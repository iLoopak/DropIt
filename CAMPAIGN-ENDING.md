# DropIt · výtvarný závěr kampaně

Komiksový předěl zůstává stavem zobrazení po skutečném zásahu jádra (`CoreHit`). Vzhled pračky navazuje na existující vlastní model. Do zavření diagonálního panelu je vidět živá 3D pračka a pravá kontaktní poloha; teprve na papírové straně ji zastoupí vlastní render už používaný v Dílně. Planeta, hvězdy, průraz a oddělené úlomky jsou nové původní vektorové vrstvy, nikoli nová herní mapa. Žádné nové fonty, importované či kopírované postavy, zvuk, rekvizity ani značka cizí předlohy.

## Posloupnost

| Čas v nativním zobrazení | Výjev |
| --- | --- |
| 0,00–0,58 s | Skutečný kontakt pračky, nájezd na její stávající polohu, jediný `KŘACH!`. Žádný teleport ani přehrání zásahu. |
| 0,58–1,53 s | Po zavření výjevu jádro v ilustraci odpálí oranžovou pračku po návratové šachtě ven. Měřítko celého výjevu táhne kamerový střih do vesmíru. |
| 1,53–2,09 s | **Celá neporušená planeta s volným okrajem**. Od podoby popraskané planety nerozlišuje jen barva: pračka je geometricky venku, s jasným prázdným odstupem. |
| 2,09–2,64 s | Jediný rozpínající se komiksový úder a deset oddělených částí: rozejde se celá planeta, ne jen další šachta. Bez celoplošného blikání. |
| 2,65–3,12 s, pak čeká | Statické `VYHRÁNO!`, střepy planety a skutečná hloubka od startu; vývojářský/průkazný běh je viditelně `TESTOVACÍ PRŮCHOD`. |

S `-reducedMotion` žádná změna kamery, let, škubání ani záblesk: na **0,60 s** setrvá pevný záběr skutečného kontaktu, **1,02 s** statická celá planeta a pračka mimo obrys, poté stejný výherní list se statickými střepy.

- `Esc` / celá plocha **Přeskočit** během sekvence ukáže **stejný** výherní list. Není to quit, nový běh, výhra navíc ani odměna.
- `Enter`, mezerník, gamepad A nebo klik na **Výsledek pádu** pustí zpět k existujícímu výsledku. `Esc`/gamepad B na již statickém listu funguje stejně. Žádné automatické shazování, Retry či výměna věže. Po převzetí fokusu a po potvrzení je požadován neutrální rámeček.

## Připojení ke kampani

Komponent není sám o sobě spouštěčem. Založit jen pro skutečný opt-in campaign mode. Handler autoritativního `CampaignCoreHit` odloží event na konec téhož `Step`: dokončit stávající odměny a záznamy, `Scene.Draw`, výsledek a až potom `Kick(in hit, Scene.WasherWorkshopFocus)`. Event nesmí vzniknout z výhledu na jádro nebo ze snímku. Volání `Kick` nelze opakovat před opravdovým resetem běhu. `Begin` state není persistentní achievement. Fyzika a její čas, hloubka, RNG, Cr ani uložený účet zde nejsou referencované.

- `internal CampaignEnding(Camera camera, bool reducedMotion)` · `Kick(in CampaignCoreHit hit, Vector3 washerFocus)`.
- `Pump(Time.unscaledDeltaTime, Application.isFocused)` je první aktivní větev `Update`; **každý** `true` blokuje normální vstup včetně posledního neutral keyup. Při `!Blocking` po tomto `Pump` obnovit přesný existující HUD a účet/výsledek. `Place`, `Launch`, `NewLayout`, `InputStep` a `Step` guardují `Blocking`; volání `Step` s hotovým výsledkem není nutné k běhu animace.
- `LoseFocus()` a `Reset()` jen v odpovídajících legitimních místech; `Dispose()` uvolní Canvas a případně vrátí kameru. Nemíchat s účtenkou, posunem kamery u běžné desky, pozastavením či etapou `Core` bez reálného zásahu.
- `Drive(...)`, `Frame`, `ButtonCentre`, `SkipCentre`, `Visible`, `Phase` a `ButtonInteractive` slouží jako read-only/deterministický witness pro oddělený nativní proof. Nativní proof používá **skutečný** terminální sweep, nikdy náhradní callback; vizuál kliknutí testuje na skutečném souřadnicovém cíli, ne deklarací. Doporučené nativní snímky (součet `Drive` `<.14`s kroků): **0,30 s** kontakt, **0,86 s** výstřel po šachtě, **1,76 s** celá planeta a pračka mimo, **2,35 s** rozpad, **3,15 s** vítězný list. Stejné proof pro tři klidové stavy 0,3 / 0,86 / 1,65 s. Na konci prokazatelně stejná kamera a stav, jako kdyby uživatel finále přeskočil.

## Kontroly

`dotnet run --project Tests/CampaignEndingAudit.csproj -c Release`: **1 322 528** čistých testů (24–240 Hz, 13 poměrů stran včetně 640×480, skutečná mezera mezi celou planetou a konzervativní hranicí otočené pračky, neutral, refocus, motion/skip, přesná závěrečná fáze a kadence). Ve 640×480 je průměr planety přibližně 282 px a kotva obrázku pračky má 88 px; netvrdí to řez skutečné fotometrie. Statická kompilace proti DLL ze stávající Unity aplikace má 0 warningů / 0 chyb se samostatnou třídou tvaru kontraktu mimo repo. Neměří lidské ovládání ani kameru po skutečném `CoreHit`, to vyžaduje složení s ověřeným průchodem.

## Samostatný orbital art pass (opt-in kampaň, stejný zásah a čas)

Náhrada vektorového globu používá původní [Blender geometrii a její FBX reimport](ArtSource/orbital-finale/README.md): 3 hladké vrstvy planety, 15 objemových kusů a 6 vývojových expozic reálného 3D rozpadu. V herní obrazovce je prakticky používá jeden 2.5D atlas, nikoli druhý fyzikální svět nebo dodatečná Unity kamera. Atlas se načte až po validním `CoreHit`, při jeho nepřítomnosti zůstane dřívější vektorová výtvarná cesta. Hladinu, čistou celoplanetovou pauzu a skip náhrada nemění.

Po čistém držení se krátce rozžehnou větvené trhliny **uvnitř** obrysu. Při rozpadu: soustředěný žhavý střed, hladké ohnivé vrstvy před i za pravými modelovými deskami, jeden tlumený rozpínající se tlakový prstenec a různě velké uhlíky. Statická výhra ukazuje velké sálající kusy a oddělenou pračku. Redukovaný pohyb pořád pouze přepíná pevné záběry; neobsahuje pohyblivou koronu, škubnutí, blesk ani tlakový prstenec.

Výtvarný budget: 1536×1024, 1,448,445 B PNG, max 6 MiB bez komprese, jeden atlas v již existující dávce Canvas, přibližně ≤1160 dodatečných transientních vertexů i při překryvu. Žádný nový fyzikální objekt, světlo ani VFX systém v živé věži. Audit skutečné alfové hranice atlasu je `node ArtSource/orbital-finale/viewport.mjs`; v 640×480 je celý obrys v záběru a viditelně oddělený od pračky, včetně konzervativní diagonály otočeného obrázku.
