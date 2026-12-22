# Zkamenělé moře: Hlubiny bez krabic

V běžné plné Kampani (**K**) tvoří celých čtyřicet devět pater Hlubin jediný 294m odkryv dávného moře. Skála přechází přes hranice jednotlivých pater; její tvar, šířka i nasvícení pokračují ve stejné světové soustavě. **Nezrušili jsme skutečné stropy:** drží přesně tam, kam je možné narazit, a po průrazu se správné místo skutečně otevře. Cíle, čepy, rozbitná vejce, amonit a jedinečná kancelář na spodním okraji pásma dál patří svým původním systémům.

Místo téměř stejné kostry na každé stěně sleduj při sestupu jednu zakřivenou minerální žílu. U vystouplého příboje ji doprovázejí teplé vrstvy pískovce, občas se otevře vysoký zkamenělý korálový vějíř. Zespoda se přidá temná zvětralá dutina geody a šikmé břidličné štíty. Jsou to prostorové objekty s tloušťkou a mezerami, nikoli plošný vzor nebo nové neviditelné překážky. Jejich orientace a geologie se mění se seedem.

## Zkus v běžném Playeru
- Použij **K** na testovacím profilu a obvyklý [postup ke garáži a hlubokým vrstvám](CampaignStrataPlaytest.md). Ve výchozím seedu 41 jde o **298.–346. patro**. Nedotýkej se produkčního savu a nepoužívej diagnostický pilot ani zkratku k finále.
- Sleduj úsek nejprve při průrazu, pak v opakovaném pokusu: praskliny a poloha dopadu se nesmí ztratit v kresbě skály. Přes více pater má žíla zůstávat vcelku. Na nejmenším podporovaném okně zkontroluj, zda je poznat celý postup od příboje po břidlici a zůstávají čitelná pračka, skutečný čep i mezera po dopadu.
- Na spodním a horním rozhraní se přirozeně vrátí sousední původní zóna. Obě části Štafety a krátká věž si nechávají původní grafiku a účet.
- Skála používá ověřený **URP/Lit materiál z původní fosilní místnosti**, nikoli nenasvětlený materiál HUD. Jeden současně viditelný úsek má jediný materiál, nanejvýš tři úseky jsou aktivní. Stejná trasa v téže věži používá tutéž geometrii bez opakovaného generování.

## Opakovatelná kontrola bez nativního okna
```sh
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- sea 64
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- 128
```

Prvním příkazem projde 64 normálních párů kampaní přes výběr K, garáž, skutečná patra, zásahy, účtenky a Jádro. Při 1 114 párech pádů bylo 285 192 kontaktů a jejich výplat totožných s referencí; opakovaný konec má +0 Cr. Vzniklo 64 odlišných celkových tvarů. Přes 704 rozhraní sousedních částí byl maximální rozdíl samotných povrchů menší než 0,001 mm. 25 824 paprsků ověřilo, že ve stěně nezeje mezera; kontroluje se také, že žádný vrchol ani hrana řezu nevstupuje do skutečného pádu pračky. Jedna část měla 1 998 až 3 457 trojúhelníků.

Volitelným dalším argumentem je cílová složka: vyexportují se skutečné trojúhelníky a hladké normály, souřadnice fyzických pater, časovaný průlet do Jádra a jeho kontakty. Srovnávací technický render ze stejné kamery kombinuje tyto podklady s původními FBX/Blender meshi včetně desek a prasklin. Osm záběrů na ověřené trase neskrylo žádný pixel pračky, slabých švů ani středových podpěr; přirozené přední boky skryly přibližně 3 % původně viditelných pixelů desek na levém a pravém okraji. Nejde o zachycení Unity Playeru: částice, přesné osvětlení na konkrétním GPU a nativní plynulost je nutné posoudit na skutečném zařízení.
