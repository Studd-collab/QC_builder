# QC Chart Builder

Et program til laboratoriets interne kvalitetskontrol (QC). Opsæt analytter med korttype og Westgard-regler, indtast dagens kørsel, se kontrolkort, før QC-log og gem det hele som en Excel-projektmappe.

Hele appen er én fil: [`index.html`](index.html).

**Brug appen:** https://claude.ai/artifact/X41AwP45yKkBcU4BvZo6TM
Her gemmes data i Claude og deles med dem, appen er delt med. Åbnes `index.html` direkte i en browser, gemmes data kun i den browser, og Excel-eksport er ikke tilgængelig.

## Funktioner

- **Mapper** – hvert laboratorium i afdelingen (analysegruppe, fx Porfyri) får sin egen mappe, og laboratoriets QC-analytter oprettes i mappen. Mapper kan have undermapper (fx Porfyri › Urin og Porfyri › Plasma), og en mappe kan flyttes ind i en anden. I *Generér Excel* vælger eller fravælger et flueben ved en mappe, undermappe eller opsætning alt, der ligger under den.
- **Flere analytter og niveauer** – én opsætning (fx ALA/PBG) kan rumme flere analytter og flere niveauer. Hver kombination har sit eget lot, middelværdi, SD og kontrolkort, mens korttype, bestemmelser og regler er fælles.
- **Analytter og regler** – korttype (Levey-Jennings, I – MR, X̄ – R, X̄ – S), 1–6 bestemmelser pr. kørsel, fast target eller grænser beregnet af de første N kørsler, og Westgard-reglerne 1-2s, 1-3s, 2-2s, R-4s, 4-1s og 10x sat til advarsel eller afvisning. Reglerne tjekker både kørslens middelværdi og hver enkelt bestemmelse (i rækkefølge, også på tværs af kørsler), så fx én bestemmelse på eller uden for ±3 SD afviser kørslen. Grænserne tæller med: et resultat på præcis ±3 SD (fx 7 med target 10 og SD 1) afvises, og præcis ±2 SD giver advarsel.
- **QC-input** – indtast resultaterne fra papirskemaet. Middel, z-score og regelkontrol opdateres, mens du taster. Resultaterne skal skrives med præcis det antal decimaler, der er valgt for analytten (Dec.). Med 1 decimal accepteres fx 9,0, men ikke 9 eller 9,05. Det samme gælder indtastningsvinduet i Excel. I Excel-cellerne afvises for mange decimaler, og cellen viser altid det valgte antal.
- **Regelbrud** – en dialog kræver kommentar, korrigerende handling og beslutning, som gemmes i QC-loggen.
- **Kontrolkort** – Levey-Jennings-kort plus range-, S- eller MR-kort og en resultattabel pr. analyt.
- **Oversigt** – status for alle analytter og regelbrud, der mangler logindførsel. I Excel viser oversigtsarket status for hver QC og har knappen til indtastning.
- **Importér** – CSV/TXT-eksport fra instrumentet. Kolonner og instrumentkoder (fx `QC1·GLU`) kobles til analytter.
- **Generér Excel** – vælg hvilke analytter der skal med, og om alle kørsler eller kun de seneste N skal med. Filen får oversigtsark, ét ark pr. analyt med formler og et Shewhart-kort pr. niveau, og QC-log.
- **Indtastning i Excel** – Excel-filen gemmes som `.xlsm` med knappen **Indtast QC-resultater** på hvert QC-ark og ved siden af titlen på oversigten. Knappen åbner et vindue (VBA-makro), hvor man vælger QC-opsætning (fx ALA/PBG), skriver dato, tid og initialer og pr. analyt og niveau bestemmelserne. Vinduet er kun til data; kommentarer skrives i QC-loggen (se nedenfor). Felterne farves grøn/gul/rød efter z-score, mens man skriver. **Gem** tjekker felterne og skriver kørslen i den næste tomme række på det rigtige ark, og bagefter vises status og Westgard-regler for hvert niveau. Niveauer uden tal springes over. Nye kørsler kan også skrives direkte i tabellen. Vinduet bygger sine felter ud fra det skjulte ark `QC_cfg`. Fravælg makroen i eksportvinduet for at få en almindelig `.xlsx`. Med makroen gemmes `.xlsm`-filen i en `.zip` sammen med en kort vejledning, fordi `.xlsm` ikke kan hentes direkte fra appen. Fjern blokeringen af zip-filen, før du pakker den ud: højreklik → Egenskaber → sæt flueben i *Fjern blokering*. Ellers kan makroerne ikke køre.
- **Valg i indtastningsvinduet** – vælg QC-opsætning eller **Alle**, og afgræns til én analyt og ét niveau. Tomme niveauer springes over, når der gemmes.
- **QC-log i Excel** – dobbeltklik på cellen i kolonnen *Kommentar* ud for en kørsel. Så åbner et vindue, hvor man skriver kommentar, korrigerende handling, beslutning (godkend/afvis) og initialer. Indførslen lægges i arket QC-log (arket oprettes, hvis det mangler), og kommentaren skrives i cellen. Giver en kørsel advarsel eller afvisning, når man gemmer med knappen, spørger vinduet, om man vil skrive i QC-loggen med det samme. *Uden log* på oversigten tæller advarsler og afvisninger uden kommentar.
- **Shewhart-ark i Excel** – hver analyt får sit eget ark, hvor alle niveauer står side om side (fx ALA niveau 1 og 2). Hvert niveau har lot, target, SD, range-grænse og ±2/3 SD øverst, og en tabel med dato, initialer, bestemmelserne, x̄, z-score for hver bestemmelse og range. z-scorerne farves grøn (≤ 2 SD), gul (2–3 SD) og rød (> 3 SD), og range farves rød, når den er over range-grænsen. Range-grænsen (største tilladte forskel mellem bestemmelserne i samme kørsel) skrives pr. analyt og niveau under Analytter og regler; uden en grænse farves range ikke.
- **Kontrolkort i Excel** – Levey-Jennings-kortene har farvede zoner, der følger reglerne: grøn inden for ±2 SD, gul fra 2 SD op til 3 SD (advarsel) og rød fra 3 SD og ud (afvis). Akselinjerne ligger på hver SD. Hver kørsel står over sit nummer som punkter (bestemmelser og x̄) uden linjer imellem. Kortene viser target, ±2 SD og ±3 SD fra start og har plads til 20 kørsler, så man kan se zonen for hvert punkt, også før der er data. Kortet bliver bredere, når der kommer flere kørsler. Advarsler og afvisninger markeres med gul og rød. Range vises kun i tabellen, farvet grøn eller rød efter range-grænsen. Kolonnebredderne tilpasses, så al tekst kan læses.

## Opdatering

Ændringer laves i `index.html` og lægges både her og i appen på claude.ai.
