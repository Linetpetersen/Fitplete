# Salling ØKO – 50 importerede fødevarer

Importeret 13. november 2026 fra BilkaToGos egne offentlige produktdeklarationer. Alle 50 varer er verificeret som Salling ØKO og økologiske. De er oprettet på den eksisterende brugerkonto, så de findes under **Mine fødevarer** og i fælles søgning.

Udvalget består af 13 pastaprodukter, 6 ristyper, 5 tørrede bælgfrugter, 4 andre kornprodukter, 2 slags havregryn, 11 bælgfrugtkonserves, 6 tomatprodukter, majs, kartofler på glas og kokosmælk.

Tørrede, kogte og friske varer er adskilt i navnene. To passata-varianter har forskellige deklarationer pr. 100 g og er derfor oprettet separat med variantstørrelse i navnet. Ingredienser vejes i den tilstand, der står i navnet; tallene for tørre ris/pasta er ikke værdier for kogt vægt.

## Kostfibre

- Kostfibre er valgfrit. Et ikke-oplyst tal gemmes som `null` og vises som `-` på fødevaren. Et eksplicit indtastet 0 forbliver 0.
- I opskrifter og måltider bidrager et manglende fibertal med **0 g**, som aftalt. De øvrige næringsværdier beregnes normalt.
- 20 varer har et deklareret fibertal; 30 har det ikke. Summen af kostfibre kan derfor være lavere end det faktiske indhold.
- Eksisterende næringssnapshots ændres ikke af senere katalogrettelser.
- Migrationen `20261113164530_MakeFoodFiberOptional` er anvendt. Den gør kun `Foods.FiberPer100g` og `RecipeIngredients.FiberPer100gSnapshot` nullable; den sletter ingen rækker eller eksisterende fibertal.

## Verifikation

- **50 fødevarer oprettet og genindlæst fra SQL Server.** Alle fem værdier pr. 100 g er sammenholdt med datagrundlaget via API.
- Importen er kørt igen: **0 nye rækker, 50 eksisterende fundet**, så den opretter ikke dubletter ved gentagelse.
- **212/212 NUnit-tests bestået.** Nye tests dækker manglende fibertal, nulbidrag og bevarede opskrifts-/måltidssnapshots.
- **10 Android-kontroller bestået** i separat test-app, inklusive tomt felt, eksplicit 0, rydning af felt, beregninger og søgning efter importerede varer.
- API accepterer også, at fiberfeltet helt udelades. Opskrift med 100 g testvare uden fibertal + 50 g havregryn fik 5 g kendte fibre i alt og 2,5 g pr. portion.
- Midlertidige testkonti, testfødevarer, opskrifter og måltider er fjernet. Sluttilstand: 1 bruger og 50 Salling ØKO-fødevarer.
- Ingen Git-commit eller staging er udført.

**Samlet build af `Fitplete.slnx` bestået: 0 fejl og 0 advarsler.** Backend, tests og Mobile-targets til Android, iOS, Mac Catalyst og Windows er kompileret. Appforløbet er kørt på Android-emulator; de øvrige platforme er kun buildkontrolleret.

## Vareliste og kilder

Alle værdier nedenfor gælder pr. 100 g som deklareret hos BilkaToGo. Protein, kulhydrat, fedt og kostfibre er i gram. Kildelinkene er BilkaToGos egne produkt-URL’er fra deres produktsitemap. EAN, varenummer, rå kildenavn og de oprettede Fitplete-id’er er gemt i [JSON-datagrundlaget](data/salling-oeko-bilkatogo-2026-11-13.json).

