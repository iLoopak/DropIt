# Naučený začátek: zkouška tempa 48 až 174 m

Cíl není přidat další QTE. Běžné opakování vyžaduje znovu všechny šipky, i když už hráč jejich fyzické průchody zvládl a chce zkoušet jen následující část. Volba **T** v tomto samostatném náhledu odstraňuje jejich opakované povinné zadávání. **R** zůstává stejné ruční opakování.

## Právě jedna změna

Po některém pádu se v náhledu zapamatuje nejlepší prokázaný souvislý začátek (1–4 impulzy, i skutečný nájezd). Počítá se až proražená deska nebo poslední žebro daného úseku, ne pouhé zmáčknutí šipky nebo sebrání kroužku. Na stopu se pak ukáže např. **T · naučené 2/4**.

- **T** znovu spustí skutečnou pračku ze střechy se stejným nájezdem. Skutečně proletí všemi patry, nabírá kroužky a přehraje jen směry doložené dřívějšími otevřenými deskami. Žádné přeskočené patro, teleport, změna času, povinná nápověda nebo obcházení odporu.
- První neprokázaný kroužek zůstane ruční: **TEĎ TY · SEBRÁNO n/4** se směrem a původním oknem. Ruční šipka může také převzít řízení od probíhajícího přehrání; pro jinou trasu od střechy použij **R**. Pružina se **vždy** volí a ovládá ručně.
- Paměť je jen v jedné běžící zkoušce, po zavření zmizí. Není záznam hloubky, nová schopnost, peněženka, Cr ani uložený postup. Stejná geometrie 382 pozic jako na `887ce9a`, poslední oddělené jádro zůstává. Změny nezasahují běžný režim ani starší samostatné zkoušky.

Po nativním ověření spouštěj oddělený Decor build:

```sh
/bin/bash Game/build-mac.command BuildCampaignDecor
open -n Game/Build/DropIt.app --args -campaignUpperRehearsalPreview
```

Po prvním zastavení v 18 m použij S a další mezerník. V seedu 162 první šipka → a ignorování další nabídky končí ve 54 m, naučený 1/4. **T** provede tutéž první šipku a předá druhý kroužek hráči. S ručními ← → ← a bez E dojede pračka do 156 m. **R** bez šipek dál končí ve 36 m. Náhled odmítne kombinace s dalšími herními režimy nebo profilem.

## Párový model nedokonalých pokusů

Stejný model a stejných 192 nových seedů pro každou kombinaci. Reakce se losují z předem daného intervalu modelu, přidá se prodleva zobrazení, zmeškaný pokyn, občasná opačná šipka a chybný nájezd. U pružiny část hráčů modelově čeká příliš dlouho nebo ji pustí brzy. V obou srovnáních je prvních 48 m totožných na stejném pokusu: před skutečným úspěchem se T nijak neuplatní. Limit 20 pokusů. Cenzurovaný výsledek „> 20“ neznamená nulovou dosažitelnost.

| Model hráče / zkouška | 48 m | 90 m | 126 m | 156 m | 174 m | 174 m do 20 pádů |
|---|---:|---:|---:|---:|---:|---:|
| Navyklý, ručně | 2 | 3 | 3 | 3 | 4 | 192/192 |
| Navyklý, T | 2 | 2 | 3 | 3 | 3 | 192/192 |
| Učící se, ručně | 3 | 7 | 11 | 11 | 17 | 180/192 |
| Učící se, T | 3 | 5 | 5 | 6 | 6 | 192/192 |
| Syntetická pomalá odezva, ručně | 5 | > 20 | > 20 | > 20 | > 20 | 83/192 |
| Syntetická pomalá odezva, T | 5 | 9 | 10 | 10 | 11 | 192/192 |

Čísla ve sloupcích hloubek jsou **P90 pokusů**, ne minuty. U učícího se modelu je medián 174 m **6 → 3 pokusy**. Model ručního opakování měl **524 zastavení ve 36 m** a **759 opakovaných nezdarů nejpozději v 78 m poté, co už něco zvládl**; s T **114 a 55**. Opakování dříve zvládnutého prvního impulzu je větší problém než nová pružina. Po zavedení T vyčnívají dosud nenaučené volby na 54/78 m u pomalejšího modelu. Pořád nepřidávat povinná rychlá stisknutí; příště měřit první skutečně viditelný pokyn a zkoumat časovou rezervu právě těchto dvou nových rozhodnutí.

Citlivost na 96 dalších seedech: všichni vždy správně zarovnají přes S a T lze využít jen v polovině oprávněných pokusů. Medián prvních 174 m **6 → 4**, P90 **15 → 9**, dosažení **92 → 96 z 96**. Rozdíl tedy není pouze oprava míření ani předpoklad, že T použije každý pokaždé.

Model obsahuje předpoklady vypsané na začátku auditu a 1,75 s uvažovaného přestupu mezi pokusy. T se v hlavní variantě používá, kdykoli je dostupné. Z těchto výsledků neodvozovat skutečné časové rozložení 150 horních nebo 381 celkových pater, dobu hraní člověka ani Remote Desktop. Největší nejistota: kolik hráčů pochopí přehrání a vůbec ho použije, nikoli pevně testované fyzické pozice.

## Opakování a kontrola

```sh
dotnet run -c Release --project Tests/UpperRehearsalAudit.csproj
dotnet run -c Release --project Tests/UpperRehearsalAudit.csproj -- --holdout
dotnet run -c Release --project Tests/UpperRoutesControlsAudit.csproj -- --play-rehearsal 162
```

V cloudu prošlo 31 383 kontrol nového důkazu. V terminálu prošel skutečný vstup: 54 m, stisk T, právě jeden naučený impuls, tři ruční volby a 156 m, stisk R bez vstupu a 36 m. Sedm starších sad má totožné výstupy; běžná kampaň má opět shodných 486 pádů, 25 073 kontaktů a stejný výpis účtenek (`b5b097b6…05a4c`).

Terminál používá tentýž ovladač a fyziku. U pružiny v něm lze projet jen volným pádem; nenahrazuje drženou systémovou klávesu. Vstupy přes automatizovaný terminál jsou důkaz herní vstupní cesty a kontaktů, ne gameplay videa ani fyzické klávesnice Unity.

Nativní brána: stejný postup izolace a identity jako v [UpperSpringLegPlaytest.md](UpperSpringLegPlaytest.md). Na skutečném obraze zkontrolovat žádné T před prvním oprávněným pádem, 54 m po prvním impulzu, T viditelně od střechy, skutečný průlet a první ruční pokyn; dále R bez vstupu 36 m, převzetí šipkou, úplně nové otevření bez paměti, plný naučený nájezd a vždy ruční pružinu. Ověřit 498×366, 640×480, 1440×900, vypnutý zvuk, omezený pohyb i fokus. Mac ani vzdálený klient nejsou součástí tohoto důkazu.
