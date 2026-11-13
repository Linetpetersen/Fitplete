# Forside og kalender

Forsiden på `/` bruger CalendarLayout og viser en dansk ugekalender eller
månedsoversigt. Siden kræver det eksisterende Account-login. Profilknappen
åbner `/profile`, og linket under Madplan åbner `/foods`.

## Kalenderdata

`ICalendarDataService.GetEntriesAsync(from, to, cancellationToken)` modtager et
inklusive datointerval og returnerer CalendarEntry-værdier for Nutrition,
Training og Cycle.

DI bruger foreløbig EmptyCalendarDataService. Derfor vises tomme oversigter,
og der oprettes ingen fiktive måltider, træningspas eller cyklusregistreringer.
API og databaseskema er uændret. En konkret datakilde tilføjes, når de relevante
registreringsmoduler er implementeret.

Dagsvisningen indlæser hele den viste mandag–søndag-uge, også når ugen krydser
et måneds- eller årsskifte. Månedsvisningen indlæser den viste måned. Når man
går tilbage fra en anden måned til den valgte dag, indlæses dagsvisningens
interval igen. Ved overlappende indlæsninger anvendes kun svaret fra den
seneste forespørgsel.

## Datoer og visning

- Dags dato følger enhedens lokale dato.
- Ugen starter mandag og anvender ISO-ugenumre.
- Datoer og månedsnavne formateres på dansk.
- Valgt dato og dags dato markeres hver for sig.
- Knapperne har aria-label, eksplicit aria-pressed og aria-current for dags dato.
- Home.razor.css leveres gennem det eksisterende Fitplete.Mobile.styles.css.
- MainPage respekterer systembjælker og skærmudskæringer gennem
  SafeAreaEdges.Container. Android-vinduet bruger mørke systemikoner til
  appens lyse baggrund, så knapper og statusikoner ikke overlapper.

Pakken er integreret i den eksisterende app. Den tidligere forside er erstattet,
så der fortsat kun er én komponent med `@page "/"`.
