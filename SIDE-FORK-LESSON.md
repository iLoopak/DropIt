# Dvě dráhy · zkouška půjčeného impulsu

```sh
open -n Game/Build/DropIt.app --args -sideForkLesson
# Zopakovat stejnou skladbu:
open -n Game/Build/DropIt.app --args -sideForkLesson -layoutSeed 41
```

**1 · Spára:** Proletíš přímo, bez další klávesy.
**2 · Impuls:** Průlet označeným kroužkem nabije jeden boční posun. Šipku
se slovem **TEĎ** stiskni, než doletíš na ocelovou výztuhu. Můžeš také kliknout na zvýrazněné tlačítko. Pokud nic nezmáčkneš, zvolíš
opačnou stranu nebo to zkusíš až těsně u desky, pád skončí výš než na
první dráze. Včasný posun do skutečné spáry dovolí překonat i překážku,
která zastavila první dráhu. Kroužek ani výběr v panelu sám vrtat nedokáže.

Před pádem se volí klikem nebo **1 / 2**, pouští se mezerníkem nebo
kliknutím do scény, **R** opakuje stejnou věž a stejný výběr. Hraní
bez přesného míření myší je záměrné. Nové rozložení může přehodit
směr impulsu i patro s kroužkem. Průlet kroužkem potvrdí slovní
nápověda i krátký zvuk. Kroužek se krátce stáhne k pračce; v režimu
omezeného pohybu zůstává okamžitý statický pokyn a zvuk. Po sebrání
proběhne krátké zpomalené okno jen v této lekci; pád stále používá stejné
fyzikální kroky. Šipku nemačkej předem: podržení ji nezařadí do fronty.
Na výsledku se dozvíš, jestli stisk předběhl nabití, minul spáru nebo
už nestihl výztuhu. Při nepoužité půjčce přijde prostá rada pro další pokus.
V panelu není předem vypsaná hloubka ani spočtená výherní trajektorie.

V tomhle samostatném testu nejsou Cr, koupě, odemykání nebo normální
uložený osobák. Závaží na **E** ani Rychlý rozjezd na **G**
v lekci nejsou dostupné, a to ani při kombinaci přepínačů. Kroužek je
skutečný výpůjční bod v modelu pádu, ne připravovaná dobíjecí baterie.
Běžná 24patrová věž, V3 i původní volný `-sideImpulsePilot` zůstávají
samostatně a neuměle si nemění konstrukci.

## Proč výsledky opravdu vycházejí jinak

Tři skutečné výztuhy využívají stávající místnosti, modely nábytku a
konstrukční materiály; nad úvodními dvěma průrazy a pod touto zónou
se nic nepřestavuje. Bezpečná a riziková polohy se volí ze seedu.
Vnější sousední pruh u kroužku je záměrně pevný, aby špatný stisk
náhodou nevyužil spáru spolehlivé dráhy. Otvor rozhoduje podle X
v okamžiku skutečného kontaktu.

Vzor pro kontrolu fyziky, nikoli návod s výsledky před pádem:
seed 41 nebo 42 dává **18 < 30 < 42 m**, seed 79 **24 < 36 < 48 m**
(nevhodná akce / spolehlivá dráha / včasný impuls). Ověřené reakční časy
a různé obnovovací frekvence jsou v testech níže; nejde o lidské měření
ani o potvrzení ceny vylepšení.

```sh
dotnet run --project Tests/ForkLessonAudit.csproj -c Release -p:NuGetAudit=false
dotnet run --project Tests/ForkPracticeAudit.csproj -c Release -p:NuGetAudit=false
out=$(mktemp -d)
Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode \
  -screen-width 640 -screen-height 480 -sideForkProof \
  -dropProofOut "$out" -logFile "$out/proof.log"
grep -E 'DROPIT (FORK|PROOF PASS)' "$out/proof.log"
```
