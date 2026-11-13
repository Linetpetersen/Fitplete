# Nutrition – beslutninger

## Eksisterende opskrifter bevarer deres næringsværdier

Besluttet af brugeren 9. november 2026: En ændring i en fødevares næringsværdier
må **ikke** automatisk ændre eksisterende opskrifter.

Ved implementering af opskriftsdelen skal hver opskriftsingrediens derfor gemme
en kopi af fødevarens næringsværdier pr. 100 gram på det tidspunkt, den tilføjes.
Kopien skal gemmes sammen med ingrediensen i databasen.

Opskriftens samlede næringsindhold og næringsindhold pr. portion skal beregnes
ud fra de gemte ingrediensværdier og gram, aldrig ved at hente de aktuelle
næringsværdier fra fødevarekataloget. Ændring af gram eller antal portioner
skal også anvende de gemte værdier.

Et eventuelt FoodId bruges som reference til kataloget og må ikke i sig selv
medføre genindlæsning eller overskrivning af ingrediensens gemte næringsværdier.
Kun en udtrykkelig handling i opskriften kan vælge nye ingrediensværdier.

Accepttest til opskriftsdelen: Opret en opskrift, opdatér dens fødevare i
kataloget, genindlæs opskriften fra databasen, og kontrollér, at dens gemte
næringsværdier og beregnede totaler er uændrede. Nye ingredienser kan fortsat
oprettes ud fra katalogets aktuelle værdier.

## Implementeret i Nutrition 2A

`Recipe` og `RecipeIngredient` er nu implementeret i Domain med NUnit-tests.
`Recipe.AddIngredient(Food food, decimal grams)` kopierer de fem næringsværdier
pr. 100 gram til ingrediensens egne felter. Der gemmes ingen reference til det
mutable Food-objekt. `FoodId` og `RecipeId` bevares som identifikatorer.

`CalculateTotalNutrition()` og `CalculatePerPortionNutrition()` tager derfor
ikke et dictionary med aktuelle fødevarer. Beregningen bruger udelukkende
ingrediensens egne værdier. Nye ingredienser får katalogets aktuelle værdier,
mens gram- og portionsændringer bevarer det oprindelige snapshot.

Det tilsendte 2A-materiales dynamiske beregning og test, der forventer ændrede
opskrifter efter en katalogredigering, er tilpasset brugerens beslutning ovenfor.
En manglende fødevare afvises ved tilføjelse; beregning af en eksisterende
opskrift kræver ikke adgang til kataloget.

## Implementeret i Nutrition 2B–2E

Application, repository, SQL-mapping, API og Android-side er tilføjet.
`RecipeIngredient` gemmer nu også `FoodNameSnapshot`. De eksisterende
næringsfelter i Domain har beholdt deres navne, mens SQL-kolonner og DTO'er
bruger endelsen `Snapshot`, som i den tilsendte pakke.

Migrationen `20261109190303_AddRecipesWithSnapshots` er anvendt på den lokale
`FitpleteV1Db`. Den tilføjer alene `Recipes`, `RecipeIngredients` og deres
indekser. Ingredienser har sammensat primærnøgle `(RecipeId, FoodId)` og
cascade delete fra opskriften. `FoodId` har ingen fremmednøgle til kataloget,
så et snapshot overlever sletning af den oprindelige fødevare.

Opskrifter er fælles for brugere med JWT, ligesom fødevarekataloget.
`CreatedByUserId` kommer fra JWT ved oprettelse og sættes til null, hvis
brugeren slettes. Opskriften og dens ingredienser bevares.

Gram lagres med tre decimaler. Application afviser flere decimaler frem for
at lade SQL runde dem, så beregningen er ens før og efter genindlæsning.

Snapshotreglen er kontrolleret mod SQL Server efter katalogredigering og
fødevaresletning, og i Android efter genstart. Android-siden `/recipes`
tilbyder søgning, oprettelse, redigering, sletning, ingredienshåndtering og
næringsindhold i alt og pr. portion i det eksisterende farvetema.

Efter 2B–2E var måltidsregistrering og kalenderkobling planlagt til Nutrition
del 3; disse funktioner er nu implementeret som beskrevet nedenfor.

## Nutrition 3A – måltidsregistreringens domæne

`Nutrition/Meals/MealType`, `MealItemType` og `MealEntry` er implementeret.
Hver registrering tilhører en bruger, en dato og morgenmad, frokost,
aftensmad eller snack. Enum-værdierne er eksplicitte og skal bevares ved
senere SQL-mapping.

