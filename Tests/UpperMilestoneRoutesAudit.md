# Dva další přechody: rozbočovač a svod

**Výsledek výzkumu pro další prototyp, nikoli nová výchozí kampaň.** Převedení stejné geometrie do samostatně spustitelné zkoušky je v [UpperRoutesNativePlaytest.md](UpperRoutesNativePlaytest.md). Přesný základ `f9bfdd83946c4a30e9e08e99d9819ab4fb8a1dd1`. Offline měření zůstává v `Tests/`; přepínač hráče používá stejný solver a nemá oprávnění k účtence. Neobsahuje ceny, Cr ani ukládání. Vozík bere existující model.

## Co si vyzkoušet dál

1. Stejná první dvě patra jako v dnešním náhledu; první padá bez pomoci. Po jeho skutečném zastavení zůstává původní 0,25m impuls. Výzkumné rozšíření zachová fyziku prvních sedmi desek (indexy 0–6). Deska, na níž dnes náhled končí v 48 m, je v rozšíření původní běžný průjezd kampaně. Tím vznikne další patro pro přípravu rozhodnutí, bez skrytého zpomalení či zmrazení pračky.
2. **Rozbočovač, 54 m:** po skutečném otevření předchozí příčné výztuhy se ve značené dráze nabízí výraznější odraz. Obě šipky fungují bez nákupu. Otevřou jednu ze dvou skutečných spár. Na jedné trase pračka následně skutečně zasáhne a rozbije servisní vozík (v solveru původní kolizní typ stolu, odpor 3); druhá jede čistě kolem. Se zrcadlením seedu se zrcadlí i vozík. Obě varianty mají stejnou hloubku a žádnou vymyšlenou odměnu. Bez druhého zásahu je 54 m fyzický stop.
3. **Svod, 78 m:** po průletu částí pod vozíkem se objeví druhý viditelný sběratelný bod. Mírnější šipka **dovnitř** vrátí pračku k prostřední spáře. Vypršení, opačná šipka nebo ignorování zastaví pád v 78 m; správný stisk prodlouží průlet na 90 m. V obou případech je to skutečná deska a běžný nový pokus, žádné hlášení výhry/prohry kampaně. Pozdější fyzický svět stále obsahuje původní přízemí, podzemí i jádro; stop v 90 m není zkrácené pole ani teleport.

Obě nové výztuhy mají R36; v 90 m následuje fyzický R44 strop bez spáry, který má být v budoucím náhledu vidět. Zadní vrstvy a současná veřejná 18/36/48 m lekce se nemění. Do Unity teprve připravit zřetelně dvě kapsy, potvrzení zásahu do skutečného vozíku a čitelnou šipku dovnitř. Pozice značek jsou fyzické; v náhledu nezvětšovat skutečný interval jen kvůli vizuálu. Pro ovládání ukázat značku a jasnou volbu v předstihu; 1,44s okno od samotného kontaktu není slib o skutečné vzdálené ploše.

## Co jsme fyzicky měřili

- 48 tréninkových seedů pro srovnání 48 kombinací geometrie a bočního pohybu, neshody neprodávat jako ladění. Starší 48m rozbočovač v holdoutu skutečně zastavil pračku i po včasném stisku; na pohyb už nezbyla dráha. Na původním pozdějším návrhu svodu stejný problém potvrdil 15Hz případ. Posunutí **značky výš** a přidání čisté dráhy je řeší bez změny gravitačního modelu.
- 512 dalších seedů, každý s oběma skutečnými cestami a pěti nájezdy z pevného 21cm intervalu. 5 120 rozdílných pádů s akcí, 2 560 opravdových zásahů do vozíku. Cíle 54 → 78 → 90 m (+24, +12), nikoli stometrové skoky. Rozhodnutí zamýšlené po 1,20 s bylo při 15/24/60/144 Hz s dvojicí 183ms záseků skutečně přijato v 1,202–1,382 s. Nejkratší skutečný modelový let od značky k desce 2,291 / 2,002 s. 4 096 případů špatného směru nebo skutečně opožděného vstupu vedlo k odpovídajícímu fyzickému stopu. Zvolený cílový X ze střechy nenahradil potřebný dřívější pohyb v žádném z 1 024 ověření.
- 97 648 obyčejných prvních pádů na hranách a v intervalech skončilo nejpozději 36 m; žádné přízemí/jádro. Dvě první desky do 3,177 s modelové fyziky. Nejdelší celý obyčejný pád v této úloze do 6,648 s. Nejde o reálnou délku kampaně, hráčskou úspěšnost ani měření přes Remote Desktop.

