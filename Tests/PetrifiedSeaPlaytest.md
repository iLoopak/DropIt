# Zkamenělé moře: Hlubiny bez krabic

V běžné plné Kampani (**K**) tvoří celých čtyřicet devět pater Hlubin jediný 294m odkryv dávného moře. Skála přechází přes hranice jednotlivých pater; její tvar, šířka i nasvícení pokračují ve stejné světové soustavě. **Nezrušili jsme skutečné stropy:** drží přesně tam, kam je možné narazit, a po průrazu se správné místo skutečně otevře. Cíle, čepy, rozbitná vejce, amonit a jedinečná kancelář na spodním okraji pásma dál patří svým původním systémům.

Místo téměř stejné kostry na každé stěně sleduj při sestupu jednu zakřivenou minerální žílu. U vystouplého příboje ji doprovázejí teplé vrstvy pískovce, občas se otevře vysoký zkamenělý korálový vějíř. Zespoda se přidá temná zvětralá dutina geody a šikmé břidličné štíty. Jsou to prostorové objekty s tloušťkou a mezerami, nikoli plošný vzor nebo nové neviditelné překážky. Jejich orientace a geologie se mění se seedem.

## Zkus v běžném Playeru
- Použij **K** na testovacím profilu a obvyklý [postup ke garáži a hlubokým vrstvám](CampaignStrataPlaytest.md). Ve výchozím seedu 41 jde o **298.–346. patro**. Nedotýkej se produkčního savu a nepoužívej diagnostický pilot ani zkratku k finále.
- Sleduj úsek nejprve při průrazu, pak v opakovaném pokusu: praskliny a poloha dopadu se nesmí ztratit v kresbě skály. Přes více pater má žíla zůstávat vcelku. Na nejmenším podporovaném okně zkontroluj, zda je poznat celý postup od příboje po břidlici a zůstávají čitelná pračka, skutečný čep i mezera po dopadu.
- Na spodním a horním rozhraní se přirozeně vrátí sousední původní zóna. Obě části Štafety a krátká věž si nechávají původní grafiku a účet.
- První verze používala jednobarevnou škálu z původní fosilní místnosti. **Současný řez** používá šest skutečných materiálů URP/Lit. Nejsou součástí HUD: nasvětlená zrna, hranice krystalů a vrstvy se natáčejí s konkrétním úlomkem. Nanejvýš tři úseky jsou aktivní. Každý se kreslí podle skutečně použitých materiálů (nejvýše šest místo původního jednoho). Na slabším GPU proto stojí za to zkontrolovat plynulost.
- Na horní hraně každého kamenného stropu zůstává původní fyzická dotyková rovina. Spodek je nepravidelně podemletý, odlišně v pískovci s oolity, světlejším útesovém vápenci a štípatelné břidlici. Sedm kusů konkrétní desky k sobě opravdu pasuje. Střepy používají původní náraz a původní trajektorie; při návratu do jiné zóny se její původní desky a materiály obnoví. Zesílené patro si ponechá modřejší odstín, skrytý strop u Jádra zůstává skrytý.
- Skála pokračuje do stran i za starý rovný okraj řezu. Minerální kapsa nese skutečné nepravidelné krystaly s různě dlouhými hroty, korálový vějíř větvené frondy; vystupující skalní římsy zůstávají za předměty, do kterých lze narazit.

## Opakovatelná kontrola bez nativního okna
```sh
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- sea 64
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- 128
```

Prvním příkazem projde 64 normálních párů kampaní přes výběr K, garáž, skutečná patra, zásahy, účtenky a Jádro. Při 1 114 párech pádů bylo 285 192 kontaktů a jejich výplat totožných s referencí; opakovaný konec má +0 Cr. Vzniklo 64 odlišných celkových tvarů. Přes 704 rozhraní sousedních částí byl maximální rozdíl samotných povrchů menší než 0,001 mm. 25 824 paprsků ověřilo, že ve stěně nezeje mezera; kontroluje se také, že žádný vrchol ani hrana řezu nevstupuje do skutečného pádu pračky. Jedna část měla 1 998 až 3 457 trojúhelníků.

Volitelným dalším argumentem je cílová složka: vyexportují se skutečné trojúhelníky a hladké normály, souřadnice fyzických pater, časovaný průlet do Jádra a jeho kontakty. Srovnávací technický render ze stejné kamery kombinuje tyto podklady s původními FBX/Blender meshi včetně desek a prasklin. Osm záběrů na ověřené trase neskrylo žádný pixel pračky, slabých švů ani středových podpěr; přirozené přední boky skryly přibližně 3 % původně viditelných pixelů desek na levém a pravém okraji. Nejde o zachycení Unity Playeru: částice, přesné osvětlení na konkrétním GPU a nativní plynulost je nutné posoudit na skutečném zařízení.


## Materiálová kontrola a reprodukce A/B (23. 12.)

Z původní větve i nové větve vyexportuj podklady stejné normální kampaně (seed 41). Příkaz `sea` exportuje při prvním seedu; jeden stačí pro obrázky. Obě běžné datové řady flight.tsv a hits.tsv musí být bajtově identické. Ve stejné kameře se při porovnání mění pouze řez a desky. Náhled rekonstruuje výřez z geometrie hry a původního modelu pračky; **není to snímek Unity Playeru**. Blender používá vlastní světelný výpočet a vynechává nebe, HUD, prach a volné úlomky.

```sh
python3 Tests/check_sea_stone_assets.py
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- sea 64 /tmp/dropit-after
# /tmp/dropit-before je shodný export z cbc4f2d5.
blender -b -t 3 --python-exit-code 1 -P ArtSource/PetrifiedCut/contact_sheet.py -- /tmp/dropit-before /tmp/dropit-after /tmp/dropit-ab
```

Ověření: 12 odlišných konstrukcí desek, 84 jednotlivých uzavřených střepů; každá hrana každého pevného dílu má právě dvě opačně orientované přilehlé plochy. Největší rozdíl objemu mezi celkem a součtem střepů je 0,00000012 m³. Minimální odsazení čelní plochy za skutečným švem je 11,1 mm. Pro 64 seedů: 1 114 párů pádů, 285 192 totožných kontaktů i jejich výplat, 704 spojů, 25 824 paprsků krytí zadní stěny. Ve vzorku 2 754–4 453 trojúhelníků na aktivní část, původní limit je 4 500. Opakování Jádra +0 Cr. Nezávislá sada 128 průchodů stále dává mediány 40,53 / 48,19 / 87,11 minuty podle použití garáže a časovaných čepů. Je to simulace, ne hráčský čas.

Pro nativní dozkoušení: **běžná hra → Kampaň (K)**, výchozí seed 41, skutečný průjezd Hlubinami, bez diagnostické izolace. Zopakuj průlet stejným místem, podívej se na rozlomenou desku, šev, čep a návrat do původních materiálů za oběma hranicemi pásma. Ověř první příjezd a znovunavštívené místo na slabším GPU. V cloudu se zkompiloval celý runtime proti knihovnám Unity 6000.3.29 a uGUI; původní upozornění CS0108 v úvodu hry zůstává. Nativní Player, přesné chování importéru na cílovém zařízení, mobilní FPS a GC ve vykreslovacím vlákně nebyly ověřeny.