Fødevarer registreres i gram med navn og næringsværdier pr. 100 gram kopieret
ved oprettelsen. Opskrifter registreres i portioner med navn og næringsværdier
pr. portion kopieret ved oprettelsen. Registreringen henter ikke katalogdata
igen ved beregning eller mængdeændring. En senere opskriftsændring påvirker
derfor heller ikke et allerede registreret måltid.

`ChangeAmount` ændrer kun mængden; `MoveTo` ændrer dato og måltidskategori;
`SetConsumed` markerer planlagt/spist. De bevarer ejer, kilde, snapshots og
oprettelsestidspunkt. En ny post er planlagt (`IsConsumed == false`).
Fødevarer tillader mere end 0 og højst 100000 gram; opskrifter tillader mere
end 0 og højst 1000 portioner.

3A indeholder alene Domain og NUnit-tests. Private registreringer kræver
brugerfiltrering og adgangskontrol i kommende Application/repository/API;
`UserId` på entiteten håndhæver ikke dette alene. Planlagte og spiste
dagssummer skal også behandles særskilt i den kommende dagsoversigt.

Når SQL-lagring tilføjes, skal navn og alle fem næringsværdier gemmes sammen
med registreringen, og datatyperne skal vælges med hensyn til præcisionen
i opskriftens næringsværdier pr. portion. Snapshots må ikke afhænge af, at
den oprindelige fødevare eller opskrift fortsat findes.

## Nutrition 3B–3E – måltider, dagsoversigt og kalender

Application, SQL Server, API og Android er implementeret. De seks endpoints
under `/api/meals` kræver JWT. Bruger-ID kommer altid fra tokenet og bruges
i repositoryets filtrering ved både ID-, dags- og periodeopslag. Fremmede
ID'er giver 404 ved opslag, ændring og sletning. Der returneres kun den
aktuelle brugers registreringer og summer.

`PlannedNutrition` summerer alene `IsConsumed == false`; `ConsumedNutrition`
summerer alene `IsConsumed == true`. Statusændring flytter næringen mellem
summerne. De fem næringsværdier beregnes for hver sum uden dobbelttælling.
Datointervaller er inklusive og begrænset til 93 dage.

Migrationen `20261111153847_AddMealEntries` er anvendt på den lokale
`FitpleteV1Db`. Den opretter kun `MealEntries` med dato som `date`, mængde som
`decimal(12,3)` og næringssnapshots som `decimal(18,6)`, samt indeks på
`(UserId, Date)` og FK til Users med cascade delete. `SourceId` har ingen
FK til Foods eller Recipes, så måltidet bevares ved sletning af kilden.

Application afrunder opskriftens næringsværdier pr. portion til seks
decimaler, før snapshot-entiteten oprettes. Det sikrer samme beregning i
POST-svaret og efter SQL-genindlæsning. Mængder med mere end tre decimaler
afvises frem for at blive afrundet i databasen. Ugyldige redigeringsfelter
valideres inden mutation af den trackede entitet.

Android-siden `/meals?date=yyyy-MM-dd` håndterer registrering, redigering,
flytning, status og sletning. `NutritionCalendarDataService` henter aktuelle
personlige måltider uden at cache dem mellem brugere og mapper dem til
Nutrition-poster. Kalenderkortets link bruger den valgte dato. Uge- og
månedsmarkeringer viser dage med måltider. Training og Cycle er fortsat
tomme, indtil deres egne moduler implementeres.

Kontrolleret med 161 NUnit-tests, 76 HTTP-/SQL-kontroller og 11 Android-
kontroller. Brugeradgang, adskilte summer, kildeændring/-sletning, genstart,
præcision og kontosletningens cascade er testet. Alle testkonti og testdata
er fjernet efter kontrollen.

## Nutrition del 4 – ernæringsmål og skalerbar madfinder

Madplanen bruger nu en dagsoversigt med personlige mål, spist/planlagt og
en dagbog. Tilføjelse foregår på `/meals/add` med den valgte dato og
måltidskategori. Der er ingen Alle-, scan- eller Mine måltider-fane.

Ved åbning hentes alene `meal-catalog/recent?take=20` og
`meal-catalog/my-foods?skip=0&take=20`. Mine opskrifter hentes første gang
fanen åbnes. Egne fødevarer og opskrifter pagineres med 20 ad gangen og
filtreres efter bruger-ID fra JWT. Opskrifter uden ingredienser udelades.

