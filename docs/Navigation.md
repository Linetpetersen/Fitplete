# Fælles navigation

MainLayout og CalendarLayout bruger begge `FitpleteHeader`. Den gamle
NavMenu og den hvide linkbjælke rendres ikke længere. Baggrunden er
#FFF7F9 helt op bag headeren. Profil- og kalenderikoner vises, når brugeren
er logget ind, mens Fitplete-brandet også vises på login/registrering.

- Profilikon: `/profile`.
- Fitplete-brand: `/`.
- Kalenderikon: `/?view=month`, med gyldig `date` fra den aktuelle side.
- Tilbage fra madfinder og mål: madplanen på samme dato.
- Tilbage fra madplan: kalenderen på samme dato.
- Tilbage fra fødevarer/opskrifter: madfinderen med dato og måltidskategori.
- Tilbage fra profil: forsiden. Forside og login/registrering har ingen
  global tilbageknap.

Home understøtter `view` og `date` som query-parametre. Kalenderens
asynkrone indlæsning bruger fortsat seneste forespørgsel og henter hele
den synlige uge, også over månedsgrænser. Datoskift i madplan opdaterer
URL'en, så headerens links følger den viste dato.

Navngivne sider i navigationspakken er flettet ind i den aktuelle kode.
Der er bevaret redigering af gram, dato og måltidskategori, madfinderens
debounce, lazy loading, paginering og snapshots samt eksisterende knap-
og fokusfarver. Katalogerne tilgås fra madfinderen. Backend, endpoints og
databasemodellen er uændrede.

Verificeret: 169 eksisterende NUnit-tests, build med 0 fejl/0 advarsler og
17 Android-kontroller. Testkonto, testkatalogposter og testmåltider er
fjernet igen.
