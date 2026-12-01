import fs from 'node:fs/promises';
import path from 'node:path';
import zlib from 'node:zlib';

const base = 'http://127.0.0.1:5115';
const output = path.resolve('docs/screenshots');
await fs.mkdir(output, { recursive: true });
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));

const debugPort = process.env.CDP_PORT ?? '9222';
const targets = await (await fetch(`http://127.0.0.1:${debugPort}/json/list`)).json();
const page = targets.find(target => target.type === 'page');
if (!page) throw new Error('Edge page target табылмады.');
const socket = new WebSocket(page.webSocketDebuggerUrl);
await new Promise((resolve, reject) => { socket.addEventListener('open', resolve, { once: true }); socket.addEventListener('error', reject, { once: true }); });
let sequence = 0;
const pending = new Map();
socket.addEventListener('message', event => {
  const message = JSON.parse(event.data);
  if (!message.id || !pending.has(message.id)) return;
  const { resolve, reject } = pending.get(message.id); pending.delete(message.id);
  message.error ? reject(new Error(message.error.message)) : resolve(message.result);
});
function send(method, params = {}) {
  return new Promise((resolve, reject) => { const id = ++sequence; pending.set(id, { resolve, reject }); socket.send(JSON.stringify({ id, method, params })); });
}
async function evaluate(expression) {
  const result = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
  if (result.exceptionDetails) throw new Error(result.exceptionDetails.text);
  return result.result?.value;
}
async function navigate(url) {
  await send('Page.navigate', { url: `${base}${url}` });
  await sleep(900);
}
async function screenshot(name) {
  await evaluate('window.scrollTo(0, 0)');
  const { data } = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: false });
  await fs.writeFile(path.join(output, name), Buffer.from(data, 'base64'));
}
async function setFile(selector, filePath) {
  const { root } = await send('DOM.getDocument', { depth: 1 });
  const { nodeId } = await send('DOM.querySelector', { nodeId: root.nodeId, selector });
  if (!nodeId) throw new Error(`File input табылмады: ${selector}`);
  await send('DOM.setFileInputFiles', { nodeId, files: [path.resolve(filePath)] });
}
async function fillStudent(suffix) {
  await evaluate(`(() => {
    const set=(name,value)=>{ const el=document.querySelector('[name="'+name+'"]'); el.value=value; el.dispatchEvent(new Event('input',{bubbles:true})); };
    set('FirstName','Сынақ'); set('LastName','Студенті ${suffix}'); set('Specialty','Ақпараттық технологиялар');
    set('Email','capture${suffix}@studenthub.kz'); set('Course','2');
  })()`);
}
async function submitForm() {
  await evaluate(`(async()=>{const form=document.querySelector('form.card-panel');const response=await fetch(form.action,{method:'POST',body:new FormData(form),credentials:'include'});const html=await response.text();document.open();document.write(html);document.close();})()`);
  await sleep(600);
}

await send('Page.enable'); await send('Runtime.enable'); await send('DOM.enable');
await send('Emulation.setDeviceMetricsOverride', { width: 1440, height: 1000, deviceScaleFactor: 1, mobile: false });

await navigate('/Account/Login');
await evaluate(`(() => { document.querySelector('[name="Email"]').value='admin@studenthub.kz'; document.querySelector('[name="Password"]').value='Admin123!'; document.querySelector('form').requestSubmit(); })()`);
await sleep(1300);

const assets = path.resolve('tools/screenshot-assets'); await fs.mkdir(assets, { recursive: true });
if (!process.argv.includes('--validation-only')) {
await navigate('/Students?pageNumber=1'); await screenshot('01-students-page-1.png');
await navigate('/Students?pageNumber=2'); await screenshot('02-students-page-2.png');
await navigate('/Students?searchString=' + encodeURIComponent('Назерке')); await screenshot('03-search-results.png');
await navigate('/Students?searchString=' + encodeURIComponent('МұндайСтудентЖоқ')); await screenshot('04-empty-search.png');
await navigate('/Students?searchString=' + encodeURIComponent('а') + '&pageNumber=2'); await screenshot('05-search-pagination.png');

const pngPath = path.join(assets, 'avatar.png');
await fs.writeFile(pngPath, makePng());
await navigate('/Students/Create'); await fillStudent('Avatar'); await setFile('#ProfileImage', pngPath); await sleep(400); await screenshot('06-avatar-upload.png');
await submitForm();
await navigate('/Students?searchString=' + encodeURIComponent('Студенті Avatar')); 
const detailHref = await evaluate(`document.querySelector('.student-actions a')?.getAttribute('href')`);
if (!detailHref) throw new Error('Жаңа студенттің профилі табылмады.');
await navigate(detailHref); await screenshot('07-student-profile.png');
}

const svgPath = path.join(assets, 'not-image.svg'); await fs.writeFile(svgPath, '<svg xmlns="http://www.w3.org/2000/svg"><text>not allowed</text></svg>');
console.log('invalid-extension:start');
await navigate('/Students/Create'); await fillStudent('Svg'); await evaluate(`{const old=document.querySelector('#ProfileImage');old.replaceWith(old.cloneNode(true));}`); await setFile('#ProfileImage', svgPath); await submitForm(); await screenshot('08-invalid-extension.png');
console.log('invalid-extension:done');

const largePath = path.join(assets, 'large.png'); await fs.writeFile(largePath, Buffer.alloc(2 * 1024 * 1024 + 1, 1));
console.log('large-file:start');
await navigate('/Students/Create'); await fillStudent('Large'); await evaluate(`{const old=document.querySelector('#ProfileImage');old.replaceWith(old.cloneNode(true));}`); await setFile('#ProfileImage', largePath); await submitForm(); await screenshot('09-file-size-limit.png');
console.log('large-file:done');

const fakePath = path.join(assets, 'fake.png'); await fs.writeFile(fakePath, Buffer.from([137,80,78,71,13,10,26,10,1,2,3,4]));
console.log('fake-image:start');
await navigate('/Students/Create'); await fillStudent('Fake'); await setFile('#ProfileImage', fakePath); await submitForm(); await screenshot('10-invalid-image-content.png');
console.log('fake-image:done');
socket.close();

function makePng() {
  const signature = Buffer.from([137,80,78,71,13,10,26,10]);
  const header = Buffer.alloc(13); header.writeUInt32BE(96,0); header.writeUInt32BE(96,4); header[8]=8; header[9]=6;
  const rows=[]; for(let y=0;y<96;y++){ const row=Buffer.alloc(1+96*4); for(let x=0;x<96;x++){const i=1+x*4; row[i]=49;row[i+1]=87;row[i+2]=213;row[i+3]=255;} rows.push(row); }
  return Buffer.concat([signature, chunk('IHDR',header), chunk('IDAT',zlib.deflateSync(Buffer.concat(rows))), chunk('IEND',Buffer.alloc(0))]);
}
function chunk(type,data){const name=Buffer.from(type);const length=Buffer.alloc(4);length.writeUInt32BE(data.length);const crc=Buffer.alloc(4);crc.writeUInt32BE(crc32(Buffer.concat([name,data])));return Buffer.concat([length,name,data,crc]);}
function crc32(data){let crc=0xffffffff;for(const value of data){crc^=value;for(let i=0;i<8;i++)crc=(crc&1)?(crc>>>1)^0xedb88320:crc>>>1;}return (~crc)>>>0;}
