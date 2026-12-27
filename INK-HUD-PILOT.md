# Ink HUD · volitelný výtvarný pilot

Přidej `-inkHudPilot` k normálnímu spuštění ověřeného macOS buildu. Bez něj se použije stávající vzhled. Je možné ho zkombinovat s `-economyFlat24Pilot` **nebo** `-economyBands24Pilot`; typ účtu a jeho pravidla se nemění. Volba `-cobaltBackdrop` stále předchází obloze a `-reducedMotion` vynechá švihové čáry úplně. U lokálních 6podlažních/dev režimů zůstává standardní HUD.

Pilot pracuje s typografií, kresbou a rozestavením současného HUDu. Váže se na skutečnou hloubku, řez, průhyb/slabiny, vyztužení, závaží a výsledek; nepočítá alternativní trasu a nemění kameru ani model pračky. V režimu `-fastStartPilot` zůstává G klikatelný až po skutečné kvalifikaci, jinak se ve výtvarné variantě nezobrazuje. Ovládání pulzu, resetu, účtenky a Dílna jsou stejné. F1/F2 jsou pořád skutečná tlačítka. Žádné falešné menu a žádný automatický QTE.

Kresba stínu, šrafy a závěrečný otisk jsou původní procedurální tvary. Teplá obloha je pouze barevná volba existujících skyline vrstev, ne postproces nad světem nebo světlo. Závěrečné čáry se ohraničují na vnější 16 % obrazovky (vpravo 14 %), po 380 ms zmizí a neblokují vstup. Základní kontrast popisků je inkoust na papíru nebo papír na inkoustu, výztuha je od spáry rozeznatelná i tvarem.

## Písmo

[Bangers](https://github.com/google/fonts/blob/main/ofl/bangers/METADATA.pb), Vernon Adams, SIL OFL 1.1. Statický font přímo z [připnutého oficiálního zdroje](https://github.com/googlefonts/bangers/tree/ca6d2f15db343ee373e9c62a127f3a48cd251228), SHA-256 `4160a7311de9342674cce9160cde9fcbb30f48190397d86ff1b70b455af65824`, licence v témže Resources balíčku. Všechny české znaky ověřeny v cmap; drobné texty si ponechávají LegacyRuntime a existující Space Mono. Jedna kopie pouze v projektu, žádný runtime download.

## Ověření

Nativní zdokumentovaný vstup: `-economy24Proof -economyBands24Pilot -inkHudPilot`. Stejný proof ve 640×480 s `-reducedMotion`, bez `-inkHudPilot` pro kontrolu defaultu a s `-economyFlat24Pilot` pro druhou sazbu. Aktivní pilot kontroluje české glyfy i hranice UI, funkční F1/F2, Retry, Aim, layout a nepřekrytou účtenku. Výstupy `Ink01-actual-aim`, `Ink02-actual-receipt`, `Ink03-settled-receipt` jsou z Unity a použitá částka pochází z běžného účtu v TestMemory.
