# DropIt workshop / cobalt service print

The workshop is an original ripped, lightly misregistered two-ink poster built
around the actual drop load. It keeps one interactive diagram, one clean detail
strip and one optional real 8 Cr action. There are exactly five real hit targets
in the drawing (the washer is the root, followed by four inspectable nodes), not
a mock of a larger technology tree. Selection is a notched ring and amber dashed
route; a purchased branch retains its mint solid route; hover alone is a thin
outline. Edit the existing WorkshopModel only in a separate change to gameplay.

## Reproduce artwork

From root, using the existing Blender 4.5 source and the macOS Swift SDK:

```sh
Blender --background --factory-startup --python ArtSource/UI/render_workshop_hero.py -- \
  ArtSource/Wave0/DropIt.blend Game/Assets/DropIt/Resources/DropIt/Workshop-Washer.png
swift ArtSource/UI/paint_workshop_poster.swift "$PWD"
```

The photo contains the scene's existing Washer_Body, Washer_Door and Sock
models, with a different camera and lights, not a new game object. The Swift
script paints authored paths, four drawn mechanic pictograms, stippling, and
paper tears. Artwork is fixed and local. All readable state, focus and purchase
text is live C# (with the already-vendored [Space Mono](SpaceMono.md)); it is not
printed into the background. The overlay contains no audio, externally licensed
graphics, or extra gameplay. The optional WIP capture under Proof is an offline
concept (only when the directory exists).

Supplied game screenshots informed the placement of radial nodes, an
illustration behind the layout, and distinctions between a preview and an
earned route. No images, fonts, icons, geometry, or text were extracted from
those screenshots or are distributed with the project.
