"""Generate C# review catalog from the authored FBX bounds/palettes and socket grammar."""
from pathlib import Path
import sys,json
src=Path(__file__).resolve().parent
base=src.parent.parent
out=base/'Game/Assets/DropIt/Runtime/BelowDeckCatalogData.cs'
pack=json.loads((src/'BelowDeck-sockets.json').read_text())
audit=json.loads((src/'BelowDeck-audit.json').read_text())
paint=json.loads((base/'Game/Assets/DropIt/Art/BelowDeck/palette.json').read_text())['materials']
labels={
 'arrival':'Vjezd','maintenance':'Údržba','overflow':'Stání','service_run':'Zásobovací průchod',
 'compactus':'Kartotéka','intake':'Příjem spisů','conservation':'Konzervace','dispatch':'Expedice',
}

def lit(x):return json.dumps(x,ensure_ascii=False)
def f(x):return format(float(x),'.7g')+'f'
def vec(v):return 'new Point('+','.join(map(f,v))+')'
def mount(x):return 'new Mount('+','.join([lit(x['id']),lit(x['asset']),lit(x['role']),vec(x['pose'])])+')' if x else 'default'

rows=['// Generated from ArtSource/BelowDeck; use emit_gallery.py after changing sources.',
      'namespace DropIt','{','    public static partial class BelowDeckCatalog','    {',
      '        static readonly Module[] ModuleData={']
for m in sorted(audit,key=lambda x:x['name']):
    n=lit(m['name']);s='new[]{'+','.join(map(lit,m['slots']))+'}'
    rows.append(f"            new Module({n},{vec(m['min'])},{vec(m['max'])},{m['tris']},{s}),")
rows+=['        };','        static readonly Swatch[] PaintData={']
for m in sorted(paint,key=lambda x:x['name']):
    rows.append('            new Swatch('+','.join([lit(m['name']),lit(m['hex']),f(m['metallic']),f(m['smoothness'])])+'),')
rows+=['        };']
for group,templates in pack['kits'].items():
    rows+=['        static readonly Template[] '+group.capitalize()+'={']
    for key,template in templates.items():
        rows+=['            new Template('+lit(key)+','+lit(labels[key])+',new[]{']
        for node in template['modules']:rows+=['                '+mount(node)+',']
        rows+=['            },'+mount(template['futureFixture'])+','+(vec(template['rareSocket']) if template['rareSocket'] else 'null')+'),']
    rows+=['        };']
rows+=['    }','}']
text='\n'.join(rows)+'\n'
if '--check' in sys.argv:
    assert out.read_text()==text,'C# catalogue is stale'
    print('PASS generated module, palette and layout constants from original author sources')
else:out.write_text(text)
