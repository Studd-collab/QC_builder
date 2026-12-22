# QC Chart Builder som Windows-program

Det samme som appen, men som et program med eget vindue. Det kører uden internet, og data ligger i en fil på pc'en.

## Start programmet

Åbn mappen [`QC Chart Builder`](QC%20Chart%20Builder) og dobbeltklik på **QC Chart Builder.exe**.

- Der skal ikke installeres noget. Filerne i mappen skal blive sammen. Vil du flytte programmet, så flyt hele mappen.
- Genvej på skrivebordet: højreklik på **QC Chart Builder.exe** → *Vis flere indstillinger* → *Send til* → *Skrivebord (opret genvej)*.
- Programmet er ikke signeret. Windows kan derfor vise en advarsel om ukendt udgiver eller blokere det, især hvis filen er hentet fra nettet eller kommer fra en anden pc. Spørg IT-afdelingen, om det må bruges på arbejds-pc'en.
- Programmet bruger Microsoft Edge WebView2, som følger med Windows 11.

## Hvor er mine data?

I filen `qc-data.json` i mappen `QC Chart Builder` i din brugermappe, fx `C:\Users\dit-navn\QC Chart Builder\qc-data.json`. Stedet vises i programmet under **Indstillinger › Datafil**, og knappen **Åbn mappen** fører dig derhen.

Alt gemmes automatisk. Kan der ikke gemmes, viser programmet en rød bjælke, og det advarer, hvis du lukker imens. Data er kun på denne pc og deles ikke med andre.

## Sikkerhedskopi

- **Automatisk:** Programmet lægger en kopi pr. dag, det bruges, i mappen `Sikkerhedskopier` ved siden af datafilen og beholder de seneste 60. Der gemmes også en kopi, før data erstattes eller slettes samlet.
- **Selv:** Tryk på **Gem en sikkerhedskopi…** under *Indstillinger › Datafil*, og gem den et andet sted, fx på afdelingens drev. De automatiske kopier ligger på samme pc og hjælper ikke, hvis pc'en går i stykker.
- **Hent en kopi tilbage:** Tryk på **Indlæs data fra fil…** og vælg kopien. Den erstatter det, der er i programmet. Er datafilen beskadiget eller væk, tilbyder programmet selv den nyeste kopi ved start.

## Flyt data fra appen

Appen har ikke en knap til at gemme alle data i én fil.

- **Appen på claude.ai:** Bed Claude om at lave en overførselsfil med appens data. Tryk derefter på **Indlæs data fra fil…** i programmet og vælg filen.
- **`index.html` åbnet direkte i en browser:** Åbn [`Hent data fra browseren.html`](Hent%20data%20fra%20browseren.html) i den samme browser, tryk på **Gem data som fil**, og indlæs filen på samme måde. (Afprøvet i Edge.)

Appen og programmet har hver sine data. Det, du ændrer det ene sted, kommer ikke automatisk med det andet sted.

## Excel

**Generér Excel** gemmer `.xlsm`-filen direkte der, hvor du vælger. Den skal ikke pakkes ud af en zip-fil.

## Når appen er blevet ændret

Programmet bygges ud fra appens `index.html`, som ikke ændres. Luk programmet, og kør i mappen `QC_builder`:

```powershell
powershell -ExecutionPolicy Bypass -File program\byg.ps1
```

Datafilen bliver ikke rørt. Under *Indstillinger › Datafil* står, hvilken udgave af appen programmet er bygget fra.

| Fil | Indhold |
|---|---|
| `byg.ps1` | Bygger programmet. Bruger kun det, der følger med Windows, og filerne i `webview2` |
| `kilde/Program.cs` | Vinduet, datafilen, sikkerhedskopier og Gem/Åbn-vinduer |
| `kilde/bro.js` | Forbinder appen med datafilen og Gem-vinduet |
| `kilde/tilpasninger.json` | Tekster, der er anderledes i programmet end i appen. Ændres en af dem i appen, stopper byggeriet og siger hvilken |
| `webview2/` | Microsofts WebView2 SDK 1.0.4402.50 (fra nuget.org) med licens |

Til afprøvning kan programmet startes med en anden datamappe: `"QC Chart Builder.exe" --data C:\sti\til\testmappe`
