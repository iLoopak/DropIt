// Original atlas and abstract firework marks. PNG packing uses only Node built-ins.
// First 7 tiles are rendered original Blender geometry; no stock/VFX downloads.
import fs from 'node:fs';
import path from 'node:path';
import { deflateSync, inflateSync } from 'node:zlib';
import assert from 'node:assert/strict';
const stage=process.argv[2];
assert(stage,'usage: node atlas.mjs <stage>');
const W=1536,H=1024, table=[
 ['whole',0,0,576],['f0',599,0,300],['f1',909,0,300],['f2',1219,0,300],
 ['f3',599,311,300],['f4',909,311,300],['f5',1219,311,300],
 ['flame',0,593,330],['plume',345,628,320],['coal',684,628,320]];
const buf=Buffer.alloc(W*H*4);
const clamp=(z,l=0,h=1)=>Math.max(l,Math.min(h,z));
const mix=(a,b,t)=>a+(b-a)*t;
const ease=(t,a,b)=>{t=clamp((t-a)/(b-a));return t*t*(3-2*t)};
function rgba(k,x,y,r,g,b,a){const i=(clamp(y+k[2],0,H-1)*W+clamp(x+k[1],0,W-1))*4;buf[i]=r;buf[i+1]=g;buf[i+2]=b;buf[i+3]=a;}
function readPng(p){
 const b=fs.readFileSync(p);assert(b.subarray(0,8).equals(Buffer.from('89504e470d0a1a0a','hex')),p);
 let w=0,h=0,n=0;const blocks=[];
 for(let o=8;o+12<=b.length;){const s=b.readUInt32BE(o),t=b.toString('ascii',o+4,o+8),d=b.subarray(o+8,o+8+s);o+=s+12;
  if(t==='IHDR'){w=d.readUInt32BE();h=d.readUInt32BE(4);assert(d[8]===8&&[2,6].includes(d[9])&&d[12]===0,p);n=d[9]===6?4:3;}
  if(t==='IDAT')blocks.push(d);
 }
 const d=inflateSync(Buffer.concat(blocks));assert.equal(d.length,(w*n+1)*h,p);
 const pixels=Buffer.alloc(w*n*h);
 function paeth(a,b,c){const p=a+b-c,pa=Math.abs(p-a),pb=Math.abs(p-b),pc=Math.abs(p-c);return pa<=pb&&pa<=pc?a:pb<=pc?b:c;}
 for(let y=0;y<h;y++){
  const ro=y*(1+w*n),oo=y*w*n,t=d[ro];
  for(let i=0;i<w*n;i++){
   const a=i<n?0:pixels[oo+i-n],b=y?pixels[oo-w*n+i]:0,c=y&&i>=n?pixels[oo+i-w*n-n]:0;
   pixels[oo+i]=(d[ro+i+1]+(t===1?a:t===2?b:t===3?(a+b)>>1:t===4?paeth(a,b,c):0))&255;
  }
 }
 return {pixels,w,h,n};
}
function resample(tile, source){
 const {w,h,n,pixels}=readPng(source), sz=tile[3], valid=(x,y)=>(y*w+x)*n;
 for(let j=0;j<sz;j++)for(let i=0;i<sz;i++){
  const x=clamp((i+.5)*w/sz-.5,0,w-1),y=clamp((j+.5)*h/sz-.5,0,h-1);
  const tx=x%1,ty=y%1,xi=Math.floor(x),yi=Math.floor(y);
  const pts=[[xi,yi,(1-tx)*(1-ty)],[Math.min(xi+1,w-1),yi,tx*(1-ty)],
   [xi,Math.min(yi+1,h-1),(1-tx)*ty],[Math.min(xi+1,w-1),Math.min(yi+1,h-1),tx*ty]];
  let r=0,g=0,b=0,a=0;
  for(const [u,v,s] of pts){const q=valid(u,v),k=s*(n===4?pixels[q+3]:255);r+=pixels[q]*k;g+=pixels[q+1]*k;b+=pixels[q+2]*k;a+=k;}
  const out=a>0?[r/a,g/a,b/a,a].map(Math.round):[0,0,0,0];rgba(tile,i,j,...out);
 }
}
function hash(x,y,k){
 let z=Math.imul(x^0x228d72,73267)^Math.imul(y^0x7d72f,971951)^Math.imul(k,2213);
 z^=z>>>15;z=Math.imul(z,47631101);z^=z>>>16;return (z>>>0)/4294967296;
}
function noise(x,y,k){
 const xi=Math.floor(x),yi=Math.floor(y),u=ease(x-xi,0,1),v=ease(y-yi,0,1);
 return mix(mix(hash(xi,yi,k),hash(xi+1,yi,k),u),mix(hash(xi,yi+1,k),hash(xi+1,yi+1,k),u),v);
}
function fbm(x,y,s){let f=0,a=.53;for(let i=0;i<5;i++){f+=a*noise(x,y,s+i*26);x*=2.02;y*=2.07;a*=.47;}return f;}
const levels=[[.00,79,20,40],[.18,127,33,48],[.35,189,49,44],[.50,238,77,41],[.67,247,139,56],
 [.79,255,190,75],[.89,255,222,127],[1.00,255,237,177]];
