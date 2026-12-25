# Servisní přeskok po 126 m

Samostatná nová zkouška, ne nová výchozí kampaň nebo díl do prodeje. Pouze tady otevře skutečný příjezd do **126 m** volbu: **volný pád k bočnímu dorazu** nebo **natažená pružina do užší servisní šachty**. Čtyři dřívější směrové volby jsou stejné. Nový přeskok není pátý kroužek ani opakování šipky.

## Jak projet

Až po ověření nativního buildu:

```sh
/bin/bash Game/build-mac.command BuildCampaignDecor
open -n Game/Build/DropIt.app --args -campaignUpperSpringPreview
```

- Pusť pračku na úvodních 18 m, stiskni **S**, pusť klávesu a nově stiskni **mezerník**. V seedu 162 je sled na čisté větvi **→ ← → ←**, ve větvi s vozíkem **→ → ← →**. Výchozí režim, původní 48m, 90m a 126m zkoušky zůstávají oddělené. Kombinace dvou režimů nebo peněženky se odmítne ještě před otevřením normální hry.
- Po skutečném průrazu ve **126 m** panel ukáže obě cesty ještě před rozhodnutím. Není nutné lovit předmět nebo reagovat na malou šipku. **Nemačkej nic** pro širší vnější průlet: skutečný stop v **156 m**. Nebo **drž E alespoň 0,78 s, počkej na čitelné NABITO a pusť E**, kdykoli po nabití, ale během 2,65 s od zobrazení volby v modelu. Kartou poběží odděleně natažení a čas.
- Plné uvolnění posune pračku dovnitř do těsnější servisní šachty. Skutečně prorazí dvě hustší desky (R24 v 156 m a R18 v 168 m) a narazí až do pevného dorazu v **174 m**, tedy **+18 m** oproti klidné cestě. Předčasné puštění E odtáhne pračku jen do mezery mezi průchody a končí fyzickým stopem v **150 m**. Držení před úsekem, držené E až po vypršení, navrácený fokus a automatické opakování samy nespustí přeskok.
- Karta odlišuje připravenou pružinu, její vypuštění a zvolený výsledek pádu. Opravdový výsledek označuje až náraz, ne barva ani zvuk. Praktická značka **NABITO** zůstává i bez animace nebo zvuku. **R** opakuje pád s čerstvou volbou; **Esc** ukončí náhled. Nezapisuje Cr, rekord ani běžný profil.

## Fyzika a ověření

Je to přechod do vedlejšího servisního pruhu téže věže, ne druhá obří věž. Upravuje jen pět skutečných desek (126/150/156/168/174 m) ve volitelném režimu. Původní místnosti, vybavení, gravitace i křivka bočního pohybu zůstávají. Uvnitř má točivá pružina jednorázový posun 0,88 m, částečná jen 0,40 m, bez teleportu a bez změny svislé energie. Skutečné překrytí dvou posunutých slabin měří 0,58 m proti 0,86 m vnější spáře. Pokračování má stále 381 desek a skutečné oddělené jádro jako stock.

```sh
dotnet run -c Release --project Tests/UpperSpringLegAudit.csproj
dotnet run -c Release --project Tests/UpperRoutesControlsAudit.csproj
```

- 512 seedů, 1 024 naprosto shodných historií příjezdu do 126 m. Pouze původní doraz se v této variantě otevírá ve skutečné spáře, na stejném místě, se stejnou rychlostí a časem.
- 5 120 nabitých pokusů do 174 m, 5 120 bezpečných průletů do 156 m a 5 120 krátkých pokusů s nárazem v 150 m. Dalších 1 024 E držených před úsekem a 1 024 držených přes vypršení se bezpečně dokončilo bez automatického přeskoku. 1 024 chybných výhybek vůbec neodemklo E; 3 072 obyčejných prvních pádů zůstalo nejdéle v 36 m.
- Skutečné přijetí uvolnění v modelu 1,901–2,621 s po výzvě při 15/24/60/144 Hz a propadech 183 ms. Před prvním rozdělením cest je alespoň 3,089 s modelového letu. Nejmenší rezerva v užší spáře ve vzorku 0,025 m; držení není časová loterie, ale dřívější fyzický nájezd má význam.
- 417 794 kontrol fyziky a izolace, 179 105 kontrol vstupu včetně obrazu čitelného stavu jako datového výstupu, fokusu a restartu. Dřívější testy 48/90/126 m mají totožné výstupy. Shoda standardní kampaně: 486 pádů, 25 073 kontaktů a stejné účtenky (`b5b097b6…05a4c`). To není měření herního času, snímků nebo Remote Desktopu.

## Nativní brána

Přesný commit sestavit jen v oddělené kopii s podepsanou aplikací, ne ve spuštěném hráčově projektu. Postup identity, zamčeného počítače a snímků podle [UpperRoutesNativePlaytest.md](UpperRoutesNativePlaytest.md) a [UpperTransferLegPlaytest.md](UpperTransferLegPlaytest.md). Testovat bez přepínače, všechny tři dřívější předvolby, nový samostatný přepínač a kombinaci s peněženkou. Pro klasickou startovní kontrolu použít oddělenou testovací identitu, nikdy nepoužívat svůj profil.

Při 498×366, 640×480 a 1440×900 uložit snímek před 126 m a poté:
1. První hotový snímek volby, obou cest a jejich důsledků. Snímek spár a výhledu na nezakrytou dráhu.
2. První skutečný zobrazený stav nabíjení a stav **NABITO**. Držení při plné kartě nesmí posunout X, dokud nepřijde čerstvé uvolnění E. Počkat ve stavu NABITO na dvou různých chvílích, zkusit i nový stisk po ztrátě a návratu fokusu a držené E přes začátek i konec.
3. Čas skutečného uvolnění klávesy, první snímek odezvy a zdokumentovaný skutečný posun X. Odlišit čas na rozhodnutí od latence zobrazení a vstupu. Opakovat bez zvuku a při `-reducedMotion`.
4. Vlevo i vpravo skutečná 150/156/174 m, vnitřní pohyb až po uvolnění, kontrola barvy a přímý zásah do hustších spár. Nesmí se zaměnit text NABITO s fyzickým průrazem. Vzdálená klávesnice a snímky vyžadují společný čas na straně klienta; simulátor je nenahrazuje.

Žádné tvrzení o nové funkci ve standardní kampani nebo o úspěšném Remote Desktopu bez těchto samostatných důkazů.
