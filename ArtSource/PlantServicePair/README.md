# Servisní filtr nad kufry: kandidát pro strojovnu

**Pouze zdrojový model a offline test.** Nic se nespouští v Unity a zatím nejde o
funkci v hráčském buildu. Žádné nové body, odpor, náhodné tahy ani změna trasy.
Na jedné dosažitelné straně jsou dvě různé věci; při zásahu obou zbývá mezi
kontakty nejméně 275 ms, aniž by bylo nutné předstírat druhou přeživší dráhu.

## Ověření z kořene repa

```sh
python3 -B ArtSource/PlantServicePair/check.py
dotnet run --project Tests/CampaignPlantPairAudit.csproj -c Release
```

Obě kontroly patří k sobě. První čte skutečné FBX včetně existujícího
`GarageBreakKit` a obou zrcadlení šablon `console` a `pressure`; ověřuje
polohu, profil, spojitost kusů v klidu a místo pro pevný držák.
Druhá používá přímo `CampaignFull`, `CampaignArt.PlantData.cs`, `Fall.Position`,
`CampaignSmash.Outline.Cross` a profil kufrů z `ArchiveSmashRoster`. Analytický
předvýběr musí přežít skutečný pád bez schopností na středu vybraného pruhu
i ±0,145 m od něj. Test neprohlašuje celý interval mezi vzorky za průchozí.

Základ `4f54f27`, seedy 0–1023: z 28 672 pater techniky je 5 063 kandidátů
v 923 věžích se dvěma zásahy **i** průletem bez zásahu. Na 2 856 z nich lze
trefit i samotný filtr. 7 638 dvojic pádů, 2 699 823 shodných původních
kontaktů, 2 542 nezměněných doletů k jádru. Nejde o počet nových pater ve hře.

| Seed 0, patra 198 a 199 (od 1) | Zásahy | Otisk původního pádu |
|---|---|---|
| X −2,4 | žádný | `f600a127e36d20c6` |
| X +1,2 | filtr | `1edf80f893aef217` |
| X +2,4 | filtr, potom kufry | `fba7387d5ebd1eef` |

## Recept pro pozdější zapojení

Metry Unity, kladné jednotkové měřítko, bez změny orientace jako u GSB;
s = ±1 je předem zvolená strana, nikoli poloha hráče při puštění.

| Umístění X/Y/Z | V klidu | Po zásahu |
|---|---|---|
| (0,0,0) | jeden `PSC_Boom_Left` nebo `PSC_Boom_Right` | beze změny, není cíl |
| (2,20·s; 0; 0) | `PSC_Filter_Intact` | `PSC_Filter_Shard_Head` + `PSC_Filter_Shard_Cup` |
| (3,50·s; 0; 0) | původní `GSB_CaseStack_Intact` | původní `GSB_CaseStack_Shard_Lower` + `PSC_Case_Shard_Upper` |

Pivots jsou v `PlantServicePair-audit.json`. Obě části filtru mají společný
nulový pivot: otáčet kolem vlastního středu meshe. Horní patro kufrů spojuje
tělo s víkem, používá původní materiály GSB; neimportovat kopie materiálů.
Držák a filtr používají zdejší paletu PSC. 7 původních meshů + 1 držák +
2 kusy filtru + 2 kusy kufrů = 12 slotů, nikoli archivační režim jednoho zásahu.
Nezkoušet přidat obě sady ke všem 8–9dílným šablonám.

Před zapojením zbývá importní kontrola a atomický fallback, nezávislé bity
zásahů v rámci jednoho patra, trasy a dosedání úlomků mimo díru, podpěru
a další rekvizity, kontrola obou orientací, restartů a uvolňování oken
v nativním Playeru. Dnešní důkaz nekryje oblouky letících dílů, řízený
pohyb do stran ani další vizuální úpravy pračky.

Parametrický zdroj byl ověřen Blenderem 4.3.2. Následující příkaz znovu
zapíše jen kandidátské FBX, audit a paletu v této složce. Potom zopakuj testy.

```sh
blender -b --factory-startup --threads 2 --python-exit-code 1 -P ArtSource/PlantServicePair/build.py
```
