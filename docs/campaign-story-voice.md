# DropIt · offline hosté Infinity v4

Tři neměněné české WAVy pro Wyatta (Revizor) a Baxtera (pekelný
dispečer). Vrstvy Servisačky, včetně jejího dabingu a tréninkových
pokynů, tento doplněk nemění.

```sh
open -n "/cesta/k/DropIt.app" --args -campaignSlice -campaignStoryPrelude -campaignStoryVoice -campaignDispatcher
```

Bez výslovného `-campaignStoryVoice` se žádný z nových klipů nenahraje
ani nepřehraje. Dosavadní čitelné titulky zůstanou ve svých plochách.
Hluboký ani úvodní přednes nenahrazuje ovládání. Není tu fronta,
povinné čekání, vzdálené TTS, síťové volání, změna Cr, nový zápis
postupu ani posun kamery.

| Soubor | Zdroj | Rámečků 48 kHz mono PCM 16 bit | SHA-256 |
| --- | --- | ---: | --- |
| `dispecer_prichod.wav` | Baxter, Infinity v4 | 184320 | `aa50dc773dc7947cad501255c5f38eda34de9c983c63e29f70f16ad5e3416868` |
| `revizor_prvni_uctenka.wav` | Wyatt, Infinity v4 | 149760 | `d74f1b7d17d3188f035d57ec5adbba6c75e27638872f1a9c04ee4692d3725244` |
| `revizor_konec.wav` | Wyatt, Infinity v4 | 142080 | `374ce9d97a038f8b50a3c9d453d34d9a14884778dc97b3281519ff6ee093fb75` |

Přesný schválený zdrojový archiv SHA-256
`8ca818ce3be771674e527b6fff5ba928298d479275fcc562cbdab523a3cad60c`.
Stavy a importy jsou jednotlivě ověřitelné. Žádné původní zkušební
nahrávky se touto změnou nevkládají ani nepřebírají.

## Kde se v reálném pádu použije replika

- **Pekelná přepážka**: jedině po skutečném vstupu do existujícího
  osazeného posledního sálu Hlubin a úspěšném položení čitelného
  portrétu. Předem viditelné kulisy hlášku nespustí. Pro nezakrytou
  hlasovou verzi zůstane tentýž statický titulek nejvýš 4,02 s,
  aby obsáhl neměněný 3,84s WAV. Při zakrytí panelu, změně plochy,
  ztrátě fokusu nebo aktivním prvku, který potřebuje reakci, má hra
  přednost a řeč se zastaví. Při vypnutém hlasu má panel původních 3,10 s.
- **První úvodní skutečný doklad**: nový běžný plný pokus s opravdu
  proplacenou úvodní prémií a oběma úvodními deskami. Vznikne pouze
  čitelný popisek vlevo při autentickém průklepu; nenahrazuje
  pravý Revizorův obrázek u pozdějších dokladů. Žádné hraní při
  pouhém otevření Dílny, +0, zkoušce, změně fokusu nebo při přeskočení
  k hlubšímu výsledku. Čtení nezakryje Cr a nemůže blokovat tlačítka.
- **Pevný závěrečný obraz**: příslušný veřejný režim kampaně musí
  skutečně zapsat první novou výhru a kamera musí přirozeně doběhnout
  do výsledku téhož pokusu. Zpřístupnění dílu, dříve vyhraný stav,
  nový pokus po výhře, neúspěšný zápis, generická koncovka, Micro
  a DEV hlas ani popisek nespouštějí. Přeskočení se pozná z již
  přijatého střihu (nová čtecí informace `WasSkipped` na původním
  `cut`, nikoli z nového vstupního zpracování). Redukovaný pohyb
  umí stejný čitelný závěr bez pohybu kamery, hlas se neruší jen kvůli
  sníženému pohybu. Nepotvrzuje se žádný nový čas ani tlačítko.

Podmínka pro průklep i závěrečný popisek je samostatný
`-campaignStoryPrelude`; závěr používá existující veřejný playtest
skutečného konce. Žádné klipy se nevybírají z náhodných assetů, nepřidává
se dabing dříve skrytým detailům a znělka se nedohání po zavření své plochy.

## Ověření před vydáním

```sh
dotnet run --project Tests/StoryVoicePolicyAudit.csproj -c Release -p:NuGetAudit=false
dotnet run --project Tests/CampaignEndingAudit.csproj -c Release -p:NuGetAudit=false
```

Cloudová kontrola skutečného pádu a atomického rozhodnutí pracuje v paměti
bez hráčových souborů. Netestuje zpracování zvuku Unity, skutečný režim
vstupů, hlasitost mixu ani kompozici v nativním okně.

<details>
<summary>Neveřejný průchod nativní zkouškou (spoiler)</summary>

V nové izolované pracovní kopii na nativním stroji, ne přes uživatelův
běžící pád ani jeho uložené účty:

1. U vozíku bez hlasového přepínače stejné obrázky, hloubka, Cr a ovládání,
   žádný klip. S přepínačem a čerstvým běžným
   `-campaignWalletPilot`: osvědčený X −2,4 v normálním startovním
   seedu 41 (bez argumentu pro nucení seedu). Ověřit +8 a levý
   autentický popisek; otevřít P uprostřed věty, obsloužit Servisačku
   bez souběhu. Druhý stejný pád +0, bez nové věty. Ztlumená hra
   stejný popisek, bez přednesu.
2. Stejné celé osazení s `-campaignInfernalRoomPreview` a
   `-campaignInfernalBackdropPreview`, prokazatelně X +2,4.
   Snímek a audio až po reálném vstupu do skutečně vybaveného sálu.
   Varianta mimo příslušné patro, se špatným startem, se skrytou
   úzkou kompozicí nebo přerušením nehraje. Porovnat A/B stejný solver
   a vyúčtování. Otestovat ztrátu fokusu před replikou i při ní,
   pak návrat bez nového přehrání.
3. Postup v existující autorizované izolované kampani #51. Nejprve
   pravý první zásah, bez výherní hlášky. Normální nákup a nový
   fyzický zásah s úspěšným zápisem: Wyatt mluví až v přirozeném
   výherním záběru. V jiném čerstvém kontrolovaném profilu zopakovat
   s Esc během animace, s novým potvrzením výherního rámce, se
   sníženým pohybem a bez zvuku. Ve stejném vyhraném profilu další
   skutečný pokus nesmí udělat novou výhru, platbu ani repliku.
4. Prohlédnout češtinu na 1440 × 900 a 640 × 480; v úzké ploše
   mohou nečitelné plochy zůstat skryté a tiché. Na čitelném širokém
   výsledku popisek nemá křížit čísla, portrét, Orbit, potvrzovací
   tlačítko ani UI Servisačky. Velikost výřezu ani obsluhu
   klávesnice nepřizpůsobovat délce WAVu.

</details>
