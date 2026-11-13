# Opskrifter: ejerkontrol, atomisk gemning og enkel madplan

Implementeret og testet 13. november 2026. ZIP-pakken er flettet med de seneste rettelser. Ingen Git-commit eller staging er udført. De slettede `.http`-filer er ikke genoprettet.

## Resultat

- **Serverbaseret ejerkontrol:** Alle ændrende opskriftsmetoder i Application kræver bruger-id og kontrollerer ejeren. Andre brugere og ejerløse opskrifter afvises med HTTP 403. Manglende opskrifter giver 404. Delte opskrifter kan fortsat læses, søges og bruges af indloggede brugere.
- **Begrænset søgning:** Tom søgning eller under to tegn giver `[]` uden repository-kald. SQL Server søger på navnets begyndelse og returnerer højst 25 opskrifter i stabil rækkefølge. Mobilservicen stopper også korte søgninger. `/recipes` sender til Mine opskrifter og bevarer dato/måltid, hvis de er angivet.
- **Atomisk gemning:** POST/PUT sender hele opskriften og alle ingredienser samlet. Serveren validerer først navn, portioner, 1–200 ingredienser, unikke og gyldige FoodId'er, gram og nye fødevarer. Derefter gemmer repository én gang. Flere SQL-skrivninger i samme `SaveChangesAsync` ligger i én SQL Server-transaktion.
- **Bevarede snapshots:** Eksisterende ingredienser beholder navn/brand og næringsværdier ved ændring af gram, selv efter katalogændring eller sletning af kilden. Nye ingredienser får snapshots fra kataloget. Udeladte ingredienser fjernes.
- **Ingen halve HTTP-forløb:** De tidligere ingrediens-endpoints er fjernet fra controlleren, og mobilens trinvise gemmekald er erstattet med ét kald. De bevarede Application-hjælpemetoder har også ejerkontrol.
- **Én madplan:** Alle registreringer tæller i `TotalNutrition` og i dagens kalorier/makroer/fibre. Statusvalg, spist/planlagt-tekster og statusknapper er fjernet fra Android og kalenderbeskrivelser. Gamle poster med begge `IsConsumed`-værdier tæller med. Legacy-kolonnen og de tidligere DTO-totaler er bevaret af hensyn til kompatibilitet.

Ingen ændring af EF-modellen eller tabellerne; **ingen migration kræves**. Tema, direkte oprettelsesformularer, dato/måltid og tilbage-navigation er bevaret. Account er ikke ændret i denne leverance.

## Verifikation

- **209/209 NUnit-tests bestået**, ingen fejlede eller sprunget over. Dette inkluderer ejerkontrol på alle serviceveje, ejerløse opskrifter, snapshots, manglende nye fødevarer, null/ugyldige/duplikerede ingredienser, søgegrænser, samlede mobile requests og dagstotaler.
- **113 API-/SQL-kontroller bestået**, inklusive forventede HTTP-statusser. To testbrugere blev brugt til læsning/brug af fælles opskrifter og afvisning af andre brugeres ændringer. Mere end 25 testopskrifter blev oprettet for at kontrollere resultatgrænsen.
- **SQL-rollback verificeret i separat testdatabase:** EF blev sat til én SQL-kommando pr. batch. En interceptor tvang en fejl, efter at første skrivning var gennemført i transaktionen. Frisk DbContext bekræftede, at fejlet CREATE havde efterladt hverken opskrift eller ingredienser. Fejlet UPDATE havde rullet navn, portioner, gram, ingrediensfjernelse/-tilføjelse og alle snapshots tilbage. En efterfølgende gyldig fuld opdatering lykkedes. Testdatabasen blev slettet bagefter.
- **19 Android-kontroller bestået** på API 35-emulator i isoleret test-app. Oprettelse og redigering sender ét samlet POST/PUT uden ingrediens-kald. Fejlet oprettelse gemte intet; fejlet opdatering bevarede oprindelig opskrift i databasen. Rettet input kunne efterfølgende gemmes.
- Dagens poster med blandede gamle statusflag gav 470 kcal. Fremtidige poster med `false` gav også 470 kcal. Tilføjelse af 370 kcal fødevare og en opskriftsportion på 185 kcal gav i alt **1025 kcal**, både i API og Android. Mål 2000 kcal viste **975 tilbage**.
- Android-layout, næringsoversigt og den forenklede madplan er visuelt kontrolleret. Kalenderen viser ingen statusord.
- EF rapporterer ingen modelændringer siden seneste migration.
- Alle syntetiske API-/Android-testdata er fjernet. Database før/efter: Users=1; Sessions=15; Foods=0; Recipes=0; Ingredients=0; Meals=0; Goals=1. Den normale konto og dens data er bevaret.

