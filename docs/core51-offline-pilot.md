# Koncové ždímání (#51) – oddělený vývojový průchod

**Nejde o zapnutou produkční změnu.** Běžné `-campaignSlice`, současná
peněženka a cvičení, 24 pater, DEV, proof a krátký řez si ponechávají své
chování. Vývojový režim vyžaduje současně `-campaignSlice`,
`-campaignWalletPilot` a `-campaignCore51Preview` v normálním desktopovém
buildu, ne proof/editor/batchmode/forced seedu. Volitelný přepínač
`-campaignWorkshopPractice` zachovává současnou bezplatnou lekci.

Přepínače samy nestačí. Privátní build musí obsahovat neveřejný TextAsset
`Resources/DropIt/PrivatePilots/Core51.txt` s jediným řádkem ve tvaru
`DROPIT-OFFLINE-CORE51-1:<schválený kladný celý počet Cr pro zkoušku>`.
Nejde o argument nebo hráčskou volbu. Soubor a jeho `.meta` jsou
ignorované Gitem; v obyčejně sestaveném kandidátu nejsou a není dostupná
žádná prodejní cena. Nekopírovat vývojovou konfiguraci do distribuovaného
buildu, dokud není ověřený skutečný horizont hráčských pokusů.

## QA bez skutečného uloženého účtu

- Vytvořit samostatnou dočasnou složku `dropit-core51-disposable-*` přímo
  pod systémovým adresářem pro dočasné soubory. V ní může být předem
  **kopie zkušebního** v1 vyrobeného starším skutečným solverem, ne
  uživatelův profil. Pro pozdější standalone proof se tato složka
  předá v `DROPIT_CORE51_DISPOSABLE_ROOT` a nový 32znakový testovací otisk
  v `DROPIT_CORE51_DISPOSABLE_NONCE` se shoduje s dočasným `qa.cookie`.
  Žádný nový kód tohoto pilotu nepoužívá `Application.persistentDataPath`.
- V2 v novém namespace `dropit-core51-offline-pilot-v2/ledger.dat` pod
  dočasným kořenem má atomický import v1 přes vlastní zámek a nový soubor.
  Čte pouze platná původní data. V1 nijak nezmění ani nečte znovu po
  úspěšném prvním importu; mezi účty se nesynchronizuje. Neznámá či
  porušená V2 verze nepadá zpět na v1. V2 neuznává fakt z dřívějšího
  finále jako nový záznam `coreSeen` nebo výhru. Smaže-li se explicitní
  dočasný QA kořen, je to reset zkoušky, nikoli hráčova uložená data.
- V2 řídí Cr, autentický účet a #51 jednou revizí. Jeden závěrečný commit
  zapisuje existující účtenku a případnou nabídku/výhru společně. Nákup
  za potvrzené herní Cr ukládá zároveň jednu účtenku, vlastnictví a
  automatické nasazení pro příští start. Stará cena Průsvitu a složky
  příjmu se nemění. Fakt, že praskne víko a hráč narazí na nové jádro,
  nevytváří bonus Cr. Abort/diagnostika se nevyplatí. Po selhání souboru
  nebo zastaralé relaci nic neslibujeme a neodpálíme.

## Pozorovatelné chování

1. Díl není v běžném plakátu s 50 uzly ani v pohledu před prvním skutečným
   dotykem. Po opravdovém kontaktu s již odkrytým kulovým cílem zobrazí
   úspěšně uložený `coreSeen` oznámení a odkaz `Dílna [P]`. Pračka zůstane
   v reálném výsledku; pustit kameru do vesmíru by v tuto chvíli byla chyba.
2. V Dílně vede samostatná karta `51 · Koncové ždímání [K]` na servisní
   list. Enter nebo klik potvrzuje skutečný nákup až na listu a jen
   při reálném zůstatku. P zavírá celou Dílnu jako dřív; Esc vrací na mapu.
   Bez potvrzeného účtu/ceny žádná nabídka. Bez peněz jen skutečný schodek,
   bez falešné „odemčeno“ nebo volného vybavení. Existující uzly a volná
   lekce jsou mimo tento list stále stejné.
3. Vybavení je zachycené při novém skutečném vypuštění ze střechy. Retry
   stejného seedu/osy je nový běh; znovu doručená stará událost není.
   Samostatná dřívější ruptura desky, pozdě zakoupené vybavení ani DEV
   nelze započíst. Druhý fyzický zásah s už placeným a nasazeným #51
   trvale uloží výhru, potom se hraje stejná orbita/exploze (nebo výchozí
   střízlivá varianta se sníženým pohybem). Další průchod netvrdí novou
   výhru. Styl, časování, model a obyčejné výhry mimo pilot se nemění.

## Offline ověření

```sh
dotnet run --project Tests/CampaignCore51Pilot.csproj -c Release -p:NuGetAudit=false
```

Proof používá skutečný solver a vyhrazený QA soubor / mock transakce.
Dvě různá data seedu, syntetický pokus ve skutečně otevřeném víku,
platné fyzické kontakty, opakované či abortované staré lístky, test-off
flaky save, autoritativní v1→v2 copy, původní Průsvit/bezplatná lekce,
debit a skutečný druhý zásah jsou ověřené bez Unity. Obsahuje pouze
výslovně neprodukční částky v testu. Viditelnost/čitelnost listu v
nativním Playeru, jeho vstup myší/P/K/Enter/Esc a konkrétní výkon zatím
nejsou změřené; to vyžaduje samostatný QA build s výše popsaným kořenem.
