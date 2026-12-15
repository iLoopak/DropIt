# Suť v DropIt

Některé z původních Blender úlomků po průrazu zůstanou v záběru. Menší úlomek
může proletět dalším otvorem, pokud ho pračka včas skutečně otevřela a kus
se vejde dovnitř. Na nejvýš o dvě patra nižší desce se usadí vedle díry.
Starší úlomky se schovají spolu s odrolovanou místností. Retry a nové
rozložení suť zruší. Nejsou z ní body ani nové srážky.

Implementace používá existující fragmenty bez dalších instancí a kolizních
objektů. Výpočet pózy je deterministický při daném průrazu a pokusu; jiný pokus
může rozházet stejné kusy jinak bez změny fyziky pračky.

```sh
dotnet run --project Tests/RubbleProof.csproj -c Release -- "$PWD"
./Game/verify-mac.command
```

První test používá hranice skutečných Blender meshů a kontroluje 2 304
párových pádů (6 a 12 pater). V 5 127 030 pozicích ověřil stěny, průchody
a usazení: 992 průletů druhým otvorem a 16 755 usazení. Druhý spustí skutečnou
hru a kontroluje usazené viditelné úlomky, druhý skutečný otvor a čistý další
pokus. Dávkový test není měření FPS ani zkouška s hráči.
