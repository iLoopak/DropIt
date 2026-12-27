# Hotelový servis: dvě skutečně zasažitelné rekvizity

**Volitelný zdrojový kandidát za trojicí** `-campaignSlice -campaignSmashPilot -campaignHotelRoster`.
Bez hotelové volby nebo v běžném/krátkém/DEV režimu nechává všechno původní.
`-campaignArtPilot` je nepovinný: zachová dříve schválenou zadní niku tam, kde ji
původní seed vybral. V ostatních pokojích zůstane postel na svém místě.
Bistro a snídaňový salonek mají už dříve zapojený bodovaný servírovací
stolek; zde se nemění jejich assety, trasa, kolize ani odměna.

Astra vytvořila přední župan na mosazném stojanu a smaltovaný košík s
hotelovými ručníky, obojí s původními materiály hotelu. Každý se opravdu
rozpadne až při průletu aktivní dráhou: stojan a župan, potom koš a prádlo.
Spolu s čtyřmi kusy v rozbitém stavu zabere dvojice nejvýš pět z dvanácti
existujících slotů, počítáno včetně nepovinné niky. Nic se neinstancuje v
pádu. Kusy dosednou mimo skutečnou díru a zmizí s recyklací místnosti.

Běžný pád pozorujeme v původním 120Hz kroku a v pevném X. Rozbití
rekvizit nevytváří žádné `Fall.Impact`, nepřidává Cr, nemění výztuhu,
body, Core ani profil; nové ceny a odměny nejsou součástí tohoto
pilotu. Pokud chybí obě validní sady nebo není volná kapacita, nepřidá se
ani jeden kus. Pilot je omezený na schválený typ pokoje, nikoli libovolné
skříňky na jiné úrovni. Není zatím kvalifikovaný pro budoucí pohyb v X.

## Co je ověřené mimo Unity

Z kořene repozitáře, Blender 4.3.2 a .NET 8:

```sh
blender -b --factory-startup --threads 2 --python-exit-code 1 \
  -P ArtSource/HotelServicePair/verify.py
python3 -B ArtSource/HotelServicePair/check_room.py
dotnet run --project Tests/CampaignHotelPairAudit.csproj -c Release
```

- Šest skutečně importovaných FBX meshů, oba kompletní páry střepů
  triangulací a materiály přesně skládají své původní rekvizity. Kontaktní
  hrany mají přes X ±0,50 m skutečné souvislé plochy na 2,56 a 0,86 m.
- Dvě skladby sériového hotelu a čtyři montáže optional niky: 118 816
  trojúhelníků mimo přední koridor. Konzervativní vizuální poloviční šířka
  pračky v tomto Z řezu při normálním houpání je 1,3186 m.
- 716 040 poloh dílů (aktuální C# výpočet, skutečné obálky FBX, obě zrcadla).
  Vlastní strana ≥0,300 m, za hranou otvoru ≥0,035 m a uvnitř okraje
  patra ≥0,021 m. 2 díly v klidu, nanejvýš 4 po nárazech a 1 zadní nika.
- 4 367 ověřitelných pokojů (A/B 2 144/2 223) v 1 014 ze 1 024 seedů.
  Každý má dosažitelný průlet bez zásahu, jedním i dvěma. Každá z těchto
  drah projde i po posunu o ±0,145 m. Poloha rekvizit nezná hráčův záměr.
- 15 368 párových pádů při různých FPS včetně výpadků, 3 582 831
  shodných původních kontaktů, 30 736 shodných účtenek a 3 074 nezměněných
  doletů k jádru. Pokojové průlety při tomto vzorkování: bez volby
  **74 360 / 0 / 0 / 0**, s volbou **42 335 / 18 914 / 13 111 / 0**
  pro 0/1/2/3 zásahy. 94 968 zásahů původního jídelního stolku zůstalo
  stejných. Jde o výsledky vzorkovaných cílů, ne odhad hráčského chování.

| Seed 0, patro 39 (styl B) | Zásahy | Otisk původního pádu |
|---|---|---|
| `hotel-both`, X +1,20 | stojan, potom koš | `1edf80f893aef217` |
| `hotel-rack`, X 0 | stojan | `12880614f2b87b67` |
| `hotel-caddy`, X +2,40 | koš | `fba7387d5ebd1eef` |
| `hotel-miss`, X −2,40 | žádný | `f600a127e36d20c6` |

Při dvojitém zásahu je stojan na X 0,40 m, koš na X 2,00 m. Skutečné časy
33,0052 / 33,2202 s, původní deska ve 33,3277 s. Rozdíl mezi zásahy je v
sadě minimálně 0,2125 s, nejsou to dva vizuály vyvolané jednou kolizí.

## Další brána: skutečný Player

Ještě **neproběhla Unity kompilace, import ani nativní zkouška**, pouze
Blender import, skutečný zdrojový test a kontrola syntaxe. Použij čistou
samostatnou kopii, Unity 6000.3.29f1 a `Game/build-mac.command BuildCampaignDecor`.
Před **každým** spuštěním získej úspěšný výpis procesů; pokud se výpis
nepodaří nebo běží Unity/DropIt, nic nestartuj ani neukončuj.
Log musí obsahovat `DROPIT HOTEL CONTACT IMPORT`. Používej ověřený
podepsaný build, ne stávající veřejné umístění ani testovací peněženku.

```sh
scene=hotel-both # Potom hotel-rack, hotel-caddy, hotel-miss.
out=$(mktemp -d)
Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode \
  -campaignProof -campaignArtPilot -campaignSmashPilot -campaignHotelRoster \
  -layoutSeed 0 -smashSample "$scene" -dropProofOut "$out" -logFile "$out/pilot.log"
```

Zopakuj všechny čtyři dráhy bez `-campaignHotelRoster` v jiném adresáři.
Srovnej přesné otisky i nulu bodovaných zásahů navíc; snímky v každém běhu
ukazují před, při a po kontaktu ve 1440 × 900 a 640 × 480. Jednou zopakuj
`hotel-both` bez ArtPilot (s postelí), jednou jen s HotelRoster bez
SmashPilot. Ověř poslední byt `residential-pair-both`, dvě strojní patra
`plant-both`, původní Archive, a běžný výchozí režim Mixed24.

## Zdroj modelů a náhled

```sh
blender -b --factory-startup --threads 2 --python-exit-code 1 \
  -P ArtSource/HotelServicePair/verify.py -- preview
# Regenerace (změny exportu znovu ověřit a vědomě připnout):
blender -b --factory-startup --threads 2 --python-exit-code 1 \
  -P ArtSource/HotelServicePair/build.py
```

Náhled je Blender se skutečnými FBX pokoje, desky a pračky z verze
`63d65cc`, ne screenshot z Unity. Žádné externí obrázky, písma, textury
ani palety. Zdroj i ověřený FBX jsou oddělené od zapojení ve hře.
