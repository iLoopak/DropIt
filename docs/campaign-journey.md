# Drop It: cesta až k jádru

Volitelná samostatná kampaň: **381 skutečných generovaných pater / desek**.
Každá deska má skutečnou výšku, kontakt a odolnost. I poslední deska
praskne. Teprve v odhalené šachtě o čtyři metry níž pračka narazí na
zakřivený povrch žhavého jádra (samostatný fyzický cíl, nikoli další patro).
Kamera nespouští výhru sama a žádný pád nepřeskočí; přepíná až pravý kontakt.

    open -n Game/Build/DropIt.app --args -campaignSlice

38patrový **diagnostický** výřez používá samostatné -campaignMicro. Nejde
o výchozí režim, tutoriál, zkrácenou publikovanou kampaň ani přenos
milníků. Klasickou hru otevřeš bez přepínače, 24patrové ekonomické
pokusy pořád používají své původní přepínače a účty.

Zavěšení je skutečná střecha, první dvě desky jsou průrazné při běžném
pádu. Nadzemní náplň skládá prostředí kanceláří, hotelu, bytů, salonů a
restaurací. U jednoduššího materiálu se mění spára, tvrdší výztuhy
nejsou namalované jen jako dekorace. Obtížný slot se nesmí změnit po
Retry. Několik různých tras končí i před přízemím, v technice a v
hlubinách. Alespoň jedna normální cesta vhodnou startovní osou dojde
až do jádra; nevyžaduje zakoupenou schopnost ani debug. Výchozí
ověřovací seed 41, ruční start X +2,4 m. Nápověda pouze ukazuje aktuální
fyzické spáry; výchozí X zůstává neutrální a nic se neodemkne samo.

## Mapový manifest v1

| ID skutečné fáze | Počet | Nulové indexy | Obsah |
|---|---:|---|---|
| Tower | 150 | 0–149 | Seedované sousedství tematických 10patrových bloků a autorizované horní sady |
| Ground | 1 | 150 | Skutečná deska přízemí, značený přechod do podzemí |
| Garage | 22 | 151–172 | Autorské garážové sady a uložené varianty rozmístění |
| Archive | 22 | 173–194 | Archivní bloky, volitelné zadní detaily |
| Plant | 28 | 195–222 | Server/údržba, dva typy strojoven, výztuže |
| Shallow | 32 | 223–254 | Kořeny a mělké vrstvy |
| Cavern | 42 | 255–296 | Jeskyně a dutiny, malá ložiska |
| Deep | 49 | 297–345 | Hluboké řezy a fosilie |
| Mantle | 34 | 346–379 | Rozpálené vrstvy a konečný nálet |
| Core | 1 deska + 1 cíl | 380–381 | Průraz víka, viditelný vzduch a skutečný kontakt s kruhovým řezem jádra |

381 desek neznamená 381 unikátních FBX. Znovu se používají ověřené
autorské stavebnice; seed může měnit nájemce/pokoje, bloky, přesná
osazení, umístění překážek, prostupné spáry a výztuhy. Pod zemí jsou
všechny tyto nové rekvizity inertní a hratelné kolize činí desky,
neutrácejí ani nepůjčují peníze. Pravý průhled do pekelné kanceláře v
posledním patře Hlubin není klikací portál nebo další namodelovaný level.

Deska je široká, směrem dolů jsou stupně řezem po 6 m. Hlubiny a plášť
se nezískají podle pozice kamery. Game state se mění jen z autentických
kontaktů, které prošly v pořadí solverem. **CoreHit** vznikne jednou
na zakřiveném povrchu cíle po průrazu úplně všech 381 desek včetně
víka; samotný průraz nenastaví milník `Core`. Kontakt se počítá z
nejvyššího bodu elipsoidu pod půdorysem pračky (ne podle času animace).
Rozměr napadeného povrchu kontroluje při sestavení 45 vzorků ze
skutečných importovaných trojúhelníků. Intro a
kreslený výstřel pračky do prostoru a následná celoplanetární exploze
modifikují jen obraz, kamera se vrátí ke skutečnému výsledku.

V diagnostice nebo DEV se dá vidět stejný konec, ale nic z toho
neoznačuje skutečnou výhru. Nákupy, odměny, hráčův rekord a úložiště
zásadně připojené nejsou. Milníky návrhových větví jsou pouze v paměti
otevřené hry; jiné verze saveů se ani nepoužijí. Časy první hry, ceny,
prodejní rozložení příjmu a samostatná hratelná odbočka nejsou této
integraci slíbené.

Výška i pořadí fází jsou z dat, ne z čísla vloženého do rendereru.
Zobrazený řez i u dlouhé verze obsáhne nejvýš 7 hot pater současně.
Zadní koláž tvoří jediná opakovaně používaná projekce, dole se pevné
kusy pojí na stejných 12 pozicích každého aktivního slotu. Horní
interiéry a pohyblivá skutečná vybavení mají stávající počítané zásoby.
Neoptimalizuje se tím automaticky GPU ani místo načtených textur;
výkon řezu patří ověřit v pravém hráči, viz protokol níže.

## Audit

    dotnet run --project Tests/CampaignSpineAudit.csproj -c Release -p:NuGetAudit=false
    dotnet run --project Tests/MixedEconomyPilot.csproj -c Release -p:NuGetAudit=false

Stejný build otestujeme s běžnou fyzikou, omezeným pohybem, odděleným DEV
a krátkou diagnostikou bez profilu. Odladit na skutečném stroji šířky
640×480, 1440×900 a čtvercový konec; kontrola drží zvlášť skutečný sweep
od střechy, otevřené víko nad žhavým jádrem ještě bez výsledku, záběry
z jednotlivých fází, výstřel, celou planetu, explozi
a přijetí výsledku bez falešné interakce ve hře.

    out=$(mktemp -d)
    Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode \
      -campaignProof -dropProofOut "$out" -logFile "$out/campaign.log"

Audit nepouštět, zatímco běží jiná instance hry nebo Unity. Zdrojový
handoff není automaticky podepsaný nebo vizuálně certifikovaný export.
