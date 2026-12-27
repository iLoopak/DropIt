# Pevný bod: vyjeď stranou, vrať se, nebo zůstaň

V běžné kampani vyber **K**. Po Průsvitu a Bočním impulsu (20 Cr) a po otevření 12 stropů můžeš v dílně zvolit **P → 4 → koupit za 24 Cr → nasadit**. Vybraný nástavec používá stejný držák jako původní impuls, skener a spojka. Volba ani nákup ho nenasadí samy. Obyčejný Boční impuls nadále nabízí 3 samostatné výjezdy; Pevný bod má 2 výjezdy a ke každému volitelný návrat.

## Jak ho používat

Po otevření dvou stropů stiskni šipku vlevo/vpravo (nebo barevné tlačítko). **Značka ve světě zůstane na původní svislici.** Vytipuj si vybavení či spáru po straně. Po dokončení pohybu lze stisknout opačnou šipku označenou **Zpět**. Cena za vyčkávání není v sekundách: po čtvrtém dalším otevřeném stropu původní stopa zmizí. Když návrat nechceš, nemusíš nic mačkat. I po posledním bočním výjezdu můžeš využít poslední platný návrat.

- Návrat míří přesně na místo výjezdu, i když původní pohyb zastavil kraj věže; není to druhý pevně dlouhý skok opačným směrem.
- Čas, energii, poražené překážky a odměny nepřetáčí zpět. Oba směry používají fyziku skutečného pádu a stejných 0,28 s jako původní impuls.
- Další výjezd získáš po 12 stropních průrazech od předchozího výjezdu, případně po 3 stropních průrazech a skutečně rozbitém vybavení. Návrat měřidlo nevyprázdní ani nenabije. Pokud už po třech stropech dobiješ přes vybavení, můžeš v posledním patře okna buď zpět, nebo druhou šipkou ještě dál. Nový výjezd připne kotvu k právě opuštěnému pruhu.
- Šipka současně ukazuje nejbližší fyzický kontakt v aktuálním patře. U čepů se může objevit „K čepu“ nebo „Západka: E“. Ani jedna nápověda ti neslibuje dost energie na průraz.
- Staré inventáře se pouze přečtou. Teprve koupě mění soubor součástek. Na variantu s novým nástavcem nestahuj starší sestavení. Kampaň nemění počítání Cr ani původní režimy.

## Stejná pračka, tři dráhy

Věž 41, střecha, X = +1,20 m. Všechny tři varianty mají stejnou výbavu a počáteční stav; liší se jen stisky šipek.

| Co uděláš | Konferenční stůl ve 4. patře | Kde se pračka zastaví |
| --- | --- | --- |
| Padáš rovně | Mineš ho | 172. patro |
| V 3,175 s vyjedeš vlevo a zůstaneš | Rozbiješ ho v 4,708 s | 78. patro |
| Stejný výjezd, v 4,858 s návrat vpravo | Rozbiješ tentýž stůl | 172. patro |

Vrať se ze špatného úhlu a můžeš si naopak zavřít hezčí dráhu: při startu na střed stejné věže zůstaneš po levém výjezdu ve hře do 183. patra, ale při návratu v 4,075 s jen do 78. Stůl je příklad skutečného kontaktu, ne záruka nových Cr.

## Ověření

```sh
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- anchor 128
# Navíc: ulož přesné vzorky poloh a seznamy kontaktů pro výše uvedené alternativy.
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- anchor 128 ./anchor-qa
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- rotor 128
```

- 128 generovaných věží. Audit začíná skutečnou volbou K a vybírá přes dílnu. Ani trasy ani první vklad se nenastavují v uloženém profilu; nákup je z příjmů za pády. Výpůjčky v samostatných režimech se nepřenášejí.
- **3 872 ručních návratů** v modelu proti shodné dráze bez návratu: 1 560 skončilo hlouběji, 1 632 dříve a 680 ve stejném patře. 234 odboček rozbilo kus vybavení, které přímá dráha ve stejném patře opravdu minula; u 72 z nich návrat zároveň dosáhl hlouběji než setrvání mimo původní stopu.
- 523 návratů z krajních, zkrácených výjezdů; 1 130 kontrol prošlého okna. Soubor obsloužil i 128 posledních návratů bez zbývajícího výjezdu. Po předchozím tahu se 10× dobilo čistě stropy a 118× zrychleně díky vybavení.
- **794 identických opakování +0 Cr**. Již proplacená hloubka ani vybavení nic znovu nevydělají. Změněný kontakt, výměnu nástavce během pádu, neoprávněný kus výbavy a poškozený nákupní soubor kontrola odmítá. Při shodných časech vstupu a vypnutém zastavení při dopadu se čas a poloha každého kontaktu shodovaly mezi 30/60/120 Hz na 8 dalších průletech; běžné scénáře se zastavením při dopadu používaly i 15 a 144 Hz.
- Všechny dvojice **128/128 kampaní přes 382 pozic** dojely k jádru s aktivním řízením i bez něj. Řidič podle herních nápověd využil návrat v 56 věžích; medián byl v obou případech **41,62 minuty**. Jde o simulovaný rozvrh pádů a rozhodnutí, ne čas lidského playtestu.
- Původní rotor: 128/128, 881 opakování +0, 10/10 ověřených příjezdů k západce a stejné časové mediány 39,85/41,33 min. Dále 32 nezávislých kampaní bez nové výbavy, 14 starších regresních sad a překlad celého runtime proti Unity **6000.3.29** / uGUI. Nativní Unity Player, fyzická klávesnice/myš, čitelnost 3D značky v pohybu a FPS na Macu nebyly ověřeny.
