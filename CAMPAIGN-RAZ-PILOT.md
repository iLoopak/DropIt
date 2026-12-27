# Ráz v kampani · opt-in prototyp

`-campaignSlice -campaignWalletPilot -campaignRazPilot` (desktop). Nejde o nový výchozí režim, prodávaný skill ani zkopírování dosavadní kampaně. Zkušební peněženka má vlastní soubor i formát; běžná V1, účet finále #51 a starší 12/24 zůstávají beze změny. Explicitně neslučitelné režimy nejsou důvodem k tichému přechodu na jiný účet. Cena Rázu není, pravidla existujícího nákupu Průsvitu se nemění.

První skutečně dokončený pád se dvěma otevřenými úvody zpřístupní bezplatnou výuku **Dílna → Ráz → Vyzkoušet zdarma** a pokusy s jedním skutečným závažím, pokud pro ně tato věž má ověřenou dráhu. Kroužek/závaží nic samo nerozbije ani neplatí. Po sebrání stiskni **E** (nebo klik na panel); síla působí jen na právě dosažitelnou výztuhu. Žádné zpomalení kampaně ani korekce X. Když není ověřená dráha, UI odkáže do Dílny a neslibuje neexistující pickup.

**Proč a kde:** bereme první z nejbližších tří fyzických výztuh, pokud celý reálný dosah zásahu na dané trase nezvládne běžný pád, ale včasný Ráz otevře skutečně další úsek bez přeskočení více než 17 desek. Výpočet používá přesná rozhraní spár, výztuh a vybavení i s posuny v konkrétním seedu. Minimum pro schválení je 26 cm, typicky 48 cm na první výztuze. Žádné přelosování, jiná hmotnost základní pračky, vynucený seed nebo nová geometrie.

**Co počítá účet:** jediná skutečná spotřeba získaná při fyzickém průchodu slotem během stejného rezervovaného pádu. Bez stejných solverových údajů (čas, energie, otevření a konkrétní deska), bez ručního E, po zrušeném pokusu nebo ve výuce/DEV se bonusový kontakt nepoužije jako důkaz. Dál platí výhradně původní pravidla peněženky: pouze nové skupiny skutečně otevřených desek, nové způsobilé velké vybavení nebo první skutečný mezník. Opakování stejné škody dává platnou účtenku na **+0 Cr**. Jednotka Rázu, částečný let, přízemí již oceněné jindy ani další plocha u jádra nepřidají speciální odměnu.

## Stav ověření

```bash
dotnet run --project Tests/CampaignRazPilot.csproj -c Release -- --held
```

- Seed 41: chladný normální úvod X −2,4: 18 m a +8. Přirozená vedlejší trasa X +2,8: 120 m a +13 od dosud krátkého účtu, případné sebrání bez E stejná kontaktní stopa. Skutečné včasné E: 198 m a +3 další nové Cr, shodná trasa znovu +0.
- Seed 42: na trase skutečného závaží 18 → 120 m, úvod +8, dodatečných +12 za novou škodu a první skutečnou výztuhu, žádná obnovitelná prémie.
- Oddělený deterministický holdout 128 seedů (nikoli lidé): 91 s fyzicky certifikovanou trasou, 37 bez. 1092 spárovaných scénářů na okrajích/středem slotu, bez E a s E po 0,25 s při 15/20/60/144 Hz s 183 ms zásekem; +13 až +17 desek tam, kde je nabídka. Žádný průlet až do přízemí, legální neutrální pád beze změny. Další 192 + 192 nezávislé sady mají samostatný raw audit; metriky nejsou lidská obratnost ani finální ceny.
- Čas od skutečného sebrání je v reálném pádu krátký, tedy ne snadný přes Remote Desktop. Učební okno je záměrně oddělené: nevydává zpomalenou výuku za čas v kampani.
- Zdrojové testy zatím, nikoli nová nativní hratelnost či nativně ověřené vizuály. Přesná nativní matice čeká na volný Mac.
