import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { readFile } from 'node:fs/promises';
import { once } from 'node:events';
import { createRelay } from './local-relay.mjs';

const image = await readFile(process.argv[2]);
const alice = 'Bearer ' + randomUUID();
const bob = 'Bearer ' + randomUUID();
const server = createRelay(new Map([[alice, 'alice'], [bob, 'bob']]));
server.listen(0, '127.0.0.1');
await once(server, 'listening');
const base = 'http://127.0.0.1:' + server.address().port;
const request = (token, path, method = 'GET', body) => fetch(base + path, {
  method, body, headers: { authorization: token, 'content-type': 'image/jpeg' }
});
try {
  assert.equal((await request(alice, '/send/bob', 'POST', image)).status, 201);
  const [snap] = await (await request(bob, '/inbox')).json();
  assert.equal(snap.from, 'alice');
  const path = '/open/' + snap.id;
  assert.equal((await request(alice, path, 'POST')).status, 404);
  const results = await Promise.all([request(bob, path, 'POST'), request(bob, path, 'POST')]);
  assert.deepEqual(results.map(r => r.status).sort(), [200, 404]);
  assert.deepEqual(Buffer.from(await results.find(r => r.ok).arrayBuffer()), image);
  assert.deepEqual(await (await request(bob, '/inbox')).json(), []);
  console.log('OK: ' + image.length + ' JPEG bytes, recipient only, consumed once.');
} finally {
  server.close();
}
