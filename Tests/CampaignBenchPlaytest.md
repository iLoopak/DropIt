# Dílna po Průsvitu: jeden držák, dvě práce

**Referenční izolovaná zkouška dílů (před nosnými vrstvami):** zdejší srovnání stolu až do 346. patra patří starší verzi. V současné nové Kampani zůstávají nákup, spáry a význam obou dílů; hlubší cestu po první garáži určuje [fyzické rozebrání konstrukcí](CampaignStrataPlaytest.md).

**Vstup hráče:** běžný desktopový Player bez argumentů → **K** → normální pád → **P** → Průsvit za 8 Cr. Pro srovnání použij dvě oddělené testovací identity nebo dvě kopie testovacího profilu po koupi Průsvitu. Nepoužívej ani nemaž osobní savy. Pro úplnou výtvarnou sadu v pracovní kopii: `bash Game/build-mac.command BuildCampaignDecor`.

## Dva pokusy ze stejného stavu

Výchozí věž, start ze středu: první zastavení na **78. patře**, účtenka **+42 Cr**, po Průsvitu **34 Cr**. Dražší ani levnější díl se pouhým otevřením Dílny nikdy nekoupí. Když není ve věži skutečný vhodný cíl, Dílna cenu po hráči nechce. Na jiném seedu se nabídka, náraz a výplata mohou lišit.

| | Rázová spojka | Stíny nábytku |
|---|---|---|
| Proč | Prolomit poslední skutečně zasaženou výztuhu na známé stopě. | Vést pračku jinou stopou k dosud neproplacené skupině stolů či bufetů. |
| Dílna | **2** otevře detail za **16 Cr**. | **1** otevře detail za **28 Cr**. |
| Nákup a držák | První potvrzení až z detailu kupuje, další **Nasadit díl** opravdu vybaví. Po nákupu zbývá **18 Cr**. | Totéž; po nákupu zbývá **6 Cr**. |
| Hraní | Ze středu: bez E znovu 78. patro a **+0**. Před skutečným žetonem se otevře okno **E / klik**; při správném průchodu výztuha povolí. Model: **85. patro, +3 Cr**, identický opakovaný zásah **+0**. | Vrať se k míření a **A/D** sleduj šipku k dosud nezaplacenému nábytku. Tato věž má skutečný stůl na **83. patře**. Při X okolo **+0,95 m** měřený pád došel do **346. patra**, celkem **+84 Cr** za veškerou novou škodu, ne 84 za stůl. Totožné opakování **+0**. |

- Stíny se dívají jen po splnitelném cíli, nejvýš 32 pater před dosavadní potvrzenou hloubkou. Nikdy neuvolní pračku, neupraví směr ani nepřipíšou Cr. Při maximálním zaplacení skupin už v dané oblasti nic nenabízejí.
- Spojka se učí ze skutečného ukončeného běžného pádu v **téže věži**. Nenabízí se na neprorazitelném nebo již vyhraném konci. Předčasné držené E nic neudělá; čerstvý stisk v okně připraví pouze tuto konkrétní ránu. Ztráta fokusu přípravu zruší. Po změně věže nebo novém spuštění se musí vhodný náraz znovu odehrát. Dokud je spojka skutečně nasazená v dané věži, zásah se neskrývá ve zrychleném průletu.
- Jednu součástku lze před pádem zdarma sundat nebo nahradit druhou. Vlastnictví přežije restart, nasazení je pro aktuální sezení. V1 se kvůli novému nákupu nepřepisuje: oddělená evidence vybavení se odečítá od vydělaných Cr. Dvojí nákup stejné součástky je odmítnutý, Štafeta a specializované piloty tuto evidenci nečtou.

**Regrese:** `dotnet run --project Tests/CampaignBenchAudit.csproj -c Release`. Testuje fyzický pád a skutečné účtování, vstupní volbu do Dílny, opakování, dočasné soubory a oddělení účtů. Na nativním Playeru je ještě potřeba projít ovládání myší, viditelnost kroužku/šipky při 640 × 480 a pocit načasování.
