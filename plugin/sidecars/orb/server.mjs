import http from 'node:http'
import { randomBytes, timingSafeEqual } from 'node:crypto'
import { spawn, execFile } from 'node:child_process'
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { homedir } from 'node:os'
import { join } from 'node:path'
import { promisify } from 'node:util'

const execFileAsync = promisify(execFile)

const LS_ADDRESS = process.env.ANTIGRAVITY_LS_ADDRESS || ''
const CSRF_TOKEN = process.env.ANTIGRAVITY_CSRF_TOKEN || ''
const AGENTAPI_EXE = process.env.ANTIGRAVITY_AGENTAPI_EXE || ''
const APP_DATA_DIR = process.env.ANTIGRAVITY_APP_DATA_DIR || join(homedir(), '.gemini', 'antigravity')
const LOCAL_APP_DATA = process.env.LOCALAPPDATA || join(homedir(), 'AppData', 'Local')
const RUNTIME_DIR = join(LOCAL_APP_DATA, 'agy-orb')
const RUNTIME_FILE = join(RUNTIME_DIR, 'runtime.json')
const ORB_DIR = join(APP_DATA_DIR, 'scratch', 'agy-orb')
const ORB_EXE = join(ORB_DIR, 'AgyOrb.exe')
const TOKEN = randomBytes(32).toString('hex')

let activeConversationId = ''
let orbChild = null

function checkToken(req) {
  const auth = String(req.headers.authorization || '')
  const provided = auth.startsWith('Bearer ') ? auth.slice(7).trim() : String(req.headers['x-orb-token'] || '').trim()
  if (!provided || provided.length !== TOKEN.length) return false
  try {
    return timingSafeEqual(Buffer.from(provided), Buffer.from(TOKEN))
  } catch {
    return false
  }
}

async function callLS(method, payload = {}) {
  if (!LS_ADDRESS || !CSRF_TOKEN) {
    throw new Error('ANTIGRAVITY_LS_ADDRESS or ANTIGRAVITY_CSRF_TOKEN not set')
  }
  const url = `http://${LS_ADDRESS}/product.v1.ConversationService/${method}`
  const res = await fetch(url, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      'Connect-Protocol-Version': '1',
      'x-antigravity-csrf-token': CSRF_TOKEN,
    },
    body: JSON.stringify(payload),
  })
  if (!res.ok) {
    const errText = await res.text().catch(() => '')
    throw new Error(`${method} failed (${res.status}): ${errText.slice(0, 200)}`)
  }
  return await res.json()
}

function parseTranscript(convId) {
  if (!convId || !/^[0-9a-f-]{8,}$/i.test(convId)) return { messages: [], liveSteps: [] }
  const logPath = join(APP_DATA_DIR, 'brain', convId, '.system_generated', 'logs', 'transcript.jsonl')
  if (!existsSync(logPath)) return { messages: [], liveSteps: [] }
  try {
    const raw = readFileSync(logPath, 'utf8')
    const lines = raw.split(/\r?\n/)
    const out = []
    let liveSteps = []
    for (let i = 0; i < lines.length; i++) {
      const line = lines[i].trim()
      if (!line) continue
      let obj
      try { obj = JSON.parse(line) } catch { continue }
      // Capture latest update_steps checklist
      if (Array.isArray(obj.tool_calls)) {
        for (const tc of obj.tool_calls) {
          if (tc && tc.name === 'update_steps' && tc.args && Array.isArray(tc.args.steps)) {
            liveSteps = tc.args.steps
              .filter((st) => st && st.title)
              .map((st) => ({ title: String(st.title), status: String(st.status || 'pending') }))
          }
        }
      }
      const type = String(obj.type || obj.role || '').toUpperCase()
      const source = String(obj.source || '').toUpperCase()
      if (type === 'USER_INPUT' || type === 'USER' || type === 'USER_MESSAGE' || source === 'USER_EXPLICIT' || obj.role === 'user') {
        const rawText = extractText(obj.content ?? obj.text ?? '')
        const cleanUser = stripUserWrapper(rawText)
        if (cleanUser) out.push({ id: `u-${obj.step_index ?? i}`, role: 'user', text: cleanUser })
      } else if (type === 'PLANNER_RESPONSE' || type === 'ASSISTANT' || type === 'MODEL' || obj.role === 'assistant' || obj.role === 'model') {
        const text = extractText(obj.response ?? obj.content ?? obj.text ?? '')
        if (text) out.push({ id: `a-${obj.step_index ?? i}`, role: 'assistant', text })
      }
    }
    return { messages: out.slice(-50), liveSteps }
  } catch {
    return { messages: [], liveSteps: [] }
  }
}

