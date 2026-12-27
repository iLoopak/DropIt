# Zkušební stolice v Dílně (13)

Po prvním dohraném úvodním pádu v **Kampani (K)** otevři **P**. V horní části výkresu jsou dva malé lístky: **6 · Zkus odraz** a **7 · Zkus Na čas**. Lístek nebo číselná klávesa pouze připne kartu. Teprve **T · Vyzkoušet bez koupě** otevře stolici. Není nutné předem zaplatit za Průsvit ani kupovat či nasazovat zkoušený díl. Do běžného pádu se schopnost přenese jen tehdy, když ji později skutečně koupíš a nasadíš v původním obchodě. Před prvním dokladem, v krátké hře, Štafetě, proofu ani starém pilotu se lístky neukazují.

| Na stolici | Co udělá |
| --- | --- |
| Mezerník / Spustit | Pustí již připravenou pračku před cílem. Nic za tebe nestiskne. |
| F / tlačítko akce | Na čas: natáhne pružinu na průrazu nebo spojí pružinu s následující dostupnou výztuhou. |
| ← / → nebo stejné tlačítko | Cílený odraz: patka se opře při skutečném nárazu; další dopad má vlastní místo a rychlost. |
| V / Tempo | Přepne ½× a 1×. Jen na stolici; výchozí půlrychlost dává prostor přečíst si stupnici. |
| Tab / Stopa | Před pádem nebo po něm změní start odrazu mezi středem a −1,2 m. Během pádu stopu nepřepíše. |
| R / Od začátku | Připraví nový pokus bez čekání na průlet sedmdesáti patry. |
| Esc / P / Zpět | I uprostřed pádu vrátí na původní připnutou kartu se stejnou peněženkou i výbavou. |

**První minuta na stolici:** zvol **7 → T → mezerník**. Na 75. patře stiskni F; část energie se uloží až při proražení. Na 78. patře se ryska pohybuje zleva k dopadu. Čti i slova: **TLAK POMŮŽE** znamená, že je deska na hranici, a **TEĎ** vyznačuje plný účinek. Stiskni F v označeném pásmu. Dole uvidíš dvě skutečně vypočtené hloubky: bez stisku 78., s plným výbojem 85. patro. Příště nech tlak být a sleduj rozdíl.

Pak **Esc → 6 → T**. Ze středu stiskni po spuštění **←**: druhý dopad do spáry znamená na čisté věži 78. → 172. patro. Po výsledku stiskni **Tab**, spusť další pokus a znovu **←**: ze startu o pruh vlevo stejný vstup míří na podpěru a znamená **172. → 3. patro**. Z dat původního odrazu 11 vycházelo 183 místo 172: tato starší kontrola nejprve projela jinou stopu a odstranila skutečný díl geologie. Při shodné věži, výbavě i šipce jsme změnili pouze výchozí stav rozlámaného podloží (0 proti 4) a příčinu přímo ověřili.

Stolice používá oddělené instance stejného `Fall` a vlastní nedotčenou věž 41. Do cvičného výseku se dostane normálním gravitačním pádem bez vstupů; nepřesouvá živou herní pračku ani negeneruje fiktivní náraz. Po vybrané akci se zbytek cesty dopočítá bez dalších schopností. Návrat tedy nevydává cvičný odraz ani objevené patro za skutečnou výplatu. `SkillTryout` nemá odkaz na peněženku, nákup, uložení, herní kameru ani aktuální pokus hráče.

## Co se změnilo v normálním pádu

Po koupi a nasazení **Na čas** má stejnou čtenou rysku i karta při skutečném letu. Pásmo vidíš po dobu přiblížení k odkryté výztuze; barva sama nestačí, proto je na něm časová poloha a text. U výchozího příkladu přichází informace o hraniční desce přibližně 1,03 s před dopadem. Plná účinnost je nadále 0,18–0,42 s před nárazem, tedy **240 ms**, nikoli nová sekundová tolerance. Na ½× máš přibližně 480 ms skutečného času, ale **jen ve zkoušce**. Hra neukládá předčasný stisk na později a sama neopakuje výboj z držené klávesy. Dál můžeš zasáhnout brzy, zvolit chybnou stopu či nereagovat vůbec.

## Ověření a omezení

```sh
bash Tests/check-skill-tryout.sh /tmp/dropit-stolice
bash Tests/check-timed-drive.sh /tmp/dropit-13-regrese
# volitelné otevřené vizuální důkazy; Python/Pillow, pro MP4 také FFmpeg
python3 Tools/render-skill-tryout.py /tmp/dropit-stolice/view /tmp/dropit-stolice-media --film
```

