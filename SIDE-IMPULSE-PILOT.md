# Půjčený boční impuls · zkouška ve 24 patrech

```sh
open -n Game/Build/DropIt.app --args -sideImpulsePilot
# Výchozí příklad pro opakování:
open -n Game/Build/DropIt.app --args -sideImpulsePilot -layoutSeed 42
```

Po dvou úvodních průrazech můžeš **jednou v každém pokusu** použít šipku
vlevo/vpravo nebo tlačítko v kartě. Pračka za 0,28 s popojede nejvýš o 25 cm
a drží novou svislici. Když už stojí u kraje, ven ji poslat nejde; ostatní
běhové klávesy ji za letu neřídí. **R** vrátí původní zamíření a nabídne
stejný zapůjčený impuls. Nic se nekupuje a peněženka ani uložený osobák
se neotevřou. Bez přepínače, v DEV, na historické desce, na krátké věži
a současně s účtem ekonomického pilotu tahle zkouška neběží.

Cíle u tlačítek říkají, jestli konec pohybu míří do viditelné spáry nebo
k existujícímu závaží; není to předpověď, že zrovna dopadneš za překážkou.
Hraje roli okamžik stisku. Nábytek, zesílení desky i závaží vyhodnocují
skutečné X v okamžiku průchodu vlastní rovinou, nikoliv X na konci snímku.
Stávající Ráz spouští pořád **E** a žádná baterie ani nový druh výplaty
v téhle zkoušce nepřibývá.

## Ověřený rozdíl, ne finální návrh větvení

Seed 42 přibližně na X −2 m, impuls asi třetinu sekundy po druhé desce:
levá spára končí na 144 m, pravá cesta k závaží na 24 m bez E a na 54 m
s E. Dobrý příklad, že směr a čas skutečně mění pád; **není to vyvážená
volba o nejhlubší pád**, protože nalevo se padá nejhlouběji tak jako tak.
Ve vzorku kandidátů jsme nenašli dostatečně robustní variantu, kdy by
viditelná riskantní větev s aktivací dávala lepší hloubku než její
spolehlivá alternativa. Zkouška proto zůstává ochutnávka ovládání, bez
nových cen, kupní větve i umělé úpravy generátoru.

## Ověření

```sh
dotnet run --project Tests/SideLoanAudit.csproj -c Release -p:NuGetAudit=false
out=$(mktemp -d)
Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode \
  -screen-width 640 -screen-height 480 -sideImpulseProof \
  -dropProofOut "$out" -logFile "$out/proof.log"
grep -E 'DROPIT (SIDE IMPULSE|PROOF PASS)' "$out/proof.log"
```

Nativní ověření simuluje klávesy i klik skutečným ovladačem. Samostatně
zkouší neměnnou dráhu stejného Retry a bezpečné vedení šňůry podél skutečných
otvorů při posunu. Nejde o měření lidské reakce ani tempa postupu.
