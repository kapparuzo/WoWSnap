import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { randomBytes } from 'node:crypto';
import { join, resolve } from 'node:path';
import { createRelay } from './local-relay.mjs';

const [action, folder, endpoint, count = '2'] = process.argv.slice(2);
if (!folder) throw Error('node server/host.mjs init ORDNER HTTPS-URL [ANZAHL] oder serve ORDNER');
const dir = resolve(folder);
if (action === 'init') {
  const url = new URL(endpoint);
  if (url.protocol !== 'https:' && !(url.protocol === 'http:' && ['localhost','127.0.0.1'].includes(url.hostname)))
    throw Error('HTTPS-Adresse oder lokaler Test erforderlich.');
  if (!Number.isInteger(+count) || +count < 2 || +count > 254) throw Error('2 bis 254 Plätze.');
  mkdirSync(dir); // Never replace an existing group.
  const peers = [];
  for (let peer = 1; peer <= +count; peer++) {
    const token = randomBytes(32).toString('hex');
    peers.push({peer, token});
    const peerDir = join(dir, 'player-' + peer);
    mkdirSync(peerDir);
    writeFileSync(join(peerDir,'peer.json'), JSON.stringify({peer,token,url:url.href}), {mode:0o600});
  }
  writeFileSync(join(dir,'relay.json'), JSON.stringify(peers), {mode:0o600});
  console.log('Ein eigener player-Ordner pro Spieler. relay.json bleibt beim Host.');
} else if (action === 'serve') {
  const peers = JSON.parse(readFileSync(join(dir,'relay.json')));
  const tls = process.env.WOWSNAP_CERT && process.env.WOWSNAP_KEY
    ? {cert: readFileSync(process.env.WOWSNAP_CERT), key: readFileSync(process.env.WOWSNAP_KEY)} : undefined;
  const addr = tls ? '0.0.0.0' : '127.0.0.1';
  const port = Number(process.env.WOWSNAP_PORT || (tls ? 8443 : 8765));
  const server = createRelay(new Map(peers.map(p => ['Bearer '+p.token, String(p.peer)])),tls);
  server.listen(port,addr,()=>console.log('WoWSnap Relay: '+addr+':'+port));
} else throw Error('init oder serve erforderlich.');
