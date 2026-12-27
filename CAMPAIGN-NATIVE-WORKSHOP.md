# Dílna 14: z tréninku do skutečného pádu

**Po prvním dokladu:** `P → 7 → T → mezerník`. Na měkké desce v 75. patře stiskni F. O tři patra níž sleduj rysku a stiskni F znovu, nebo nech pračku proletět bez výboje. Na výsledku teď zůstane ryska přesně tam, kde jsi stiskl. Když není žádný druhý stisk, není ani ryska. `R` připraví nový pokus. `Esc` vrátí stejnou kartu; ze zkoušky nic neutratíš, nezískáš ani nenasadíš.

**Co říká výsledek:** bílá ryska je tvůj stisk, zelené pásmo plný účinek. Číslo pod nimi je čas před dopadem ve fyzice (180–420 ms). Rada „zkus F o 180 ms dřív“ je naopak skutečný čas při rychlosti, kterou jsi měl v okamžiku stisku. Pozdější přepnutí `V` zpětně radu nezmění. Dobré načasování není zárukou lepší hloubky na libovolné desce; na už průchozí nebo příliš tvrdé desce se rada týká volby cíle.

[Okamžik TEĎ](docs/wave14/DropIt-14-cue.png) · [Předčasný stisk](docs/wave14/DropIt-14-early.png) · [78 → 85](docs/wave14/DropIt-14-full.png) · [Odraz na podpěru](docs/wave14/DropIt-14-pad.png). Obrázky 1280 × 800 pořídila herní kamera a Unity Canvas v macOS Playeru na Metalu, ne externí kreslící nástroj.

## Dvě závady, které odkryl nativní průchod

1. Čistý import revize `df6676b` v Unity **6000.3.29f1** ignoroval `ExcursionView.cs`. Jeho `.meta` mělo GUID se 33 číslicemi místo 32; následovaly chyby překladu `Batch` a `Ink`. Identifikátor nebyl odnikud odkazovaný. Po opravě je všech 594 verzovaných identifikátorů platných a různých.
2. Po opravě importu šel trénink projít, ale stejný postup v ostré kampani po utracení všech 42 Cr nefungoval: `R` nejdřív resetovalo míření (a tím právě nasazenou výbavu) a hned vypustilo pračku. `Na čas` se smí připojit jen během míření. Teď se skutečná výbava připojuje **po resetu, před vypuštěním**. Nezměnily se podmínky nákupu, fyzika, délka pásma ani odměny.

## Naměřeno v Playeru

Čistý účet, běžná Kampaň, věž 41, střed. Z krátké hry jsme vstoupili obsluhou volby **K**. Předčasně, včas i pozdě jsme zmáčkli F na kartě **Na čas**, zkusili návrat během pádu i odraz. Na stejném účtu jsme pak koupili Průsvit za 8, Rázovou spojku za 16 a Na čas za 18 Cr.

| Situace | Výsledek |
| --- | --- |
| Ostrý první pád bez výbavy | 78. patro, **42 Cr** |
| Zkouška: déle podržený tlak / F 1 019 ms před dopadem / F 419 ms před dopadem | bez výboje 78; předčasně 78; v pásmu 85 |
| Pozdní F, 119 ms před dopadem | 85, přesto kurzor **mimo** pásmo a rada stisknout přibližně o 180 ms dřív. Hloubka sama není měřítko přesnosti. |
| Cílený odraz vlevo, dvě startovní stopy | střed **78 → 172**; zleva **172 → 3** |
| Odchod i dokončení zkoušek | beze změny peněženky, účtenky, vybaveného dílu, času a kontaktů ostrého pádu |
| Nasazený díl, skutečný retry a dva vstupy F | 85. patro, **+3 Cr**; znovu 85., **+0 Cr** |

V dalších dvou pokusech jsme tlak uložili, ale **druhý stisk vynechali**. Běžel skutečný snímkový čas Playeru, nikoli pevné testovací `dt`; necapturovali jsme při tom obrázky. Pozorovaná plná výzva **TEĎ**: **250 ms / 15 snímků při 1×** a **483 ms / 29 snímků při ½×**. Nejdelší mezera mezi snímky během náběhu byla 17 / 18 ms. Nejde o nové hranice tolerance (ty stále odpovídají 240/480 ms) ani o záruku na jiném zařízení. [Přímý výpis Playeru](docs/wave14/player-smoke.txt).

**Rozsah:** bezokenní QA Player na macOS, nikoli Editor ani emulace UI. Zkoušely se skutečné handlery tlačítek a kláves ve hře, ne vstřikování událostí do macOS, fyzická klávesnice, RDP nebo subjektivní pocit člověka. V QA kopii dostane běžná volba K čisté desktopové argumenty a vlastní prázdné úložiště, protože veřejný build dávkovým diagnostickým spuštěním správně nepovolí otevřít normální účet. Žádné herní příznaky se v distribuovaném buildu nepovolují. Intro, hardwarové stisky, OS přepínání oken a běžné zvukové přehrávání záměrně nejsou součástí tohoto testu.

## Zopakování

```sh
python3 Tests/check_unity_asset_ids.py
bash Audit/native-workshop-proof.sh            # macOS + Unity 6000.3.29f1; bez okna; vlastní data a log
bash Tests/check-skill-tryout.sh /tmp/dropit-bench-check
bash Tests/check-timed-drive.sh /tmp/dropit-timed-check
```

Skript bere z **HEAD** jen Game, ArtSource a testovací driver. V dočasném projektu přejmenuje produkt a identifikátor, sestaví a ověří podpis. Použije Metal: s `-nographics` zařízení Null neumí ověřit materiál pro jednotlivé fáze a Kampaň se správně neotevře. Běžící editor / hru neukončuje. Běžný build neobsahuje driver, zkratku k výbavě ani cestu do QA účtu. Pro ruční vstup lze jako dřív připravit běžný oddělený Player přes [`Audit/native-skill-tryout.sh --build`](CAMPAIGN-SKILL-TRYOUT.md).

Vedle nativní zkoušky prošlo 88 kombinací cvičených průletů (20–120 Hz), 18 UI návratů, shoda původních fyzických stop, 11 520 párových voleb, 64 párů celých kampaní a všech 16 sousedních regresních sad. Výsledek bez zásahu, výbava a hospodaření nejsou odměňovány za trénink.
