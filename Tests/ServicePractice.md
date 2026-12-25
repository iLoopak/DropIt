# Servisní klapka · ověření soukromé zkoušky

Kandidát nad `4f54f27`. Nezapíná servis v kampani, neruší zkoušky Bočního impulsu ani Rázu a nepřidává nový skill, cenu, Cr, rekord nebo uloženou charge.

## Ověřené v .NET 8

```sh
dotnet run -c Release --project Tests/ServicePracticeAudit.csproj
```

Skutečný 120Hz `Fall` v těchto testech zastaví na 12 m na R34 při energii 26. Otevření po ručním stisku ponechá ten náraz v historii a pokračuje přesně z této polohy, bez dodané rychlosti, na uzavřené třetí podlaží v 18 m. Cesta spárou servis nenabídne. Test pokrývá opakování, držený vstup, protažení myši do tlačítka, přesný deadline i ztrátu fokusu. Zkouška se nemůže přihlásit do peněženky. Stejnou dráhu bez zásahu porovnává se skutečným solverem po bitech.

## Tři nativní kontroly před začleněním

1. **Vstup.** V samostatném testovacím účtu spusť release desktop build s `-campaignSlice -campaignWalletPilot -campaignServicePractice`. Dokonči normální pokus. V DÍLNĚ spusť „Servisní klapka · Vyzkoušet zdarma“ jednou klikem a jednou přes U. Bez posledního přepínače nebo před skutečným prvním výsledkem tam volba ani klávesová zkratka nemá být.
2. **Zkouška.** Na úzkém okně i přes vzdálenou plochu ověř čitelnou výztuhu, výzvu a odpočet až po nárazu. Nech čas vypršet, pak zopakuj a stiskni nové E (nebo klik) v 1,44 s. Krátké „KŘUP!“, otvor a ještě jeden pád beze změny dráhy; kabel zůstane nahoře zapojený a projde otvor, ne celou deskou. Předem držené E, pozdní E ani cesta spárou nesmějí klapku otevřít.
3. **Návrat.** Odejděte přes Esc/P i šipkou Zpět, z míření, z výzvy a ze zastavení. Dílna má na stejném uzlu zůstat otevřená; hostitelský pád, účet, doklad, rekord, náboj Rázu i kamera se nemají změnit. Zkus ještě Boční impuls a Ráz bez změny jejich ovládání.

Neprovedeno: kompilace proti Unity modulu, vykreslení, nativní vstupy a správa scény. Na cloudu bylo ověřeno čisté C# jádro a syntaxe zdrojů, žádný Unity Editor ani player se nespouštěl.
