# DropIt · Komiksové rekvizity úvodu, originál

Model `DruhaDoParu.blend` obsahuje dva původní loftované 3D svršky,
samostatné švy a levý ruční křížek, materiály pleteniny, papírové
rámečky, obrys a růžový průklep. Levá a pravá mají vlastní kolekci.
Pro chybějící část skrýt `02 • Levá / křížek na patě` a povolit
`04 • Chybějící obrys`; poslední kolekce je samostatný otisk na papíru.
Pracovní Blender soubor se bez vnějších obrázků otevře na párovém záběru.

```sh
blender -b --python ArtSource/StoryPrelude/rebuild.py -- /výstupní/složka
```

Vzniknou PNG s průhledností 768 × 232 (bez písma a externích textur)
a editovatelný source. Zkontrolovat proti aktuálnímu resource v
`Game/Assets/DropIt/Resources/DropIt/StoryPrelude/`. Pravé okno ve
`Par.png` a `Chybi.png` je pixelově stejné, promění se jen levá ponožka.
Písma a ovládání zůstávají v existujícím runtime.

| Render | SHA-256 |
| --- | --- |
| Par.png | 96fb059743770f9a42d57308b80d284863c93361184284e37f6e3aa24abc1e5d |
| Chybi.png | 11e1b0f85aaf3f3c3e3f4f0515aae3b60c1c110c022c5a74c4e3867ae3105db7 |
| Pruklep.png | ff83a633107333c6989b0849162e975b7f46c6b95bafb102b752dda4cb871d1d |

Vytvořeno a zkontrolováno v Blenderu 4.3.2. Nejde o modifikaci cizí kresby,
modelu, fontu nebo imagegen textury.
