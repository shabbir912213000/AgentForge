// The authenticated hub offers WebSockets only. Accept the JSON handshake,
// pings and one receive-only notification. Only HTTP can supply view data.
export function listenForUpdates(onLive: () => void, invalidate: () => void, onLost: () => void) {
  const url = new URL('/api/v1/updates', location.origin)
  url.protocol = url.protocol === 'https:' ? 'wss:' : 'ws:'
  const socket = new WebSocket(url)
  const separator = '\x1e'
  let live = false
  let closed = false
  let revision: number | undefined
  let lastMessage = Date.now()

  function stop() {
    if (closed) return
    closed = true
    clearInterval(timer)
    socket.close()
  }

  function lost() {
    if (closed) return
    stop()
    onLost()
  }

  function send(message: object) {
    try {
      socket.send(JSON.stringify(message) + separator)
    } catch {
      lost()
    }
  }

  const timer = setInterval(() => {
    if (!live || Date.now() - lastMessage >= 35000) lost()
    else send({ type: 6 })
  }, 10000)
  socket.onopen = () => { if (!closed) send({ protocol: 'json', version: 1 }) }
  socket.onerror = socket.onclose = lost
  socket.onmessage = ({ data }) => {
    if (closed) return
    if (typeof data !== 'string' || data.length > 16384 || !data.endsWith(separator)) return lost()
    for (const frame of data.slice(0, -1).split(separator)) {
      try {
        const message = JSON.parse(frame)
        lastMessage = Date.now()
        if (!live) {
          if (typeof message !== 'object' || Array.isArray(message) || Object.keys(message).length) return lost()
          live = true
          onLive()
        } else if (message.type === 1 && message.target === 'Invalidate') {
          const next = message.arguments?.[0]?.revision
          if (!Number.isSafeInteger(next) || next < 1) return lost()
          // Always read a full snapshot, including on gaps and sequence resets.
          if (revision !== next) invalidate()
          revision = next
        } else if (message.type !== 6) return lost()
      } catch {
        return lost()
      }
    }
  }
  return stop
}
