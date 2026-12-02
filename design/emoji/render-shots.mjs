// Headless Chrome + CDP: drive the design preview and take real, un-paused screenshots.
// usage: node render-shots.mjs <scheme a|b|c> <combo|bubble> [out.png]
import { spawn } from 'node:child_process';
import { writeFileSync, mkdtempSync, existsSync, mkdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { setTimeout as sleep } from 'node:timers/promises';

const here = dirname(fileURLToPath(import.meta.url));
const CHROME = existsSync('C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe')
  ? 'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe'
  : 'C:\\Program Files (x86)\\Google\\Chrome\\Application\\chrome.exe';
const PORT = 9333;
const scheme = process.argv[2] || 'a';
const mode = process.argv[3] || 'combo';
const out = process.argv[4] || join(here, 'shots', `${scheme}-${mode}.png`);
const base = 'file:///' + join(here, 'index.html').replace(/\\/g, '/');
mkdirSync(dirname(out), { recursive: true });

const profile = mkdtempSync(join(tmpdir(), 'dsh-emoji-'));
const chrome = spawn(CHROME, [
  '--headless=new', '--disable-gpu', '--hide-scrollbars', '--mute-audio',
  '--remote-debugging-port=' + PORT, '--user-data-dir=' + profile,
  '--window-size=1280,720', 'about:blank'
], { stdio: 'ignore' });

async function waitJson(path, tries = 80) {
  for (let i = 0; i < tries; i++) {
    try {
      const r = await fetch(`http://127.0.0.1:${PORT}${path}`);
      if (r.ok) return await r.json();
    } catch (e) {}
    await sleep(100);
  }
  throw new Error('devtools not ready: ' + path);
}

const version = await waitJson('/json/version');
const pages = await waitJson('/json/list');
const page = pages.find(p => p.type === 'page');
if (!page) throw new Error('no page target: ' + JSON.stringify(pages));

const ws = new WebSocket(page.webSocketDebuggerUrl);
await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });

let seq = 0;
const pending = new Map();
const errors = [];
ws.onmessage = ev => {
  const msg = JSON.parse(ev.data);
  if (msg.id && pending.has(msg.id)) {
    const { res, rej } = pending.get(msg.id);
    pending.delete(msg.id);
    if (msg.error) rej(new Error(JSON.stringify(msg.error))); else res(msg.result);
    return;
  }
  if (msg.method === 'Runtime.exceptionThrown') {
    errors.push(msg.params.exceptionDetails?.text || 'exception');
  }
  if (msg.method === 'Runtime.consoleAPICalled' && msg.params.type === 'error') {
    errors.push(msg.params.args?.map(a => a.value ?? a.description).join(' '));
  }
};
function send(method, params = {}) {
  const id = ++seq;
  return new Promise((res, rej) => {
    pending.set(id, { res, rej });
    ws.send(JSON.stringify({ id, method, params }));
  });
}

await send('Page.enable');
await send('Runtime.enable');
await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 720, deviceScaleFactor: 1, mobile: false });
await send('Page.navigate', { url: `${base}?only=${scheme}&clean=1&live=1` });
for (let i = 0; i < 50; i++) {
  const r = await send('Runtime.evaluate', { expression: 'document.readyState', returnByValue: true });
  if (r.result?.value === 'complete') break;
  await sleep(100);
}
await sleep(400);

const script = mode === 'bubble'
  ? `(async()=>{const s=__stages.${scheme};s.send('/kuizei 今晚吃火锅！记得点毛肚');await new Promise(r=>setTimeout(r,480));return {count:s.state.count};})()`
  : `(async()=>{const s=__stages.${scheme};for(let i=0;i<7;i++){s.tap('heart');await new Promise(r=>setTimeout(r,150));}await new Promise(r=>setTimeout(r,240));return {count:s.state.count};})()`;

const evalRes = await send('Runtime.evaluate', { expression: script, awaitPromise: true, returnByValue: true });
if (evalRes.exceptionDetails) errors.push(evalRes.exceptionDetails.text || 'eval exception');

const shot = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: false });
writeFileSync(out, Buffer.from(shot.data, 'base64'));

const label = await send('Runtime.evaluate', {
  expression: `JSON.stringify({count:__stages.${scheme}.state.count, log:document.querySelector('.stage .log').textContent, bubble:document.querySelector('.bubble-layer').className})`,
  returnByValue: true
});
console.log(JSON.stringify({
  ok: true, chrome: version.Browser, out, state: label.result?.value,
  errors
}));

ws.close();
chrome.kill();
await sleep(200);
process.exit(0);
