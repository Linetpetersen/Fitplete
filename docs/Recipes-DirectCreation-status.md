# Opskrifter – direkte oprettelse og redigering

Implementeret og kontrolleret 12. november 2026. Ingen Git-commit eller staging udført.

## Ændringen

- **Madplan → Tilføj mad → Mine opskrifter → Opret opskrift** åbner `/recipes/create` direkte. Ingen opskriftsoversigt, opskriftssøgning eller ekstra opret-knap ligger imellem.
- Navn, portioner, ingredienser og næringsoversigt står på samme side med én **Gem opskrift**-knap. Ingredienser kan tilføjes, fjernes og få ændret gram, før der gemmes.
- **Rediger** på egne opskrifter åbner `/recipes/edit/{id}` med de eksisterende oplysninger og ingredienssnapshots.
- Ingredienser søges på navn eller brand, først ved klik på Søg og mindst to tegn. Den eksisterende Food API-grænse på 25 resultater genbruges. Formularen henter intet katalog ved åbning.
- Gem, Annuller og headerens Tilbage bevarer dato, måltidstype og fanen Mine opskrifter. Tilbage til Mine opskrifter genindlæser den afgrænsede liste.
- Næringsoversigten viser kalorier, protein, kulhydrat, fedt og fibre for hele opskriften og pr. portion. Eksisterende ingredienser bruger fortsat deres gemte navn/brand og næringsværdier, også efter ændring af gram eller fjernelse og gentilføjelse inden gemning.
- Indlæsning af en manglende opskrift eller en anden brugers opskrift viser ingen redigeringsformular. En fejlet indlæsning kan derfor ikke utilsigtet oprette en ny opskrift.
- Tomme ingredienslister, ugyldige portioner og gram uden for 0,001–100.000 eller med mere end tre decimaler blokerer gemning.
- Farverne `#901F46` / `#FFF7F9`, fælles header og det direkte fødevareflow er bevaret. Pakkens navigation er flettet ind med de eksisterende rettelser.

Kun mobilfiler er ændret: `RecipeCreate.razor`, tilhørende CSS, `MealAdd.razor` og `FitpleteHeader.razor`. Ingen DI-ændring, ny migration eller ændring af backend. Den ældre `Recipes.razor` findes stadig, men bruges ikke længere som mellemtrin i dette flow.

## Verifikation

- **191/191 eksisterende NUnit-tests bestået**, ingen sprunget over. Razor-forløbet er kontrolleret særskilt i Android.
- **30 Android-kontroller bestået** i en isoleret test-app på API 35-emulatoren. Dette omfatter direkte oprettelse, redigering, ingredienser, validering, begge tilbageveje, dato/måltid/fane, fejlede redigeringslinks og regression af fødevareflowet.
- **8 API-/SQL-verifikationer bestået** efter Android-forløbet. De gemte opskrifter er genindlæst via API'et fra SQL Server og kontrolleret for ingredienser, portionsantal, alle næringsværdier og manglende dubletter.
- Første opskrift: 100 g havregryn + 200 g mælk, 2 portioner = 470 kcal i alt og 235 kcal pr. portion.
- Efter ændring af fødevarekatalogets brand og næringsværdier beholdt opskriften sine oprindelige snapshots. Redigering til 150 g oprindelig havre + 50 g banan, 3 portioner, gav 600 kcal i alt og 200 kcal pr. portion. Alle fem næringsværdier blev verificeret fra SQL-genindlæsningen.
- Delvis fejl blev fremprovokeret ved at slette en valgt testfødevare inden gemning. Opskriften og første ingrediens blev gemt, næste kald gav 404. Efter fjernelse af den utilgængelige ingrediens fuldførte et nyt gemmeforsøg **samme** opskrift uden dubletter.
- Requestloggen viser ingen ubegrænsede `GET /api/foods` eller `GET /api/recipes` i det direkte flow. Ingredienssøgninger sendes med søgetekst; én karakter udløser intet HTTP-kald.
- Formular og næringsoversigt er visuelt gennemgået på Android uden vandret overflow. Ingrediensfelternes labels er tilgængelige for skærmlæsere uden at optage plads i layoutet.
- EF rapporterer ingen modelændringer siden seneste migration.
- Alle syntetiske testkonti og deres data er fjernet. Database før/efter: Users=1; Sessions=14; Foods=0; Recipes=0; Ingredients=0; Meals=0; Goals=1.

**Samlet build af `Fitplete.slnx` bestået: 0 fejl og 0 advarsler.** Backend, tests og Mobile-targets til Android, iOS, Mac Catalyst og Windows er kompileret. Appforløbet er kørt på Android-emulator; de øvrige platforme er kun buildkontrolleret.

## Eksisterende begrænsninger

- Gemning bruger flere eksisterende API-kald uden fælles transaktion. Klienten husker et opskrifts-id, som API'et har bekræftet, og genindlæser gemte ingredienser ved nyt forsøg. Afbrydes oprettelsen, før klienten modtager det nye id, er den ikke idempotent. Navigation væk efter en delvis fejl kan efterlade en ufuldstændig opskrift. Ét transaktionelt endpoint er fortsat en separat backendopgave.
- Den nye formular afviser redigering af andre brugeres opskrifter, og madfinderens redigeringslinks vises på egne lister. **Recipe API'et har stadig sin eksisterende delte adgang til ændring/sletning og ingrediensændringer.** Serverbaseret ejerskabskontrol for opskrifter er ikke implementeret af denne UI-pakke; den må ikke forveksles med fødevarernes allerede implementerede API-kontrol.
