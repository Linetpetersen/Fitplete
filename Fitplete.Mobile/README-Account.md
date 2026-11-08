# Account i Fitplete.Mobile

Del 5A–5E er integreret i den eksisterende MAUI Blazor Hybrid-app.
Backendens Domain-, Application-, Infrastructure- og API-kode er uændret.

## Kør lokalt

1. Start API'et fra solution-mappen:

   ```powershell
   dotnet run --project Fitplete.API --launch-profile https
   ```

2. Vælg `Fitplete.Mobile`, `Debug`, `net10.0-android` og Pixel 7-emulatoren i Visual Studio.
3. Start appen. Uden en gemt session vises login. En ny konto oprettes under **Opret konto**.

Android-emulatoren bruger `https://10.0.2.2:7095/`. Windows-debug bruger
`https://localhost:7095/`. Certifikatundtagelsen gælder kun Android DEBUG,
den præcise lokale HTTPS-adresse og certifikatet med `CN=localhost`.
Release kræver konfiguration af en rigtig HTTPS-API-adresse i `MauiProgram.cs`.

## Sessioner

- Access token opbevares i hukommelsen. Refresh token gemmes gennem MAUI `ISecureStorage`.
- Appstart genskaber login ved at rotere det gemte refresh token.
- Klienten fornyer tokens efter cirka 14 minutter og prøver højst én fornyelse ved HTTP 401.
- En fælles `SemaphoreSlim` beskytter refresh, login og logout mod samtidige sessionsændringer.
- Midlertidige netværksfejl sletter ikke den gemte session. **Prøv forbindelsen igen** forsøger at genskabe den.
- Logout rydder den lokale session, også hvis API'et er offline. Appen viser i så fald, at tilbagekaldelsen på serveren ikke blev bekræftet.
- Adgangskodeskift og kontosletning rydder lokal login-tilstand efter et vellykket API-kald.

## Tilpasninger til kodepakken

Adgangskoder valideres som 12–128 tegn, svarende til backend. Layoutet viser navigationen,
formularfelterne har tilknyttede labels, og brugerfladen har lokal CSS uden eksterne ressourcer.
Timeouts vises som fejlbeskeder. `ISecureStorage` og `TimeProvider` tilføres gennem DI,
så sessionslogikken kan testes uden en Android-enhed.

## Test

```powershell
dotnet build Fitplete.slnx -m:1 -p:BuildInParallel=false
dotnet test Fitplete.Tests/Fitplete.Tests.csproj
```

`Fitplete.Tests/Mobile/AccountApiServiceTests.cs` tester mobilens produktionskode gennem
linkede C#-filer og den rigtige MAUI-interfacekontrakt. HTTP, sikker lagring og tid erstattes
med kontrollerede testafhængigheder. Det dækker blandt andet tidsudløb, samtidige refresh-kald,
offline-genopretning og logout under et igangværende refresh-kald.

Android-accepttestene er desuden gennemført på Pixel 7 / Android 15 mod det lokale API
og den rigtige SQL Server-database. Testkontoen og dens sessioner er slettet igen.
