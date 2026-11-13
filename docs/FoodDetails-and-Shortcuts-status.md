# Fødevaredetaljer og genveje

Integreret 13. november 2026 fra `Fitplete_Foedevareoversigt_og_Genveje.zip`, tilpasset den eksisterende løsning.

## Funktionalitet

- Fødevarens navn i madfinderen åbner `/foods/details/{id}` med næringsindhold pr. 100 g og en gramberegner. `+` åbner fortsat hurtig tilføjelse.
- Gramberegneren opdateres lokalt under indtastning. Mængden skal være større end 0, højst 100.000 g og have højst tre decimaler. Et tomt felt kan ikke gemme den tidligere mængde.
- Manglende kostfibre vises som `-` pr. 100 g og bidrager med 0 g i beregningen. Det forklares på detaljesiden.
- Egne fødevarer har et link til redigering. Andre brugeres fødevarer kan læses og bruges, men viser ikke redigeringslinket. Den eksisterende serverbaserede adgangskontrol er bevaret.
- Navigationen viser Tilbage, Mine fødevarer og Mine opskrifter på Nutrition-sider. Genvejene åbner madfinderens faner med dato og måltidstype bevaret, også efter ændring af måltidsvælgeren.
- Tilbage fra en detaljeside gendanner finderens fane og eventuelle søgning. Søgning bevarer serverbegrænsning, minimum to tegn og 350 ms forsinkelse.
- Ingen ændringer i database, API, snapshots eller håndtering af planlagt/spist. Ingen Git-commit eller staging.

## Verificering

- NUnit: 212 bestået, ingen fejl eller oversprungne tests.
- Isoleret Android-test på emulator: egne og fælles fødevarer, ejerafhængigt redigeringslink, manglende fødevare, 150 g-beregning, decimaler, ugyldige mængder, gemning og tilbage-navigation.
- API-kontrol efter gemning: 150 g gav 300 kcal og 6 g kostfibre på den valgte dato og måltidstype.
- Headerens genveje, skift mellem faner på samme side, ændring af måltidstype og gendannelse af søgning blev kontrolleret.
- CSS og fravær af vandret overløb blev kontrolleret på Android og ved 320 px bredde. Der blev brugt et rent mobilbuild for at undgå gamle CSS-artefakter fra ZIP-filernes tidsstempler.
- API-loggen viste opslag på enkeltfødevarer og begrænsede katalogkald, ingen hentning af hele kataloget. Gramberegning udløste ingen API-kald.
- Midlertidig testkonto og testdata blev slettet. Databaseantal før og efter var identiske: 1 bruger, 50 fødevarer, 0 opskrifter og 0 måltidsregistreringer. De 50 importerede Salling ØKO-fødevarer er bevaret.

Afsluttende build af hele `Fitplete.slnx` lykkedes: 0 fejl og 0 advarsler. Android-, iOS-, Mac Catalyst- og Windows-målene blev kompileret; kørselskontrollen blev udført på Android-emulatoren.