function stripUserWrapper(s) {
  if (!s) return ''
  const matches = [...s.matchAll(/<USER_REQUEST>\s*([\s\S]*?)\s*<\/USER_REQUEST>/gi)]
  if (matches.length > 0) {
    return matches.map((m) => m[1].trim()).filter(Boolean).join('\n\n')
  }
  return s
    .replace(/<ADDITIONAL_METADATA>[\s\S]*?<\/ADDITIONAL_METADATA>/gi, '')
    .replace(/<SYSTEM_MESSAGE>[\s\S]*?<\/SYSTEM_MESSAGE>/gi, '')
    .trim()
}

function extractText(val) {
  if (typeof val === 'string') return val.trim()
  if (Array.isArray(val)) {
    const parts = []
    for (const item of val) {
      if (typeof item === 'string') parts.push(item)
      else if (item && typeof item.text === 'string') parts.push(item.text)
    }
    return parts.join('\n').trim()
  }
  if (val && typeof val === 'object' && typeof val.text === 'string') {
    return val.text.trim()
  }
  return ''
}

async function listSessions() {
  const data = await callLS('ListConversations', { pageSize: 30, includeArchived: false })
  const list = Array.isArray(data?.conversations) ? data.conversations : []
  return list
    .filter((c) => c && c.id && !c.annotations?.archived && !c.metadata?.parentConversationId)
    .map((c) => ({
      id: c.id,
      title: String(c.annotations?.title || c.state?.summary || c.id.slice(0, 8)).trim(),
      runState: String(c.state?.runState || 'RUN_STATE_IDLE'),
      updateTime: String(c.state?.updateTime || ''),
      projectId: String(c.metadata?.projectId || ''),
      pinned: Boolean(c.annotations?.pinned),
    }))
}

async function sendUserMessage(convId, text, model = '') {
  const safeModel = typeof model === 'string' && /^[A-Za-z0-9._:-]{1,64}$/.test(model.trim()) && !model.trim().startsWith('-')
    ? model.trim()
    : ''
  const args = ['send-message', '--as-user']
  if (safeModel) args.push('--model', safeModel)
  args.push(convId, text)
  const file = AGENTAPI_EXE || 'agentapi'
  const execArgs = AGENTAPI_EXE ? ['agentapi', ...args] : args
  await execFileAsync(file, execArgs, {
    windowsHide: true,
    encoding: 'utf8',
    maxBuffer: 2 * 1024 * 1024,
  })
}

function readBody(req) {
  return new Promise((resolve) => {
    const chunks = []
    req.on('data', (c) => chunks.push(c))
    req.on('end', () => {
      try { resolve(JSON.parse(Buffer.concat(chunks).toString('utf8') || '{}')) }
      catch { resolve({}) }
    })
  })
}

function sendJson(res, status, obj) {
  const body = JSON.stringify(obj)
  res.writeHead(status, {
    'Content-Type': 'application/json; charset=utf-8',
    'Content-Length': Buffer.byteLength(body),
    'Cache-Control': 'no-store',
  })
  res.end(body)
}