| Fødevare | kcal | Protein | Kulhydrat | Fedt | Kostfibre | Kilde |
|---|---:|---:|---:|---:|---:|---|
| Finvalsede havregryn øko (tørre) | 363 | 13 | 58 | 6,5 | 10 | [BilkaToGo 39411](https://www.bilkatogo.dk/produkt/salling-oeko-oekologisk-finvalsede-havregryn-1-kg/39411/) |
| Grovvalsede havregryn øko (tørre) | 363 | 13 | 58 | 6,5 | 10 | [BilkaToGo 40268](https://www.bilkatogo.dk/produkt/salling-oeko-oekologisk-grovvalsede-havegryn-1-kg/40268/) |
| Hakkede tomater øko (konserves) | 25 | 1,2 | 4 | 0,5 | - | [BilkaToGo 119482](https://www.bilkatogo.dk/produkt/salling-oeko-hakkede-tomater-oeko/119482/) |
| Tomatpuré i tube øko | 93 | 4,8 | 15 | 1 | - | [BilkaToGo 85444](https://www.bilkatogo.dk/produkt/salling-oeko-tomatpure-i-tube-oeko/85444/) |
| Kikærter øko (kogte, konserves) | 117 | 6,8 | 15 | 2,2 | 4,9 | [BilkaToGo 85491](https://www.bilkatogo.dk/produkt/salling-oeko-kikaerter-oeko/85491/) |
| Fuldkornsfusilli øko (tør) | 345 | 12 | 66 | 2 | - | [BilkaToGo 123006](https://www.bilkatogo.dk/produkt/salling-oeko-fusilli-m-fuldkorn-oeko/123006/) |
| Sorte bønner øko (kogte, konserves) | 103 | 7,5 | 15 | 0,6 | 3,9 | [BilkaToGo 85056](https://www.bilkatogo.dk/produkt/salling-oeko-sorte-boenner-oeko/85056/) |
| Røde kidneybønner øko (kogte, konserves) | 101 | 8,2 | 12 | 0,7 | 7 | [BilkaToGo 85492](https://www.bilkatogo.dk/produkt/salling-oeko-roede-kidneyboenner-oeko/85492/) |
| Majs øko (konserves) | 68 | 2,2 | 11 | 1,1 | - | [BilkaToGo 141655](https://www.bilkatogo.dk/produkt/salling-oeko-majs-oeko/141655/) |
| Fuldkornsspaghetti øko (tør) | 345 | 12 | 66 | 2 | 7,4 | [BilkaToGo 123207](https://www.bilkatogo.dk/produkt/salling-oeko-spaghetti-m-fuldkorn-oeko/123207/) |
| Spaghetti øko (tør) | 355 | 11 | 73 | 1,4 | - | [BilkaToGo 123011](https://www.bilkatogo.dk/produkt/salling-oeko-spaghetti-oeko/123011/) |
| Fusilli øko (tør) | 355 | 11 | 73 | 1,4 | - | [BilkaToGo 123260](https://www.bilkatogo.dk/produkt/salling-oeko-pasta-fusilli-oeko/123260/) |
| Basmatiris øko (tørre) | 355 | 9 | 77 | 1 | - | [BilkaToGo 41679](https://www.bilkatogo.dk/produkt/salling-oeko-oekologisk-basmatiris-1-kg/41679/) |
| Flåede tomater øko (konserves) | 22 | 1,2 | 3,8 | 0,5 | - | [BilkaToGo 116914](https://www.bilkatogo.dk/produkt/salling-oeko-flaaede-tomater-oeko/116914/) |
| Passata øko (690 g-variant) | 37 | 1,4 | 6,8 | 0 | - | [BilkaToGo 79808](https://www.bilkatogo.dk/produkt/salling-oeko-passata-oeko/79808/) |
| Røde splitlinser øko (tørre) | 389 | 24 | 63 | 2,2 | 11 | [BilkaToGo 93951](https://www.bilkatogo.dk/produkt/salling-oeko-roede-splitlinser-oeko/93951/) |
| Brune ris øko (tørre) | 358 | 9,5 | 69 | 2,9 | - | [BilkaToGo 43387](https://www.bilkatogo.dk/produkt/salling-oeko-oekologisk-bruneris-1-kg/43387/) |
| Belugalinser øko (kogte, konserves) | 97 | 7,7 | 13 | 0,5 | 4,6 | [BilkaToGo 174610](https://www.bilkatogo.dk/produkt/salling-oeko-belugalinser-oeko/174610/) |
| Bulgur øko (tør) | 342 | 11 | 67 | 1,5 | 9,6 | [BilkaToGo 93946](https://www.bilkatogo.dk/produkt/salling-oeko-bulgur-oeko/93946/) |
| Jasminris øko (tørre) | 355 | 8 | 78 | 1 | - | [BilkaToGo 43388](https://www.bilkatogo.dk/produkt/salling-oeko-oekologisk-jasminris-1-kg/43388/) |
| Fettuccine med spinat og 13% æg øko (frisk) | 279 | 9,7 | 53 | 2,5 | 2,9 | [BilkaToGo 185581](https://www.bilkatogo.dk/produkt/salling-oeko-fettuccine-m-spinat-13-aeg-oeko/185581/) |
| Pastasuppehorn øko (tørre) | 355 | 11 | 73 | 1,4 | - | [BilkaToGo 123018](https://www.bilkatogo.dk/produkt/salling-oeko-makaroni-suppehorn-pasta-oeko/123018/) |
| Grønne linser øko (kogte, konserves) | 93 | 5,6 | 14 | 0,5 | - | [BilkaToGo 87729](https://www.bilkatogo.dk/produkt/salling-oeko-groenne-linser-oeko/87729/) |
| Lumaconi øko (tør) | 355 | 11 | 73 | 1,4 | - | [BilkaToGo 123005](https://www.bilkatogo.dk/produkt/salling-oeko-pasta-lumaconi-oeko/123005/) |
| Penne øko (tør) | 355 | 11 | 73 | 1,4 | - | [BilkaToGo 123023](https://www.bilkatogo.dk/produkt/salling-oeko-pasta-penne-oeko/123023/) |
| Fuldkornspenne øko (tør) | 345 | 12 | 66 | 2 | 7,4 | [BilkaToGo 123021](https://www.bilkatogo.dk/produkt/salling-oeko-fuldkornspenne-oeko/123021/) |
| Baked beans øko (bønner i tomatsauce) | 96 | 4,8 | 15 | 0,6 | - | [BilkaToGo 96647](https://www.bilkatogo.dk/produkt/salling-oeko-baked-beans/96647/) |
| Lasagneplader øko (tørre) | 356 | 11 | 73 | 1,6 | - | [BilkaToGo 85282](https://www.bilkatogo.dk/produkt/salling-oeko-lasagneplader-oeko/85282/) |
| Røde kidneybønner i chilisauce øko | 109 | 5,6 | 19 | 0,5 | - | [BilkaToGo 85490](https://www.bilkatogo.dk/produkt/salling-oeko-roede-kidneyboenner-i-chilisauce-oeko/85490/) |
| Grødris øko (tørre) | 350 | 7,5 | 77 | 1,2 | - | [BilkaToGo 40469](https://www.bilkatogo.dk/produkt/salling-oeko-oekologisk-groedris-1-kg/40469/) |
| Passata øko (500 g-variant) | 25 | 1,3 | 3,8 | 0,5 | - | [BilkaToGo 189203](https://www.bilkatogo.dk/produkt/salling-oeko-passata-oeko/189203/) |
| Cannellinibønner øko (kogte, konserves) | 92 | 6,2 | 12 | 0,8 | - | [BilkaToGo 197917](https://www.bilkatogo.dk/produkt/salling-oeko-cannelliniboenner-oeko-255-g/197917/) |
| Parboiled ris øko (tørre) | 352 | 7,2 | 78 | 1,2 | - | [BilkaToGo 54520](https://www.bilkatogo.dk/produkt/salling-oeko-oekologisk-parboiled-ris-1-kg/54520/) |
| Fuldkornscouscous øko (tør) | 338 | 12 | 65 | 1,5 | 8 | [BilkaToGo 108746](https://www.bilkatogo.dk/produkt/salling-oeko-fuldkornscouscous-oeko/108746/) |
| Fuldkornsfettuccine med 5% æg øko (frisk) | 260 | 9,4 | 48 | 2,2 | 6 | [BilkaToGo 185582](https://www.bilkatogo.dk/produkt/salling-oeko-fuldkornsfettuccine-m-5-aeg-oeko/185582/) |
| Soltørrede tomater i olie øko | 497 | 5,1 | 20 | 43 | - | [BilkaToGo 162639](https://www.bilkatogo.dk/produkt/salling-oeko-soltoerrede-tomater-oeko/162639/) |
| Perlebyg øko (tør) | 330 | 10 | 62 | 1,2 | 16 | [BilkaToGo 93948](https://www.bilkatogo.dk/produkt/salling-oeko-perlebyg-oeko/93948/) |
| Grønne linser øko (tørre) | 347 | 22 | 54 | 1,5 | 11 | [BilkaToGo 108828](https://www.bilkatogo.dk/produkt/salling-oeko-groenne-linser-oeko/108828/) |
| Langkornede ris i kogepose øko (tørre) | 343 | 6,7 | 78 | 0,5 | - | [BilkaToGo 185707](https://www.bilkatogo.dk/produkt/salling-oeko-langkornede-ris-i-kogepose-oeko/185707/) |
| Borlottibønner øko (kogte, konserves) | 86 | 6,3 | 10 | 0,6 | - | [BilkaToGo 197918](https://www.bilkatogo.dk/produkt/salling-oeko-borlottiboenner-oeko-252-g/197918/) |
| Kartofler øko (kogte, glas) | 62 | 1,1 | 12 | 0,5 | - | [BilkaToGo 79359](https://www.bilkatogo.dk/produkt/salling-oeko-kartofler-oeko/79359/) |
| Kikærter øko (tørre) | 349 | 20 | 48 | 5,9 | 14 | [BilkaToGo 108839](https://www.bilkatogo.dk/produkt/salling-oeko-kikaerter-oeko/108839/) |
| Bønnemix øko (kogt, konserves) | 102 | 7,3 | 12 | 1,1 | 6,9 | [BilkaToGo 162640](https://www.bilkatogo.dk/produkt/salling-oeko-boennemix-oeko/162640/) |
| Perlespelt øko (tør) | 364 | 16 | 65 | 2,1 | 10 | [BilkaToGo 93949](https://www.bilkatogo.dk/produkt/salling-oeko-perlespelt-oeko/93949/) |
| Hvide bønner øko (tørre) | 333 | 23 | 60 | 0,9 | 15 | [BilkaToGo 93953](https://www.bilkatogo.dk/produkt/salling-oeko-hvide-boenner-oeko/93953/) |
| Tortelloni med spinat og ricotta øko (frisk) | 257 | 9,9 | 41 | 5,3 | - | [BilkaToGo 185570](https://www.bilkatogo.dk/produkt/salling-oeko-tortelloni-oeko/185570/) |
| Røde kidneybønner øko (tørre) | 337 | 23 | 61 | 1 | 15 | [BilkaToGo 105907](https://www.bilkatogo.dk/produkt/salling-oeko-roede-kidneyboenner-oeko/105907/) |
| Tortelloni med grøntsager og ost øko (frisk) | 265 | 8,7 | 37 | 8,6 | - | [BilkaToGo 185569](https://www.bilkatogo.dk/produkt/salling-oeko-tortelloni-m-groentsager-og-ost-oeko/185569/) |
| Kokosmælk øko (konserves) | 172 | 1,6 | 3 | 17 | - | [BilkaToGo 85363](https://www.bilkatogo.dk/produkt/salling-oeko-kokosmaelk-oeko/85363/) |
| Butter beans, limabønner øko (kogte, konserves) | 92 | 6,2 | 12 | 0,8 | - | [BilkaToGo 135319](https://www.bilkatogo.dk/produkt/salling-oeko-butter-beans-oeko/135319/) |
