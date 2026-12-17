# DropIt · model planety a odlomených desek

Autorský 3D pack pro výtvarnou iteraci finále DropIt. `DropIt-Orbital.blend` má hladkou kulovou kůru, samostatný plášť s oblačností, atmosférický lem a **15 jedinečných uzavřených objemových kusů**. Každý kus má originální zakřivený povrch, skutečnou tlustou vrstvu stěny, pět materiálových pásem/žhavé řezy a vlastní pivot v metrech. Tvary vznikly geodetickým dělením sféry s jemně štípanými okraji, nikoli rastrací předchozího obrázku. Mezi délkou a šířkou objektů nejde jen o změnu měřítka. Přepnout z kolekce `01 · Orbit` do `02 · Fifteen independent …`, pokud se má inspektovat složený vnitřek. Jednotky Blender jsou metry; v FBX je Y up, −Z forward.

- `OrbitalGlobe.fbx` = 3 vrstvy planety, `OrbitalPlates.fbx` = 15 nezávislých watertight meshů. Blender 4.5.17 LTS → FBX → nezávislý čistý import prošel pro všech 18: **57 376 trojúhelníků**, 0 otevřených hran a 0 nepřipojených bodů. 15 odlišných objemů; zachované UV, původní pivoty a materiálové sloty. Nasvícení a složité uzlové materiály jsou v autorském `.blend`, FBX nepředstírá přenos blenderovských uzlů do Unity.
- `OrbitalGeometry.json`, `OrbitalReimport.json` mají přesná čísla. Ve vykreslení do 2.5D herního panelu se **modely nepřidávají do hry jako fyzické objekty**; skutečné Blender pohledy na ně jsou v jednom atlasu. Na hlášení o připravenosti artu tedy odlišit model, render, vizuální kód a schválenou nativní aplikaci.
- `OrbitalAtlas.json` je vlastní rozpis tileů včetně skutečných alfových hran. Prvních sedm tileů: jeden render celé 3D planety, šest transparentních expozic týchž 15 kusů v odlišných výtvarných polohách, bez herní kolize. Žádné cizí obrázky. Tři poslední tiley jsou původní abstraktní emise, ne simulace fyziky nebo návod na výbuch.

## Reprodukce

```sh
BL="$HOME/Applications/Blender.app/Contents/MacOS/Blender"
D="$(mktemp -d /tmp/dropit-orbital.XXXXXX)"
"$BL" --background --factory-startup --threads 2 --python-exit-code 1 \
  -P ArtSource/orbital-finale/model.py -- --stage "$D" --render all --samples 16 --resolution 688
"$BL" --background --factory-startup --threads 2 --python-exit-code 1 \
  -P ArtSource/orbital-finale/verify.py -- --stage "$D"
"$BL" --background --factory-startup --threads 2 --python-exit-code 1 \
  -P ArtSource/orbital-finale/flipbook.py -- --stage "$D"
node ArtSource/orbital-finale/atlas.mjs "$D"
node ArtSource/orbital-finale/viewport.mjs "$D/OrbitalAtlas.json"
```

Tag metadata fallbacků, žádné nákupy ani asset-store závislosti. Soubor SHA256 stanoví přesné aktuálně auditované Blender/Fbx výstupy a herní atlas; různé verze Blenderu/CPU mohou změnit bake bitově bez topologické změny.
