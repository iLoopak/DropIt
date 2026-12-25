# DROP IT! · Nad mrakodrapy · výškové pozadí

Na startu je výhled nad sousedními střechami výškových domů. Patra, ustoupené koruny, drobné střešní nástavby a pomalejší vzdálená zástavba naznačují velkou výšku. V této sadě není vidět země ani nízké městečko. Pocit vysokého patra neznamená, že je tak dlouhý i hratelný úsek. Kulisa nic nemění na počtu pater, dráze, kamerovém řízení, osobáku, kreditech ani dílně.

Všechna města a obloha jsou **původní Blender geometrie** bez stažených podkladů. Export je trojice samostatných textur `DaySky`, `FarHighrise` a `NearHighrise` (1024×672, sRGB, běžná alfa). Vedle PNG v Resources je jediný URP shader: jedna plocha a tři textury, bez stínů, zapisování hloubky a koliderů. Při pohledu se dvě siluety pohybují různě pomalu. Základní kobalt zůstává standard. Textury se za běžného startu výslovně nenačítají.

`TownDay` je odlišný návrh pro výhled blíž k ulici; v této úpravě se nerozmíchává ani nepřepíná. Near/far jsou dva skutečně oddělené obrazové zdroje, ne dvě části jednoho vyfoceného panoramatu.

## Zkouška v samostatné místní kopii

Původní opt-in byl nativně ověřený nad `fb4dc94`: A/B má identických 189 pádů a nulové kobaltové okraje v kontrolních snímcích 640×480, 1440×900 a 1440×600. Ve sjednocené větvi zůstává flag výslovný; výchozí pozadí zůstává kobalt.

```sh
./Game/build-mac.command
open -n Game/Build/DropIt.app --args -towerSkyBackdrop
```

Druhý příkaz spouští volitelné pozadí jen v horní hratelné věži. Stejný build bez argumentu ukáže původní kobalt. Chybějící část, nekompatibilní shader a příliš úzký/široký pohled se nezapínají. Podporovaný poměr stran je od 4:3 do 2.4:1; mimo rozsah zůstává kobalt, dokud se okno nevrátí do rozsahu.

### Shodný nativní A/B po sestavení

Použij jen jeden ověřovací proces současně a neměň během páru žádnou jinou volbu. Režim důkazu neukládá uživatelský rekord ani kredity. Začni dvěma plnými záběry; opakuj i v rozměru 640×480 s `-compactProof`.

```sh
cd Game
APP="$PWD/Build/DropIt.app/Contents/MacOS/DropIt"
mkdir -p Logs/sky-A Logs/sky-B
"$APP" -batchmode -screen-width 1440 -screen-height 900 -dropProof \
  -dropProofOut "$PWD/Logs/sky-A" -logFile "$PWD/Logs/sky-A.log" -layoutSeed 41 -noShake -noFreeze
"$APP" -batchmode -screen-width 1440 -screen-height 900 -dropProof \
  -dropProofOut "$PWD/Logs/sky-B" -logFile "$PWD/Logs/sky-B.log" -layoutSeed 41 -noShake -noFreeze -towerSkyBackdrop
grep -F 'DROPIT TOWER SKY on' Logs/sky-B.log
! grep -q 'DROPIT TOWER SKY' Logs/sky-A.log
diff -u <(grep -E 'DROPIT (ROUTE|PROOF PASS)' Logs/sky-A.log) \
        <(grep -E 'DROPIT (ROUTE|PROOF PASS)' Logs/sky-B.log)
```

- Otevři oba stejně pojmenované kontrolní snímky. A má původní kobalt a B jasný obrys pračky proti obloze. Herní díly i kontakty musí zůstat shodné. Zvlášť sleduj vodorovné švy, siluety průhledných částic a rekord v pravé mezeře.
- V B zkontroluj rychlý pád s `-devInfiniteMass` i klidné zastavení; v obou polohách má být jen výšková zástavba. Opakování vrací stejnou horní kompozici. Při měnění šířky se při běžných poměrech stran nesmí objevit okraj obrazu. Je-li viewport nepodporovaný, log ukáže „cobalt fallback“.
- Pomocí Frame Debuggeru ověř jeden kreslící průchod bez interakce se světly či stíny. U okrajů zůstávají čitelné krémové a světle modré nápisy; prostředek za pračkou se nestíní. Tmavší okraj je součástí jednoho shaderu **jen pro opt-in**, nepřidává novou konzoli ani měnící se HUD. Výkon, barevné podání a pořadí vykreslení nejsou zatím nativně naměřené.

## Reprodukce zdroje a přenosné ověření

```sh
BL="$HOME/Applications/Blender.app/Contents/MacOS/Blender"
SRC="ArtSource/TowerSky"
"$BL" -b --factory-startup --threads 2 --python-exit-code 1 -P "$SRC/build_sky.py" -- proof
dotnet run --project Tests/TowerSkyAudit.csproj -- "$PWD"
python3 Tests/tower_sky_contrast.py
```

Blender zapisuje PNG do `Game/Assets/DropIt/Resources/DropItTowerSky/`; nemění jejich `.meta` ani shader. Lze vynechat `proof` pro čisté textury a zdroj. Příznak `proof` vytváří dvě stejně zarámované úvodní verze a dva další pohledy, se zdrojovou pračkou a deskami. Pokud ještě není přítomný bytový pack, používá se u středních pater původní kancelář. Toto jsou rendery Blendu, ne herní screenshoty.

Platné C# výstupy projdou kompilací s reálnými knihovnami Unity 6000.3.29f1 pro Editor (včetně build skriptu) i pro macOS Standalone. Přenosný audit kontroluje hashe všech tří PNG a přesné shody pozic s exportem, fallback podmínek a 24 240 vzorků rohů. Samostatná kontrola 4 455 skutečných pixelových vzorků odhaduje kontrast na krajích: nejnižší poměr tří stávajících barev textu je po ztmavení 4,87:1 místo 1,00:1. Audit pokrývá místa, kde se závoj v shaderu uplatňuje naplno, nikoli nově posunuté prvky ve středním přechodu. Finální herní čitelnost potvrzuje nativní A/B.
