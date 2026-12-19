# QC Chart Builder

Et program til laboratoriets interne kvalitetskontrol (QC). Opsæt analytter med korttype og Westgard-regler, indtast dagens kørsel, se kontrolkort, før QC-log og gem det hele som en Excel-projektmappe.

Hele appen er én fil: [`index.html`](index.html).

**Brug appen:** https://claude.ai/artifact/X41AwP45yKkBcU4BvZo6TM
Her gemmes data i Claude og deles med dem, appen er delt med. Åbnes `index.html` direkte i en browser, gemmes data kun i den browser, og Excel-eksport er ikke tilgængelig.

## Funktioner

- **Mapper** – hvert laboratorium i afdelingen (analysegruppe, fx Porfyri) får sin egen mappe, og laboratoriets QC-analytter oprettes i mappen.
- **Flere analytter og niveauer** – én opsætning (fx ALA/PBG) kan rumme flere analytter og flere niveauer. Hver kombination har sit eget lot, middelværdi, SD og kontrolkort, mens korttype, bestemmelser og regler er fælles.
- **Analytter og regler** – korttype (Levey-Jennings, I – MR, X̄ – R, X̄ – S), 1–6 bestemmelser pr. kørsel, fast target eller grænser beregnet af de første N kørsler, og Westgard-reglerne 1-2s, 1-3s, 2-2s, R-4s, 4-1s og 10x sat til advarsel eller afvisning.
- **QC-input** – indtast resultaterne fra papirskemaet. Middel, z-score og regelkontrol opdateres, mens du taster.
- **Regelbrud** – en dialog kræver kommentar, korrigerende handling og beslutning, som gemmes i QC-loggen.
- **Kontrolkort** – Levey-Jennings-kort plus range-, S- eller MR-kort og en resultattabel pr. analyt.
- **Oversigt** – status for alle analytter og regelbrud, der mangler logindførsel.
- **Importér** – CSV/TXT-eksport fra instrumentet. Kolonner og instrumentkoder (fx `QC1·GLU`) kobles til analytter.
- **Generér Excel** – vælg hvilke analytter der skal med, og om alle kørsler eller kun de seneste N skal med. Filen får oversigtsark, ét ark pr. analyt med formler og to kort, og QC-log.
- **Indtastning i Excel** – oversigtsarket har gule felter til nye kørsler (dato, initialer og resultater for alle QC'er). Resultaterne lægges automatisk ind i hvert QC-ark med middel, z-score og Westgard-regler, kontrolkortene vokser med, og oversigten opdateres. Kræver Excel 2010 eller nyere.

## Opdatering

Ændringer laves i `index.html` og lægges både her og i appen på claude.ai.