## Oddělené parametry, nic neoceňovat

| Přepínač experimentu | Co se fyzicky změnilo | Výsledek ve vedlejším vzorku |
| --- | --- | --- |
| Hmotnost `m/m₀ = 1,0242 / 1,0351 / 1,04` | Ekvivalentní `R / (m/m₀)` jen v prvních dosažitelných kolizních segmentech bez dodatečných podpor; prop i deska. Stejná gravitace, počáteční rychlost i boční akce. Pevný bonus `+12` na podpěře před touto výzkumnou mezí není přítomen. | 0/1 152 různých obyčejných stopů v každé variantě. Neladit pasivní cenu jen z procent. |
| Hmotnost `1,0625` | Stejná nezávislá změna hmotnosti; běžná výztuha R34 fyzikálně přestává být nad hranicí `8² / 2 = 32` odporových jednotek. | 421/1 152 překročí 36 m, až 90 m. Se stejným `m` R34 na novém svodu prošla bez druhého pokynu 768/768, R36 tomu zabrání. Nedávat tento skok na globální první upgrade. |
| Rychlost střechy `v₀ = 0,630 / 0,977 / 1,167 m/s` | Obstojí jako samostatný svislý start, nemění hmotnost ani směr/dosah impulzu. | 0/1 152 jiných hloubek v každé variantě. Může změnit dobu prvního dopadu, neřeší rozhodnutí. |
| Aktivní boční `Δv_peak` | Původní křivka a trvání 0,28 s; `Δx = 0,75 · 0,28 s · Δv_peak`. Bez svislého kopnutí, pouze po skutečném sběru. Nové zvolené 2,952 m/s (0,62 m) a 1,619 m/s (0,34 m). | Při základních hodnotách 768/768 aktivních testů skončilo v 90 m bez automatického svodu. Varianta 0,50 m mine pozdější značku nebo nezáměrně projede svod; získá jen 256/768 plných sekvencí. 0,68 m dá pouze 512/768. Víc boční síly není automaticky lepší. |

Výpočty a samostatný identický běh běžné účtenky mají odlišné role: tato studie nic nepřipisuje. Dosavadní produkční model stále potřebuje další vlastní fyzické milníky a pozdější playtest dřív, než půjde odvozovat délku kampaně, nákupní ceny či pravděpodobnost úspěchu.

## Opakování

```sh
dotnet run -c Release --project Tests/UpperMilestoneRoutesAudit.csproj
dotnet run -c Release --project Tests/UpperMilestoneRoutesAudit.csproj -- --variants
dotnet run -c Release --project Tests/UpperMilestoneRoutesAudit.csproj -- --seed 162
dotnet run -c Release --project Tests/FirstMilestoneStockParityAudit.csproj
```

Audit sestavuje stejné `Fall`, privátní nezávislé vstupní rozhraní a plán 382 pater jako nová volitelná zkouška. Placená kampaň nadále vyžaduje `CampaignSlice`; soukromý `UpperRoutesTrial` její účtenkové brány neuznají. Výzkumné hodnoty hmotnosti a rychlosti patří výhradně do offline variant, přepínač hráče má jen jednu ověřenou dvojici impulzů. V původním testovém prototypu nikdy nevznikal profil; totéž platí pro novou samostatnou zkoušku.
