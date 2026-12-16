# Servisačka: dílna a cvičení

Original approved Servisačka dialogue cutout. The exact transparent 512 × 416
RGBA PNG is in `Game/Assets/DropIt/Resources/DropIt/WorkshopGuide/Servisacka.png`.
It is a portrait, not a new game character, map node or shortcut. The full
character art isn't part of the player. SHA-256:
`e0ca29f703eac3009d3c418534667fddc03a243bcc8b62501aca12a7d6d4a36c`.

## Opt-in

`-campaignWorkshopGuide` enables the art/text in the normal campaign's
existing Dílna. No special save, entitlement, receipt or currency record is
added. Without that flag, or in DEV and Micro, the guide does not load or
draw. One skippable line on the first fully visible Dílna visit per game
process; arrows, selection or a first trial are never held up by it. Hover,
focus and click show one truthful note for the currently displayed Průsvit,
Boční impuls or Ráz card; the separate free klapka strip has a hover note
when present. None creates a live offer where the original map does not
have one. Unimplemented nodes, the #51 sheet and an armed Service purchase confirmation
keep their original UI.

In the existing three-floor free lessons, lines follow actual pickup and
impact state. The original interaction / key markers and clocks remain in
front. Bad input and exhausted windows do not show successful release.
The guide is an observer after the original controls and never consumes
mouse presses or keys. `Dál` dismisses the introduction within a description
area separate from the real action target. No service is contacted.

## Větší portrét ve spodním okraji

Když je vidět některá rada v mapě, schválený PNG dostane vlastní krémový
komiksový výřez vlevo. Nemá ořez ani změnu výrazu; hlava vystupuje nad
servisní pásek, ale nejnižší zásahový obdélník končí 12 jednotek nad ním.
Všechny aktivní popisky jdou hned vedle výřezu. Je to věrná kopie popisků
aktuálního uzlu, ne druhý výběr. Obnova zobrazení vrátí původní popisky beze
změny uzlu, ceny nebo tlačítka. Přivítání, detail i `Dál` jsou ve stejném
pravém popisovém pruhu; cvičení zůstává bez přesunu a zvětšení.

Aktuální schválený obrázek má viditelných 485 × 381 z 512 × 416 pixelů.
V diagnostice při šířce 497 px je viditelná plocha přibližně 68 × 54 px
místo 27 × 21 px. Když se delší název do vedlejšího sloupce nevejde, použije se užší
výřez a teprve při neřešitelném přetečení zůstane dřívější inline portrét.
Diagnostika používá skutečný C# layout, ale ne Unity textový/renderovací
backend.

Spusť `dotnet run --project Tests/WorkshopGuideInsetAudit.csproj`; ověřuje
všech 50 existujících polí, mezeru nad obrázkem, poměr stran, vnitřní okraje,
ochranu textu/tlačítek a malé formáty 497 × 350 a 497 × 365, 640 × 480 i
čtyři širší. Nativně navázat na stávající Guide audit níže: se stejnou
testovací účtenkou přeměřit 497 × 365 a 640 × 480, odklikat `Dál`, šipky a Tab,
otevřít Průsvit / obě skutečné zkoušky a po návratu zkontrolovat žádný druhý
portrét ani překrytí tlačítek ve velmi nízkém okně.

## Verification to run after native integration

- `dotnet run --project Tests/WorkshopGuideAudit.csproj`: offer gating,
  one intro per process, actual Ráz/Boční impuls/klapka session transitions,
  voice policy, no fee in novel copy, and layout action gap. A passing .NET
  audit verifies source decisions, not Unity import/canvas/audio.
- At 1280 × 720 and 1920 × 1080 start a clean player with both normal campaign
  and guide flags. Enter through the actual damage receipt. Check one
  nonblocking dialog, then `Dál`, mouse hover over a real skill,
  keyboard or pinned selection and click of an unchanged action. Close and
  reopen; there is no second intro. Open the #51 sheet under its legitimate
  conditions; no guide should overlay it.
- Try each already enabled free three-floor lesson, actually press
  directional input after the marker, E after Ráz pickup and E only
  once klapka's timed control is visible. Compare safe, missed and success
  outcomes, cancellation/focus loss and low volume. The original marker,
  timer and hidden balance should stay untouched.
- Repeat with no guide flag, guide-only, and guide plus optional Voice flag.
  Inspect import/render/crispness at both sizes, no hidden label crossing
  the action row, and compare unchanged original progression, ledger and
  physics with flags off. With audio off or unavailable, all lessons work.

## Possible later characters

Keep this lane limited to Dílna. A Revizor could observe only a real settled
receipt via `EconomyView.Show` / `DamageReceiptView` (not a pending quote or
practice). A Hell dispatcher belongs to the first actual arrival in the
Infernal-office phase, coordinated with `CampaignArt` and the real fall state,
not preview screens or just a loaded art pack. Use separate observers and
resources; avoid playing dialogue over the active tutorial.