**Samlet build af `Fitplete.slnx` bestået: 0 fejl og 0 advarsler.** Backend, tests og Mobile-targets til Android, iOS, Mac Catalyst og Windows er kompileret. Appforløbet er kørt på Android-emulator; øvrige platforme er kun buildkontrolleret.

## Postman: ændret request-form

`POST /api/recipes` og `PUT /api/recipes/{id}` modtager nu den **fulde** opskrift. Brug `Content-Type: application/json` og dit Bearer-token:

```json
{
  "name": "Havregrød",
  "portions": 2,
  "ingredients": [
    { "foodId": "INDSÆT-FØDEVARE-GUID", "grams": 100 },
    { "foodId": "INDSÆT-EN-ANDEN-FØDEVARE-GUID", "grams": 200 }
  ]
}
```

PUT erstatter den ønskede ingrediensliste; ingredienser, der ikke sendes med, fjernes. POST med kun navn/portioner giver nu 400. De tidligere POST/PUT/DELETE-ruter under `/api/recipes/{id}/ingredients` er fjernet. Læsning af opskrift og sletning af egen opskrift bruger fortsat de samme ruter som før.

Søg med eksempelvis `GET /api/recipes?search=Hav`. Tom søgning giver ikke hele kataloget. Dagsoversigten bruger `GET /api/meals/day?date=2026-11-13` og feltet `totalNutrition`.

## Atomicitet og resterende begrænsninger

**Atomicitet** er A'et i ACID: En transaktion gemmer hele ændringen eller intet. Det er nu testet ved en reel SQL-fejl midt i oprettelse/opdatering.

Det er forskelligt fra idempotens: Hvis serveren gemmer en hel opskrift, men svarforbindelsen går tabt, kan et nyt POST stadig oprette en ekstra opskrift. Idempotency keys og beskyttelse mod samtidige redigeringer er fortsat separate forbedringer. Den nuværende rettelse efterlader ingen halv opskrift ved en ingrediens- eller SQL-fejl.

## Kontosletning – forklaring, ingen Account-ændring

Der er to separate spørgsmål:

1. **Hvilke data bliver liggende?** Nuværende databaseregler sletter brugerprofilen og private måltider, mål og refresh-sessioner. Fælles fødevarer og opskrifter bevares, men deres ejer-id bliver `null`. Andre brugeres snapshots ændres ikke. Fritekst med personlige oplysninger bliver ikke automatisk anonymiseret af, at ejer-id fjernes.
2. **Hvornår ophører API-adgang?** Et allerede udstedt JWT kan stadig have en gyldig signatur og fremtidig udløbstid efter kontosletningen. Eksempel: Sletning kl. 14.00 gør ikke automatisk et token, der udløber kl. 14.10, ugyldigt. Visse fælles API-endpoints kan derfor fortsat godkende tokenet i dette tidsrum. Et brugeropslag ved tokenvalidering kan lukke denne adgang ved at afvise en slettet konto.

Slettebekræftelsens tekst og validering af JWT mod kontoens aktuelle eksistens er ikke ændret, fordi den vedhæftede samtale beder om en forklaring på Account-delen. Denne leverance ændrer opskrifter og madplan som beskrevet ovenfor.