Global katalogsøgning kræver mindst to tegn og 350 ms pause efter sidste
ændring. Der søges efter navnepræfiks i SQL Server, ikke i et downloadet
katalog. Serveren anvender fælles sortering og begrænsning over fødevarer
og opskrifter; Android beder om højst 20 resultater, og API'et begrænser
alle forespørgsler til 1–25 resultater. Opskrifters kalorier pr. portion
beregnes som SQL-aggregater uden at indlæse ingredienssamlingerne.

Senest tilføjet grupperer brugerens måltidshistorik efter kildetype og
kilde-ID og sorterer efter seneste `CreatedAtUtc`, uafhængigt af måltidets
dato. Slettede kilder filtreres fra før resultatgrænsen, så gyldige ældre
forslag stadig kan fylde listen. En ny tilføjelse opdaterer historikken;
gentagne tilføjelser af samme kilde giver én række. Forslag bruger aktuelle
katalogværdier ved en ny registrering; allerede gemte måltider beholder
deres egne snapshots.

Migrationen `20261111173611_AddNutritionGoalsAndCatalogIndexes` tilføjer
NutritionGoals med en række pr. bruger, cascade delete og decimal(9,2),
samt indeks til egne fødevarer/opskrifter og brugerens kildehistorik. De
gamle enkeltkolonne-ejerindeks erstattes af de tilsvarende sammensatte
indeks. Ingen eksisterende tabeller genoprettes. Mål med flere end to
decimaler afvises for at bevare samme værdier før og efter SQL-lagring.

De separate administrationssider `/foods` og `/recipes` anvender fortsat
deres tidligere katalogendpoints. De er ikke omfattet af madfinderens
paginering og bør få selvstændig serverpaginering før stor katalogdrift.

## Valgfrit mærke på fødevarer

Food og Food-DTO'er har nullable `Brand`, højst 100 tegn. Navn er fortsat
obligatorisk og højst 150 tegn. Mærke trimmes, og tom/blank tekst gemmes
som null. Der er ingen unikhed på navn eller navn/mærke. Produkter med
samme navn kan derfor have forskellige identiteter og næringsværdier.

Den eksisterende seks-arguments `Food.Update` bevarer mærket; den nye
overload med mærke kan ændre eller fjerne det. PUT-DTO'en har Brand som
valgfrit felt, og de aktuelle Android-formularer indlæser og sender det
ved redigering.

Madfinderens søgning bruger SQL-præfiks på navn ELLER mærke og bevarer
servergrænsen og 350 ms debounce. Alle katalogrækker medtager Brand, så
egne fødevarer, seneste forslag og søgeresultater kan vise det. Opskrifters
fødevarevælger viser også mærket for at skelne produkter med samme navn.
Den gamle FoodRepository-søgning er nu også prefix-baseret på navn/mærke
og begrænset til 25 resultater. Den separate opskriftsadministration har
fortsat sit tidligere katalogkald.

Opskriftens ingrediensvælger har tilsvarende serversøgning på navn/mærke,
så en vare uden for de første 25 fødevarer stadig kan findes og vælges.

Nye fødevare-snapshots bruger `Navn · Mærke`, når et mærke findes.
Eksisterende opskrifts- og måltidssnapshots omskrives ikke. Da et lovligt
navn plus et lovligt mærke kan fylde 253 tegn, udvider migrationen
`20261111233200_AddFoodBrand` de to snapshot-navnekolonner fra 150 til
253 tegn ud over at tilføje nullable Foods.Brand og IX_Foods_Brand.
Det er en udvidelse af felterne; eksisterende data bevares. Opskrifters
egne navne har fortsat grænsen på 150 tegn.

Fra madfinderens Mine fødevarer kan brugeren åbne `/foods/create` direkte
eller administrere eksisterende fødevarer. Begge veje bevarer den valgte
dato og måltidskategori gennem den fælles header og tilbage-navigation.

Kontrolleret med 181 NUnit-tests, 77 HTTP-/SQL-kontroller og 13 Android-
kontroller, inklusive en fødevare indsat før migrationen, produkter med
samme navn, mærkesøgning, fulde 253-tegns snapshots, redigering og genstart.
Alle midlertidige testdata er fjernet igen.
