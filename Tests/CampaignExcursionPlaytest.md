# Vnější výhoz · první opravdová cesta ven

Běžná kampaň **K**, nikoli zkouška, showroom ani náhodný teleport. Po koupi Průsvitu a po fyzickém dosažení potřebné hloubky stojí **P → 5 → Výhoz 18 Cr**. Koupě a nasazení jsou dvě potvrzení, stejný držák jako Boční impuls, Pevný bod a spojka. Když už máš díl zakoupený, stačí příště nasadit. Začni ze střechy. U každé věže vybere hra skutečné servisní patro bez překážky, jehož otvor a obě střechy jsou ukotveny ke skutečným výškám pater. Hud připomene číslo patra.

1. Pusť pračku běžným způsobem a dostaň se k servisnímu oknu. Při průchodu se na okamžik (1,35 s skutečného času) otevře volba, až je skříň plně pod horní deskou. **← / → nebo kliknutí** volí směr, žádný držený vstup se sám neodpálí. Bez volby pokračuje normální pád.
2. **← Svah:** vodorovný výhoz, skutečný balistický pád na první šikmou plochu, ztráta normálové složky rychlosti, skluz po obou spojitých částech terasy a nájezd na fyzickou střechu západního domu. Je to delší proskok, ne animace přehraná nad původním pádem.
3. **→ Věž:** let k východnímu domu s nezávislou výškou a vzdáleností; vodorovná rychlost před příletem postupně klesne k nule. V označeném úseku za letu máš ještě **jednu vědomou šipku** na jemné posunutí místa dopadu. Ta mění skutečný kontakt se stropní deskou.
4. Kamera během letu plynule ukáže celou cestu mezi budovami, skutečný terén, další vzdálenou zástavbu, a zvýrazní pouze už proběhlou část fyzické dráhy. Při nárazu se přiblíží k řezu přijímací budovy. Volba sníženého pohybu vypne plynulý přejezd kamery a stopu. Výchozí servisní otvor opravdu nahradí skladovou boční stěnu. Na pozdějším příletu je střecha ta samá skutečná deska, kterou vyhodnocuje motor.

Fyzický pád si nese vypočtenou polohu a svislou rychlost až do prvního nárazu. Po prvním průrazu se přebytečná rychlost utlumí na běžnou hodnotu; žádné nové trvalé násobiče. Přílet do budovy není záruka průrazu. Může tě zavést do výhodné spáry nebo na pevné místo.

**Odměny:** Výhoz nesmí přeskočit dosud neproplacené patro. Důkaz o celém pohybu, včetně ručních vstupů a skutečného pořadí kontaktů, se před účtováním znovu spočítá. Přeskočená patra se neoznačí jako proražená. Za nový kontakt, skutečné nové vybavení nebo skutečně větší novou hloubku je normální odměna; opakování téhož nic znovu nevydělá. Staré masky inventáře 1–7 a C–F se normálně přečtou, nový bit pouze při nákupu.

## Technické zkoušky

```sh
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- outside 64 ./outside-qa
dotnet run --project Tests/ExcursionWorldAudit.csproj -c Release -- ./outside-scenes
```

Druhý příkaz nepouští Unity. Nezávisle zaznamená přesné vrcholy, materiálové barvy a údaje kamery z produkční třídy ExcursionView ve skutečné poloze ze solveru. Exportované JSONy jsou vhodné pro technické 3D náhledy. Nativní Player může mít jiné světlo, perspektivu, skutečné materiály i efekty; technický render není vydáván za snímek z Unity.

| Metrika | 64 plných věží |
| --- | ---: |
| Obě skutečné trasy na stejné věži | 64/64 |
| Svislá rychlost při skutečném nárazu do střechy | 10,17–12,60 m/s (běžný limit 8 m/s) |
| Opačná korekce v přeletu mění místo konečného zastavení | 56/64 |
| Jiné legální nájezdové stopy: nejlepší z dvojice korekcí hlouběji než rovně | 70/192, max +122 pater |
| Varianty, které skutečně překonaly už uloženou hloubku | 91 |
| Opakování shodné dráhy | 128× +0 Cr |
| Párové celé kampaně až k 382. pozici | 64/64, v aktivní variantě 64 ručních výhozů |
| Medián simulovaného běhu aktivní/bez použití | 44,80/45,11 min |

Na věži 41, stejné počáteční X = 2,4, dojede rovný pád do 172. patra. Výhoz na západ prochází přes servisní otvor v 5. a do západní budovy v 13. patře při 10,174 m/s. Přímý výlet na východ dopadne do skutečné střechy v 11. patře při 11,600 m/s a pokračuje až do 183. patra.

Další přesná alternativa: seed 1082149748, X = -2,4. Rovně zastaví na 69. patře. Ruční výhoz vpravo a následná pravá korekce přistane v 9. patře a pokračuje až do 172. patra. Uložený průchod již měl 171 otevřených stropů, proto tento návrat dostane +0 Cr; nedochází ke znovuproplacení přeskočených stropů.

Výhled ve výchozí vrstvě 03 je **první modelovaný průmyslový prototyp**, nikoli finální art direction. Navazující [04 art / camera pass](ExcursionArt04.md) tento prototyp nahrazuje bez změny fyziky. Terasový svah je geometricky přesná technická komunikace; ještě nemá přirozený modelovaný kopec a okolní budovy potřebují vlastní siluety, fasády a materiály. Další vizuální kolo má ponechat fyziku beze změny.

Nativní interakční test na Macu není součástí důkazu. Testy používají skutečný solver, dílnu, model účtu, ověřený vstup a celé kampaně, ale nejsou lidským playtestem. Na zařízení je třeba ověřit čitelnost celého obrazu, FPS, konkrétní překryvy a odezvu myši při otevřeném okně.
