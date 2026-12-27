# DropIt · Pekelný dispečer (opt-in)

Ve skutečně osazené kanceláři na konci Hlubin se jednou za spuštění ukáže
krátký komiksový portrét: **„Reklamace věčnosti. Váš pád evidujeme.“**
Jde o jedinou stávající místnost, ne o novou oblast. Panel je tichý,
nepřijímá vstup a nic nepřidává k účtence. Pád, kolize, kamera, fyzický čas,
rekordy, Cr, postup i finále zůstávají stejné.

## Zapnutí

```sh
open -n "/cesta/k/DropIt.app" --args -campaignSlice -campaignDispatcher
```

Jde jen o doplněk platné plné kampaně. Je možné zachovat již používané
doplňky kampaně; `-campaignDispatcher` sám nevolí účet, nic nemigruje
a nezapíná peněženku. Bez přepínače se ani nezaloží pozorovatel a portrét
se nenačte. Neplatí pro krátký výřez, běžnou 24patrovou hru, nucený seed,
vývojářskou hmotnost, editor, hromadnou zkoušku ani jednotlivé lekce.

Pozorovatel nejprve vyžaduje **skutečně otevřenou předchozí desku a průchod
spodní hrany pračky pod její rovinu**. Samotný dotyk nestačí. Musí být
opravdu validovaný `IF_` prvek osazený ve správném plánu stejné věže a ve chvíli
zobrazení živý renderer ve správném patře. Závislost je na autentické
poslední místnosti Hlubin, ne na pevném čísle, tématu pozadí nebo milníku.
Chybějící či vyřazený portrét, sestava kanceláře nebo místo panelu se
nekompenzuje fiktivním dialogem.

Panel je statický ve všech režimech sníženého pohybu, nejdéle 3,10 s a jen
během aktivního pádu. Při ztrátě fokusu, výsledku, Dílně nebo aktivním
okně ovládání zmizí. Zůstává vlevo před hlavním řezem a pod horními
informacemi. Malé a úzké viewporty jej schovají celý, například 640 × 480.
Čitelný průlet má přednost před portrétem. Žádné automatické pozdější
přehrání ani zápis doručení do hráčova souboru; v dalším spuštění lze
návštěvu zažít znovu.

## Rozsah a autoři

- Původní Blender portrét navržený pro DropIt; 512 × 416 RGBA bez resamplu
  a bez převzatých značek. SHA-256:
  `f2b7450475b7232bec20776fd63aa2487f25f11457860b7a53e5484eadc2add8`.
- Samostatný `DropGameDispatcher` na objektu hry. Odebírá jen existující
  `Fall.Position`, přijímá vlastní `LateUpdate`, běží bez nového event
  systému a nezabírá `DropGame.LateUpdate` z průvodkyně v Dílně.
- Scénář *Druhá do páru*, dabing a budoucí podatelna jsou mimo tento patch.

## Ověření

```sh
dotnet run --project Tests/CampaignDispatcherAudit.csproj -c Release -p:NuGetAudit=false
```

Čistý .NET audit zahrnuje normální počáteční seed 41, plné skutečné pády
po všech pěti osách, 15/30/60/144 Hz s 183ms záseky, bitově stejné kontakty
s pozorovatelem i bez něj, nový pokus, zakázané režimy a matici rozmístění.
Neověřuje Unity import, zobrazení ani ukládání uživatelského postupu.

### Nativní witness (se samostatným QA patchem, ne v distribuční sadě)

Přidat jen jeho vyhrazený QA commit na samostatnou kopii. Beze změny scény
spustit stejný nativní full build zvlášť jako A a B. Neprovádět během
běžícího Unity nebo uživatelského pádu.

```sh
player="/cesta/k/DropIt.app/Contents/MacOS/DropIt"
a=$(mktemp -d)
b=$(mktemp -d)
"$player" -batchmode -campaignProof -campaignDispatcherWitness -dropProofOut "$a" -logFile "$a/native.log"
"$player" -batchmode -campaignProof -campaignDispatcherWitness -campaignDispatcher -dropProofOut "$b" -logFile "$b/native.log"
grep 'DROPIT DISPATCHER' "$a/native.log" "$b/native.log"
```

V obou případech výchozí seed **41**, běžný ověřený start **X +2,4 m**
a skutečné sestoupení od střechy. Žádný teleport, odměna ani profil.
Dynamicky najít poslední platnou místnost Hlubin a ověřit, že aktuální
manifest má index **345** (346. místnost). Porovnat `DISPATCHER TRACE`.
Při B zkontrolovat stejné dva snímky v okamžiku skutečného vstupu:
`Dispatcher-346-wide.png` (1440 × 900, viditelný panel bez kolize s UI)
a `Dispatcher-346-compact.png` (640 × 480, panel úplně skrytý).
V A nemá být žádný z těchto souborů ani cue. Zopakovat B s
`-reducedMotion`; stejný text a geometrie. Pokud neprojde odpovídající
pohled a čitelnost, nenechat přepínač v uživatelském buildu.
