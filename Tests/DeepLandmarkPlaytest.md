# Podzemní řezy v plné Kampani

Tři rozměrné 3D modely dostaly v dlouhé věži konkrétní místo a vlastní reakci na skutečný náraz. Nejde o nový druh odměny, klávesu ani další průchodovou podmínku. Staré savy bez vrstvené konstrukce a izolované režimy se nemění.

| Co vyhledat (příklad: výchozí seed 41) | Čeho si všimnout při dalších pokusech |
|---|---|
| Krasová katedrála, 269. patro | Přírodní oblouk má průhled a stékající vápencové sloupy. Po odlomení úchytu klesne jeho okolí; nespadne současně i nedotčená druhá strana. |
| Amonitovo lože, 304. patro | Uvnitř velké spirály rozeznáš žebra a komory schránky. Zkus nejprve jednu stranu a pak střed. Uvidíš, který kus se sesunul v tomhle pádu a který už zůstal dole z dřívějška. |
| Kruh Jádra, 382. patro | Proražení skutečného stropu odhalí kovovou indukční korunu a otevře její dvě části; střed koruny se uvolní až po opravdovém kontaktu pračky s původním elipsoidním cílem. |

## Zkouška v Playeru

V běžném desktopovém sestavení použij oddělený testovací profil, zvol **K** a hraj [vrstevnatou kampaň](CampaignStrataPlaytest.md). Fotky mají smysl po úvodním pádu, běžném nákupu dílu a zpřístupnění garáže; zkušební finálová scéna ani zapnutá vývojářská nekonečná hmotnost nejsou náhradou.

- Ve výchozí věži můžeš po postupu do 269. patra ověřit např. **X +2,375 m**: jeden kus změní polohu i při nulové účtence. Při dalším pádu má změna zůstat, ne se znovu rozehrát. U 304. patra v téže trase vedou běžné nájezdy **+1,220** a **+1,303 m** ke dvěma různým částem.
- U třetí místnosti se podívej nejdřív před otevřením stropu, pak po něm a při kontaktu. V nejmenším podporovaném okně ani při posunu kamery nesmí reliéf zakrýt pračku a samotné Jádro. Při sníženém pohybu je zachovaný tentýž výsledek bez animovaného přechodu.
- Po návratu do krátké věže / Štafety se nesmí přenést žádný model ani odměna. Při návratu ke kampani se nesmí připsat předchozí zásah podruhé.

## Co ověřuje automatická zkouška

```sh
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- landmarks 64
dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- 128
```

První příkaz vede 64 párů účtů přes produkční vstup výběru kampaně, nákupy, garáž, zásahy a konec. Na 1 114 spárovaných pádech se zapnutým a nepřipojeným pozorovatelem interpretovala stejná trasa **285 192 totožných kontaktů** i stejné výplaty. Replay finále dal vždy 0 Cr. Rozpad se spouští jen událostí opravdového zásahu a nevytváří druhý kolizní povrch. Je možné uvést ještě výstupní adresář za počtem seedů pro export totožných trojúhelníků před zásahem a po něm. Druhý příkaz ověřuje, že dřívější postup přes deset nosných vrstev, cenotvorba a dosažitelnost zůstávají stejné.

Tvary mají 1 536, 3 568 a 2 128 trojúhelníků; používají jeden současně viditelný renderer a čtyři materiály. Nezávislý technický náhled na originálních Blender/FBX podkladech ověřil čitelnost z běžného úhlu a střet hloubek kovové koruny navíc z obou stran. **Není to snímek z Unity Playeru**. Živé osvětlení, rychlost při streamování a dojem nárazu při běžné jízdě je třeba ověřit v nativním buildu.
