# Boční impuls · tři skutečná patra na zkoušku

```sh
open -n Game/Build/DropIt.app --args -sideForkLesson
# Stejná skladba znovu, s alternativním komiksovým HUDem:
open -n Game/Build/DropIt.app --args -sideForkLesson -inkHudPilot -layoutSeed 41
```

**1 · Spára:** pusť pračku a dál nic nemačkej.
**2 · Impuls:** pusť pračku do kroužku. Až se na kartičce ukáže **← TEĎ**
nebo **→ TEĎ**, stiskni právě tu šipku nebo klikni na zvýrazněnou kartu.
Držená šipka z doby před kroužkem se nespustí sama. Další náboj nezískáš.
**R** zopakuje stejnou dráhu, **1 / 2** změní výběr, **Nový pokus** změní
rozložení. Tahle krátká zkouška zatím nemá tlačítko v Dílně.

Po skutečném nabití se kroužek krátce přitáhne k pračce. Slovní cue,
směr i zvuk fungují i bez animace; režim omezeného pohybu efekt vypne.
Od vykresleného cue se jen v téhle zkoušce na chvíli zpomalí příděl
času stávající 120Hz fyzice. Rozmezí je volnější pro pomalejší překreslení
a ovládání přes vzdálenou plochu, ne záruka reakce konkrétního hráče.
Po dopadu výsledek odliší doložený předčasný, špatný nebo pozdní stisk
a vysvětlí další pokus.

## Co se opravdu pohybuje

1. **Lehká první deska** se skutečně prorazí ze startu v klidu.
2. **Výztuha a měřený průletový kroužek.** Při nesprávné akci pračka
   fyzicky stojí na 12 m. Ocelový obklad na hraně má výřezy v reálných
   pruzích s nižším odporem; nejsou to nové kolidery ani díry dřív, než
   se příslušná deska doopravdy otevře. Viditelný kroužek je přibližně
   1,9× širší než samotné sběrné okno.
3. **Záchyt.** Bezpečná dráha dojede na skutečnou pevnou zkušební překážku
   ve výšce 16,85 m, včasná projede mimo překážku až na skutečnou desku
   v 18 m. Neexistuje čtvrtá podlaha, náskok ani teleport. Rozdíl mezi
   dvěma úspěšnými drahami je skutečné místo kontaktu, ne čísla jen v UI.

Zkouška se nepíše do osobáku, účtu, ceny ani výplaty. Původní běžná
24patrová věž, V3, Ráz na **E**, rychlý rozjezd na **G** a referenční
`-sideImpulsePilot` zůstávají od zkoušky oddělené.

## Ověření

V dávkové zkoušce skutečné fyziky obě strany (seedy 41/42), 384 nezávislých
skladeb, 14 624 pádů, 15/20/60/144Hz včetně 183ms záseků. V měření bylo
1,30 s od pokynu stále použitelné u 1 536/1 536 párovaných případů;
1,50 s už nebylo. Stejný okamžik vstupu v solveru má shodné kontakty,
rychlost i energii. Je to výsledek naprogramovaného vstupu, ne měření lidí.

```sh
dotnet run --project Tests/ShortForkAudit.csproj -c Release -p:NuGetAudit=false
out=$(mktemp -d)
Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode \
  -screen-width 640 -screen-height 480 -sideForkProof \
  -dropProofOut "$out" -logFile "$out/proof.log"
grep -E 'DROPIT (FORK|PROOF PASS)' "$out/proof.log"
```
