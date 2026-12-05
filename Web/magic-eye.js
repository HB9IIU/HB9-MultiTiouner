// Vintage phosphor eye, shared by Receiver and Auto Monitor. No network polling.
(()=>{
const rates=['1/4','1/3','2/5','1/2','3/5','2/3','3/4','4/5','5/6','8/9','9/10'];
// Approximate normal-frame DVB-S2 Es/N0 references, matching core dvbs_s2.cpp table 13.
// These guide the visual scale; they are not a measurement of decoder margin.
const references={QPSK:[-2.35,-1.24,-.30,1,2.23,3.10,4.03,4.68,5.18,6.20,6.42],
'8PSK':[null,null,null,null,5.50,6.62,7.91,null,9.35,10.69,10.98],
'16APSK':[null,null,null,null,null,8.97,10.21,11.03,11.61,12.89,13.13],
'32APSK':[null,null,null,null,null,null,12.73,13.64,14.28,15.69,16.05]};
const clamp=x=>Math.max(0,Math.min(1,x)),eyes=new Set();let animation=0,lastFrame=0;
function tick(now){animation=0;if(now-lastFrame<33){animation=requestAnimationFrame(tick);return;}const dt=Math.min(.1,(now-lastFrame)/1000||.033);lastFrame=now;let moving=false;
for(const eye of eyes){if(!eye.node.isConnected){eyes.delete(eye);continue;}const alpha=1-Math.exp(-dt/(eye.target<eye.value?.10:.22));eye.value+=(eye.target-eye.value)*alpha;eye.light+=(eye.bright-eye.light)*alpha;if(Math.abs(eye.value-eye.target)>.002||Math.abs(eye.light-eye.bright)>.002)moving=true;else{eye.value=eye.target;eye.light=eye.bright;}eye.draw();}if(moving)animation=requestAnimationFrame(tick);}
function wake(){if(!animation){lastFrame=performance.now()-33;animation=requestAnimationFrame(tick);}}
class MagicEye{
constructor(parent){this.node=document.createElement('div');this.node.style.cssText='display:flex;align-items:center;justify-content:center;gap:8px;flex-shrink:0;min-width:0;min-height:72px';this.canvas=document.createElement('canvas');this.canvas.style.cssText='width:72px;height:72px;display:block';this.canvas.setAttribute('role','img');this.caption=document.createElement('span');this.caption.style.cssText='font-size:12px;color:#a9bbd3;white-space:pre-line;font-variant-numeric:tabular-nums;display:block;flex:0 0 52px;width:52px;line-height:18px';this.node.append(this.canvas,this.caption);parent.append(this.node);this.value=this.target=this.light=this.bright=0;eyes.add(this);this.update(null);}
update(ch,running=true){this.updated=performance.now();const valid=!!(running&&ch?.enabled&&ch.locked&&!ch.error&&typeof ch.mer==='number'&&Number.isFinite(ch.mer));let reference=ch?.standard===2?references[ch.modulation]?.[rates.indexOf(ch.fec)]:null;
// Optional browser preference: scale overrides per DVB standard/modulation/FEC.
let goodMargin=5;try{const options=JSON.parse(localStorage.getItem('magicEyeScale')||'{}');if(Number.isFinite(options.goodMarginDb)&&options.goodMarginDb>0)goodMargin=options.goodMarginDb;const custom=options.thresholds?.[`${ch?.standard}:${ch?.modulation}:${ch?.fec}`];if(Number.isFinite(custom))reference=custom;}catch{}
const known=Number.isFinite(reference),fraction=valid?clamp(known?(ch.mer-reference)/goodMargin:ch.mer/15):0;
this.target=valid?.12+.88*fraction:0;this.bright=valid?1:0;
this.caption.textContent=valid?'MER\n'+ch.mer.toFixed(1)+' dB':(ch?.locked?'MER\nunavailable':'No lock');
this.node.title=valid?(known?'MER quality indication using an approximate modulation/FEC reference; not a measured decoding margin.':'MER quality indication: fallback scale 0–15 dB; decoding threshold unknown.'):'No valid locked MER measurement; RF strength is not used.';
this.canvas.setAttribute('aria-label',valid?'Signal quality, MER '+ch.mer.toFixed(1)+' dB':'Signal quality unavailable');wake();}
draw(){const c=this.canvas,dpr=Math.min(3,window.devicePixelRatio||1),size=Math.round(72*dpr);if(c.width!==size){c.width=c.height=size;}const g=c.getContext('2d');g.setTransform(dpr,0,0,dpr,0,0);g.clearRect(0,0,72,72);
const x=36,y=36,outer=28.8,cap=11.2,light=this.light;
function disc(radius,gradient){g.fillStyle=gradient;g.beginPath();g.arc(x,y,radius,0,Math.PI*2);g.fill();}
let metal=g.createLinearGradient(10,8,62,64);metal.addColorStop(0,'#5c5f5d');metal.addColorStop(.45,'#222623');metal.addColorStop(.7,'#4a4d4b');metal.addColorStop(1,'#181b19');disc(35.6,metal);
disc(33.3,'#030504');let glass=g.createRadialGradient(x,y,0,x,y,32.8);glass.addColorStop(0,'#0c1510');glass.addColorStop(.8,'#050a07');glass.addColorStop(.93,'#3a3830');glass.addColorStop(1,'#161614');disc(32.8,glass);
if(light>.01){g.save();g.globalAlpha=light;let glow=g.createRadialGradient(x,y,outer*.7,x,y,outer*1.16);glow.addColorStop(0,'rgba(40,255,120,.35)');glow.addColorStop(1,'rgba(40,255,120,0)');disc(outer*1.16,glow);
let phosphor=g.createRadialGradient(x,y,0,x,y,outer);[[0,'#d6ffb0'],[.3875,'#c2ff9e'],[.5275,'#7cff98'],[.72,'#2ee874'],[.9,'#0d9e48'],[1,'#043d1c']].forEach(([p,c])=>phosphor.addColorStop(p,c));disc(outer,phosphor);
g.save();g.beginPath();g.arc(x,y,outer,0,Math.PI*2);g.clip();for(let i=0;i<240;i++){const angle=2*Math.PI*i/240,variance=((i*73)%17)/17;g.strokeStyle=i%3?'rgba(0,45,18,.14)':'rgba(235,255,230,.12)';g.lineWidth=.22;g.beginPath();g.moveTo(x+(cap+variance*2)*Math.cos(angle),y+(cap+variance*2)*Math.sin(angle));g.lineTo(x+outer*Math.cos(angle),y+outer*Math.sin(angle));g.stroke();}
const half=(2+(1-this.value)*48)*Math.PI/180;for(const angle of [Math.PI/2,Math.PI*1.5]){g.fillStyle='rgba(3,24,11,.89)';g.beginPath();g.moveTo(x,y);g.arc(x,y,outer+1,angle-half,angle+half);g.closePath();g.fill();}g.restore();g.restore();}
let centre=g.createRadialGradient(x-cap*.35,y-cap*.4,0,x,y,cap*1.4);centre.addColorStop(0,'#2c312e');centre.addColorStop(.7,'#0d100e');centre.addColorStop(1,'#020302');disc(cap,centre);
if(light>.01){g.strokeStyle=`rgba(110,255,150,${.43*light})`;g.lineWidth=1;g.beginPath();g.arc(x,y,cap-.6,0,Math.PI*2);g.stroke();}
let reflection=g.createRadialGradient(25,22,0,25,22,17);reflection.addColorStop(0,'rgba(255,255,255,.24)');reflection.addColorStop(1,'rgba(255,255,255,0)');g.fillStyle=reflection;g.beginPath();g.ellipse(25,22,17,14,0,0,Math.PI*2);g.fill();
g.strokeStyle='rgba(255,255,255,.13)';g.lineWidth=.9;g.lineCap='round';g.beginPath();g.arc(x,y,30.2,.26,1.22);g.stroke();}

}
setInterval(()=>{for(const eye of eyes){if(!eye.node.isConnected){eyes.delete(eye);continue;}if(performance.now()-eye.updated>1800&&eye.bright){eye.update(null);}}},1000);
window.MagicEye=MagicEye;
})();