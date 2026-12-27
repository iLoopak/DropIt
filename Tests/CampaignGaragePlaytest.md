# Garážový naviják: střecha, nebo podzemí?

**Historický kontrolní vzorek:** níže uvedené hloubky jsou pro samostatný naviják na revizi `09c3b533`, před přidáním nosných vrstev. Pro současnou novou hru použij [Kampaň: nosné vrstvy](CampaignStrataPlaytest.md).

V tehdejším běžném Playeru zvol **K**. Pro nativní zkoušku použij oddělené testovací prostředí, ne osobní účet nebo jeho save. Potvrzený postup na výchozí věži:

1. Pusť pračku ze středu (78. patro, +42 Cr). V Dílně za 8 Cr pořiď Průsvit; za 28 Cr kup Stíny nábytku a zvlášť je nasaď. Garáž zatím nesmí být přístupná.
2. Ze střechy miř za dosud neproplaceným nábytkem. Při X kolem +0,95 m skončí pád ve 346. patře, celkem +84 Cr. Až po uzavření účtenky přibude v levé části lišty zůstatku **B: Start z garáže**. Prostý start bez správně dokončeného pádu, samotný nákup ani podobná hloubka ze staré věže nestačí.
3. Klikni na tuto část lišty nebo stiskni **B**. Vůbec nic se neutratí ani nespustí: visíš z krátkého navijáku pod stropem garáže ve 156. patře. Ručně zamiř pomocí **A/D** nebo myši; Průsvit jen potvrdí spáru na desce bezprostředně pod pračkou. Nezná cíl tvé nové trasy.
4. Uprostřed narazíš přibližně po 0,83 s a dostaneš +0. Na stejné věži vede levá spára (X −1,26 m) do 223. patra, vnitřní pravá (+1,14 m) do 346. a krajní pravá (+2,34 m) až k Jádru. Poslední varianta po rekordu na 346. patře přidá +9 Cr. Opakování téhož pádu +0. Jde o výsledky skutečných kolizí v simulaci, nikoliv pevné zóny výhry.
5. Zvol **B: Zpět na střechu**. Nasazený díl se neztratil. Neproplacený nábytek dál vyžaduje skutečnou cestu ze střechy. Nová věž nebo nový Player není dokladem průchodu: garáž je potřeba v té konkrétní věži znovu najít.

Stanoviště používá podle seedu jednu ze tří existujících garážových výztuh. Nevyrábí díry nad hlavou, nepřenáší do nového pokusu kinetickou energii ze střechy a nezvyšuje rychlost simulace. Nativně ještě ověř polohu kamery, místní zásuvku a čitelnost skutečných spár; při 640 × 480 také oddělené kliknutí na zůstatek proti tlačítku **Dílna** a to, že uvolnění téhož kliknutí pračku nepustí.

**C# regrese:** `dotnet run --project Tests/CampaignGarageAudit.csproj -c Release`. Pokrývá normální K, skutečné nákupy a průjezd, fyzikální pády mezi 15 a 144 Hz, nový hloubkový rekord, zrušení pokusu, prázdnou/stávající peněženku, návrat na střechu, obě geologické rekvizity a řádné finále. Porovnává čas k prvnímu garážovému rozhodnutí i s dřívějším dobrovolným zrychlením známé trasy.
