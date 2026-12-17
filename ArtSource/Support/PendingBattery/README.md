# Baterie pro zásobu aktivní schopnosti · výtvarný návrh

**Není v dnešní hře.** Bez implementované omezené schopnosti se šestihranné mosazné
závaží nemění na baterii a baterie se v řezu ani v přehledu neobjevuje.
Modrozelená skříňka s kontakty a jediným svítícím dílem představuje doplnění
jedné jednotky samostatného náboje, ne +30 % hmotnosti.

`PendingBattery.blend` je původní 3D studie: smaltovaný obal, tmavá pryž,
keramické lůžko a kovové kontakty. Model a světla jsou oddělené v kolekcích.
Zdroj nemá externí textury, písma ani značky. `PendingBattery.png` je studiový
render z Blenderu, ne snímek hratelného buildu. Žádný FBX ani definice Unity
prefabu nejsou z této studie publikované.

Až bude bezpečně omezená aktivní schopnost, umí její vlastní zásobník nahlásit
`RefillActiveStock`. Slot se zobrazí jen pro schopnost, která tu jednotku
skutečně spotřebuje. Baterie nemá sama odemykat schopnost, přidávat Cr, zvyšovat
rychlost nebo měnit energii dopadu. Přesná pravidla a počet osazení závisí na
následujícím samostatném průletu s reálnou schopností.

Z kořene repozitáře, s Blenderem 4.5:

```sh
blender -b --factory-startup --threads 2 --python-exit-code 1 \
  -P ArtSource/Support/PendingBattery/build.py -- /tmp/dropit-battery-proof
```
