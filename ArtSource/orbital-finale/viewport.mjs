// Use actual cropped alpha from the seven authentic model renders, not nominal
// UV or nominal geometry alone. Verifies the opening clear orbit composition.
import fs from 'node:fs';
import assert from 'node:assert/strict';
const atlas=JSON.parse(fs.readFileSync(process.argv[2]||new URL('./OrbitalAtlas.json',import.meta.url),'utf8'));
const g=atlas.tiles.whole.shape, s=atlas.tiles.whole.size;
const px=[Math.abs(g[0]/s-.5),Math.abs(g[1]/s-.5),Math.abs((g[2]+1)/s-.5),Math.abs((g[3]+1)/s-.5)];
const actualOut=Math.max(...px)*2.36;
const sizes=[[320,582],[500,640],[540,640],[600,640],[639,640],[768,640],[640,480],
 [1366,768],[1440,900],[1920,1080],[2560,1440],[2560,1080],[3840,1080]];
const reports=[];
const norm=(a)=>Math.max(.55,Math.min(4,a));
function surface(h){return ((h>>16)&255)*.2126+((h>>8)&255)*.7152+(h&255)*.0722;}
function lumen(v){return v<=.04045?v/12.92:((v+.055)/1.055)**2.4;}
function lum(h){return .2126*lumen(((h>>16)&255)/255)+.7152*lumen(((h>>8)&255)/255)+.0722*lumen((h&255)/255);}
assert(surface(0xffebcc)>180);
const textContrast=(lum(0xffebcc)+.05)/(lum(0x2e1b40)+.05);
assert(textContrast>10,'cream-on-violet text contrast');
for(const[w,h]of sizes){
 const a=norm(w/h),wide=a>=1.28,r=Math.min(.294,.332*a),para=Math.max(0,Math.min(1,(a-.55)/.76));
 const tx=wide?.438:.439,ty=wide?.456:.435;
 const scale=Math.min(.184,.223*a),distance=r+.065+scale*.86,angle=1.05+(.815-1.05)*para;
 const wx=tx+Math.cos(angle)*distance/a,wy=ty+Math.sin(angle)*distance;
 const visible=r*actualOut;const wash=Math.SQRT1_2*scale;
 const gap=distance-visible-wash;
 const planetMargin=Math.min(w*tx-visible*h,w*(1-tx)-visible*h,h*ty-visible*h,h*(1-ty)-visible*h);
 const washerMargin=Math.min(w*wx-wash*h,w*(1-wx)-wash*h,h*wy-wash*h,h*(1-wy)-wash*h);
 assert(gap*h>=23&&planetMargin>=5&&washerMargin>=3,`${w}×${h}: ${gap*h}/${planetMargin}/${washerMargin}`);
 reports.push({viewport:`${w}×${h}`,globePixels:Math.round(visible*h*2),washPlatePixels:Math.round(scale*h),
  gapPixels:Math.floor(gap*h),planetMarginPixels:Math.floor(planetMargin),washerWorstMarginPixels:Math.floor(washerMargin)});
}
console.log(JSON.stringify({gates:'PASS',source:'actual Blender render alpha >= 28 / 255, union worst rotated washer square',
 contrast:Number(textContrast.toFixed(2)),reports},null,2));
