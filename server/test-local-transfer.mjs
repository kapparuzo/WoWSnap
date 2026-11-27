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
  const health = await fetch(base + '/healthz');
  assert.equal(health.status, 200);
  assert.equal(await health.text(), 'wowsnap-relay');
  assert.equal((await fetch(base + '/inbox')).status, 401);
  assert.equal((await request(alice, '/send/bob', 'POST', image)).status, 201);
  const secondImage = Buffer.concat([image, Buffer.from([0])]);
  assert.equal((await request(alice, '/send/bob', 'POST', secondImage)).status, 201);
  const listed = await (await request(bob, '/inbox')).json();
  assert.equal(listed.length, 2);
  const [first, selected] = listed;
  assert.equal(selected.from, 'alice');
  assert.notEqual(first.id, selected.id);
  assert.deepEqual(await (await request(bob, '/inbox')).json(), listed);

  const path = '/open/' + selected.id;
  assert.equal((await request(alice, path, 'POST')).status, 404);
  const results = await Promise.all([request(bob, path, 'POST'), request(bob, path, 'POST')]);
  assert.deepEqual(results.map(r => r.status).sort(), [200, 404]);
  assert.deepEqual(Buffer.from(await results.find(r => r.ok).arrayBuffer()), secondImage);
  assert.deepEqual(await (await request(bob, '/inbox')).json(), [first]);

  const remaining = await request(bob, '/open/' + first.id, 'POST');
  assert.equal(remaining.status, 200);
  assert.deepEqual(Buffer.from(await remaining.arrayBuffer()), image);
  assert.deepEqual(await (await request(bob, '/inbox')).json(), []);
  console.log('OK: two snaps listed without consumption, selected by ID, recipient only, consumed once.');
} finally {
  server.close();
}
