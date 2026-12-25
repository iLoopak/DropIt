# Pohled po dopadu · Mixed24

    open -n Game/Build/DropIt.app --args -landingViewPilot

Kamera při skutečném zastavení neodjíždí nahoru. Nechá pračku v obraze
a plynule ukáže nejvýš **dvě skutečná patra pod ní**, pokud existují.
Jsou to stejné právě živé místnosti, stejné desky a stejné vybavení z
aktuálního seedu. Původní stream má pořád nejvýš sedm aktivních pozic,
bez dalšího načítání. Záběr nechává místo ve stejném pravém prostoru,
ať se ukazuje účtenka, nebo není vůbec zapnutá.

Na skutečně poslední desce aktuálního prototypu místo dalších místností
uvidíš otevřenou technickou šachtu s označením **TESTOVACÍ KONEC**. Nejde
o terén, přízemí, nové hratelné patro ani další fyzický povrch. Pokračování
není předem namodelované. Šachta neobsahuje kolider a funguje jen jako
omezený obrazový motiv. Přízemí se nesmí odvodit z konce aktuálního pole
podlaží, až vznikne, dostane vlastní autorský bod.

Běžný start bez přepínače, let, Retry, fyzika, odměny a režimy ekonomiky
se nemění. Třípatrový trénink Impulsu si ponechá svůj záběr i s přepínačem. Záběr pracuje s poměry 1:1 až 2,4:1; mimo rozsah zůstává původní
kamera. Nastavení omezeného pohybu vypne přechod, nikoli význam záběru.

## Ověření

    dotnet run --project Tests/LandingViewAudit.csproj -c Release -p:NuGetAudit=false
    out=$(mktemp -d)
    Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode \
      -landingViewProof -dropProofOut "$out" -logFile "$out/proof.log"

S účtenkou existujícího 24patrového testu bez zápisu na disk:

    out=$(mktemp -d)
    Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode \
      -landingViewProof -economy24Proof -economyBands24Pilot \
      -dropProofOut "$out" -logFile "$out/proof.log"

Klíčový je výstup DROPIT PROOF PASS a pozice skutečných rohů 3D místností,
ne pouze návratový kód. A/B se pořizuje ze stejného opravdového dopadu bez
dalšího posunu solveru, za letu musí být obě kamery totožné. Samostatná
matematická kontrola jednoho zbývajícího patra nevyrobí v současném
generátoru nepřirozený dopad pro screenshot.
