# Reprodução da amostra web

Usar exclusivamente na cópia isolada com Forneria.Demo em Development, endereço de loopback da sonda. Usar uma pasta de evidências nova por ensaio porque a sonda acrescenta registros. A lista routes foi produzida no PowerShell por

~~~powershell
rg -o --no-filename '@page "[^"]+"' src/Forneria.Demo/Forneria.Demo.Pages/Pages/Showcase | Set-Content routes
~~~

Node 26.13.0, Playwright Core 1.66.0 e axe-core 4.14.1 instalados fora do produto. Salvar os trechos em .cjs junto a node_modules. Ajustar o caminho do Chromium instalado. Chamar node caminho-do-arquivo.cjs pasta-de-evidencias a partir da raiz da cópia. Manter o servidor local e o bloqueio das demais origens. Para a segunda rodada inverter o teste de largura do tema para 1366, salvar cruzamento.jsonl e desabilitar screenshots.

## Rotas

~~~js
const fs=require('fs'),{chromium}=require('playwright-core');
(async()=>{
const b=await chromium.launch({executablePath:process.env.LOCALAPPDATA+'/ms-playwright/chromium_headless_shell-1255/chrome-headless-shell-win64/chrome-headless-shell.exe'});
let paths=fs.readFileSync('routes','utf8').match(/\/showcase[^"]*/g),out=process.argv[2];
await Promise.all(Array.from({length:4},async()=>{
let p=await b.newPage();await p.route('**/*',r=>r.request().url().startsWith('http://127.0.0.1:51678/')?r.continue():r.abort());
while(paths.length){let path=paths.shift();try{
let res=await p.goto('http://127.0.0.1:51678'+path,{waitUntil:'domcontentloaded',timeout:20000});await p.waitForTimeout(600);
await p.addScriptTag({path:require.resolve('axe-core/axe.min.js')});
for(let w of [1366,320]){
await p.setViewportSize({width:w,height:850});
await p.evaluate(w=>document.documentElement.dataset.theme=w===320?'dark':'light',w);await p.waitForTimeout(180);
let r=await p.evaluate(async()=>{let m=document.querySelector('main')||document.body;
let a=await axe.run(m,{runOnly:{type:'tag',values:['wcag2a','wcag2aa','wcag21a','wcag21aa','wcag22aa']}});
return {scope:m.tagName,theme:getComputedStyle(document.body).backgroundColor,title:m.querySelector('h1')?.innerText,dom:m.querySelectorAll('*').length,extra:document.documentElement.scrollWidth-innerWidth,overflow:[...m.querySelectorAll('*')].filter(x=>x.clientWidth&&x.scrollWidth>x.clientWidth+4&&getComputedStyle(x).overflowX=='auto').slice(0,4).map(x=>x.className.toString()),incomplete:a.incomplete.map(x=>x.id),violations:a.violations.map(v=>[v.id,v.nodes.length,v.nodes[0].target,v.nodes[0].failureSummary])}});
fs.appendFileSync(out+'/rotas.jsonl',JSON.stringify({path,w,status:res.status(),...r})+'\n');
if(['/showcase/buttons','/showcase/datagrid','/showcase/tabs','/showcase/formfield','/showcase/dialog'].includes(path))await p.screenshot({path:out+'/'+path.split('/').pop()+w+'.jpg',quality:78})
}
}catch(e){console.log(path,e.message.slice(0,140))}}}));
await b.close()})()

~~~

## Interação dirigida

~~~js
const {chromium}=require("playwright-core");
(async()=>{const b=await chromium.launch({executablePath:process.env.LOCALAPPDATA+'/ms-playwright/chromium_headless_shell-1255/chrome-headless-shell-win64/chrome-headless-shell.exe'});
try{
const p=await b.newPage(),base='http://127.0.0.1:51678',out=process.argv[2];
await p.route('**/*',r=>r.request().url().startsWith(base+'/')?r.continue():r.abort());
console.log(b.version(),require('axe-core').version)
for(let [path,sel] of [['tabs','.omni-tabs-bar'],['splitter','.omni-splitter'],['buttons','.omni-section-demo'],['slider-rating','.omni-rating'],['progress-circular','.omni-progress-circular'],['/cadastros/categorias','main']]){
await p.goto(base+(path.startsWith('/')?path:'/showcase/'+path));await p.waitForTimeout(900);
let el=p.locator(sel).first();console.log(path,await p.title(),await el.count());if(!await el.count())continue;
await el.evaluate(x=>x.scrollIntoView({block:'center'}));await p.waitForTimeout(500);
if(path=='tabs'){
let tab=el.locator('[role=tab]').first();await tab.focus();
for(let key of ['Start','ArrowRight','End','Tab','Enter']){if(key!='Start')await p.keyboard.press(key);await p.waitForTimeout(180);console.log(key,await el.evaluate(x=>[...x.children].map(y=>[y.innerText,y===document.activeElement,y.tabIndex,y.ariaSelected,!!document.getElementById(y.getAttribute('aria-controls'))])))}
}
if(path=='splitter'||path=='slider-rating'||path=='progress-circular')console.log(await p.locator(path=='splitter'?'[role=separator]':path=='slider-rating'?'.omni-rating[role=img]':'[role=progressbar]').evaluateAll(xs=>xs.slice(0,5).map(x=>[x.role,x.ariaLabel,x.ariaValueNow,x.querySelectorAll('button').length])))
if(path.startsWith('/'))continue;
await p.screenshot({path:out+'/foco-'+path+'.jpg',quality:82});
await p.setViewportSize({width:320,height:790});await p.evaluate(()=>document.documentElement.dataset.theme='dark');await el.evaluate(x=>x.scrollIntoView({block:'center'}));await p.waitForTimeout(600);await p.screenshot({path:out+'/compacto-'+path+'.jpg',quality:82});await p.setViewportSize({width:1280,height:720})}
}finally{await b.close()}})()

~~~
