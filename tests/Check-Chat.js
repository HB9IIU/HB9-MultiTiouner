const fs = require('fs'), vm = require('vm'), assert = require('assert');
const html = fs.readFileSync('Web/index.html', 'utf8');
const scripts = [...html.matchAll(/<script(?:\s[^>]*)?>([\s\S]*?)<\/script>/g)].map(m => m[1]);
const script = scripts.find(s => s.includes('BATC wideband chat (/api/chat)'));
assert(script, 'chat script not found');
const elements = new Map();
function el(id) {
  if (!elements.has(id)) elements.set(id, {value:'', textContent:'', disabled:false, hidden:false, style:{}, children:[], classList:{contains:()=>false,toggle(){},remove(){}}, setAttribute(){}, addEventListener(){}, focus(){}, replaceChildren(){}, append(){}, getBoundingClientRect(){return {left:0,top:0}}});
  return elements.get(id);
}
let sent = [], fail = false;
const context = {document:{querySelector:el, hidden:false}, localStorage:{getItem(){return ''},setItem(){}}, console, setInterval(){}, setTimeout(){}, innerWidth:1000, innerHeight:800, fetch:async (url,options)=>{sent.push({url,options});return {ok:!fail,statusText:'Conflict',json:async()=>fail?{error:'Not connected'}:{accepted:true}}}};
vm.runInNewContext(script, context);
el('#chat-call').value='HB9DUG (service01)';el('#chat-call').oninput();
assert.equal(el('#chat-call').value,'HB9DUG (service01)');
assert.equal(el('#chat-as').textContent,'You appear as: HB9DUG (service01)');
el('#chat-name').value='Michel';el('#chat-name').oninput();el('#chat-input').value='hello';
(async()=>{
 await el('#chat-form').onsubmit({preventDefault(){}});
 assert.equal(sent.length,1);assert.equal(sent[0].url,'/api/chat/send');assert.equal(sent[0].options.method,'POST');
 assert.deepEqual(JSON.parse(sent[0].options.body),{callsign:'HB9DUG (service01)',name:'Michel',text:'hello'});
 assert.equal(el('#chat-input').value,'');
 fail=true;el('#chat-input').value='retry';await el('#chat-form').onsubmit({preventDefault(){}});
 assert.equal(el('#chat-note').textContent,'Not connected');assert.equal(el('#chat-input').value,'retry');
 const rows=[{dataset:{name:'HB9DUG Michel',message:'Beacon received'},hidden:false},{dataset:{name:'B',message:'Hello there'},hidden:false}];
 el('#chat-messages').children=rows;
 el('#chat-search').value='BEACON';el('#chat-search').oninput();
 assert.equal(rows[0].hidden,false);assert.equal(rows[1].hidden,true);assert.equal(el('#chat-search-count').textContent,'1 match');
 el('#chat-search').value='hb9dug';el('#chat-search').oninput();
 assert.equal(rows[0].hidden,false);assert.equal(rows[1].hidden,true);
 el('#chat-search').value='michel';el('#chat-search').oninput();
 assert.equal(rows[0].hidden,false);assert.equal(rows[1].hidden,true);
 el('#chat-search').value='missing';el('#chat-search').oninput();
 assert.equal(rows[0].hidden,true);assert.equal(rows[1].hidden,true);assert.equal(el('#chat-search-count').textContent,'0 matches');
 el('#chat-search').value='';el('#chat-search').oninput();
 assert.equal(rows[0].hidden,false);assert.equal(rows[1].hidden,false);
 console.log('PASS: chat sends correct request and preserves text on server error (mocked; no message posted)');
})().catch(e=>{console.error(e);process.exitCode=1});
