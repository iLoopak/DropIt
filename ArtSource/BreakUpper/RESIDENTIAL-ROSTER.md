# Obytná patra: dvě skutečné rekvizity na jedné dráze

Nad přesným c886627 navazuje přenos 33467ee. Zkouška potřebuje oba
přepínače -campaignSmashPilot a -campaignResidentialRoster, úplnou kampaň
a hotové zdrojové modely. Bez druhého přepínače zůstává dříve vydaný
úvodní byt; strojovna, Archiv a hlubiny mají původní pravidla.
Při neplatném importu nebo nedostatku pozic se na patře ponechá původní
vybavení. Žádné kolidery, změna výztuh ani odměn, uložených dat nebo seedu.

Původní přenos nabízí koš na prádlo a odkapávač ve dvou vzájemně
oddělených drahách. Každý skutečný pád proto zasáhne nanejvýš jeden.
Jen v prověřeném klidném bytu jsou dvě dráhy složené vedle sebe jako
jedna dosažitelná ulička: nižší proutěný koš u dveří, vysoký odkapávač
vedle něho. Koš je nižší i ve skutečném modelu a profil kontaktu
používá stejné měřítko. Obě věci dostanou vlastní kontakt ve skutečném
sweepu 120 Hz a vlastní původní čtyři kusy. Obě na jedné dráze lze
urazit jen tam, kde existuje také skutečný průlet mimo. Je-li dostupná
další dráha, hráč může zasáhnout pouze jednu. Staré výstražné bytové
výztuhy, nábytek na pozadí a začátek hry se nemění.

## Ověřeno bez Unity

- Ve 1 024 ověřených seedech je 2 661 takových klidných bytů v 917
  věžích, z toho 424 nově způsobilých. Katalog má 11 203 dalších bytů
  a 674 úvodních svědků; to není počet unikátních modelů ani počet
  nových pater jediné věže.
- 9 401 A/B pádů (15/20/60/144 Hz, prodlevy, opakování, ±0,145 m):
  2 769 924 shodných původních kontaktů, 18 802 dokladů, 2 390
  nezměněných doletů k jádru. Nejmenší prodleva mezi dvěma skutečnými
  zásahy byla 39,3 ms. Max. 9 z 12 slotů včetně původního zadního lehátka.
- Ve stejných dosažených bytových průletech byly **0 / 1 / 2 / 3**
  zásahy před úpravou **45 979 / 67 895 / 0 / 0**, po ní
  **44 878 / 61 003 / 7 993 / 0**. Jen upravené byty:
  **8 337 / 8 696 / 7 993 / 0**. Jde o výběr testovaných svědeckých
  drah, ne odhad hráčského chování. Tři zásahy zatím nepřidáváme.
- Zdrojové FBX mají obě místa pokrytá v 291 vzorcích na každém
  zrcadlení. 11 388 pozic otvoru dalo bezpečné dosednutí; jednotlivá
  skupina úlomků se při rotaci drží ve své půli s rezervou ≥0,055 m.

```sh
python3 -B ArtSource/BreakUpper/check_residential.py
dotnet run --project Tests/CampaignResidentialRosterAudit.csproj -c Release
dotnet run --project Tests/CampaignApartmentPairAudit.csproj -c Release
```

## Nativní zkouška dosud neprovedena

Nejdřív v čisté kopii BuildCampaignDecor; potom testovací Player
s -campaignProof -campaignArtPilot -campaignSmashPilot -layoutSeed 0.
Pro každý vzorek zopakovat bez a s -campaignResidentialRoster.
Vyžadovat shodný otisk fyziky, kontrolu nových i recyklovaných pozic,
stejné zadní lehátko, skutečnou stopu úlomků a čitelnost na 640×480.
Spustit jen po čerstvém ověření, že neběží Editor ani jiný Player,
bez vývojářské váhy a bez osobní peněženky.

| -smashSample, seed 0, patro 40 | X | Výsledné zásahy | Otisk pádu |
|---|---:|---|---|
| residential-pair-both | +1,20 | odkapávač, potom koš | 1edf80f893aef217 |
| residential-pair-hamper | 0 | koš | 12880614f2b87b67 |
| residential-pair-dishes | +2,40 | odkapávač | fba7387d5ebd1eef |
| residential-pair-miss | −2,40 | žádný | f600a127e36d20c6 |

Kontrola původního katalogu: seed 41, patro 14, residential-hamper /
residential-dishes / residential-miss. Repríza seed 9 home-left,
plant-both, archive-case, fosilie i běžná Mixed24 je nezávislá na novém
přepínači; očekává stejnou původní stopu. Žádná nová binárka ani push.
