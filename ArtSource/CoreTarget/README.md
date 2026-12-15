# CoreTarget (source-only)

`CT_Core` is a new indivisible, three-dimensional magma target: matte tectonic plates, bright material in its cracks, and five low modelling-cut cooling ridges around its face. It is not a slab, projectile, trigger, reward, cinematic planet, or light effect. The preview places the stock washer above it only to show scale. The exported FBX has one mesh, named `CT_Core`, with no washer, code, camera, light, animation or Collider.

## Runtime contract

- Meters; authoring Blender uses X/horizontal, Y/depth, Z/height and the existing shared DropIt FBX Y-up exporter. `DropItBuild.Bind` applies its usual 180° Y correction. Unity local pivot `(0,0,0)`, camera side `-Z`.
- Analytic radii in Unity X/Y/Z: `(4.60, 1.65, 1.85) m`. Intended centre is at `(0, .38, 0)` in the **separate physical contact bay below the final breakable cap**, not pasted in front of the cap. `Y(. . .) = centreY + 1.65 sqrt(1-(X/4.60)^2)` on the `Z=0` solver line. Actual BVH-backed Blender vertical ray certificates are stored in `CoreTargetCheck.json`.
- The asset does not decide when to show, grant, or explode anything; the real cap must be opened first, then the separate genuine contact. It does not replace the game’s core finale. Palette names are project-original. Standard URP Lit paint works without an emission material; the brighter four named shades may optionally receive the documented restrained emission tints, not required for collision or silhouette. No included full-screen shader/glyphs or flashing effect.
- Preserves old FBX/source code. This pack alone does not change any approved build or launch.

```sh
blender -b --factory-startup --threads 2 --python-exit-code 1 --python ArtSource/CoreTarget/build.py -- preview
blender -b --factory-startup --threads 2 --python-exit-code 1 --python ArtSource/CoreTarget/reexport.py -- /tmp/dropit-core-cold
blender -b --factory-startup --threads 2 --python-exit-code 1 --python ArtSource/CoreTarget/verify.py -- /tmp/dropit-core-cold
```

The review images are Blender renders, not evidence of native Unity visibility or the physics handoff. No Unity/Player launched for this authoring step.
