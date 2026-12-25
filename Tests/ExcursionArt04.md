# Vnější výhoz · 04 / art & camera pass

Cíl: odhalení úplně jiného světa v momentě, kdy pračka skutečně opustí střechu / servisní otvor. Výchozí vrstva 03 zůstává mechanicky neměnná; 04 mění výhradně skutečnou scénickou geometrii, výtvarnou paletu, vizuální polohu modelu a kameru.

## Scéna ve hře

- **Západní trasa:** úzký sjezdový kanál se dvěma přesně původními fyzickými rovinami je vyříznut do organického modelovaného hřbetu. Kolem něj je souvislý 3D výškový terén s přirozenější křivkou do údolí, zvlněnými zelenými výběžky za dráhou, střídmými skalními výchozy, lesními skupinami a podrostem, drobnými domky a konturovou stezkou. Stromy, podrost, stezka a základy vycházejí ze stejného triangulovaného povrchu. Vysoké koruny se nedávají do předního zorného pásu, aby nezakrývaly hráče.
- **Odjezd:** zdobená vyšší věž s vertikálními pilastry, vlastní okenní skladbou a žlutými mechanickými rámy na skutečně otevřeném servisním patře. Okolní řez je pořád původní živý stock modul s napojeným solverem.
- **Východní přílet:** odlišný skleněný ateliér, asymetrická terakotová výtahová věž, fasádní znak a skutečná přijímací deska bez dekorace v letovém koridoru. Západní přílet má identitu cihlové vodárny se širokými klenutými okny, zadní halou a vlastním komínem.
- **Měřítko a hloubka:** cesty, malá auta, osvětlení, domy v údolí, bloky bytových/administrativních staveb s různými siluetami, hodinová věž, vodojem, další vzdálené vrstvy města a měkké barevné horské siluety. Přední a zadní městské modely mají vlastní hloubku, nejsou obrázek ve skyboxu. Modely jsou stylizovaná hračka/komiks, ne pokus o fotorealismus.
- **Poloha pračky:** při skluzu se původní pračka skutečně vizuálně natočí podle tangenty, nikoli do kamene. Při blízkém styku s terénem se model srovná a jeho drobná prezentační vůle zabraňuje prokreslení přes rovinu; střed logického kontaktu a fyzický pád zůstanou beze změny. Dvě světlé stopy zobrazují pouze již skutečně proběhlou část pohybu.

## Kamera

Před odletem je normální ortografický řez. Po skutečném ručním výhozu kamera plynule ukáže celý létající objekt, přejde přes skoro paralelní dlouhý objektiv na skutečnou perspektivu 39°, lehce se přemístí podle průběhu fyzické trajektorie a otevře městské panorama. Západní trasa má vyšší pohled kvůli reálnému kopci. Při skutečném dopadu se souřadný systém pohledu přebázuje společně se scénou a v přibližně 1,48 s se záběr znovu vrátí na původní řez. Režim sníženého pohybu používá statický panoramatický záběr bez perspektivního odjezdu a bez kreslené stopy. Herní HUD, fyzika a účtování se nemění.

## Ověření a reprodukce

```sh
# Přesná binární kontrola všech pádů, fyzických kontaktů a účtenek.
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- outside 64 ./outside-qa --trace

# Skutečná exportovaná produkční geometrie, pohyb kamery a natočení modelu,
# 4 semena, každé obě trasy.
dotnet run --project Tests/ExcursionWorldAudit.csproj -c Release -- ./outside-scenes 4
python3 Tests/check_excursion_clearance.py ./outside-scenes/*.json

# Rozpočet vykreslovaných aktivních geometrických dávek: 64 semen.
dotnet run --project Tests/ExcursionWorldAudit.csproj -c Release -- ./outside-scenes 64 --budget
```

- Stejný audit byl spuštěn v izolované kopii 03 a 04 (jediným rozdílem pro účely porovnání je stejný zapisovač SHA-256). **3 746 fyzických pádů a 732 734 skutečných kontaktů/vyúčtování** mají identický hash `6efb03a7d30f29d75872561fedb35ece336d8b175e8dcf3519f3037e27babfbe`; jednotlivé výstupy a všechny zapisované trasy TSV shodné po bajtu. 64/64 plných dvojic kampaní přes 382 pozic, 128 opakování +0 Cr.
- Fyzický solver Fall.cs, oba účtovací moduly, vstupní integrace, dílna a ostatní mechanické soubory jsou po bajtu stejná verze jako 03. Původní rotor a Pevný bod oba 128/128, neutrální postup 32/32 a 17 regresních sad. Unity runtime compile proti referencím 6000.3.29/uGUI.
- Kamera: stejný výpočet jako skutečný Unity renderer, 0,50 / 1 / 1,78 / 2,40 poměry stran; celé skutečné průlety, kontrola práhů zarámování i přebáze v okamžiku skutečného kontaktu. Zjednodušený model kamery nevyužívá video ani předrenderované obrázky.
- Trojúhelníkový audit testuje průnik skutečných scénických vrcholů s 181 konzervativními natočenými objemy pračky na každé z osmi drah. Shrink o cca 8–12 cm proti plným rozměrům modelu dovoluje dotyk reálné střechy a svahu, nikoli hluboký vizuální průnik. Doplňková kontrola zorných čar sleduje kameru a viditelnost ve širokém záběru. Netýká se načtených stock Unity prefabů ani konkrétního světla/stínů na zařízení. Přesná čísla finálních logů jsou v QA.
- Rozpočet: pevný test pod 90 000 trojúhelníků a 66 aktivních materiálových dávek na 64 skutečných dvojicích panoramat. To je množství exportované geometrie, nikoli naměřené FPS nebo počet draw calls v nativním Playeru.

## A/B a hranice vizuálního důkazu

Každá trasa v technickém srovnání má ve všech sloupcích přesně stejnou fyzickou polohu a rychlost ze stejné věže. A03 = původní modely a předchozí ortografické zarámování; B04 stejné zarámování = pouze rozdíl scénické geometrie a prezentace pračky; B04 perspektiva = nový skutečný plán kamery. Exteriérové vrcholy jsou převzaté přímo z produkčního rendereru. Stejné světelné schéma, původní FBX pračky a shodné stock místnosti rekonstruované pro technický náhled z autorizovaných zdrojů. Tyto obrázky jsou **Blender technické rendery**, nikoli záběry z Unity Playeru.

04 je viditelné art přepracování prvního výseku, ale ještě není finální profesionální vizuální úroveň. Především samotný strmý fyzický sjezd zůstává přiznaná úzká cesta na hraničním svahu. Native Unity scénu na Macu, GPU výkon, chování perspektivního přechodu vůči UI a konkrétní materiály/stíny na zařízení musí potvrdit Player playtest. Žádné tvrzení o FPS ani o nativním obrazovém výsledku.
