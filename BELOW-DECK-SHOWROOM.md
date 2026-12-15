# DropIt · výtvarná vzorkovnice podzemí

Výtvarné studio má čtyři varianty garáže a čtyři archivu. Přepínej je šipkami, A/D, klávesami 1–8 nebo kliknutím; Tab mění zónu. **Není to hratelná kampaň**. Používá skutečný Unity prefab s originálními 19 FBX moduly a 33 remapovanými materiály. Závora, vozík, ukázka slabé spáry a vzácný spis nemají fyziku, sílu, cenu ani odměnu.

```sh
open -n Game/Build/DropIt.app --args -belowDeckShowroom
# Nepovinná inspekce jiné deterministické skladby:
open -n Game/Build/DropIt.app --args -belowDeckShowroom -belowDeckSeed 41
```

Bez přepínače běží stejných 24 pater. Vzorkovnice načítá vygenerovaný prefab **jen při svém startu**, nemá referenci v normální scéně a nespouští věž, nejlepší skóre, účet ani workshop. Nemění skutečné rozhraní půdy, záchyt, podzemní postup, herní generátor ani nárazy. Obrázky ze vzorkovnice je třeba odlišovat od dřívějších Blender renderů.

## Kontroly z kořene repozitáře

```sh
python3 ArtSource/BelowDeck/emit_gallery.py --check
dotnet run --project Tests/BelowDeckShowroomAudit.csproj -c Release -- "$(python3 ArtSource/BelowDeck/gallery_signature.py)"
./Game/build-mac.command
./Game/verify-mac.command -belowDeckProof
./Game/verify-mac.command -mixedProof
./Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode -fastStartProof -dropProofOut "$PWD/Proof/BelowDeck/G-regression"
```

C# audit porovnává všechna rozmístění s **nezávislým původním Python zdrojem**: 15 360 sestav, 121 432 lokálních pozic, 322 183 nepřekrývajících se dvojic, 52 vzácných spisů a 8 odlišných karet. Očekávaný podpis `70737d3b632fa071`. Nativní `-belowDeckProof` čte skutečně naimportované meze, trojúhelníky, barvy a názvy; projde všech osm karet a uloží rozměry 1440 × 900 i 640 × 480. Kontroluje návrat na první kartu, absenci fyziky/účtu a nepodstrčené vykreslení. Nezaměňovat tento kontrolní kód ani kompilaci proti Unity API za potvrzený běh nativního přehrávače, dokud skutečně neproběhne.
