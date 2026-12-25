# DropIt · Podatelna věčnosti

Tři původní 3D díly pro jediný stávající výklenek pekelné kanceláře. Kovaný rám se žhavými spárami, pod ním skutečně otevřený rošt a nakloněný struskový žlab; ožehlé zásuvky se spisy vlevo; vpravo železná přepážka a vyvolávací číslo **666**. Tlumená máta na sluchátku navazuje na dispečera. Číslo i láva jsou geometrie, ne textura z obrázku. Původní úředník ve výklenku zůstává; do balíku se nepřidává nový portrét ani model postavy.

## Zdroj a kontrola

- `InfernalDocket.blend`: jeden editovatelný soubor. Kolekce `InfernalDocket` obsahuje jen tři exportní meshe na jednotkovém měřítku a pivotu v nule; v náhledu jsou skryté, aktivuj je v Outlineru pro editaci zdroje. Kolekce `Proof A/B` drží stávající a novou sestavu, `Proof Context` stock geometrii měřítka. `InfernalDocket.fbx` obsahuje výhradně tři neutrální díly, žádné světlo, kameru, animaci ani kolizi.
- `InfernalDocket-sockets.json`: absolutní lokální souřadnice ve výklenku Y-up, X doprava, Z směrem od kamery; více podrobností v `stage.py`. `palette.json`: původní sRGB, drsné matné plochy, maximálně čtyři malé samosvítivé materiály. V Unity se případné násobky emise aplikují na tyto čtyři nátěry, nikoli do kamery, sklepa nebo slabé spáry. Bez post-processingu zůstávají čitelné i jejich základní barvy.
- Opakovaný FBX export se shoduje v orientované geometrii jednotlivých trojúhelníků a přiřazení materiálů, nezáleží na verzi Blenderu, která sloty přeuspořádá. Tři meshe, **12 350 trojúhelníků**; všech 5 004 trojúhelníků skutečného fosilního shellu/levého žebra mimo obálky nové sestavy a žádný překryv s původním úředníkem. Doručený asset uvnitř X 2,367–5,200, Y 0,5945–2,307, Z 1,2585–1,882 m.
- `InfernalDocketProjection.json`: ve stejném 4°/−9° řezu a ortho 7,44 m jako pád hluboko ve hře, potvrzené viditelnosti velkého čísla a žlabu přes trianglové paprsky proti původnímu ostění ve 640×480, 1280×720 a 1600×900. Blender A/B používá původní model zkameněliny, desek a pračky. Světla jsou rekonstrukce pro srovnání, ne nová světla ve hře; detail i galerijní teplý odraz jsou samostatné ukázky, ne záběr z Unity Playeru.

Sestavení / kontrola z kořene repozitáře, Blender 4.3.2:

```sh
ART="$PWD/ArtSource/InfernalDocket"
OUT="$PWD/Proof/InfernalDocket"
blender -b --factory-startup --threads 6 --python-exit-code 1 -P "$ART/build.py"
blender -b --factory-startup --threads 3 --python-exit-code 1 -P "$ART/verify.py" -- "$OUT/Validation"
blender -b --factory-startup "$ART/InfernalDocket.blend" --threads 3 --python-exit-code 1 \
  -P "$ART/projection.py" -- "$ART/InfernalDocketProjection.json"
blender -b --factory-startup "$ART/InfernalDocket.blend" --threads 6 --python-exit-code 1 \
  -P "$ART/render.py" -- Compact Context Detail Stock Stock-Detail Gallery
```

`build.py` znovu vytváří asset z autorského `kit.py`; při ruční editaci .blend použij selektivní postup exportu z `verify.py`, namísto přepsání úprav. Statistika a skutečné ověření nátěrů jsou uloženy v `InfernalDocketCheck.json`; hash FBX souboru nese i nepodstatná metadata exportu, pro opakování geometrie slouží kanonický hash trianglů.

## Případná integrace (zatím výtvarný kandidát)

Nahraď až volitelně a atomicky **pouze jeden** stávající výklenek na `layout.At(CampaignPhase.Deep).Last`. Sestava má šest umístění: původní `DY_Fossil`, nezměněné levé `DY_FossilRib`, `IF_Clerk` na původním soketu, tři nové díly. Ostatních šest starých dekoračních mountů v okénku se v této variantě současně nesmí stát viditelnými. Všechny sokety jsou uložené v metrech a nové díly mají **kladnou jednotkovou škálu**; neměnit jejich šířku, zrcadlení by obrátilo nápisy.

Při pozdějším napojení ověřit, že jsou přítomny všechny tři díly, palette pasuje na aktuální materiály a svět, a měřítko/kamera nejen v Blenderu, také v nativním Playeru. Chybí-li byť jeden z nich, vrátit celý původní výklenek včetně jeho stávajícího dispečerského načasování. Nezavádět změnu fyziky, částic dráhy, hratelného povrchu, poškození, počítání Cr, seedu, ukládání ani počtu pater. Tohle **není nová herní zóna ani kulisa za budovou**, jen původní náhrada pro jedno inertní pekelné okénko. Později lze kované přepážky a kartotéky zužitkovat v různých nových recepturách, ale nejdřív po nativní kontrole tohoto výklenku.