const server = http.createServer(async (req, res) => {
  const url = new URL(req.url || '/', 'http://127.0.0.1')
  const pathname = url.pathname

  if (req.method === 'GET' && pathname === '/api/health') {
    sendJson(res, 200, { ok: true, service: 'agy-orb', activeConversationId })
    return
  }

  if (!checkToken(req)) {
    sendJson(res, 401, { ok: false, error: 'unauthorized' })
    return
  }

  try {
    if (req.method === 'GET' && pathname === '/api/state') {
      const sessions = await listSessions()
      if (!activeConversationId || !sessions.some((s) => s.id === activeConversationId)) {
        activeConversationId = sessions[0]?.id || ''
      }
      const active = sessions.find((s) => s.id === activeConversationId) || null
      const phase = active && active.runState === 'RUN_STATE_RUNNING' ? 'thinking' : 'idle'
      const parsed = parseTranscript(activeConversationId)
      sendJson(res, 200, {
        ok: true,
        phase,
        activeConversationId,
        sessions,
        liveSteps: parsed.liveSteps,
        messages: parsed.messages,
      })
      return
    }

    if (req.method === 'POST' && pathname === '/api/sessions/select') {
      const body = await readBody(req)
      const id = String(body.conversationId || '').trim()
      if (id) activeConversationId = id
      sendJson(res, 200, { ok: true, activeConversationId })
      return
    }

    if (req.method === 'POST' && pathname === '/api/sessions/new') {
      const created = await callLS('CreateConversation', {
        title: '',
        model: 'flash',
        tags: ['agy-orb'],
        prompt: [],
      })
      const newId = String(created?.conversation?.id || '')
      if (newId) activeConversationId = newId
      sendJson(res, 200, { ok: true, activeConversationId })
      return
    }

    if (req.method === 'POST' && pathname === '/api/messages') {
      const body = await readBody(req)
      const text = String(body.text || '').trim()
      const model = String(body.model || '').trim()
      if (!text) {
        sendJson(res, 400, { ok: false, error: 'empty text' })
        return
      }
      let targetId = String(body.conversationId || activeConversationId || '').trim()
      if (!targetId) {
        const created = await callLS('CreateConversation', {
          title: '',
          model: model || 'flash',
          tags: ['agy-orb'],
          prompt: [{ text }],
        })
        targetId = String(created?.conversation?.id || '')
        activeConversationId = targetId
        sendJson(res, 200, { ok: true, conversationId: targetId })
        return
      }
      await sendUserMessage(targetId, text, model)
      sendJson(res, 200, { ok: true, conversationId: targetId })
      return
    }

    sendJson(res, 404, { ok: false, error: 'not found' })
  } catch (err) {
    sendJson(res, 500, { ok: false, error: String(err?.message || err) })
  }
})

function startOrbExe() {
  if (!existsSync(ORB_EXE)) {
    console.error('[agy-orb] AgyOrb.exe missing:', ORB_EXE)
    return
  }
  orbChild = spawn(ORB_EXE, [], {
    cwd: ORB_DIR,
    stdio: 'ignore',
    windowsHide: false,
  })
  orbChild.on('exit', () => { orbChild = null })
  orbChild.on('error', (err) => console.error('[agy-orb] spawn error:', err?.message))
}

server.listen(0, '127.0.0.1', () => {
  const addr = server.address()
  const port = typeof addr === 'object' && addr ? addr.port : 0
  mkdirSync(RUNTIME_DIR, { recursive: true })
  writeFileSync(RUNTIME_FILE, JSON.stringify({
    pid: process.pid,
    port,
    token: TOKEN,
    updatedAt: new Date().toISOString(),
  }, null, 2), 'utf8')
  console.log(`[agy-orb] standalone sidecar listening on 127.0.0.1:${port}`)
  startOrbExe()
})

function shutdown() {
  if (orbChild) {
    try { orbChild.kill() } catch {}
    orbChild = null
  }
  server.close(() => process.exit(0))
  setTimeout(() => process.exit(0), 1000)
}

process.on('SIGTERM', shutdown)
process.on('SIGINT', shutdown)
