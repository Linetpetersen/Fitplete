# Fødevarer – First Edition

Kontrolleret 12. november 2026 mod den lokale solution, SQL Server og en Android API 35-emulator. Ingen Git-commit eller staging er udført.

## Implementeret

- `Madplan → Tilføj mad → Mine fødevarer` har direkte **Rediger** på egne varer. Oprettelse og redigering deler formularen, herunder valgfrit brand og næringsværdier pr. 100 g.
- Sletning kræver **Ja, slet**. **Fortryd** ændrer intet. Gem, slet, annuller og headerens tilbageknap bevarer dato, måltid og fanen Mine fødevarer.
- Application-lagets `FoodService` kræver bruger-id ved ændring og sletning og kontrollerer ejerskab inden ændring af objektet. Andre brugere og ejerløse systemvarer afvises med `FoodAccessDeniedException`, som API'ets centrale fejlhåndtering oversætter til HTTP 403. JWT-identiteten bestemmer ejeren; klienten kan ikke angive en anden ejer.
- Alle indloggede brugere kan stadig læse, søge, beregne næring og bruge fælles fødevarer i opskrifter og måltider. Appen viser ingen redigeringsformular ved direkte navigation til en anden brugers vare.
- Opskriftssiden indlæser ikke fødevarer ved åbning. Ingredienser findes gennem søgning på mindst to tegn. Mobile service, Application og repository afviser tomme/korte søgninger. SQL Server søger på begyndelsen af navn eller brand og begrænser resultatet til 25 med stabil sortering.
- Madfinderens eksisterende begrænsninger, egne lister, debounce, snapshots, præcision og tema `#901F46` / `#FFF7F9` er bevaret. Tidligere rettelser i Razor-filerne er flettet med pakkens ændringer.
- Ingen ny migration eller databaseændring. `AddFoodBrand` er allerede anvendt, og EF rapporterer ingen modelændringer siden seneste migration.

## Afsluttende kontrol

- [x] Opret fødevare med og uden brand.
- [x] Rediger egen fødevare direkte fra madfinderen, inklusive navn, brand og kalorier. Fjern også brand igen.
- [x] Slet fødevare med bekræftelse; test også Fortryd.
- [x] Anden bruger får HTTP 403 ved PUT og DELETE; ejerløse systemvarer er også beskyttet.
- [x] Søg på både navn og brand på serveren.
- [x] Tom og kort søgning returnerer ingen katalogdata; Android sender ingen tom katalogforespørgsel.
- [x] Tilføj opskriftsingrediens gennem søgning efter brand.
- [x] Gamle opskrifter og måltider beholder navn, brand og alle næringsværdier efter katalogredigering og sletning.
- [x] Dato 20. november 2026, måltid Snack og Mine fødevarer bevares i Android-forløbet, også ved headerens tilbageknap.
- [x] NUnit og Android-forløb bestået. Se buildresultat nedenfor.

## Verifikation

- **191/191 NUnit-tests bestået**, 0 fejlede og 0 sprunget over. Nye tests dækker søgegrænser uden repository-/HTTP-kald, ejerskab, systemvarer samt ændring/fjernelse af brand.
- **89 API-/SQL-kontroller bestået**, inklusive forventede HTTP-statusser. Testet med to uafhængige brugere og mere end 25 fødevarer for at kontrollere serverens resultatgrænse.
- **25 Android-kontroller bestået** gennem appens WebView på emulatoren og API-requestlog. En isoleret test-app blev brugt, så den normale apps loginoplysninger ikke blev ændret.
- Android viste 720 kcal og oprindeligt brand på et eksisterende måltid efter katalogændring og sletning. En nyere opskriftsingrediens beholdt sit eget snapshot på 750 kcal og det daværende brand efter sletning.
- Syntetiske brugere, fødevarer, opskrifter og måltider er fjernet. Databaseantallene er identiske før og efter: Users=1; Sessions=13; Foods=0; Recipes=0; Ingredients=0; Meals=0; Goals=1.
- Den midlertidige API-proces og test-app er fjernet. Den emulator, der allerede kørte ved opgavens start, er bevaret.

**Samlet build af `Fitplete.slnx` bestået: 0 fejl og 0 advarsler.** Backend, tests og Mobile-targets til Android, iOS, Mac Catalyst og Windows er kompileret. Android-forløbet er kørt på emulator; de øvrige platforme er kun buildkontrolleret.

Den ældre opskriftsoversigt bruger stadig sin hidtidige indlæsning af opskrifter. Særskilt paginering af opskriftsoversigten er ikke en del af denne fødevareleverance.
