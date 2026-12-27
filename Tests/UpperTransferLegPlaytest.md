# Boční výhybka po 90 m

Toto je samostatná volitelná zkouška v plném buildu Decor, ne běžná kampaň nebo nový placený díl. Navazuje přímo na oba fyzické průlety z `00cb559`. Stávající `-campaignUpperRoutesPreview` stále končí v 90 m a jeho uložené účty ani starší `-campaignFirstMilestonePreview` se nemění.

Po **nativním ověření**, v izolované kopii s podepsanou aplikací:

```sh
/bin/bash Game/build-mac.command BuildCampaignDecor
open -n Game/Build/DropIt.app --args -campaignUpperTransferPreview
```

Přepínač použij samostatně. Druhý herní režim či účet znamená odmítnutí, ne spuštění normálního profilu. Běžné volby velikosti okna, `-noShake` a `-reducedMotion` zůstávají volitelné.

## Jak projet

1. Po titulku novým mezerníkem dokonči skutečný úvodní pád; v seedu 162 skončí v 18 m. Pak **S**, pustit klávesu a další **mezerník**.
2. První kroužek **→**. U rozbočovače volíš **←** pro čistou trasu nebo **→** pro skutečný zásah vozíku. U svodu se vrať šipkou dovnitř. Do skutečného kontaktu v 90 m mají obě trasy stejnou fyziku jako dřív; právě původní pevný strop se v této variantě otevírá ve středové spáře.
3. Po průrazu přichází **modrý kroužek** ve skutečné příjezdové kapse. **VÝHYBKA! · SEBRÁNO 4/4** ukáže směr **ven do vlastní koleje**, ne na druhou stranu. Máš okno 1,95 s od sběru. V seedu 162 je sled **→ ← → ←** čistý, **→ → ← →** zasáhne vozík. Každá šipka je nový samostatný stisk. Potvrzení směru zůstává až do fyzického zastavení, i při omezeném pohybu. Potvrzení není výhra.
4. Výhybka v **108 m** má dvě skutečné krajní spáry, vzdálené 2,40 m, a zavřený střed. Bez reakce, s pozdní reakcí nebo s pohybem dovnitř pračka narazí na skutečnou desku. Správný posun otevře slabinu na své straně a ve stejné koleji dovolí průraz žebra ve **120 m**. Poslední pevná deska je ve **126 m**, tedy +18 m od nového místa rozhodnutí. Tohle je jedno nové rozhodnutí, ne dvě povinné rychlé šipky. **R** opakuje poslední pád, **Esc** ukončí náhled; pokus neukládá nic.

Za výhybkou zůstávají původní fyzické kapitoly, 381 desek a oddělené jádro. Změny jsou jen čtyři desky ve volitelné variantě; místnosti, stolek a další fyzické vybavení na dotčených patrech zůstávají stejné. Není tu nový prodej, Cr, rekord ani příběhová výhra.

## Ověřeno v cloudu

```sh
dotnet run -c Release --project Tests/UpperTransferLegAudit.csproj
dotnet run -c Release --project Tests/UpperRoutesControlsAudit.csproj
dotnet run -c Release --project Tests/UpperRoutesControlsAudit.csproj -- --play-transfer 162
```

- 512 seedů, na obou stranách 1 024 naprosto shodných historií kontaktů před bývalým 90m stropem a shodný čas, souřadnice a rychlost samotného příchodu na 90 m. V testu se změní odpor ve středové spáře, nikoli místo nárazu. Obě větve vedou do výhybky z reálného svodu, nepoužívají skok nebo teleport.
- 5 120 aktivních průletů, 5 120 případů odmítnutí (nečinnost, špatný směr, vypršení, nedokončený předchozí průlet) a 5 120 obyčejných prvních pádů do nejvýš 36 m. Dva předchozí pruhy stále rozlišují skutečný zásah vozíku (2 560 aktivních průletů) a čistou stopu.
- Pro simulovaný pozdní stisk vyšlo přijetí v 1,739–1,864 s včetně propadů 183 ms a 15/24/60/144 Hz. Od skutečné polohy při sběru ke kontaktu ve 108 m nejméně 2,290 s modelového času, nejmenší rezerva ve spáře 0,145 m. Není to měření vykreslení, lidského času kampaně ani Remote Desktopu.
- Interaktivní terminál přes opravdovou vstupní cestu: oba sledy skončily v 126 m po stisku přibližně 1,69 s od textové výzvy; opačný a chybějící stisk skončily v 108 m. Je to automatizovaný vstup pty, ne skutečná klávesnice ani vizuální důkaz.
- Kódy mimo zkoušku nepřidají kartu ani nabídku. Porovnání běžné kampaně: 486 pádů, 25 073 kontaktů a totožné účetní výsledky (`b5b097b6…05a4c`). Starší testy prvního přechodu a původní 90m zkoušky zůstávají zelené.

## Další brána: skutečná aplikace a snímky

Postup izolovaného buildu a ochrana identity viz [UpperRoutesNativePlaytest.md](UpperRoutesNativePlaytest.md). Nespouštět do hráčova aktivního běhu nebo na zamčeném Macu. Zkoušky bez přepínače, s původním 90m režimem a s konfliktem s peněženkou musí projít bez zápisu; pro běžný režim použít oddělenou testovací identitu. Referenční stop 90 m nejdřív zkoušet beze změny. Testovat čistý 126m build a samostatnou pomocnou kopii, nikdy neposlat hráči pomocnou lokaci nebo profil.

V nativním okně 498×366, 640×480 a 1440×900 zachytit:
- skutečný průraz 90m spáry, modrý kroužek před sebráním a první dokončený snímek s pokyny (T0);
- nový stisk šipky (T1), skutečný posun X na stejnou stranu, první dokončený snímek **SEBRÁNO 4/4** s potvrzením směru (T2) a první skutečný kontakt/výsledek (T3);
- obě strany, viditelně otevřené krajní spáry, nezakrytý panel, fyzické 108 m/126 m, nečinnost, opačná šipka, vypršení, R a pauzu přes fokus. Totéž bez pohybu/zvuku: potvrzení musí fungovat vizuálně samo.

Po T0 zkusit okamžitý vstup i stisk za 1,65 s. Změřit T1−T0 a T2−T1 podle jednoho časového zdroje, oddělit skutečnou klávesnici od instrumentace a řízeného vstupu. Pro vzdálené hraní měřit výhradně snímek/stisk/odezvu na straně klienta. Úspěch modelu ani textový terminál nejsou důkaz Macu ani RDP.