- 88 cvičných průletů (20, 30, 60, 120 Hz, ½×/1×, obě stopy odrazu, předčasný/včasný/pozdní/žádný výboj). 24 průletů bez volby odpovídalo originálnímu pádu. Před/po každé zkoušce seděl zůstatek, číslo posledního dokladu, inventář, stav podloží, čas i počet nárazů skutečného pádu. Normální čistý K: první neutrální střed 42 Cr; Průsvit 8 + Rázová spojka 16 + Na čas 18 = 0 Cr zbývá; 78 → 85 dá +3 Cr a opakování +0.
- Skutečné metody sestavení, vykreslení a přijetí vstupu nového `WorkshopTryoutView` byly přeloženy s malým bezokenním adaptérem. 18 otevření a návratů, 9 plných jízd vstupem F/myš/šipka ve třech rozměrech (640×480, 1280×720, 1440×900). Ověřeno: lístek jen vybírá, pokus startuje až na pokyn, vynechaný stisk/fokus nic neprovede, návrat se nepropíše jako nákup. Adaptér nezahrnuje nativní OS události, rasterizaci Unity ani dostupnost skutečného ovladače.
- Předchozí fyzické a ekonomické kontroly: 16 sousedních sad, 11 520 dvojic Na čas, 64 dvojic plných kampaní; 640 opakování +0. Porovnání základny 12 a této revize: totožný binární otisk **732 734** skutečných nárazů a dokladů při 3 746 pádech. Výbava, běžný čas, riziko a postup nejsou za odměnu ze stolice přeladěny.
- Vizuální důkaz bere popisky, rysku, polohy, barvy a skutečnou trojúhelníkovou grafiku pračky přímo z testovaného view. Písmo je rasterizované zvlášť. **Nejde o záznam nativního Unity Playeru.**

## Ruční check na Macu

Automatizovaný průchod scénou skutečného macOS Playeru, odznova po koupi a opakování, je od vlny 14 [ověřený včetně snímků, rozlišení a omezení](CAMPAIGN-NATIVE-WORKSHOP.md). Následující recept navíc ověří pocit při fyzickém ovládání.

Použij pouze mimo běžící Unity/DropIt. **Nespouštěj stávající produkční `.app` proti vlastnímu rozehranému save.** Z ověřeného checkoutu spusť:

```sh
# 1. Volitelné: zkontroluje přípravu bez startu editoru nebo Playeru.
bash Audit/native-skill-tryout.sh --prepare
# 2. Až je Mac skutečně k dispozici: nová dočasná kopie, Unity 6000.3.29f1.
bash Audit/native-skill-tryout.sh --build
# 3. Skript vypíše přesnou cestu k ověřenému, nově sestavenému Playeru a logu.
# Nebo výslovně --launch místo --build, pokud chceš po sestavení hned otevřít okno.
```

Skript bere z **HEAD** jen Game a ArtSource, pro tento build mění firmu, produkt a bundle identifier na jedinečná QA jména, kontroluje bundle identifier a podpis. Nemění rozpracovaný projekt a nepoužívá produkční namespace pro peněženku ani PlayerPrefs. Aplikaci otevírá teprve výslovný režim `--launch` nebo příkaz, který vypíše po `--build`.

1. Z krátké hry **K**, po intru nechat střed, mezerník. Na první opravdové účtence ověř **42 Cr**, 78. patro. **P → 7 → T**, nejdřív otestuj ½×, pak **V** a 1×. Zkus jednou příliš brzy a jednou na TEĎ. Poznamenej na jakém displeji/vzdáleném ovládání je ryska čitelná a zda se zelené pásmo dalo stihnout bez znalosti videa.
2. **Esc → 6 → T**. Zkus oba směry i dvě startovní stopy. Jednou odejdi uprostřed oblouku. Má zůstat stejná karta; účet **42 Cr**, žádný nasazený díl, žádný nový rekord nebo doklad. Zkus klávesnici i klik, 1280×800 a zmenšené okno. Pro zkoušku ztráty fokusu přepni okno a vrať se, nesmí se sám vybrat směr či utratit F.
3. Vrať se k opravdovému pádu: vyber a **kup** Průsvit, **2 → Koupit** Rázovou spojku, **7 → Koupit → Nasadit díl**, zavři Dílnu (**P**). **R** na stejné středové stopě. Ve skutečné věži F před 75. a při čitelné rysce před 78. patrem. Výsledek bez zásahu / s výbojem **78 / 85**, nová výplata **+3**, na shodném opakování **+0**. Půlrychlost ani cvičný stav nesmí proniknout do ostrého pádu.
