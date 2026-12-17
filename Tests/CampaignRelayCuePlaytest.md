# Štafeta: krátká kontrola předstihu Průsvitu

Volitelný náhled ve Štafetě, bez změny trasy, výtvarných podkladů nebo původní hry. Explicitní režim má **účet jen v paměti**. Po zavření nic nedědí; nečte ani nemění původní účet, cenu, rekord nebo uložené průlety. První karta upozorní, že náhled nic neukládá; ani dokončený náhled neslibuje uloženou výhru. Běžný režim bez nového přepínače se nemění.

Volba se **neprovede** dřív. Koupený Průsvit popíše první novou spáru po odehraném známém úseku a až po návratu na 1×. Pod pračkou musí být skutečný kroužek odpovídající dosud neprovedenému pohybu, nejvýš 6,4 m daleko. Boční pohyb z předchozího úkonu musí být dokončen. Náhled používá běžnou tipovou kartu, bez velké šipky a časomíry. „PŘÍŠTÍ: VLEVO“ znamená připravit se; teprve „TEĎ DOLEVA!“ znamená stisknout. Na skutečném rozcestí se v předstihu označí +1 jen tehdy, když jej může skutečně získat jedna z fyzických větví. Finální zatáčka se předem neprozrazuje.

## Krátká ruční kontrola

V samostatné kopii s oddělenou testovací identitou aplikace sestavit release bez vývojářských přepínačů. Neotvírat už používanou hru nebo aktivní editor. Ve složce soukromé kopie:

```bash
bash Game/build-mac.command BuildCampaignDecor
open -n Game/Build/DropIt.app --args -campaignSlice -campaignRelayPilot -campaignArtPilot -campaignRelayCuePreview -screen-width 640 -screen-height 480
```

Strojový model nativní čitelnost neprokazuje. Pro ruční porovnání nepouštět více kopií hry naráz.

1. Zavřít úvod. Na první kartě se ukáže **NÁHLED BEZ ULOŽENÍ**. Potom mezerník pro běžný první pád na 18 m. Otevřít **P**, potvrdit **Enter** dvakrát a zavřít **P**. Průsvit pořád stojí 8 Cr. Při zkoušce bez nákupu se předstih nesmí zobrazit.
2. **S**, mezerník, první kroužek, stisknout až šipku podle skutečného pokynu. Při správné volbě se pád zastaví na 54 m.
3. Podržet **T**. Než přijde první **nová** volba, musí se nejprve zpomalit na 1× a potom ukázat karta **PŘÍŠTÍ: ROZCESTÍ**. Teprve na výzvě **VYBER ŠIPKU!** se má objevit plný ukazatel a zpřístupnit stisk. Na tomhle rozcestí teď **nic nemačkej**. Zastaví znovu na 54 m za 0 Cr.
4. Ověřit čitelnost řádku, kontrast a absenci aktivní šipky a časomíry u předstihu. Ostrá výzva má své plné okno 1,55 s. Zopakovat i v 498×366. Zásek nebo ztrátu fokusu při tomto porovnání nepočítat.
5. Odděleně: držet šipku už při nápovědě. Nesmí vydat impuls bez nového stisku po skutečném sebrání. Stejné pravidlo kliknutí do jiného okna, R ručně, krátké/držené T a hráčem vedený poslední průlet. Samostatnou kontrolou zkusit náhled bez koupě Průsvitu; původní příprava, žádný nový text.

## Důkaz bez Unity

```bash
dotnet run -c Release --project Tests/CampaignRelayAccountAudit.csproj -- --cue
dotnet run -c Release --project Tests/CampaignRelayAccountAudit.csproj -- --cue --holdout
```

512 nových seedů vedle startovního 41. 32 669 zobrazených nápověd (20 035 směrů, 12 634 rozcestí, z toho 2 465 skutečných dobíjení); všechny odpovídaly následné fyzicky vyzvednuté výzvě. Žádné prázdné sliby. Předstih 0,733–1,000 s v modelu při 15/24/60/144 Hz, včetně původních 183ms záseků ve skutečné volbě. Ukazatel a zpracování stisku po vyzvednutí shodné. 34 748 párových pádů, 6 202 035 bitově shodných kontaktů, shodné účtenky a nákupy. Před 1 053 fyzickými finálními výzvami ani jedna časná nápověda; 513 shodných výher až po druhém zásahu. Časný stisk nebo přepnutí fokusu nespustí nový impuls.

Host test navíc použil skutečný vstup do hry, text a ukazatele HUD s náhradami Unity: běžná hra, B a nevlastněný Průsvit předstih neukázaly, koupený Průsvit v náhledu ano a stav profilu se nezapsal. Ani jeden z offline testů není měření člověka, skutečných pixelů, kvality textu přes vzdálenou plochu nebo splnění cílové délky kampaně.
