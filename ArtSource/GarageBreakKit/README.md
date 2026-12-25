# DropIt · servisní kufry, kandidát na volitelné rozbití

Originální nízká sestava dvou plechových servisních kufrů pro garáž. Zepředu ji poznáš podle dvojice stříbrných držadel, šikmých rohů a okrové servisní značky. Po zásahu se může vyměnit za čtyři samostatné objemy: dolní kufr, rozlomené levé a pravé tělo horního kufru a odpadlé víko. Jde o výtvarný podklad a návrh místa, **nikoli o nový funkční předmět v hráčském buildu**.

- Editovatelná metrická scéna `GarageBreakKit.blend`, bez cizích modelů/textur a balíček pro import z `Game/Assets/DropIt/Art/GarageBreakKit` s pasivními modely. Názvy v Blenderu mají prefix kolekce `GarageBreakKit__`, exportované názvy jsou bez něj.
- Jeden viditelný mesh před nárazem (2 588 trojúhelníků, osm materiálových skupin), po nárazu čtyři samostatná tělesa celkem 2 616 trojúhelníků a 23 skupin před runtime batchingem. Nejde o měření výkonu Unity. Žádné kolidery, runtime materiály, animace, kamery nebo světla navíc. Použij stejné sdílené materiály podle exportované palety. Není potřeba současně vykreslit neporušenou verzi i kusy.
- Jednotky níže jsou metry po převodu do Unity (X šířka, Y výška a +Z dozadu), nikoli nezpracované Blender souřadnice. První verze bere jednotkové měřítko, nulovou rotaci a jen jednu zrcadlenou stranu v jednom patře.

| FBX uzel | Pivot v klidové sestavě (X,Y,Z) | Trojúhelníky |
|---|---:|---:|
| `GSB_CaseStack_Intact` | `(0,0,0)` | 2588 |
| `GSB_CaseStack_Shard_Lower` | `(0,.240,0)` | 720 |
| `GSB_CaseStack_Shard_UpperL` | `(-.272,.758,0)` | 556 |
| `GSB_CaseStack_Shard_UpperR` | `(.272,.758,0)` | 556 |
| `GSB_CaseStack_Shard_Lid` | `(0,1.083,0)` | 784 |

## Návrh pro pozdější připojení

V rámci existujícího vzhledu `Garage / maintenance` přičíst k počátku daného patra `(−1.80, 0, .03)` **nebo** `(+1.80, 0, .03)`. Neobklopovat pračku oběma sestavami. Nepoužít je pro neověřenou kombinaci se stojanem/show-fixture ani je zaměnit se zadním `storage1`: vizuální výměny za přezouvačku a stojan pneumatik jsou záměrně nerozbitné dekorace mimo dráhu. K existujícím zadním rekvizitám šablony je od nové sestavy alespoň 1.5525 m dělící mezera podle jejich AABB. Auto nebo jiná nově vysunutá rekvizita v témže patře vyžaduje nový test, ne rozšíření povolené kombinace podle názvu.

Intaktní obálka od pivotu: `X ±.544`, `Y 0..1.150`, `Z −.380..+.3655`. Hladká horní dopadová plocha je skutečně v `Y=1.150` i ve vizuálu. Pro budoucí rozhodování používat rozměr a výšku této rekvizity, ne toleranci širokého kancelářského stolu. Blízká rovná dráha `X=−2.4` (levá) nebo `+2.4` (pravá) s obálkou vzpřímené pračky dává příčný průnik .944 m. Uprostřed `X=0` zůstává .256 m v **téže vzpřímené** poloze, nikoli při libovolném náklonu. Protější krajní dostupná dráha zůstává 1.923 m od konzervativní koule modelu při libovolné jeho rotaci v tomto příčném řezu. To je důkaz alternativní vizuální trasy, ne simulace QA.

V prvním hráčském pilotu jednou přepnout intaktní mesh na nejvýše čtyři kosmetické kusy po jednom nativně ověřeném skutečném kontaktu padající pračky s úzkou rekvizitou. Zachovat lokální pivoty vůči mountu. Části nenechávat ovlivňovat pračku, podlahu, kabel ani další rekvizity; odstranit podle existujícího budgetu částic. Pouhý seed, viditelný model, aktivace patra nebo zásah do desky nesmí triggerovat vizuální destrukci. Chybí-li kterýkoli uzel, guard nesmí detekci připojit; buď stará scéna beze změny, nebo explicitní neměnný vizuální fallback mimo trajektorii. Tento balíček **nemění fyziku, brzdění, slabiny, seed, odměny nebo Cr**. QA na import, callbacky při skutečném průletu (včetně vynechání na opačné straně a průletu vysokou rychlostí) a na reset v nové hře zbývá v Unity/Playeru.

## Ověření a opakování

Metrická validace proběhla na datech `bb48dac696e0864b8d9b2040c37342e26f8ae444` v Blenderu 4.5.17 LTS. V čerstvě reimportovaném modelu mají všechny komponenty uzavřenou konzistentní topologii a normály. Obě půlky mají osm souhlasných bodů na společném lomu s opačnými normálami. 36 344 obousměrných sond vnějšího povrchu při přesném sestavení vykázalo maximální odchylku 0.073 mm; 247 sond ověřilo horní plochu. Druhý export z uloženého .blend dal shodný sémantický otisk jmen, umístění, trojúhelníků a normál. SHA-256 jednotlivých souborů a přesná ověření jsou v `GarageBreakKitCheck.json`; `GarageBreakKit-audit.json` uvádí metrické rozměry u každého exportu.

Z kořene repozitáře, s binárkou `blender` 4.5 LTS v PATH:

```sh
# Kontrolní export do lokálního výstupu, originál nepřepisuje.
mkdir -p Proof/reexport
blender -b --factory-startup --python-exit-code 1 ArtSource/GarageBreakKit/GarageBreakKit.blend -P ArtSource/GarageBreakKit/reexport.py -- "$PWD/Proof/reexport"
blender -b --factory-startup --python-exit-code 1 -P ArtSource/GarageBreakKit/verify.py
blender -b --factory-startup --python-exit-code 1 -P ArtSource/GarageBreakKit/preview.py
# Autor po úpravě parametrického zdroje, přepíše .blend a FBX.
blender -b --factory-startup --python-exit-code 1 -P ArtSource/GarageBreakKit/build.py
```

Preview ukazuje rozložené díly v ručně nastavených pózách a čitelnost v existující garážové šabloně (Blender 9°/4°, ortho půlvýška 7.44 m). Jde o statické rendery, žádná simulace nebo screenshot ze spustitelné hry.
