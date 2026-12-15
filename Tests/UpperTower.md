# Nadzemní bloky: Wave 0.9

**Co je hratelné:** 12 podlaží poskládaných z hotových místností, pět výsledných hloubek v každém seedu, ruční ráz a posuvné okno pro sedm aktivních místností. **Co to není:** 108 různých interiérů, streaming dlouhé věže, nové modely ani ekonomika. Starší verzi nechává přepínač `-sixFloorTower`.

## Na čem záleží při hraní

`Trial12` obsahuje 11 rozbitných podlah a jednu pevnou záchytnou desku. Dvě první desky pustí jakékoli X. Pak se na čtyřech nosných stropech vždy ztratí jedna z dosud schůdných svislých tras. Slabé pásy zůstávají viditelné přes skutečnou `WeakMask`, ne přes dekoraci. Na 3.–4., 5.–6., 7.–8. a 10.–11. desce může pokus skončit. Pátá trasa vede bez upgradu až na 12. desku. Konkrétní pořadí vyřazení pruhů určí seed. Pět různých výsledků pro pět os **není** pět rozhodnutí během letu.

Příklad, seed **41**: hotelový salonek, pokoj, snídaně, ředitelna, zasedačka, kancelář, pracovní boxy, expedice, jednání, kopírka, bistro, záchyt. Při shozu na osách zleva doprava:

| X (m) | −2,4 | −1,2 | 0 | +1,2 | +2,4 |
|---|---:|---:|---:|---:|---:|
| Skutečný dopad od závěsu (m) | 30 | 48 | 18 | 72 | 66 |

Uprostřed tedy pračka skončí na třetí desce, o pruh vpravo až dole. Změnu cíle lze provést před vypuštěním. Test nespoléhá na řízení ve vzduchu. Případná pozdější boční korekce nesmí přepsat základní certifikát: její spotřebu a příčný průlet kolem nábytku je třeba ověřit zvlášť.

## Skládání a pravidla

- **Kanceláře, 5:** vedení, jednání na jedné ze tří pozic, dvojice různě vybavených pracovišť, provozní místnost. Jeden skutečný psací stůl v pracovní dvojici.
- **Hotel, 3:** salonek s druhým typem ředitelského modulu, opravdový hotelový pokoj, snídaně s vozíkem.
- **Akce a zázemí, 3:** jednání, bistro a provoz v různém pořadí. Provoz vždy používá jiný model než kancelářská skupina.
- **Záchyt, 1:** stávající konferenční prostor jako ve Wave 0.7, ne nový model lobby. Bez nábytku v dráze, spár a výztuh. Viditelný popisek testu má být „Záchyt“, nikoli příslib dosažení přízemí kampaně.
- Uvnitř skupiny se mění role, směny podpůrných prostor, typy stolů i osazení. Stavební plán, provoz a nábytek mají vlastní proudy náhody. Kosmetiku nadále určuje `TowerStack.Dressing(i)`, kde `i` je skutečné patro, nikoli pozice v poolu.
- Před sestavením se kontroluje deset konkrétních shellů a všechny čtyři nárazové prvky. `UpperTower.CanBuild(...)` při chybějící vazbě vrátí false. Výchozí šestipatrovou variantu pak ponechat, jen pokud prošla svými vlastními kontrolami. Nepoužívat `TowerStack.AllShells` jako důkaz dostupnosti. `HotelTwin` ani byty se nevydávají za dodaná patra.
- Bytová zóna později potřebuje vlastní `RoomShell`, vazby v editoru, chování při zásahu a kontrolu záběru i průjezdnosti tří sestav. Až poté ji lze zařadit jako samostatnou obytnou skupinu se stejnou roztečí. Změnu významu seedu promítnout do `UpperTower.Revision`.
- `Capacity108` skládá 10 kancelářských, 10 hotelových a 9 servisních bloků a jedinou koncovou desku. Prověřuje pohyb přes staré hranice 32/64/96, vazby po recyklaci a koncový záchyt v 648 m. Čtyři testovací bariéry nestačí na kampaň a **jedna svislice dosáhne dna i bez vylepšení**. Nepouštět do běžné hry, nebodovat ani na této variantě nezapínat ráz: mezi bariérami by přeskočil příliš velkou část. Neodvozuje čas do přízemí.

