import { createServer } from 'node:http';
import { createServer as createSecureServer } from 'node:https';
import { randomUUID } from 'node:crypto';

// Each provisioned peer has its own in-memory inbox.
export function createRelay(peers, tls) {
  const inboxes = new Map([...peers.values()].map(id => [id, new Map()]));
  const handler = async (req, res) => {
    const reply = (code, body = '', type = 'text/plain') => {
      res.writeHead(code, { 'Content-Type': type, 'Cache-Control': 'no-store' });
      res.end(body);
    };
    if (req.method === 'GET' && req.url === '/healthz') {
      return reply(200, 'wowsnap-relay');
    }
    const user = peers.get(req.headers.authorization);
    if (!user) return reply(401);
    const inbox = inboxes.get(user);
    if (req.method === 'GET' && req.url === '/inbox') {
      return reply(200, JSON.stringify([...inbox].map(([id, snap]) => ({ id, from: snap.from }))), 'application/json');
    }
    const open = req.url.match(/^\/open\/([a-f0-9-]+)$/);
    if (req.method === 'POST' && open) {
      const snap = inbox.get(open[1]);
      if (!snap) return reply(404);
      inbox.delete(open[1]);
      return reply(200, snap.image, 'image/jpeg');
    }
    const send = req.url.match(/^\/send\/([a-z0-9]+)$/);
    if (req.method !== 'POST' || !send || !inboxes.has(send[1]) || send[1] === user) return reply(404);
    if (req.headers['content-type'] !== 'image/jpeg') return reply(415);
    try {
      const chunks = [];
      let size = 0;
      for await (const chunk of req) {
        size += chunk.length;
        if (size > 16 * 1024 * 1024) return reply(413);
        chunks.push(chunk);
      }
      const image = Buffer.concat(chunks);
      if (image.length < 4 || image.readUInt16BE(0) !== 0xffd8) return reply(415);
      const target = inboxes.get(send[1]);
      if (target.size >= 4) return reply(429);
      target.set(randomUUID(), { from: user, image });
      reply(201);
    } catch {
      if (!res.destroyed) reply(400);
    }
  };
  return tls ? createSecureServer(tls, handler) : createServer(handler);
}
