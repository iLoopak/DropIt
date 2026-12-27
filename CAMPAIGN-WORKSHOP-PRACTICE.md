# Drop It • bezplatná zkouška v kampani
Samostatný opt-in nad kampanovým účtem. Před publikováním binárky ověř nativní obraz, vstupy a návrat.

    open -n Game/Build/DropIt.app --args -campaignSlice -campaignWalletPilot -campaignWorkshopPractice

Po první **skutečně dokončené** kampanové účtence s oběma úvodními deskami stiskni P a otevři kartu **Boční impuls**. Stiskni **Vyzkoušet zdarma**. Stačí první dokončení, není podmínkou nulové Retry, koupě Průsvitu ani zůstatek. Za volitelnou zkoušku se nic neplatí a nemůže přibýt Cr, nový rekord, dovednost v kampani, vlastnictví ani výkon schopnosti. Výběr či pouhé připnutí karty žádnou akci neprovádí. V běžné kampani bez obou volitelných přepínačů, DEV, proof, micro a jiném pilotu se nová nabídka vůbec neukáže.

V reálném třípatrovém cvičném řezu zvol 1 nebo 2. Pusť mezerníkem, na skutečné druhé trase můžeš jednou stisknout vyznačenou šipku. Escape/P i **Zpět** se vracejí na stejnou připnutou kartu bez restartu kampaně. Doběhnutý pokus se po krátkém výsledku vrátí sám; R v posledním snímku nebo další otevření je bez poplatku. Bezpečná trasa má skutečnou překážku na 16,85 m, risk bez odbočení 12 m a včasný směr 18 m. Cvičení původního sólového režimu a jeho fyzikální kroky se nemění.

Cvičný Fall a vizuály jsou samostatné. Půjčené mohou být zdrojové prefaby, nikoli živý CampaignArt plán, pozice kamery, uložení a cash-in. Sekundární kamera renderuje izolovanou vrstvu mimo hlavní snímek do textury. Při opuštění se vrátí pouze dřívější bit této vrstvy; hostitelský render target, pozice a zbytek kamerových příznaků zůstávají. Pokud se nepodaří otevřít izolované prostředí, zůstane stejná karta i stejný účet a místo příslibu se ukáže stručný stav.

## Kontrola
    dotnet run --project Tests/CampaignWorkshopPracticePilot.csproj -c Release -p:NuGetAudit=false

Model 544 kontrol, 80 skutečných mini pádů (v obou směrech, 15/20/60/144 Hz s 183ms záseky), skutečná první +8, zaplacená 0 i opakovaná 0 účtenka s nabídkou, cyklus bez změny identity skutečného pádu, seed, zůstatek, účtenka a přesné připnutí na mapě. Regrese původní 50karetní mapy, peněženky, 512 dřívějších párových výplat a čistého samostatného třípatrového testu prošly. Runtime i Editor přeloženy s referencemi Unity 6000.3.29f1; tento most nebyl spuštěn v Unity.

Před nasazením: izolovaný nově připsaný doklad +8→první možnost vstoupit; opravdový volný +0 po koupi/Retry také; nativní klik/Enter/volba 1 a 2/šipka/Exit ze středu pádu/projeď a vrať se, srovnat před/po bitově stejný vlastní účet a původní kamera po navrácení. Ověřit 640×480 i 1440×900, ostrý půjčený kroužek/ocel bez hlavní kampanové vrstvy, moderní ink i Plain, snížený pohyb a běžný build bez nabídky. Žádné skutečné save v automatizovaném proofu.
