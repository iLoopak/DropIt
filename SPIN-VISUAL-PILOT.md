# DropIt · Roztočený buben (jen vizuální pilot)

Bez argumentu je hra původní. V podepsané macOS aplikaci zapni **-spinVisualPilot**. Při míření stiskni **F**; buben se roztočí, dalším F ho vypneš. Po puštění pračky mezerníkem nebo myší se motor vypne, buben a krátké zhoupnutí ještě **0,92 s simulačního času** dobíhají. Ve vzduchu F motor znovu nezapne. Ráz na **E**, ovládání Dílny **P**, mezerník a opakování **R** tímto hookem nejde nahradit. Test žádnou schopnost nenabízí ke koupi.

```sh
open -n "/cesta/DropIt.app" --args -spinVisualPilot
open -n "/cesta/DropIt.app" --args -spinVisualPilot -reducedMotion
```

Omezený pohyb nechá viditelný stav napájení a statický buben, ale bez rolování, kývnutí a rotačního efektu. Nezvyšuj sílu základního camera shake. Po zapracování souběžného originálního kabelu spustit oba vizuální piloty společně: kabel je při míření v zásuvce, po puštění se vytáhne a vizuální motor pouze doběhne. Tento změnový balík neobsahuje kabel, ceník, katalog padesáti vylepšení ani zvuk.

## Čím se skutečně hýbe

Původní FBX má **Washer_Body, Washer_Door, Sock** a žádný samostatný buben. Původní neprůhledné sklo, guma, odlesky, klika a pant zůstávají. Pro pilot se přes tmavou středovou glazuru přidá velmi mělká točící se optická vložka, záměrně uvnitř obrysu skla. Používá původní **GlassEdge** a **Glint**, geometrický profil původního skla a jeho skutečný střed 0 / −0,127 / −0,762 m. Pant má původní změřené −0,676 / −0,127 / −0,844 m. Vložka se hýbe spolu s ním, neotáčí samotným sklem. Kontrola při vytvoření nejdřív ověří autorované názvy originálních dílů, čelo/pant, materiály a nepřítomnost Collider/Rigidbody v potomcích; při nesouladu se pilot vůbec nepřipojí.

Všechna viditelná tělesa jsou při zapnutí argumentu pod novým **render-only** mezikusem. Původní mount, skutečná poloha pračky, cíl kamery, lišta zavěšení, prostor pro kontakt a kola pádu se nepřepisují. Kamera ani čas pádu se houpáním nemění. Během napájení se naklonění pláště animací nepřidává, takže napojení kabelu nenatahuje. Klopení až po uvolnění: maxima kolem **+12°, −9°, 0°**, navíc mírné kývnutí ±2,2°. Víc efektu čteš ve skříni a bubnu, ne v X; změna kolizního obrysu je přesně nulová. Bez nové matematiky rozjezdu, zrychlení, aktivního zdroje, vibrací ovladače nebo zvuku.

## Co je ověřeno

- All-runtime C# compile se skutečnými referencemi Unity **6000.3.29f1** a UGUI, bez otevření Editoru, 0 chyb a varování.
- **dotnet run --project Tests/WasherSpinPilot.csproj -c Release**: 103 484 kontrol a **3 840 shodných skupin signatur** OFF / napájený a dobíhající / omezený pohyb (11 520 skutečných původních fall průchodů). Porovnání zahrnuje X, skutečný dopad, časy, odpor, speed, Ráz na reálných kontaktech, výplatu i milníky a střídání normálních/stall framů. Hash **6BF8EB4501C39198**.
- Sklo je ve zdrojovém auditu, použít archivovaný FBX; ověření opacity/renderingu ještě čeká na nativní snímek. Offline kompilace není nativní smoke. Aktuální Unity nebylo spuštěno.

## Kombinovaný nativní smoke, až je slot volný

**Jediná kompilace po sloučení s kabelem**, pak lze spustit více zkušebních běhů ze stejné appky. Neměnit uživatelův rozpracovaný projekt. Root rozhodne, jaký pilotní přepínač má finální kabel (připojit jej k příkazu níže). Top tower 24 pater; sonda dokáže běžet i s původním 12patrovým profilem.

```sh
cd "/cesta/ke/sloučenému stagingu/Game"
./build-mac.command
app="$PWD/Build/DropIt.app/Contents/MacOS/DropIt"
"$app" -batchmode -spinVisualProof -screen-width 1440 -screen-height 900 \
  -dropProofOut "$PWD/Logs/Spin1440" -logFile "$PWD/Logs/spin1440.log"
"$app" -batchmode -spinVisualProof -screen-width 640 -screen-height 480 -reducedMotion \
  -dropProofOut "$PWD/Logs/Spin640Reduced" -logFile "$PWD/Logs/spin640-reduced.log"
```

Pokud chceš účtenku i v nativním důkazu, přidej **-economy24Proof -economyBands24Pilot** pro oddělený výhradně paměťový účet. -spinVisualProof nijak neotevírá běžný účet; bez této explicitní kombinace je vypnutý. Běh musí skončit **DROPIT PROOF PASS mode=spin-visual** a vytvořit W01–W05. Volá stejnou akci, která obsluhuje obyčejné F. V témže binárním buildu přidej standardní **-mixedProof** kontrolu a samostatný již ověřený běh vodiče, pokud má jiný přepínač. Žádný druhý Unity build kvůli měření.

Při vizuální kontrole otevřít W01/W02 pro čitelnost skutečně roztočeného středu (čelo zůstává stejné), W03/W04 pro odpojení kabelu a opačné loby při stejné pozici kořene a kamery a W05 po odeznění. Zkontrolovat, jestli glint zůstává neotáčený, žádná retuš ve tvaru knoflíku nenapodobuje pohyb kliky, vizuální natočení není hluboko v desce a horní popisek nezasahuje do jiných nápověd ani u 640×480. U redukovaného pohybu je model statický, zůstává čitelný stav. Pokud původní sklo vložku kompletně zakryje nebo naopak vyplave před odlesk jako samolepka, nejprve doladit hloubku a barvu v této funkci, ne měnit prefaby, pád, ekonomiku nebo kameru.
