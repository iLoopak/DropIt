# Na čas – ruční pružina v běžné kampani K

**P → 7 → Koupit (18 Cr) → Nasadit díl.** Potřebuješ Průsvit, koupenou Rázovou spojku a dříve otevřených 12 stropů. Nic se nekupuje automaticky. Na výchozí věži 41 přinese první neutrální pád ze středu 42 Cr: stačí přesně na Průsvit (8), spojku (16) a tento díl (18). Obchod v jiné věži nenabídne základní spojku, pokud v ní není opravdu použitelný cíl; zaplacená výbava přetrvává do dalších věží. „Na čas“ nahradí předchozí nasazený díl. Nenaklání a nepřemisťuje pračku.

1. Na běžné desce stiskni **F** (nebo klikni na **Napnout**). Pružina se opře teprve při skutečném proražení. Odebere část zbytkové energie. Ze zlomeného stropu se odvine brzdicí pásek dlouhý nejvýše tři metry; pračka je pak skutečně pomalejší.
2. V nejvýše šesti následujících stropech vyber výztuhu. **PROJDE SAMA** a **TLAK NESTAČÍ** jsou důvody nestřílet naslepo. **TLAK POMŮŽE** znamená, že samotná pračka na právě viditelnou desku energeticky nestačí, ale správně sepnutá spojka ano. Stiskni znovu **F** nebo **Udeřit** na **TEĎ** (0,18–0,42 s před skutečným nárazem). Předčasné i opožděné sepnutí má menší účinek. Nápověda u desky nikdy neslibuje další patro ani výplatu; nic za hráče nespouští.
3. Pokud se vracíš po úplně stejné stopě, štítek připomene patro poslední fyzicky zasažené výztuhy bez použití aktivní schopnosti. Při změně stopy nebo věže zmizí. Bez vhodného stropu můžeš nechat celý průchod bez zásahu; výsledek je bitově stejný. Použitá pružina se na dalším pádu znovu připraví.

## Co se opravdu pohybuje

Při otevření vybrané desky se uloží až 78 % skutečné zbytkové kinetické energie, nejvýše 19 jednotek před ztrátami. Krátký odvíjecí pásek odvádí z pohybu práci síla × naměřená dráha (1,95 × maximálně 3,00 m); další skutečný dotek jej shodí. Uložení má účinnost 87 % a celkovou mechanickou kapacitu 19 jednotek; přebytek se disipuje. Výboj se přičte jen jednou, v rychlosti právě před vybraným skutečným nárazem. Celý průchod může mít nula, jeden nebo dva ruční úkony. Bez externího letu, změny X, změny pevnosti, falešné kolize či připsání peněz za stisk. Na těle pračky je vinutí s měnící se délkou a při odvíjení krátký pás vedoucí k právě prolomenému patru. Díl nevynucuje otřesy kamery ani nové zvuky.

## Jak ověřit

Z kořene repozitáře, .NET 8:
```sh
bash Tests/check-timed-drive.sh /tmp/dropit-timed
# nebo jen nová mechanika:
dotnet run -c Release --project Tests/CampaignStrataAudit.csproj -- timed 128 /tmp/dropit-timed
dotnet run -c Release --project Tests/CampaignStrataAudit.csproj -- timed-pace 64 /tmp/dropit-timed/pace.csv
```

- **128 věží; 640 neaktivních stop** mělo stejné kontakty, časy, konce i účtenky jako pád bez dílu. 11 520 párových voleb: 103 hlubších (max. +13), 117 kratších, 11 300 se stejnou hloubkou. Nejde o míru úspěšnosti při cíleném hraní: 3 840 pokusů výslovně nechtělo vybít vůbec a mnoho dalších schválně mířilo na snadný strop nebo mimo účinnou dobu.
- **5 654 uskutečněných výbojů:** na 4 966 už síla stačila bez výboje, na 522 by nestačila ani dokonale sepnutá pružina. 166 bylo skutečně hraničních: 103 z nich vedlo k hlubšímu celému pádu. Při plném načasování na takto označené desce prošlo hlouběji **65/65**. Všech 117 kratších pádů skončilo už po nenáležitě vybraném natažení, před výbojem. Nejvýraznější případ (-167 pater) je přímým důsledkem zastavení na dřívější desce; nejde o smazání uložené hloubky.
- **Věž 41, střed:** 75. patro odebere 14,04 jednotky při prvním dopadu; u 78. patra skutečný výboj vrátí 16,53. Bez dílu přišlo 32 na odpor 34, s včasným výbojem 43,6. Pračka skončí v 85. místo 78. patra. **Věž 796879213:** špatné natažení bez vypuštění zastaví v 69. místo 71. patra.
- **64 dvojic plných kampaní:** oba účty začaly prázdné na standardní věži, ručně si koupily tutéž výbavu a poté z opakování četly pouze předtím skutečně dosažené desky. Všechny došly k fyzickému Jádru. Z 64 natažení bylo 61 skutečných výbojů. Medián simulovaného času 37,54 / 37,54 min; 3 aktivní kampaně byly rychlejší, 61 mírně pomalejší. Nejde o opakovatelnou automatickou zkratku pro celou hru.
- 640 opakování původních pádů a 128 opětovných dohrání Jádra vrátilo **+0 Cr**. Když výsledek uzná účet, znovu sestaví celou dráhu z původní věže, uložených stisků a mechanických západek. Změněný skutečný kontakt platit nesmí.
- Testy sdílejí kód s runtime. Technické obrazy a klip používají původní herní FBX a naměřené dráhy, nikoli snímek nativního Unity Playeru. Klávesnice, dotyk, čitelnost na fyzickém displeji ani FPS tím ověřené nejsou.
