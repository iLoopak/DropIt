# Boční impuls: vybrat si jiný dopad

**V běžné hře:** K → dokončit první pád → koupit Průsvit za 8 Cr. Až projdeš první výztuhou a zbývá 20 Cr, otevři P → 3 (*Manévry / Boční impuls*). Jedním potvrzením koupit, druhým nasadit. Volitelný díl obsadí stejný držák jako Rázová spojka nebo Stíny. Nemění fyziku pádu bez vstupu, neodemyká cizí garážový naviják a nic nekupuje automaticky. Vlastnictví se ukládá, nasazení je na jedno herní sezení. Staré masky vybavení 1–3 nová hra normálně otevře; starší sestavení neumí nově koupený díl, proto s ním nezkoušej downgrade.

- Dva stropy nabijí buben. Čerstvá šipka nebo klik přejde nejvýš o 1,20 m za 0,28 s. Síla ani rychlost pádu nevzrostou. Stisk ven z krajní polohy a současné obě šipky neutrácí náboj.
- Další náboj: 12 skutečně otevřených stropů od poslední změny směru, **nebo** otevřít tři stropy **a** rozbít kus vybavení po výstřelu. Na pořadí nezáleží. Strukturální čep není kus nábytku. V jednom pádu lze změnit stopu nejvýš třikrát. Aktivace jde před finálním stropem jen dokud ještě zbývá prostor dokončit pohyb před zakřiveným jádrem.
- Popisek u každé šipky ukazuje nejbližší fyzický kontakt v aktuálním patře. Není to předpověď vítězné dráhy. Cívka se roztočí se zvukem; pohyb má krátký náklon mimo režim omezeného pohybu. Klik pod nabíjecím tlačítkem nesmí odpálit druhý díl.
- Zkus zajet k označenému čepu až za letu a před nárazem zmáčknout E. Impuls nepřidává pevnost ani nenahrazuje správné načasování. Opakování téhož poškození nic znovu nevydělá.

## Reprodukce bez editoru

```sh
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- rotor 128
# Volitelný poslední argument: složka pro párové TSV skutečných poloh, pater a kontaktů
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- rotor 128 /tmp/dropit-rotor
```

Audit jde přes běžnou volbu K, skutečně vydělané Cr, uzel dílny, samostatné potvrzení ceny i nasazení, stejný obslužný kód vstupu a stejný swept solver jako hra. Neotvírá uživatelovy uložené účty. Před vyúčtováním pohyblivého pádu přehraje motor přijaté povely a případné západky na nové kopii původního stavu. Porovná **každý** kontakt, čas, energii, odpor, rozbité čepy a skutečné místo zastavení, nikoli pouze výsledné patro. Staré režimy neproplatí pohyb bez oprávnění.

| Stejná věž a vybavení, jiný jediný vstup | Bez šipky | ← v 3,917 s |
|---|---:|---:|
| Seed 41, start uprostřed | konec v 78. patře | konec ve 183. patře |
| Tentýž seed, start o jeden pruh vlevo | konec ve 183. patře | konec ve 3. patře |

Ve druhém příkladu má pračka při nárazu energii 32, ale pevná deska v místě kontaktu vyžaduje 46. Posunutí není bezpodmínečné vylepšení.

128 věží × 18 párových voleb; 601 kombinací skončilo hlouběji, 984 výš. 351 kontaktů s vybavením nastalo přímo během zatáčení. Deset ověřených příjezdů z garáže spojilo posun s ruční západkou a skutečným odlomením. 881 opakování bez dalších Cr. Vzorkování přes 15/30/60/144 Hz; testy zamítnou i pozměněný kontakt, změnu výbavy za letu a starší nebo cizí účty. Navíc proběhlo 14 původních regresních sad.

Ve všech 128 simulovaných průchodech s běžnými pokyny hráč došel přes 382 pozic až k jádru; jednoduchý řidič udělal aktivní korekci ve 32 z nich, kde viděl lepší sousední spáru. Medián s touto volbou byl **39,85 min**, při stejné nákupní strategii bez zatáčení **41,33 min**. Původní cesty bez nového nákupu zůstávají na **40,53 / 48,19 / 87,11 min** (garáž se západkami / bez západek / nezrychlená střecha). Jde o čas simulovaného řízení, ne odhad, jak dlouho bude člověk číst a přemýšlet.

Celý runtime včetně HUDu se přeložil proti Unity **6000.3.29** a odpovídajícímu uGUI. Nativní Player ani fyzická klávesnice/myš na Macu tady spuštěny nebyly. Na zařízení ještě ověř čitelnost obou popisků při nízkém rozlišení, zvuk, odezvu kliknutí versus šipky a to, že směrovou volbu poznáš za běžné rychlosti pádu.
