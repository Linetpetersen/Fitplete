# Ensartet kortlayout på forsiden

Integreret fra `Fitplete_Forside_Ensartet_Kortlayout.zip` den 13. november 2026.

- Madplan, Træning, Cyklus og Habits bruger fælles kortlayout, tekststørrelser, farver og afstande. Modulernes eksisterende ikonfarver er bevaret.
- Madplan viser første registrerings gemte navn, `og X flere` og én kalorielinje for hele den valgte dag. Ingen måltidsvise totaler.
- Efter brugerens rettelse er et fast link nederst på hvert kort genindført: `Åbn madplan`, `Åbn træninger`, `Åbn cyklus` og `Åbn habits`. De vises også uden registreringer og bevarer datoen.
- Træning, Cyklus og Habits har enkle dagsoversigter på `/training`, `/cycle` og `/habits`, som læser den eksisterende kalenderdatakilde. De tilføjer ingen oprettelsesfunktioner eller nye backend-moduler. Tilbageknappen vender tilbage til samme dato på forsiden.
- Tryk på oversigten åbner madplanen for den valgte dato. Den tomme tilstand er også klikbar, så man kan registrere dagens første måltid.
- Kalenderens visningsmodel er udvidet med Habits og valgfrie kalorier. Kalorier kommer fra hver måltidsregistrerings eksisterende næringssnapshot. API, database og Nutrition-beregninger er uændrede.
- Alle registreringer medtages uanset måltidstype og historisk spist/planlagt-markering. Danske tal vises med tusindtalsseparator og op til én decimal.
- De øvrige modulers fold-ud-visning er bevaret. De viser fortsat tomme tilstande, når kalenderdatakilden ikke leverer registreringer til dem.
- Ingen Git-commit eller staging.

## Verificering

- NUnit: 213 tests bestået, ingen fejl eller oversprungne tests. Den ekstra test kontrollerer, at kalenderdata bevarer kalorier for alle fire måltidstyper og begge historiske statusværdier.
- Android-emulator: seks registreringer fordelt på fire måltidstyper gav `Hele dagen: 2.345 kcal` og `og 5 flere`. Et efterfølgende katalogskift ændrede ikke registreringernes navne eller næringsværdier.
- Én registrering gav `400,5 kcal` uden en ekstra tællemarkering. En tom dag viste ingen gamle kalorier og kunne stadig åbne madplanen på den korrekte dato.
- Ensartede kortegenskaber og overskriftstypografi samt navigation frem og tilbage mellem forside, månedsoversigt og madplan blev kontrolleret på Android.

- Det endelige mellemrum før `og X flere` og de ensartede tomme tilstande er verificeret på Android. Intet vandret overløb ved normal skærmbredde eller 320 px.
- De genindførte fire `Åbn`-links er efterfølgende testet på Android: alle åbner den korrekte side, bevarer datoen og fører tilbage til samme dag. Alle fire links er også tilgængelige på en tom dag. Kontrollens navigation var skrivebeskyttet og ændrede ingen registreringer.
- Midlertidig testkonto og testdata er slettet. Antal brugere, sessioner, fødevarer, opskrifter, ingredienser, måltider og mål er identiske før og efter kontrollen. Eksisterende brugerdata og de 50 importerede Salling ØKO-fødevarer er bevaret.

Afsluttende build af hele `Fitplete.slnx` lykkedes med 0 fejl og 0 advarsler. Android-, iOS-, Mac Catalyst- og Windows-målene blev kompileret. Kørselskontrollen blev udført på Android-emulatoren.