function palette(t){
 t=clamp(t);
 const i=levels.findIndex(r=>r[0]>=t);if(i<=0)return levels[0].slice(1);
 const a=levels[i-1],b=levels[i];const f=ease(t,a[0],b[0]);return [mix(a[1],b[1],f),mix(a[2],b[2],f),mix(a[3],b[3],f)].map(Math.round);
}
function painter(k,kind){
 const size=k[3];
 for(let j=0;j<size;j++)for(let i=0;i<size;i++){
  const x=(i+.5)/size*2-1,y=(j+.5)/size*2-1;
  const n=fbm(x*4.9+5,y*4.7+6,21+kind*185);
  const curl=(fbm(x*3.6+7,y*3.83+7.5,91+kind*51)-.49)*.31;
  const u=x+.19*(fbm(x*6.2+11,y*4.9,190+kind)-.40),v=y+curl;
  const blooms=fbm(u*7.2+4,v*8.6+12,81+kind*73);
  let depth;
  if(kind===0)depth=(1-Math.hypot(u*.95,v*.98))*1.32+(n-.55)*.71;
  else if(kind===1){const tail=clamp((u+1)/2);depth=(1-Math.hypot(u*.84,(v-.21*Math.sin(tail*5))*(1.12+tail*.76)))*1.44+(n-.54)*.53-tail*.16;}
  else depth=(1-Math.hypot(u*1.50,v*1.18))*1.25+(n-.55)*.67;
  const edge=ease(Math.max(Math.abs(x),Math.abs(y)),.72,.995);
  const alpha=(1-edge)*ease(depth,-.19,.44)*(.43+.61*ease(blooms,.31,.60));
  const lit=clamp(.17+depth*.65+blooms*.50- Math.abs(Math.sin(v*14+(n-.45)*9))*.13);
  const p=palette(kind===2?lit*.71:lit);rgba(k,i,j,...p,Math.round(alpha*255));
 }
}
resample(table[0],path.join(stage,'OrbitalWhole.png'));
for(let f=0;f<6;f++)resample(table[f+1],path.join(stage,`Plate${String(f).padStart(2,'0')}.png`));
for(let i=0;i<3;i++)painter(table[7+i],i);
for(let y=1003;y<1020;y++)for(let x=1514;x<1532;x++)buf.fill(255,(y*W+x)*4,(y*W+x+1)*4);
const codes=new Uint32Array(256);
for(let i=0;i<256;i++){let c=i;for(let j=0;j<8;j++)c=c&1?0xedb88320^(c>>>1):c>>>1;codes[i]=c;}
function chunk(kind,d){const t=Buffer.from(kind),out=Buffer.alloc(d.length+12);out.writeUInt32BE(d.length);t.copy(out,4);d.copy(out,8);
 let c=0xffffffff;for(let i=4;i<out.length-4;i++)c=codes[(c^out[i])&255]^(c>>>8);out.writeUInt32BE((c^0xffffffff)>>>0,out.length-4);return out;
}
const header=Buffer.alloc(13);header.writeUInt32BE(W);header.writeUInt32BE(H,4);header[8]=8;header[9]=6;
const raw=Buffer.alloc((W*4+1)*H);
for(let y=0;y<H;y++){
 const o=y*(W*4+1),q=y*W*4;raw[o]=1;
 for(let x=0;x<W*4;x++)raw[o+x+1]=(buf[q+x]-(x>=4?buf[q+x-4]:0))&255;
}
const output=Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),chunk('IDAT',deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))]);
fs.writeFileSync(path.join(stage,'OrbitalAtlas.png'),output);
const measure={};
for(const r of table){let top=r[3],bottom=0,left=r[3],right=0,count=0,maxAlpha=0;
 for(let y=0;y<r[3];y++)for(let x=0;x<r[3];x++){
  const a=buf[((r[2]+y)*W+r[1]+x)*4+3];maxAlpha=Math.max(a,maxAlpha);
  if(a<28)continue;top=Math.min(top,y);bottom=Math.max(bottom,y);left=Math.min(left,x);right=Math.max(right,x);count++;
 }
 assert(count>r[3]*r[3]*.04&&maxAlpha>=128,r[0]);
 measure[r[0]]={x:r[1],y:r[2],size:r[3],shape:[left,top,right,bottom],pixels:count,maximumAlpha:maxAlpha};
}
assert(measure.whole.shape[0]>24&&measure.whole.shape[1]>24&&measure.whole.shape[2]<552&&measure.whole.shape[3]<552,'entire planet at atlas borders');
fs.writeFileSync(path.join(stage,'OrbitalAtlas.json'),JSON.stringify({dimensions:[W,H],rgbaBytes:W*H*4,pngBytes:output.length,tiles:measure},null,2)+'\n');
console.log('PASS 1 RGB-alpha atlas from 7 actual Blender renders and 3 original abstract emission brush tiles',output.length,'bytes');
