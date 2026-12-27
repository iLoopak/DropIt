# Rychlý rozjezd · volitelný Mixed24 pilot

    open -n Game/Build/DropIt.app --args -fastStartPilot

Dvakrát normálně dokonči **stejný** pád ze stejného místa (R zachová osu),
potom stiskni **G** nebo vpravo vyber **Rychlý rozjezd**. Vždy začneš
z původní střechy. Nejvýš první čtyři fyzicky ověřené desky uvidíš při
dvojnásobném prezentačním čase. Zbytek je původní pád; rychlost solveru
zůstává nejvýš 8 m/s a všechny autentické kontakty mají stejné pořadí,
čas simulace, energii i skutečný výsledek. **R zůstává normální.**

Paměť platí jen v aktuálním běhu a rozložení se stejnou přesnou osou
a nastavením pauzy při nárazu. Jakýkoli dosáhnutelný Ráz nechá trasu
normální. Jiný přesný vstup, nejasný kontakt, výpadek snímku nebo ztráta
focusu při pádu vrátí původní tempo, nevytvářejí nový důkaz. Pilot
nevytváří peněženku, Cr ani osobák; nelze kombinovat s ekonomikou,
půjčeným impulsem, historickou deskou, DEV, ručně určeným seedem nebo
omezeným pohybem. V běžném startu nic nového nepřibývá.

## Ověření

    dotnet run --project Tests/FastStartAudit.csproj -c Release -p:NuGetAudit=false
    out=$(mktemp -d)
    Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode \
      -screen-width 640 -screen-height 480 -fastStartProof \
      -dropProofOut "$out" -logFile "$out/proof.log"
    grep -E 'DROPIT (FAST START|PROOF PASS)' "$out/proof.log"

Nespouštěj současně s jiným Unity editorem či instancí DropIt. Samostatnou
kontrolu 1440 × 900 dostaneš změnou obou rozměrů. Jde o první použitelný
pokus, nikoli konečné řešení průletu desítkami podlaží nebo měření
rychlosti lidské volby.
