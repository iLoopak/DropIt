# Servisní filtr nad kufry: kandidát pro strojovnu

**Zdrojový kandidát za existujícím `-campaignSmashPilot`.** Ověřeno bez
Unity; před nasazením zbývá import a nativní zkouška níže. V běžném buildu
se volitelný prefab nebalí. Žádné nové body, odpor, náhodné tahy ani změna trasy.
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
Druhá používá přímo `CampaignFull`, `PlantSmashRoster`, sdílený výběr `SelectPlant`, `Fall.Position`,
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

## Složení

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

Senzor jen čte pohyb v pevném X. Rozbití filtru a kufrů má dva samostatné
časy. Vybavení účtu, tabulky odměn a odpor pater se nemění. Zásah se nezapočítá
do Cr. Ostatní šablony i jejich předměty zůstávají beze změny. Pokud chybí
volitelný pár nebo nesedí importované obálky, ve strojovně zůstane původní
obsah; při nedostatku místa se vynechá celá dvojice v daném patře.

Offline audit navíc zkouší DEV, krátkou variantu, lokální vyřazení jednoho
patra, opakovaný pokus i recyklaci slotu v `UpperWindow`. V obou orientacích
kontroluje 241 vzorků na každý ze čtyř kusů včetně natočení a dosednutí mimo
otvor. Nekryje budoucí řízený pohyb do stran ani úpravy tvaru pračky.

## Nativní ověření (zatím nespouštěno)

Použij čistou samostatnou kopii, Unity 6000.3.29f1 a `DropItBuild.BuildCampaignDecor`.
Před každým spuštěním ověř, že neběží Editor ani jiná instance hry. Vyžaduj
v logu `DROPIT PLANT CONTACT IMPORT`. V podepsaném Playeru spusť každý vzorek
nejprve bez pilotu, pak s ním. Nepoužívej produkční profil ani vývojovou hmotnost.

```sh
# Z kořene izolovaného repa. Opakuj pro plant-filter i plant-miss.
sample=plant-both
out=$(mktemp -d)
Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode \
  -campaignProof -campaignArtPilot -layoutSeed 0 -smashSample "$sample" \
  -dropProofOut "$out" -logFile "$out/control.log"

# Po skončení a kontrole, že je Player uzavřený:
out=$(mktemp -d)
Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode \
  -campaignProof -campaignArtPilot -campaignSmashPilot -layoutSeed 0 \
  -smashSample "$sample" -dropProofOut "$out" -logFile "$out/pilot.log"
```

Porovnej `DROPIT PROOF PASS mode=plant-smash` v obou bězích každého vzorku:
stejný otisk pro obě varianty, nejvýš 7 místností a 84 aktivních meshů.
Každý běh zachytí dvě sousední patra × čtyři okamžiky × dvě rozlišení.
Zkontroluj držák, usazení úlomků a čitelnost obou úderů. Zopakuj původní
kontroly Archive, domácnosti, fosilií a Mixed24 i běžný build bez volby.

## Obnova modelu

Parametrický zdroj byl ověřen Blenderem 4.3.2. Následující příkaz znovu
zapíše FBX a paletu v `Game/Assets/DropIt/Art/PlantServicePair` a audit v této složce. Potom zopakuj testy.

```sh
blender -b --factory-startup --threads 2 --python-exit-code 1 -P ArtSource/PlantServicePair/build.py
```
