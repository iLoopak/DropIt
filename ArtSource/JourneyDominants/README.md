# DropIt · Devět dominant pro dlouhou cestu

Samostatný zdrojový art pack pro budoucí variace dlouhé věže. **Nemění 381 pater, jejich fyziku, žádné z používaných světel, finále ani Core.** Nezavádí prefab do běžného startu. Vše jsou původní 3D modely pro klidnější část řezu za dráhou pračky, ne nové zásahové nebo sbíratelné předměty. V Blender scéně je při měřítkové kontrole původní pračka; v novém FBX se neexportuje.

## Tři rodiny, devět skutečně odlišných tvarů

| Téma | Mesh | Rozlišovací tvar |
| --- | --- | --- |
| Kancelář | `DV_OfficeIsland` | tvarovaná kantileverová deska, zkosené dva monitory, asymetrické zásuvky a samostatná pracovní lampa |
| Hotel | `DV_HotelNiche` | čalouněná hotelová nika, vysoké žebrované čelo a přehozená textilie |
| Byt | `DV_HomeChaise` | jinak zalomená nízká pohovka se samostatnou lenoškou, polštáři a stolkem |
| Kořeny | `DV_RootUndercut` | vrstvená, vyhloubená hlína a větvené kořeny s vlastním průřezem kůry |
| Archeologie | `DV_FossilSkull` | prostorová zkamenělá lebka s oddělenými kostmi, skutečně otevřenou čelistí a opřením v sedimentu |
| Jeskyně | `DV_GeodeFins` | odhalená geoda, nepravidelné minerální plochy vyrůstající z hlubší skály |
| Plášť | `DV_BasaltFan` | pomalu rozevřené bazaltové lamely v různých výškách |
| Plášť | `DV_PumiceCliff` | spečený porézní oblouk s opravdovým prázdným středem |
| Plášť | `DV_LavaSlot` | dvě oddělené strany rozštěpu s volným středovým pásem pro vizuál lávy |

Styl zůstává stejný: matný email, keramika a zrnitá hornina; u povrchu medové dřevo, petrolej, slonovina, tmavá břidlice; v hloubce zaoblené i lomené vrstvy mění **materiál a siluetu**, ne jen barvu. Případná láva stojí ve střízlivém tmavém kameni a nemá připomínat ukazatel spáry. Tyto modely nemají externí texturu, značky, světlo, animaci, collidery ani trigger.

## Integrace ve vlastní vlně

`Game/Assets/DropIt/Art/JourneyDominants/JourneyDominants.fbx` + `palette.json`. Běžný FBX remap z PlantRooms napojuje jednotlivé názvy a materiálové zvláštní sloty prefixu `DV`. Převzít model vázáním na jméno **jako dominantní náhradu již existujícího vizuálu ve volné zadní kapse**, ne jako další vrstvu nasypanou na stávající nábytek. `JourneyDominants-sockets.json` je data návrhu poloh; ověřené jsou jeho kladné scale/yaw a meze vůči dráze. Pro konkrétní existující room shell ověř obsazení ostatními fyzickými assety. Pokud jedna stará rekvizita stále zabírá totéž místo, odstraň ji nebo navrhni a znovu změř jinou kapsu. Není zaručeno, že kterýkoliv nezměněný pokoj přijme každý model nahodile.

Lokální `Y=0` je horní plocha skutečného slabu, `Z>0` pozadí od hráče, 6 m podlaží. Bezpečné místo vychází z přepočtu všech osmi rohů skutečného importovaného obalu i s otočením. Chceš-li zapojit nový doplněk pro lávu, vezmi samostatnou vizuální dráhu `DV_LavaSlot` mezi břehy; není to stávající herní svislá dráha pračky, přidávaná fyzika ani dopředný světelný marker. U skutečných desek rozhodují staré kolize a jejich spáry. Ušetři rozpočet: nanejvýš jedna dominanta na místo; zbytek má hlavní roli její rozdílná silueta.

## Reprodukce

```sh
BLENDER=${BLENDER:-blender}
"$BLENDER" -b --factory-startup --threads 2 --python-exit-code 1 \
   -P ArtSource/JourneyDominants/build.py -- preview
python3 ArtSource/JourneyDominants/placement.py
"$BLENDER" -b --factory-startup ArtSource/JourneyDominants/JourneyDominants.blend --threads 2 \
   --python-exit-code 1 -P ArtSource/JourneyDominants/reexport.py -- /tmp/dropit-dominants-reexport
"$BLENDER" -b --factory-startup --threads 2 --python-exit-code 1 \
   -P ArtSource/JourneyDominants/verify.py -- /tmp/dropit-dominants-reexport
```

Audit přebírá skutečný FBX dvakrát, porovnává pivots, objemové součásti a materiály, proměřuje otvor ve fosilní čelisti a oddělení obou lávových břehů. Kontrola odlišnosti rodin vrhá paprsky proti skutečným trojúhelníkům ze dvou stran, takže jiné barvy shodného modelu neprojdou. Blender snímky dokazují návrh modelu, ne nativní vzhled v konkrétní Unity scéně. Reálné zavedení modelu, chování v generátoru, hitboxy, přechody, nejnižší patro a vliv na 381 native běh zde ověřené nejsou.
