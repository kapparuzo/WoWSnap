import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { randomBytes } from 'node:crypto';
import { join, resolve } from 'node:path';
import { createRelay } from './local-relay.mjs';

const [action, folder, endpoint, count = '2'] = process.argv.slice(2);
if (!folder) throw Error('node server/host.mjs init ORDNER HTTPS-URL [ANZAHL], serve ORDNER oder check URL [PFAD-ZU-peer.json]');
if (action === 'check') {
  await checkRelay(folder, endpoint);
} else {
  runHost();
}

async function checkRelay(address, peerPath) {
  const url = new URL(address);
  const local = ['localhost', '127.0.0.1', '[::1]'].includes(url.hostname);
  if ((url.protocol !== 'https:' && !(local && url.protocol === 'http:')) ||
      url.pathname !== '/' || url.search || url.hash || url.username || url.password) {
    throw Error('Eine HTTPS-Basisadresse ohne Unterpfad angeben. HTTP ist für lokale Tests möglich.');
  }
  const request = (path, headers) => fetch(new URL(path, url), {
    headers, redirect: 'manual', signal: AbortSignal.timeout(8000),
  });
  let health;
  try {
    health = await request('/healthz');
  } catch (error) {
    throw Error(`Relay nicht erreichbar: ${error.cause?.code ?? error.name}`);
  }
  if (health.status !== 200 || await health.text() !== 'wowsnap-relay') {
    throw Error(`Die Adresse führt nicht zum WoWSnap-Relay (HTTP ${health.status}).`);
  }
  console.log('WoWSnap-Relay erreichbar.');
  if (!peerPath) return;
  const peer = JSON.parse(readFileSync(peerPath, 'utf8'));
  if (typeof peer.token !== 'string' || !/^[0-9a-f]{64}$/.test(peer.token)) {
    throw Error('Die ausgewählte peer.json enthält keinen gültigen Zugangsschlüssel.');
  }
  const inbox = await request('/inbox', { authorization: 'Bearer ' + peer.token });
  if (inbox.status === 401) throw Error('Relay erreichbar, Zugangsschlüssel abgelehnt.');
  if (inbox.status !== 200) throw Error(`Posteingang liefert HTTP ${inbox.status}.`);
  console.log('Zugang bestätigt.');
}

function runHost() {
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
    if (Boolean(process.env.WOWSNAP_CERT) !== Boolean(process.env.WOWSNAP_KEY)) {
      throw Error('WOWSNAP_CERT und WOWSNAP_KEY müssen gemeinsam gesetzt sein.');
    }
    const tls = process.env.WOWSNAP_CERT && process.env.WOWSNAP_KEY
      ? {cert: readFileSync(process.env.WOWSNAP_CERT), key: readFileSync(process.env.WOWSNAP_KEY)} : undefined;
    const addr = process.env.WOWSNAP_BIND || (tls ? '0.0.0.0' : '127.0.0.1');
    const port = Number(process.env.WOWSNAP_PORT || (tls ? 8443 : 8765));
    if (!Number.isInteger(port) || port < 1 || port > 65535) throw Error('WOWSNAP_PORT muss zwischen 1 und 65535 liegen.');
    const server = createRelay(new Map(peers.map(p => ['Bearer '+p.token, String(p.peer)])),tls);
    server.on('error', (error) => {
      console.error(`Relay-Start fehlgeschlagen auf ${addr}:${port} (${error.code ?? error.message}).`);
      process.exitCode = 1;
    });
    server.listen(port,addr,()=>console.log('WoWSnap Relay: '+addr+':'+port));
  } else throw Error('init oder serve erforderlich.');
}