### Průchod a ráz

Při rozteči 6 m vznikne za jedno patro nejvýš 18 jednotek přírůstku energie, strop je 32. Z klidu před překážkou získá pračka nejméně 14,55 jednotky ještě před nábytkem. Nábytek stojí nejvýše 3,5; běžná deska nebo zvolená slabá spára nejvýše 14. Rezerva na nevyřazené trase je nejméně 0,5. Výztuha se nikdy neobjeví na přežívající trase ani pod žlutým pruhem. Není nutné přeskakovat ze sloupce do sloupce.

V prvním pracovním návrhu výztuha na první neúspěšné dráze zvedala odpor na nejméně 45: žádná poloha neumožňovala využít ráz. V této revizi stojí každé z prvních dvou pater nejvýše 12,5 včetně stolu. První bariéra má R=33 bez výztuhy. Normálně nepustí ani při rychlostním limitu. Po ručním rázu potřebuje 33/1,30 ≈ 25,38, méně než zaručených 25,5. Výztuhy přicházejí až s další bariérou. Poslední deska má R=48 > 32 × 1,30 i jako záložní pojistku. Toto není návrh pasivního násobiče: trvalých +20 % by mohlo první rozhodnutí samo vyřešit.

## Zapojení a hranice

`DropGame` vybere delší recept jen po ověření skutečných prefabů. Simulace
používá absolutní čísla pater. Při novém rozložení se vytvoří všech 12 skutečných
místností; za pádu je aktivních nejvýš sedm sousedních podlaží. Okno se posune při
každém kontaktu i před dalším vykreslením, takže prodleva nepřeskočí rekvizitu
ani otvor. Žádné nové patro nevzniká za letu. Retry očistí rekvizity, úlomky
a okno, ale nemění skladbu ani X.

`Capacity108` běží jen v testu: hranice 32/64/96 jsou ověřené v solveru a
posuvném indexu. Delší hra potřebuje skutečný pool s limitem načtené zásoby,
přehled strukturálních bloků a měření paměti, nikoli vytvořit 108 scén naráz.

`Fall.DepthAt` je jediný údaj o fyzické hloubce od závěsu. Přehled, dokončený
dopad i osobák používají tento údaj, ne posuv kamery a ne pozici v okně.
DEV, automatický test a explicitní seed nezapisují do normálního osobáku.

## Reprodukce

Z kořene repozitáře s přiloženými soubory:

```sh
dotnet run --project Tests/UpperTowerAudit.csproj -c Release -p:NuGetAudit=false
```

Audit kompiluje skutečný solver, osobák, modul rázu a generátor z hry. Inventura 16 binárních FBX + meta kontroluje přítomnost pojmenovaných částí; nenahrazuje import, geometrii ani render.

| Měření v .NET 8, nikoli v Unity | Výsledek |
|---|---|
| 12 pater, 256 seedů, bez upgradu | 44 178 skutečných pádů, 144 pořadí místností, 238 různých profilů hloubky |
| 108 pater, 32 seedů, bez upgradu | 2 894 skutečných pádů |
| Všechny testované věže | 5 různých výsledků, plná trasa na ose i ±0,429999 m, první dva průrazy bez výjimky |
| Volitelný ráz vůči rozpracované Wave 0.8, pouze 12 pater | 256 z 256 seedů nabídlo použitelnou pozici; 768 cílených pádů s aktivací ve správný čas, zisk 1–3 patra oproti stejnému X |
| Kontrolní běhy | 512 nových rozložení, 864 opakování, 288 DEV bez osobáku |
| Okno při průletech | 45 480 kontaktů, 32 640 logických navázání, nejvýše 7 pozic; po resetu žádná platná stará vazba |
| 1 000 sestavení po zahřátí v izolovaném testu | 1 968 B na trial; 12 656 B na kapacitní věž. 100 000 statických dotazů okna bez alokací. |

Náhodná sada zahrnuje i okrajové hodnoty seedů. Měření je bez zobrazování, bez ukládání na disk a bez měření výkonu hry. Průchod pomocí rázu je ověřený za přesně načasovaného vstupu, nikoli jako úspěšnost člověka.
