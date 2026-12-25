# 09 · Vodní údolí

Předchozí geometrie nutila celý velký kopec kopírovat dvě přímé fyzické roviny. Nyní je terén na herní dráze nezávislý: k vodárně se sjíždí stejným žlabem, ale přes meandrující potok jej nese otevřený akvadukt. Hráč si může vybrat normální sjezd nebo načasovat starý zámek; nic se nekupuje automaticky. Východní trať ani fyzika či ekonomika se nezměnily. Obě panoramata sdílejí přepracované dálkové hřbety a tři městské dominanty.

## Co je v Unity

- Dva zvlněné zelené hřbety, erozní údolí, plošina pod vodojemem a lokální skalní lavice. Skutečná souvislá terénní síť pokračuje pod otevřenými oblouky, není to výměna fotografie nebo pozadí. Původní vodárenský dvůr zůstává odkrytý pro běžný dopad pračky.
- Akvadukt má kamenické ostění, klíny klenby, pilíře s rozšířenou patou, prostřední dvojité otevřené pole a skutečné světlé otvory. Začíná mimo dosedací otvor; není přidána žádná falešná herní plošina, odměna ani předpověď trajektorie.
- Potok má modelované prameniště s česlemi, pěší most, břeh, stezku a stromy na správné výšce sítě. Tři nepravidelné pásy terasového sadu hledají skutečnou vrstevnici a nevytvářejí nucený svislý konec. Na výšině stojí smaltovaný vodojem se služebním schodištěm. Ve městě jsou hvězdárna s měděnou kupolí, oblouková zimní zahrada a mansardový dům s hodinami.
- Barevná mapa vzniká ze skutečného trojrozměrného prostoru, sklonu, vlhkosti a prohnutí. Jemná kresba se filtruje podle velikosti texelu ve světových metrech; nepoužívá se opakovaná obrazová dlaždice. Jedna textura 512 × 512 se mění při stavbě kurzu, ne každý snímek. Nové modely používají původní venkovní materiálové dávky a stávající URP/Lit.

## Ověření

Ze složky repozitáře, s .NET 8 a Pythonem s NumPy. Pro porovnání vytvoř dva adresáře ze dvou samostatných checkoutů (08 a 09), ne dvakrát z nového zdroje.

```sh
dotnet run -c Release --project Tests/ExcursionWorldAudit.csproj -- ./09-scenes 4
python3 Tests/check_excursion_valley09.py ../08-scenes ./09-scenes
python3 Tests/check_excursion_clearance.py ./09-scenes/*.json
dotnet run -c Release --project Tests/ExcursionWorldAudit.csproj -- ./09-transition 6 --transition --momentum
python3 Tests/check_excursion_transition.py ./09-transition --check
dotnet run -c Release --project Tests/ExcursionWorldAudit.csproj -- ./09-budget 64 --budget
dotnet run -c Release --project Tests/ExcursionWorldAudit.csproj -- ./09-locks 16 --momentum-ui
dotnet run -c Release --project Tests/CampaignStrataAudit.csproj -- momentum 128 ./momentum.tsv
dotnet run -c Release --project Tests/CampaignStrataAudit.csproj -- outside 64 ./09-outside --trace
dotnet run -c Release --project Tests/Surface07/Surface07Audit.csproj
```

- Shodný fyzický vzorek ve čtyřech západních a čtyřech východních letech: všechny polohy, rychlosti, celých 181 vzorků náklonu/těla na každé trase, kamera i cíle beze změny. Všechny 240 západní fyzické trojúhelníky (4 × 60, dvě roviny a obrubníky) přesně stejné; ve středu údolí je mezi žlabem a krajinou 41,99 až 53,29 m.
- 6 západních a 6 východních jízd do skutečné přijímací věže, 48 následných kontaktů. Porovnání paprsků testuje herní tělo, ne jen osu kamery: žádné úplné nebo středové zakrytí při finálním nájezdu a po dopadu; v 1 792 západních snímcích po dopadu zůstal nejméně střed a čtyři paprsky čisté. Jednotlivé okrajové paprsky mohou protnout přední fasádu, stejně jako v 08.
- 128 normálních kampaní s ruční volbou zámku: TSV bajtově totožné s 08; 25 hlubších než bez zámku, nejvíc +13 pater, 256 opakování +0 Cr. Nejde o nový bonus 09. Bez ručního zámku: 3 746 fyzických pádů a 732 734 skutečných kontaktů se shodným SHA-256 `6efb03a7d30f29d75872561fedb35ece336d8b175e8dcf3519f3037e27babfbe`.
- 14 původních regresních projektů prošlo. C# runtime se zkompiloval vůči skutečným referencím Unity 6000.3.29 a uGUI (pouze zděděné varování CS0108). Přesná měření rozpočtu, světových sítí, textur, kamery a fyzické stopy jsou archivována s předáním.

## Lokální zahrání

Otevři `Game` v Unity **6000.3.29f1**, scénu `Assets/DropIt/Scenes/Wave0.unity`, Play. V dlouhé kampani **K** odemkni, zakup a nasaď **Výhoz** v Dílně (18 Cr, P → 5). V opravdovém okně stiskni levou šipku pro západní svah. Zelené pásmo zámku před střechou lze trefit přes E nebo klik; východní věž je dál na pravou šipku. Než spustíš lokální build nebo editor, ukonči jiný běžící Unity Editor pro stejný projekt.

Nativní Player ani FPS zde nebyly změřeny. A/B používá dvě skutečně exportované herní kamery/polohy, model pračky, venkovní síť, albedo a UV; Blender pro obě strany stejně přibližuje klíčové osvětlení a vnitřní desky. Obrázky nejsou screenshoty URP a neručí za světlo, stíny nebo čas prvního načtení na zařízení. Celkový herní pocit, rychlost načtení a chování myši/klávesnice patří do skutečného testu v Playeru.
