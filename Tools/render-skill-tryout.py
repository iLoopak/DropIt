#!/usr/bin/env python3
"""Render exported REAL view state & washer mesh. Not a Unity Player screenshot.
Use: python3 Tools/render-skill-tryout.py PATH_TO/view OUT [--film]
The published evidence is a silent technical visual, not an engine capture.
"""
import argparse, bisect, json, os, subprocess
from collections import defaultdict
from functools import lru_cache
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageColor
P=argparse.ArgumentParser();P.add_argument('view',type=Path);P.add_argument('out',type=Path);P.add_argument('--film',action='store_true');a=P.parse_args();a.out.mkdir(parents=True,exist_ok=True)
root=Path(__file__).resolve().parents[1];fonts=root/'Game/Assets/DropIt/Resources/DropIt'
body=next((str(p) for p in (Path('/usr/share/fonts/truetype/liberation2/LiberationSans-Regular.ttf'),Path('/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf'),Path('/System/Library/Fonts/Supplemental/Arial.ttf')) if p.is_file()),'DejaVuSans.ttf')
@lru_cache(None)
def ft(f,px):return ImageFont.truetype(body if f=='body' else str(fonts/('SpaceMono-Bold.ttf' if f=='bold' else 'SpaceMono-Regular.ttf')),px)
rows=defaultdict(list)
for v in (json.loads(x) for x in (a.view/'ui-trace.jsonl').read_text().splitlines()):rows[v['run']].append(v)
tris=json.loads((a.view/'washer-triangles.json').read_text()); uiwas=Image.new('RGBA',(328,328));u=ImageDraw.Draw(uiwas)
for q in tris:u.polygon([(x*4,y*4) for x,y in q['v']],fill=q['c'])
uiwas=uiwas.resize((82,82),Image.Resampling.LANCZOS)
INK='#110e2a';GOLD='#ffcf81';MINT='#9cf1c7';CREAM='#fff4dc';NOTE='#c5cbec';dim='#4e4b75';warnings=set()
@lru_cache(maxsize=32)
def art(name,i):
 im=Image.new('RGB',(1200,800),'#120e39');draw=ImageDraw.Draw(im)
 for node in rows[name][i]['ui']:
  x,y,w,h=[node[k] for k in ('x','y','w','h')];kind=node['kind']
  if kind=='box':draw.rectangle((x,y,x+w-1,y+h-1),fill=node['color'][:7]);continue
  if kind=='washer':im.paste(uiwas,(round(x),round(y)),uiwas);continue
  txt=node['text'];font=ft(node['font'],node['px']);lines=[]
  for para in txt.split('\n'):
   line=''
   for word in para.split(' '):
    n=(line+' '+word).lstrip() if line else word
    if line and node['wrap'] and font.getlength(n)>w:lines.append(line);line=word
    else:line=n
   lines.append(line)
  dy=node['px']*1.14; inkH=dy*(len(lines)-1)+node['px'];py=y+(0 if node['align']=='UpperLeft' else (h-inkH)/2)+1
  if inkH>h+3 or max(font.getlength(l) for l in lines)>w+3:warnings.add((txt,w,h,round(inkH),round(max(font.getlength(l) for l in lines))))
  for line in lines:
   dx=(w-font.getlength(line))/2 if node['align']=='MiddleCenter' else 0
   draw.text((x+dx,py),line,font=font,fill=node['color'][:7],anchor='lt');py+=dy
 return im
# Save a transparent trace of all metric checks so a future renderer can use its own font.
for name,frames in rows.items():
 for i in range(len(frames)):art(name,i)

def find(name,wall):return max(0,min(len(rows[name])-1,bisect.bisect_right([v['wall'] for v in rows[name]],wall)-1))
def small(d,x,y,s,c=NOTE):d.text((x,y),s,font=ft('mono',16),fill=c,anchor='lt')
def top(scene):
 v=Image.new('RGB',(1280,864),INK);d=ImageDraw.Draw(v);d.rectangle((0,0,1279,56),fill='#1d1b3c');small(d,40,19,'DROP IT / 13',GOLD);small(d,245,19,scene,CREAM);small(d,801,19,'TECHNICKÝ NÁHLED · NE Z UNITY PLAYERU',NOTE);return v

def normal(i):
 v=top('01   PRUŽINA NA ČAS');v.paste(art('timed',i),(40,64));return v

def compare(t):
 v=top('02   JEDNA ŠIPKA, DVĚ STOPY');d=ImageDraw.Draw(v)
 d.text((58,95),'Stejná šipka. Jiný druhý dopad.',font=ft('bold',41),fill=CREAM,anchor='lt');d.text((61,171),'Věž 41  /  výztuha ve 3. patře  /  v obou případech ruční stisk ←',font=ft('body',27),fill=NOTE,anchor='lt')
 for k,(name,title,where) in enumerate([('centre','ZE STŘEDU','X = 0,0 m'),('edge','O PRUH VLEVO','X = −1,2 m')]):
  x=57+k*600;i=find(name,t);d.rectangle((x,244,x+566,780),fill='#201e41');d.text((x+17,265),title,font=ft('bold',24),fill=GOLD,anchor='lt');d.text((x+355,267),where,font=ft('mono',19),fill=NOTE,anchor='lt')
  panel=art(name,i).crop((43,157,536,615));v.paste(panel,(x+36,307));
 small(d,60,815,'Průběh i konečná hloubka jsou výstup ze dvou skutečných pádů. Ve zkoušce se nic nevyplácí.')
 return v
full=next(i for i,r in enumerate(rows['timed']) if r['flag']=='full')
normal(full).save(a.out/'DropIt-13-Na-cas-ryska.png');compare(20).save(a.out/'DropIt-13-odraz-porovnani.png')
for m in sorted(warnings):print('TEXT BOUNDS:',m)
print('Exported view samples:',{k:len(v) for k,v in rows.items()},'font bounds warnings:',len(warnings))
if a.film:
 fps=24;parts=[(.8,lambda t:normal(0)),(4.5167,lambda t:normal(find('timed',t))),(.65,lambda t:normal(full)),(.43,lambda t:normal(find('timed',4.517+t))),(1.6,lambda t:normal(-1)),(.75,lambda t:compare(-.4)),(4.08,lambda t:compare(t)),(2.4,lambda t:compare(20))]
 path=a.out/'DropIt-13-stolice.mp4';p=subprocess.Popen(['ffmpeg','-hide_banner','-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s','1280x864','-r',str(fps),'-i','-','-an','-c:v','libx264','-preset','veryfast','-crf','20','-pix_fmt','yuv420p','-movflags','+faststart',str(path)],stdin=subprocess.PIPE)
 for length,mk in parts:
  for n in range(round(fps*length)):p.stdin.write(mk(n/fps).tobytes())
 p.stdin.close();assert p.wait()==0;print(path)
