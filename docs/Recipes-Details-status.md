# Opskriftsoversigt ved klik

Integreret 13. november 2026 fra `Fitplete_Opskriftsoversigt_Ved_Klik.zip`.

## Ændringen

- Klik på opskriftens navn åbner `/recipes/details/{id}` fra Mine opskrifter, Senest tilføjet og søgeresultater. `+` åbner fortsat hurtig tilføjelse.
- Oversigten viser navn, antal portioner, ingrediensernes gemte navne, gram og kalorier samt næringsindhold pr. portion og for hele opskriften.
- Portionsberegneren opdateres lokalt under indtastning. Tilføjelse kræver en mængde over 0, højst 1.000 portioner og maksimalt tre decimaler. Et tomt eller ugyldigt felt kan ikke gemme en tidligere mængde.
- Redigeringslink vises for egne opskrifter. Eksisterende adgangskontrol i API'et er bevaret.
- Tilbage-navigation gendanner dato, måltidstype, fane og eventuel søgetekst. Genvejene i headeren og den eksisterende synkronisering af madfinderens tilstand er bevaret.
- Fødevaredetaljer, snapshots, valgfrie kostfibre, tema og den fælles håndtering af måltider er bevaret. Ingen databaseændringer, nye API-endpoints, Git-commit eller staging.

## Kontrol

- NUnit: 212 bestået, ingen fejl eller oversprungne tests.
- Android-build: 0 fejl og 0 advarsler.
- Android-emulator: åbning fra alle tre lister, hurtig tilføjelse med `+`, portionsberegning, ugyldige mængder, gemning, redigering, tilbage-navigation og headerens genveje.
- En testopskrift med to portioner gav 150 kcal pr. portion og 300 kcal i alt. Tilføjelse af 1,5 portioner gav 225 kcal, 12 g protein, 30 g kulhydrat, 5,25 g fedt og 3 g kostfibre. API-opslaget bagefter bekræftede dato, måltidstype og mængde.
- Ingrediensnavne og næringsværdier blev bevaret efter ændring af én katalogfødevare og sletning af en anden. Opskriftsoversigten hentede ingen ingredienser fra fødevarekataloget.
- Andres opskrifter kunne læses uden redigeringslink. En manglende opskrift viste en fejltilstand uden tilføjelsesknap.
- Søgning med danske tegn og `&` blev gendannet korrekt sammen med fane, dato og måltidstype. Ingen ubegrænsede katalogkald i API-loggen.
- Layout kontrolleret på Android og ved 320 px bredde uden vandret overløb.
- Midlertidige testkonti og testdata er slettet. Antal brugere, sessioner, fødevarer, opskrifter, ingredienser, måltider og mål var identiske før og efter kontrollen. De 50 importerede Salling ØKO-fødevarer og eksisterende brugerdata er bevaret.

Afsluttende build af hele `Fitplete.slnx` lykkedes med 0 fejl og 0 advarsler. Android-, iOS-, Mac Catalyst- og Windows-målene blev kompileret. Kørselskontrollen blev udført på Android-emulatoren.
