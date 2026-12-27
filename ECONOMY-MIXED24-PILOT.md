# A/B ekonomiky na 24 patrech

Dva volitelné režimy téže věže. Bez přepínače se hra nezmění.

```sh
open -n Game/Build/DropIt.app --args -economyFlat24Pilot
open -n Game/Build/DropIt.app --args -economyBands24Pilot
```

Hvězdičky ani násobič skóre tu nejsou: **Cr** přibývají za otevřenou desku
a skutečně rozbité velké vybavení, maximálně jedno od každé kategorie za
patro. Účtenka se připíše až při skutečném dopadu; suť, sebrání závaží,
vynucený seed a DEV ji nevytvoří. Úvodní dvě desky a nerozbitný záchyt
pravidelně neplatí. Za prvně splněné cíle zůstává +8 (dvě úvodní desky),
+6 (první skutečná výztuha) a +6 (záchyt na 144 m). **P** otevře Dílnu;
kupuje se jen dosavadní **Průsvit za 8 Cr**.

| Hloubka vrstvy od závěsu | Jednotně: deska / vybavení | Pásma: deska / vybavení |
| --- | ---: | ---: |
| 18–54 m (rank 2–8) | 4 / 2 Cr | 4 / 2 Cr |
| 60–96 m (rank 9–15) | 4 / 2 Cr | 6 / 2 Cr |
| 102–138 m (rank 16–22) | 4 / 2 Cr | 9 / 3 Cr |

Účty **24P / JEDNOTNĚ** a **24P / PÁSMA** mají vlastní zůstatek, první prémie
i odemčený Průsvit. Nic se nepřenáší ze staršího `-economyPilot` nebo
`-economyBandsPilot`; oba dál běží na 12 patrech. Paměťový osobák se
nezapisuje do normální hry. Při kombinaci voleb, chybějících modelech
(nepravých 24 patrech), DEV nebo jakémkoli `-layoutSeed` není pilot aktivní.
Hráč si může vybrat **Nové rozložení** jako dřív; žádný testovací seed není
vnucený.

## Stejné pády, opakovatelná odměna bez prvních prémií

| Seed, poloha | Dopad | Jednotně (deska + vybavení) | Pásma |
| --- | ---: | ---: | ---: |
| 41, střed | 18 m | 0 + 0 = 0 Cr | 0 + 0 = 0 Cr |
| 41, X −1,2 | 84 m | 44 + 8 = 52 Cr | 52 + 8 = 60 Cr |
| 42, střed | 132 m | 76 + 14 = 90 Cr | 115 + 17 = 132 Cr |
| 42, X −2,75 | 144 m | 84 + 6 = 90 Cr | 133 + 7 = 140 Cr |

Důvod experimentu: v analytickém vzorku 384 skutečně sestavených rozložení
vedlo při předpokladu pěti sekund na míření a Retry přibližně 21 % rozložení
k výhodnější zkratce těsně před koncem. Pásma tento podíl snížila asi na
2 %. Nejsou záruka proti optimálnímu farmení a neřeší, že nehybný první
pád má u jednoho seedu 18 m a u druhého 132 m. Výsledek modelu není časy
hráčů ani kalibrace hodinové kampaně. Vodítko po 0 Cr, jiné ceny a nové
schopnosti jsou samostatná další rozhodnutí.

## Opakovatelná kontrola bez osobního účtu

```sh
dotnet run --project Tests/MixedEconomyPilot.csproj -c Release -p:NuGetAudit=false
for pilot in Flat Bands; do
  out=$(mktemp -d)
  Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode \
    -screen-width 640 -screen-height 480 -economy24Proof "-economy${pilot}24Pilot" \
    -dropProofOut "$out" -logFile "$out/proof.log"
  grep -E 'DROPIT (MIXED ECONOMY|PROOF PASS)' "$out/proof.log"
done
```

Dávkový test drží pokusnou ekonomiku jen v paměti. Čtyři testovací schémata
zápisu zkouší pod složkou logu. Nepřidávej `-layoutSeed`, protože úmyslně
vypne výplatu; proof si reprodukční rozložení řídí sám.
