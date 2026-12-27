# DropIt · Zkušební úvod a jediná stopa

Tento čistě výtvarný doplněk se spustí jen na vyžádání v platné celé
kampani. Nezkracuje ani neprodlužuje stávající titulku. Na jejím volném
okraji se jednou změní výřez se dvěma ponožkami. Kdo čeká, uvidí změnu;
kdo chce rovnou hrát, spustí běžný předěl stejným jediným stiskem.
Ve sníženém pohybu je od začátku vidět pevný konečný obrázek.
Drobná visačka na střeše smí být vidět jen před prvním skutečným pádem.

```sh
open -n "/cesta/k/DropIt.app" --args -campaignSlice -campaignStoryPrelude
```

Stávající doplňky plné kampaně lze nechat beze změny. Bez ověřené
kampanové peněženky poběží pouze titulka a visačka, žádný fiktivní doklad.
S existujícím `-campaignWalletPilot` dostane první skutečná dokončená
dvoupatrová úvodní úloha krátký růžový průklep vlevo. Podmínkou je nová
proplacená úvodní prémie a viditelný pravý doklad aktuálního pokusu.
Na stejném Retry s +0 Cr se průklep nevrátí. Není součástí finančního
dokladu, nic nepřidává k Cr a není položkou se sběrem nebo počítadlem.
Při rychlém prvním pádu k přízemí, do techniky či k jádru se stará stopa
nevkládá do výsledku a později ji hra nedohání.

Plná hra bez přepínače, 24 pater, Micro, explicitní seed, editor, proof,
DEV, izolované zkoušky a profily se nemění. Žádné postupové záznamy,
změny cen, dabing ani nové ovládání. Při fokusu mimo hru se vrstva skryje.
Když se stopa nevejde, není nutné nic odkliknout. Malá okna nemají visačku
ani průklep; čitelné 4:3 může ukázat jen obrázek při čekání na titulce.

## Zdroj a kontrola

- `InkStartupSplash` má jen čtecí vlastnost stávající čekací fáze,
  `StartupSplashTiming` je netknutý.
- Obě projekce jsou na vlastním přepínatelném `DropGameStoryPrelude`,
  ne na nové větvi `DropGame.LateUpdate`. V době pádu je pryč. Nepřekrývá
  pravý okraj s Revizorem, stávající účtenkou nebo stavem dílny.
- Model a výstup jsou vlastní Blender geometrie, barvy a tuš. Oba snímky
  pro výřez mají stejnou pravou polovinu a nemění okolní papír. V řezu
  nevzniká celoplošný záblesk. Viz `ArtSource/StoryPrelude/README.md`.

```sh
dotnet run --project Tests/CampaignStoryPreludeAudit.csproj -c Release -p:NuGetAudit=false
dotnet run --project Tests/StartupSplashAudit.csproj -c Release -p:NuGetAudit=false
```

### Před přidáním do nativního playtestu

Použít čerstvý testovací účet/místní izolovaný profil. Nerepublikovat
uživatelský účet, nepřepisovat soubory ani nespouštět přes živou hru.

1. Default bez přepínače: titulka, střecha a skutečný krátký výsledek bez
   přidaného obrázku, visačky i průklepu. Stejné ovládání.
2. S přepínačem a normálním pohybem: ve 1440 × 900 po startu oba díly,
   za necelou sekundu obrys levé. Kamera i tlačítko z předchozí verze.
   Stisknout poprvé hned, podruhé až po obrysu, stejně jde i myš a
   tlačítko ovladače. Podržený první klíč nesmí shodit pračku. Po skutečném
   uvolnění se normálně míří a Start je stále další stisk.
3. Totéž v 640 × 480 a s `-reducedMotion`: žádné škubání, drobná visačka
   tam, kde nepřekáží. Při rychlém přepínání fokusu nekreslit nad cizí okno.
4. Normální seed **41**, na střeše mířit **X −2,4** a shodit (ne zadat
   `-layoutSeed`). Nastane skutečný stop na třetí desce, **18 m a +8 Cr**
   pouze při prvním studeném účtu. Průklep vlevo nejvýš 3,8 s, dílna
   a normální účtenka/čísla stále dostupné. Otevři a zavři Dílnu během
   výdrže, zkus tlačítka Servisačky, pak stejné Retry: +0 Cr a žádný
   průklep. Oproti verzi bez příběhu nesmějí být změněné kontakty ani Cr.

<details>
<summary>Vývojová kontrola hluboké cesty (spoiler)</summary>

5. Oddělený čerstvý účet, stejný aktuální plný manifest, X +2,4:
   opravdu hluboký první pokus. Neodhalovat propad starým průklepem.
   Platná větev #51 stále rozhoduje o svém výsledku sama. Zvlášť ověřit
   negativní přepínače a spuštění pouhé kampaně bez peněženky.

</details>

Cloudové ověření zde nezastupuje test Unity, skutečných vstupů a kompozice.
