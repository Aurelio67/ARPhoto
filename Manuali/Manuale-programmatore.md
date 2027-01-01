<div align="center">

<br><br>

<img src="immagini/logo.png" width="96" alt="ARPhoto">

# ARPhoto

## Manuale del programmatore

*Architettura, codice delle funzioni e processo di sviluppo*

<br>

**Versione 0.6.0** · Edizione di dicembre 2026<br>
Avalonia 12 · .NET 10 · C# 14

<br><br>

</div>

---

<div align="center">

*ARPhoto — Manuale del programmatore*<br>
Prima edizione, dicembre 2026<br>
Riferita alla versione 0.6.0 dell'applicazione

</div>

> [!IMPORTANT]
> **Questo manuale si aggiorna insieme al codice.** Ogni funzione nuova o cambiata aggiorna, nello stesso lavoro, questo manuale e il *Manuale dell'utente* (vedi [capitolo 13](#13-tenere-aggiornati-i-manuali)). Un manuale che descrive un codice che non c'è più è peggio di nessun manuale.

<div style="page-break-after: always;"></div>

## Indice

**Parte I — Fondamenta**
1. [Introduzione](#1-introduzione)
2. [Ambiente di sviluppo](#2-ambiente-di-sviluppo)
3. [Architettura](#3-architettura)

**Parte II — I meccanismi comuni**

4. [Il catalogo delle funzioni](#4-il-catalogo-delle-funzioni)
5. [Dall'input al comando](#5-dallinput-al-comando)
6. [Il multilingua](#6-il-multilingua)
7. [Il modello del documento](#7-il-modello-del-documento)
8. [Impostazioni, log e servizi](#8-impostazioni-log-e-servizi)

**Parte III — Le funzioni realizzate**

9. [Le funzioni, una per una](#9-le-funzioni-una-per-una)

**Parte IV — Il metodo**

10. [Il processo per realizzare una funzione](#10-il-processo-per-realizzare-una-funzione)
11. [Esempio completo: Mostra in Esplora file](#11-esempio-completo-mostra-in-esplora-file)
12. [Regole e stile del codice](#12-regole-e-stile-del-codice)
13. [Tenere aggiornati i manuali](#13-tenere-aggiornati-i-manuali)

**Appendici**
- [A. Mappa dei file](#appendice-a--mappa-dei-file)
- [B. Prefissi delle chiavi di traduzione](#appendice-b--prefissi-delle-chiavi-di-traduzione)
- [C. Insidie note di Avalonia e Dock](#appendice-c--insidie-note-di-avalonia-e-dock)
- [D. Cronologia delle edizioni](#appendice-d--cronologia-delle-edizioni)

<div style="page-break-after: always;"></div>

# Parte I — Fondamenta

## 1. Introduzione

ARPhoto è un editor di immagini desktop scritto in C# con **Avalonia 12** su **.NET 10**. Lo scopo è doppio: offrire gli strumenti di un editor professionale e ospitare funzioni personali create su misura.

Tre idee guidano tutto il codice:

1. **Il catalogo prima di tutto.** Ogni funzione esiste fin dall'inizio come voce del catalogo, con un ID stabile in stile comando (`file.new`, `view.zoomIn`, `tool.hand`). Menu, strumenti, scorciatoie e roadmap si generano da lì; realizzare una funzione vuol dire cambiarne lo stato e aggiungere il suo ramo di esecuzione.
2. **Una funzione per volta.** Si lavora seguendo la roadmap, una funzione per sessione, provando ogni volta l'app dal vivo.
3. **Nessun testo fisso.** Ogni testo visibile passa dal sistema multilingua.

Questo manuale spiega l'architettura, descrive il codice di ogni funzione realizzata con esempi e insegna il processo per aggiungerne di nuove.

### 1.1 A chi è rivolto

A chi deve modificare o estendere ARPhoto: si presume la conoscenza di C#, di XAML e del modello MVVM. Le particolarità di Avalonia 12, di Dock e di Skia che contano qui sono spiegate dove servono.

### 1.2 Convenzioni

- I percorsi dei file sono relativi alla radice del repository: [ARPhoto/Modello/Documento.cs](../ARPhoto/Modello/Documento.cs).
- Gli esempi di codice sono estratti dal sorgente; a volte sono accorciati, e i tagli sono segnati con `//...`.
- I riquadri **Regola** indicano obblighi del progetto, non consigli.

<div style="page-break-after: always;"></div>

## 2. Ambiente di sviluppo

### 2.1 Requisiti

| Strumento | Versione |
|---|---|
| .NET SDK | 10 |
| IDE | Visual Studio 2026 con l'estensione *Avalonia for Visual Studio* (anteprima XAML), oppure Rider |
| Git | Branch di lavoro `develop`, principale `master` |

### 2.2 Comandi

```powershell
dotnet build ARPhoto.sln
dotnet run --project ARPhoto
ARPhoto\bin\Debug\net10.0\ARPhoto.exe --esporta-lingua en
```

L'ultimo comando salva `Lingue\en.da-tradurre.json` con i testi che mancano alla lingua inglese e si chiude senza aprire la finestra: è il controllo da fare dopo aver aggiunto testi.

> [!NOTE]
> Non ci sono test automatici: dopo ogni modifica all'interfaccia si avvia l'app e si controlla la sua finestra.

**Pubblicare una versione** è automatico ([pubblica.yml](../.github/workflows/pubblica.yml), GitHub Actions):

1. si aggiorna `Version` in `ARPhoto.csproj`;
2. si scrivono le novità in due file, `Pacchetti/novita/<versione>.md` in italiano e `<versione>.en.md` in inglese, con le stesse voci: un elenco per chi usa ARPhoto, che compare nella finestra Aggiornamenti e nella pagina della versione. I nomi inglesi delle funzioni sono quelli di `Lingue/en.json`;
3. si fa il commit e lo si carica;
4. si crea e si carica l'etichetta con lo stesso numero:

```powershell
git tag v0.3.0
git push origin v0.3.0
```

L'etichetta fa partire tre lavori: ZIP per Windows, AppImage per Linux (con una prova dell'aggiornamento in uno schermo virtuale) e pubblicazione. La pagina è in inglese e poi in italiano: `Pacchetti/crea-pagina.sh <versione>` mette le novità nel modello `Pacchetti/pagina-versione.md`, che ha le stesse sezioni nelle due lingue. `Pacchetti/controlla-versione.sh` ferma tutto se il numero non è quello del progetto, se mancano le novità in una delle due lingue o se le voci non sono altrettante. Su `develop` lo stesso lavoro fa pacchetti e prove, senza pubblicare, quando cambiano `Pacchetti`, `Servizi/Aggiornamenti` o il lavoro stesso: conviene guardarne l'esito in *Actions* prima di caricare l'etichetta. Con l'etichetta un errore nella prova su Linux non ferma la pubblicazione. Appena pubblicata, la versione arriva a tutti quelli che hanno ARPhoto: prima si prova l'exe, salvataggi compresi.

> [!IMPORTANT]
> `AggiornamentiService` riconosce i file dalla fine del nome, `-win-x64.zip` e `-x86_64.AppImage`, e legge le novità dalle sezioni `## Novità` e `## What's new`. Le versioni fino alla 0.5.0 leggono solo la prima. Cambiandoli, chi ha già ARPhoto non si aggiorna più.

Gli stessi passi si possono fare a mano. **La versione da distribuire** è un solo `ARPhoto.exe` autonomo, con .NET incluso:

```powershell
dotnet publish ARPhoto/ARPhoto.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o Pubblicazione
```

Si pubblica da un clone pulito. Nello ZIP vanno `ARPhoto.exe`, `appsettings.json`, `LEGGIMI.txt` (da `Pacchetti/windows`), `LICENSE.txt` e la cartella `Licenze` (da `Pacchetti/Licenze`) con i testi delle librerie, compreso il contratto di `Semi.Avalonia.Dock`; i file `.pdb` no. Una libreria nuova o aggiornata richiede il suo testo in `Pacchetti/Licenze`.

**Per Linux** si distribuisce un AppImage, un file solo che si monta da sé in sola lettura. Si pubblica senza file unico (anche da Windows), poi su Linux o in un contenitore si lancia lo script:

```bash
dotnet publish ARPhoto/ARPhoto.csproj -c Release -r linux-x64 --self-contained true -p:DebugType=none -o pubblicazione
bash Pacchetti/linux/scarica-strumenti.sh strumenti
APPIMAGETOOL=./strumenti/appimagetool RUNTIME=./strumenti/runtime-x86_64 Pacchetti/linux/crea-appimage.sh pubblicazione licenze 0.3.0 .
```

`scarica-strumenti.sh` prende `appimagetool` e `runtime-x86_64` da `github.com/AppImage`, in versioni fisse e con l'impronta controllata. In un contenitore, dove FUSE manca, serve `APPIMAGE_EXTRACT_AND_RUN=1`. `licenze` contiene `LICENSE.txt` e la cartella `Licenze`, compresa la licenza del runtime di AppImage. Si prova su un Linux vero o in un contenitore con uno schermo virtuale.

Le differenze fra i due sistemi stanno in `Servizi/Sistema.cs`, da usare al posto delle chiamate dirette:

| Membro | Perché |
|---|---|
| `Percorsi` | Confronta i percorsi: su Linux maiuscole e minuscole contano |
| `CartellaUtente` | Cartella di ARPhoto fra quelle dell'utente, creata se manca (senza `~/.config` il percorso sarebbe vuoto) |
| `CartellaDati` | Dove stanno `Logs` e `Lingue`: accanto all'exe su Windows, `~/.local/share/ARPhoto` su Linux |
| `MostraNellaCartella` | `explorer.exe` su Windows; su Linux D-Bus (`FileManager1.ShowItems`) o, se nessuno risponde, `xdg-open` sulla cartella |

Su Linux la barra del titolo è quella del sistema: `MainWindow` toglie dalla sua il titolo e lo spazio dei pulsanti, e rimette il titolo solo a schermo intero. `Program.cs` rende assoluti i file della riga di comando prima di cambiare cartella corrente. Quando il sistema chiede di chiudere (`SIGTERM`), `App` chiude la finestra come con la X: con modifiche non salvate la domanda compare lo stesso.

### 2.3 Pacchetti

| Pacchetto | Uso |
|---|---|
| `Avalonia`, `Avalonia.Desktop`, `Avalonia.Fonts.Inter` 12.1 | Interfaccia |
| `Semi.Avalonia`, `Semi.Avalonia.ColorPicker`, `Semi.Avalonia.Dock` | Tema grafico |
| `Dock.Avalonia`, `Dock.Model.Mvvm` | Pannelli agganciabili e schede dei documenti |
| `Material.Icons.Avalonia` | Icone (`MaterialIconKind`) |
| `CommunityToolkit.Mvvm` | `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]` |
| `Microsoft.Extensions.Hosting` | Host .NET: configurazione e servizi |
| `Serilog.*` | Log su file e nel debugger |
| `MetadataExtractor` | Lettura di EXIF, JFIF, PNG, BMP (risoluzione) |
| SkiaSharp (con Avalonia) | Pixel, decodifica e codifica delle immagini |

Nel progetto i **binding compilati** sono attivi di default (`AvaloniaUseCompiledBindingsByDefault`): ogni View deve dichiarare `x:DataType`, e un binding sbagliato è un errore di compilazione.

<div style="page-break-after: always;"></div>

## 3. Architettura

### 3.1 Vista d'insieme

```mermaid
flowchart TB
   subgraph Avvio
      P[Program.Main] --> H[Host .NET<br>servizi, Serilog]
      P --> A[App]
   end
   A --> MW[MainWindow]
   MW -- DataContext --> VM[MainWindowViewModel]
   VM --> CAT[CatalogoFunzioni<br>CatalogoComandi]
   VM --> F[ARPhotoDockFactory]
   F --> DVM[DocumentoViewModel]
   F --> PVM[PannelloViewModel]
   DVM --> DOC[Modello: Documento, Livello]
   VM --> SRV[Servizi: LetturaImmagini,<br>SalvataggioImmagini, FileRecenti,<br>Miniature, Impostazioni]
   SRV --> DOC
   L[Lingua] -.testi.-> MW
   L -.testi.-> VM
   L -.testi.-> CAT
```

| Strato | Cartella | Responsabilità |
|---|---|---|
| **Modello** | `Modello/` | Il documento indipendente dall'interfaccia: pixel, livelli, misure. |
| **Servizi** | `Servizi/` | Lettura e scrittura dei file, impostazioni, recenti, miniature. Nessuna dipendenza dalle View. |
| **Catalogo** | `Catalogo/` | L'elenco di tutte le funzioni, con ID, fase, stato, icona e scorciatoia. |
| **ViewModel** | `ViewModels/` | Stato e logica dell'interfaccia; comunicano con le finestre attraverso **eventi**. |
| **View** | `Views/` | XAML e codice delle finestre: input del mouse e della tastiera, finestre di dialogo. |
| **Localizzazione** | `Localizzazione/` | Testi tradotti. |

### 3.2 L'avvio

[Program.cs](../ARPhoto/Program.cs) crea l'**Host .NET** con i servizi, avvia Serilog e poi Avalonia:

```csharp
private static IHost CreaHost(string[] args) => Host.CreateDefaultBuilder(args)
   .UseContentRoot(AppContext.BaseDirectory)
   .UseSerilog((context, configuration) => configuration.ReadFrom.Configuration(context.Configuration))
   .ConfigureServices(services =>
   {
      _ = services.AddSingleton<ImpostazioniService>();
      _ = services.AddSingleton<FileRecentiService>();
      _ = services.AddSingleton<AggiornamentiService>();
      _ = services.AddSingleton<AggiornamentiViewModel>();
      _ = services.AddSingleton<ARPhotoDockFactory>();
      _ = services.AddSingleton<MainWindowViewModel>();
   })
   .Build();
```

[App.axaml.cs](../ARPhoto/App.axaml.cs), in `OnFrameworkInitializationCompleted`:

1. intercetta gli errori dell'interfaccia (quelli interni di Dock non chiudono l'app);
2. imposta **lingua** e **tema** dell'ultima sessione (la prima volta: la lingua di Windows);
3. traduce i testi di Dock e li ritraduce a ogni cambio di lingua;
4. con `--esporta-lingua xx` salva i testi da tradurre e si chiude;
5. altrimenti crea `MainWindow` con il `MainWindowViewModel` preso dai servizi, e apre i file passati sulla riga di comando appena la finestra è pronta.

> [!NOTE]
> Il previewer XAML dell'IDE non passa da `Program.Main`: `App.Host` è nullo e non si crea nessuna finestra. Per questo le View prendono i dati di esempio da [Anteprima/DatiAnteprima.cs](../ARPhoto/Anteprima/DatiAnteprima.cs).

### 3.3 ViewModel e View: chi fa cosa

Il ViewModel non conosce le finestre. Quando serve una finestra di dialogo, alza un **evento** e la View risponde:

```csharp
//MainWindowViewModel.Salvataggio.cs
public event Func<RichiestaSalvataggio, Task<SceltaSalvataggio?>>? RichiestaFileDaSalvare;
public event Func<OpzioniFormato, Func<OpzioniFormato, byte[]>, Task<bool>>? RichiestaOpzioniFormato;
public event Func<DocumentoViewModel, bool, Task<RispostaChiusura>>? RichiestaConfermaChiusura;
```

| Evento | Finestra che lo gestisce |
|---|---|
| `Avviso` | Avviso a comparsa (titolo, testo) |
| `RichiestaFileDaAprire` | Scelta dei file di Windows |
| `RichiestaFileDaSalvare` | Salva con nome di Windows |
| `RichiestaOpzioniFormato` | `Views/OpzioniFormatoWindow` |
| `RichiestaConfermaChiusura` | `Views/DomandaChiusuraWindow` |
| `RichiestaNuovoDocumento` | `Views/NuovoDocumentoWindow` |
| `RichiestaColore` | `Views/SceltaColoreWindow` |
| `RichiestaChiusura` | Chiusura della finestra principale |

Così la logica (quando chiedere, cosa fare della risposta) resta nel ViewModel, e la View si limita a mostrare.

### 3.4 Il ViewLocator

[ViewLocator.cs](../ARPhoto/ViewLocator.cs) trova la View di un ViewModel **per convenzione di nome**:

```
ARPhoto.ViewModels.Documenti.DocumentoViewModel  →  ARPhoto.Views.Documenti.DocumentoView
ARPhoto.ViewModels.Pannelli.RoadmapViewModel     →  ARPhoto.Views.Pannelli.RoadmapView
```

Un pannello senza View propria usa `PannelloView`, che mostra descrizione, contenuti previsti e fase.

### 3.5 Pannelli e documenti: Dock

[ViewModels/Dock/ARPhotoDockFactory.cs](../ARPhoto/ViewModels/Dock/ARPhotoDockFactory.cs) costruisce l'area di lavoro *Essenziali*: documenti al centro, tre zone a destra (`DestraAlto`, `DestraMedio`, `DestraBasso`) e la colonna a scomparsa (`Laterale`). Ogni pannello ricorda la sua zona: chiuso e riaperto dal menu Finestra, torna lì.

```csharp
PannelloViewModel livelli = Pannello("livelli", "Livelli", MaterialIconKind.LayersOutline, ZonaBasso, 2,
   "Elenco dei livelli del documento: il cuore del fotoritocco.",
   "Miniatura, nome, visibilità, gruppi", "Filtro per tipo, metodo di fusione, opacità e riempimento", /*...*/);
```

La factory espone ciò che serve al resto dell'app: `DocumentoAttivo`, `Documenti`, `AggiungiDocumento`, `NuovoDocumento`, `TrovaDocumento`, `AttivaDocumento`, `Chiudi`, `MostraPannello`, `PannelloAperto` e l'evento `DocumentiCambiati`.

> [!IMPORTANT]
> **Regola.** I documenti si chiudono sempre con `MainWindowViewModel.ChiudiDocumenti`, che chiede delle modifiche non salvate; mai con `CloseDockable` diretto. I pannelli extra non vanno nella colonna laterale (pinnata e a scomparsa): `MostraPannello` li mette nella zona centrale di destra.

<div style="page-break-after: always;"></div>

# Parte II — I meccanismi comuni

## 4. Il catalogo delle funzioni

### 4.1 La classe Funzione

[Catalogo/Funzione.cs](../ARPhoto/Catalogo/Funzione.cs):

```csharp
public sealed class Funzione : ObservableObject
{
   public required string Id { get; init; }            //"file.new": comando e chiave di traduzione
   public required string TitoloBase { get; init; }    //Titolo italiano scritto nel catalogo
   public string Titolo => Lingua.Istanza.T(Id, TitoloBase);
   public string Percorso => string.Join(" › ", Gruppi.Select(g => g.Titolo));
   public MaterialIconKind? Icona { get; init; }
   public string? Scorciatoia { get; init; }           //Formato di Avalonia: "Ctrl+Shift+S"
   public int Fase { get; init; }
   public StatoFunzione Stato { get; set; }            //DaAnalizzare, InSviluppo, Completata
   //...
}
```

L'`Id` fa tre lavori: è il nome del comando, la chiave della traduzione del titolo e il riferimento stabile per scorciatoie, script e (nella fase 10) il server MCP.

### 4.2 Come si scrive il catalogo

[Catalogo/CatalogoFunzioni.cs](../ARPhoto/Catalogo/CatalogoFunzioni.cs) costruisce i menu con quattro piccoli costruttori:

| Costruttore | Produce |
|---|---|
| `F(id, titolo, fase, scorciatoia, icona, stato)` | Una funzione |
| `G(titolo, [icona], voci...)` | Un menu o sottomenu |
| `L(prefisso, fase, titoli...)` | Un elenco di funzioni della stessa fase, con l'ID ricavato dal titolo (`"-"` = separatore) |
| `S` | Un separatore |

```csharp
private static GruppoCatalogo MenuFile() => G("File",
   F("file.new", "Nuovo…", 2, "Ctrl+N", MaterialIconKind.FilePlusOutline, stato: StatoFunzione.Completata),
   F("file.open", "Apri…", 2, "Ctrl+O", MaterialIconKind.FolderOpenOutline, StatoFunzione.Completata),
   G(GruppoRecenti, MaterialIconKind.History, F("file.recent.clear", "Cancella elenco file recenti", 2, stato: StatoFunzione.Completata)),
   S,
   F("file.save", "Salva", 2, "Ctrl+S", MaterialIconKind.ContentSaveOutline, stato: StatoFunzione.Completata),
   F("file.revealInExplorer", "Mostra in Esplora file", 2),
   //...
```

Gli ID dei menu e dei sottomenu si calcolano dai titoli con `Slug` (senza accenti, in *camelCase*): **File › Esporta** diventa `menu.file.esporta`. Sono anche le loro chiavi di traduzione.

### 4.3 Menu, strumenti e comandi

| Elenco | Dove | Contenuto |
|---|---|---|
| `CatalogoFunzioni.Menu` | `CatalogoFunzioni.cs` | La barra dei menu |
| `CatalogoFunzioni.Strumenti` | `CatalogoFunzioni.cs` | I gruppi della barra degli strumenti (ID `tool.*`) |
| `CatalogoFunzioni.Comandi` | [CatalogoComandi.cs](../ARPhoto/Catalogo/CatalogoComandi.cs) | I comandi fuori dai menu: menu ☰ dei pannelli, tastiera, gesti, script |
| `CatalogoFunzioni.Tutte` | calcolato | Tutto, senza doppioni; `Trova(id)` cerca per ID |

> [!IMPORTANT]
> **Regola.** Un ID compare una volta sola. Se è già in un menu o tra gli strumenti, non va ripetuto in `CatalogoComandi`: il costruttore statico tiene la prima occorrenza.

### 4.4 Lo stato e il suo effetto

| Stato | Menu | Scelta |
|---|---|---|
| `DaAnalizzare`, `InSviluppo` | Suggerimento *Arriva con la Fase N* | Avviso "Non ancora realizzata" |
| `Completata` | Nessun suggerimento | Esegue il suo ramo |

Il pannello Roadmap (`ViewModels/Pannelli/RoadmapViewModel`) conta le funzioni per fase e stato direttamente dal catalogo.

Le opzioni delle finestre legate a una funzione futura usano `OpzioneElenco`, che si spegne da sola finché la funzione non è completata:

```csharp
public sealed class OpzioneElenco(string testo, string? idFunzione = null)
{
   public string Testo { get; } = testo;
   public bool Disponibile { get; } = idFunzione is null;
   public string? Suggerimento { get; } = NonRealizzata(idFunzione);   //"Non ancora realizzata: arriva con la Fase N"
}
```

<div style="page-break-after: always;"></div>

## 5. Dall'input al comando

### 5.1 Il percorso

```mermaid
sequenceDiagram
   participant U as Utente
   participant W as MainWindow
   participant VM as MainWindowViewModel
   participant P as Parte di area<br>(Vista, ModoSchermo...)
   U->>W: clic sul menu / Ctrl+S / tasto H
   W->>VM: EseguiCommand(funzione)
   VM->>P: EseguiModoSchermo / EseguiVista
   alt la parte gestisce l'ID
      P-->>VM: true
   else
      VM->>VM: switch (funzione.Id)
      VM-->>U: oppure avviso "Non ancora realizzata"
   end
```

### 5.2 Esegui

Il cuore è `MainWindowViewModel.Esegui` in [ViewModels/MainWindowViewModel.cs](../ARPhoto/ViewModels/MainWindowViewModel.cs):

```csharp
[RelayCommand]
private void Esegui(Funzione? funzione)
{
   if (funzione is null) { return; }

   Log.Debug("Comando {Comando}", funzione.Id);
   if (EseguiModoSchermo(funzione) || EseguiVista(funzione))
   {
      return;
   }

   switch (funzione.Id)
   {
      case "file.new":
         _ = NuovoConFinestra();
         return;
      case "file.save":
         _ = SalvaAttivo(conNome: false);
         return;
      //...
   }

   if (funzione.Id.StartsWith("window.panel.", StringComparison.Ordinal)) { /* mostra il pannello */ }
   if (funzione.Id.StartsWith("tool.", StringComparison.Ordinal)) { SelezionaVariante(funzione); return; }

   //Funzione ancora da realizzare: si dice quando arriva
   Avviso?.Invoke(funzione.Titolo, Lingua.Istanza.F("avviso.daRealizzare", funzione.FaseRoadmap.TitoloCompleto));
}
```

Ogni **area** ha il suo file parziale con un metodo `EseguiArea(Funzione) : bool` che restituisce `true` se l'ID è suo:

| File | Area |
|---|---|
| `MainWindowViewModel.cs` | File, Aiuto, Finestra, strumenti |
| `MainWindowViewModel.Vista.cs` | Zoom e spostamento della vista (`EseguiVista`) |
| `MainWindowViewModel.ModoSchermo.cs` | Modi schermo, Tab, colore del tavolo (`EseguiModoSchermo`) |
| `MainWindowViewModel.Nuovo.cs` | File › Nuovo |
| `MainWindowViewModel.Salvataggio.cs` | Salva, Salva con nome, chiusura |

### 5.3 I menu

`CostruisciMenu` trasforma il catalogo in `VoceMenu` (titolo, icona, scorciatoia, comando, suggerimento, spunta). Due gruppi si riempiono a parte: **Apri recenti** (`VociRecenti`) e **Lingua** (dalle lingue disponibili). Anche **Colore del livello** è una funzione sola con un sottomenu fatto a parte (§ 9.21). Prima di aprire un menu, `AggiornaSpunte` mette le spunte sui pannelli aperti, sulle barre visibili e sul modo schermo.

### 5.4 Le scorciatoie

[Views/MainWindow.axaml.cs](../ARPhoto/Views/MainWindow.axaml.cs) legge le scorciatoie dal catalogo con `Convertitori.ParseGesto` e le divide in due elenchi:

- **con modificatori o tasti funzione** (`Ctrl+S`, `F12`): valgono sempre;
- **tasti della vista senza modificatori** (`F`, `Tab`, `Esc`): valgono solo quando il fuoco non è in un campo di testo.

Le lettere singole degli strumenti passano da `TastoStrumento(tasto, shift)`: sceglie il gruppo con quel tasto e, con Shift, la variante successiva. La barra spaziatrice tenuta accende `ManoTemporanea`. I numeri senza modificatori, fuori dai campi di testo, vanno a `TastoPercento(cifra, riempimento)`: l'opacità, o il riempimento con Shift (§ 9.18). Shift con più o meno e Shift+Alt con una lettera cambiano il metodo di fusione (§ 9.25).

La barra `/` nel catalogo è `Divide`, il tasto del tastierino. `Corrisponde` accetta anche `Oem2`, che la scrive sulle tastiere americane: senza Ctrl solo se il tasto scrive davvero `/`, con Ctrl sempre, perché in quel caso il sistema non dice quale carattere sarebbe.

**I pannelli staccati.** Un pannello staccato sta in una finestra sua, `FinestraPannello`, e i tasti premuti lì non arrivano alla principale. All'apertura la finestra si fa ascoltare con `MainWindow.AscoltaTasti(finestra)`, che collega gli stessi gestori: scorciatoie, tasti della vista, lettere, numeri e barra spaziatrice. Per sapere se si sta scrivendo si guarda il fuoco della finestra che ha ricevuto il tasto (`SiStaScrivendo(sender)`), non quello della principale. Per lo stesso motivo gli stili dei menu a comparsa (`vociMenu`) stanno in `Styles/Stili.axaml` e non in `MainWindow.axaml`, e il carattere si copia dalla principale. La mano temporanea resta accesa quando si passa dal pannello al quadro con la barra spaziatrice premuta: `Deactivated` la spegne solo se non è attiva né la principale né un pannello staccato.

**Invio nelle finestre di dialogo.** Una casella, una scelta o un elenco a discesa con il fuoco userebbe Invio per cambiare o per aprirsi, invece di confermare. [Views/InvioConferma.cs](../ARPhoto/Views/InvioConferma.cs), attivato una volta da `App`, lo passa al pulsante predefinito: a una finestra nuova basta `IsDefault="True"` sul suo OK, senza altro codice. Con l'elenco aperto Invio resta suo e sceglie la voce.

<div style="page-break-after: always;"></div>

## 6. Il multilingua

### 6.1 Lingua

[Localizzazione/Lingua.cs](../ARPhoto/Localizzazione/Lingua.cs) è un singleton con i testi della lingua scelta, cambiabile mentre l'app è aperta:

```csharp
public string T(string chiave, string? predefinito = null) =>
   _testi.TryGetValue(chiave, out string? testo) ? testo
   : _italiano.TryGetValue(chiave, out string? italiano) ? italiano
   : predefinito ?? chiave;

public string F(string chiave, params object?[] valori) => string.Format(CultureInfo.CurrentCulture, T(chiave), valori);
```

Ordine di ricaduta: **lingua scelta → italiano → testo base nel codice**. I file sono JSON piatti (chiave → testo): quelli inclusi (`Lingue/it.json`, `Lingue/en.json`, risorse Avalonia) e quelli nella cartella `Lingue` di `Sistema.CartellaDati`, che hanno la precedenza.

### 6.2 Nello XAML e nel codice

```xml
<TextBlock Text="{loc:T home.benvenuto}" />
```

```csharp
Messaggio = Lingua.Istanza.T("salva.nienteDaSalvare", "Nessuna modifica da salvare");
Messaggio = Lingua.Istanza.F("salva.fatto", nomeFile);   //"salva.fatto": "Salvato {0}"
```

`TExtension` ([Localizzazione/TExtension.cs](../ARPhoto/Localizzazione/TExtension.cs)) crea un binding all'indicizzatore `Lingua.Istanza[chiave]`: quando la lingua cambia, `Lingua` avvisa `Item[]` e tutti i testi XAML si aggiornano. I testi calcolati nel codice si aggiornano ascoltando l'evento `Lingua.Istanza.Cambiata`.

### 6.3 Le chiavi per ID

Funzioni, menu, strumenti, pannelli e fasi non hanno chiavi scritte a mano: si traducono per ID (vedi [Appendice B](#appendice-b--prefissi-delle-chiavi-di-traduzione)). Per tradurre in inglese *File › Nuovo…* basta, in `en.json`:

```json
"file.new": "New…",
"menu.file": "File"
```

### 6.4 Controllare cosa manca

[Localizzazione/EsportaTesti.cs](../ARPhoto/Localizzazione/EsportaTesti.cs) raccoglie tutti i testi italiani (file, catalogo, pannelli, Dock, predefiniti) e salva in `Lingue\xx.da-tradurre.json` quelli che la lingua non ha. Lo si lancia con `--esporta-lingua en` o da **Aiuto › Esporta testi da tradurre**.

> [!IMPORTANT]
> **Regola.** Nessun testo visibile scritto fisso. Ogni testo nuovo va in `it.json` **e** in `en.json`; dopo, `--esporta-lingua en` non deve trovare niente di nuovo.

<div style="page-break-after: always;"></div>

## 7. Il modello del documento

### 7.1 Documento, stato e livelli

[Modello/Documento.cs](../ARPhoto/Modello/Documento.cs), [Modello/StatoDocumento.cs](../ARPhoto/Modello/StatoDocumento.cs) e [Modello/Livello.cs](../ARPhoto/Modello/Livello.cs) non sanno nulla dell'interfaccia.

Il contenuto del documento è uno **stato immutabile**: dimensioni, risoluzione, pila dei livelli e livelli selezionati. Un'operazione non cambia lo stato attuale, ne crea uno nuovo; i livelli che non tocca restano **gli stessi oggetti**, con le stesse bitmap. Così la cronologia tiene molti stati spendendo memoria solo per i pixel cambiati.

```csharp
public sealed class StatoDocumento
{
   public int Larghezza { get; }
   public int Altezza { get; }
   public double Risoluzione { get; }                     //Pixel per pollice
   public IReadOnlyList<Livello> Livelli { get; }         //Dal basso verso l'alto
   public IReadOnlyList<int> Selezionati { get; }         //Posti dei livelli selezionati, dal basso; anche nessuno
   public int IndiceAttivo { get; }                       //Il più alto dei selezionati, -1 = nessuno
   public StatoDocumento ConLivello(Livello livello);     //Uno stato nuovo con un livello in più, che diventa l'attivo
   public StatoDocumento ConLivelli(IReadOnlyList<Livello> livelli);   //Selezione agli stessi posti; o un indice, o più
   public StatoDocumento ConSelezionati(IEnumerable<int> indici);      //Stessi livelli, altra selezione
   public bool StessoContenuto(StatoDocumento? altro);    //Uguali a meno della selezione
   public SKBitmap Miniatura(int lato);                   //Per il pannello Cronologia
}

public sealed record Livello(string Nome, SKBitmap Pixel, bool Sfondo)
{
   public bool Visibile { get; init; } = true;
   public double Opacita { get; init; } = 1;
   public MetodoFusione Metodo { get; init; }             //Come si mescola con i livelli sotto
   public bool Ritaglio { get; init; }                    //Si vede solo dov'è il primo livello non ritagliato sotto
   public ColoreLivello Colore { get; init; }             //Etichetta nel pannello
   public long Collegamento { get; init; }                //Lo stesso numero dei livelli collegati, 0 = nessuno (§ 9.27)
   public MascheraLivello? Maschera { get; init; }        //Nasconde una parte del livello o del gruppo (§ 9.28)
   public FusioneAvanzata Avanzata { get; init; }         //Canali, foratura, Fondi se e le altre opzioni di fusione (§ 9.31)
   public EffettiLivello Effetti { get; init; }           //Sovrapposizione colore e gli altri effetti (§§ 9.32–9.39)
   public long Id { get; init; }                          //Riconosce il livello mentre cambia: resta con with
}

public sealed class Documento : IDisposable
{
   public StatoDocumento Stato { get; }                   //Si cambia solo con Esegui o dalla cronologia
   public Cronologia Cronologia { get; }
   public event Action? Cambiato;                         //Lo stato è cambiato (operazione, annulla, ripeti)
   public event Action? AttivoCambiato;                   //È cambiata solo la selezione dei livelli
   public int Larghezza => Stato.Larghezza;               //Larghezza, Altezza, Livelli... vengono dallo stato
   public string? Percorso { get; set; }                  //null per un documento nuovo mai salvato
   public bool Modificato { get; set; }                   //Con la cronologia: lo stato è diverso da quello salvato
   public void Esegui(string nome, string? idFunzione, Func<StatoDocumento, StatoDocumento> operazione,
      IReadOnlyList<int>? livelli = null, bool continua = false);   //livelli e continua: § 7.5, una riga per più modifiche di seguito
   public void SelezionaLivello(int indice);              //Nessuno stato nuovo, il documento non risulta modificato
   public void SelezionaLivelli(IEnumerable<int> indici); //Più livelli, o nessuno
   public void EseguiSenzaCronologia(Func<StatoDocumento, StatoDocumento> operazione);   //Cambia lo stato attuale senza una riga
}
```

> [!IMPORTANT]
> **Le bitmap di uno stato non si modificano mai sul posto**: le condividono altri stati e le istantanee. Un'operazione disegna su bitmap nuove (`StatoDocumento.NuovaBitmap`) e restituisce lo stato nuovo; la cronologia diventa proprietaria delle bitmap e libera quelle che nessuno usa più.

> [!NOTE]
> Tutti i pixel sono **BGRA a 8 bit con alfa premoltiplicato**: è il formato nativo di Skia e di `WriteableBitmap` su Windows, quindi non servono conversioni per mostrarli.

`Modificato` dopo l'avvio della cronologia non è più un campo: vale `!Stato.StessoContenuto(_salvato)`: conta il contenuto, non la selezione. Annullando fino allo stato salvato l'asterisco sparisce; impostandolo a `false` (al salvataggio) lo stato attuale diventa quello salvato.

### 7.2 Comporre l'immagine

`ComponiSu` disegna i livelli visibili, dal basso, con metodo di fusione, opacità e ritaglio: lo usano sia la vista sia il salvataggio. Il lavoro è in [Modello/Fusione.cs](../ARPhoto/Modello/Fusione.cs):

- `Componi` divide l'immagine in strisce di 256 righe composte in parallelo direttamente nella memoria del risultato (21 megapixel: circa 10-170 ms per due livelli, secondo il metodo).
- `Disegna` disegna la pila su una tela; con un rettangolo la riduce (miniature). Un livello non ritagliato e i ritagliati sopra di lui si uniscono in un gruppo (`SaveLayer`), che entra nell'immagine con metodo e opacità del fondo. Fondo nascosto: sparisce tutto il gruppo. I gruppi di livelli si compongono con la stessa funzione, un livello di annidamento alla volta (§ 9.26). La maschera di un livello o di un gruppo si applica qui (§ 9.28).
- Ogni metodo è una formula SkSL (`Formula`) su colori non premoltiplicati, `b` sotto e `s` sopra. `Fusore` la compila la prima volta in uno `SKBlender`, in due versioni: libera e ritagliata (l'alfa resta quella di sotto).
- I livelli con opzioni di fusione avanzate passano da [Fusione.Avanzata.cs](../ARPhoto/Modello/Fusione.Avanzata.cs) (§ 9.31).
- Il riempimento sotto il 100% ha formule sue per otto metodi (`FormulaRiempimento`, § 9.25); per gli altri si moltiplica con l'opacità.

```csharp
MetodoFusione.Moltiplica => "b * s",
MetodoFusione.LuceLineare => "b + 2.0 * meta(s) - 1.0",   //meta() porta il grigio 128 esattamente a metà
```

*Dissolvi* non è una formula sui colori: uno shader sceglie quali punti restano, sempre gli stessi nello stesso posto. I sorteggi sono quattro, che `casi` ricava da un calcolo solo, e un punto si vede se passa tutti quelli che lo riguardano:

| Numero | Che cosa sceglie |
| --- | --- |
| `x` | l'opacità dei livelli |
| `y` | il riempimento, gli effetti in *Dissolvi* (anche su un livello con un altro metodo) e la trasparenza che non dà la forma |
| `z` | la trasparenza e la maschera dei livelli |
| `w` | l'opacità, la trasparenza e la maschera di un gruppo, insieme |

Con un sorteggio solo un livello sparirebbe sotto un altro in *Dissolvi*: i suoi puntini cadrebbero tutti negli stessi posti. Un gruppo usa `w` solo se non ha effetti, ritagliati, foratura o soglie e il riempimento è a 100 (`ConSorteggioSuo`); altrimenti fa come un livello. Chi disegna a puntini passa a `Puntini` un `Sorteggio`; nei programmi della fusione avanzata `minimo` dice quanto deve valere la forma perché il punto si veda. Le soglie di *Fondi se* non partecipano ai sorteggi: velano i puntini già scelti (§ 9.31).

> Verificato su 932 documenti di prova con forme vere, per colore medio: tutti entro 4 su 255. Nei riquadri di colore pieno le quote dei puntini sono entro il 2,5% in 674 casi su 689; gli altri sono una traccia con una sfumatura semitrasparente e gruppi con canali esclusi o con la trasparenza che non dà la forma. A 21 megapixel tre livelli in *Dissolvi* costano 57 ms.
>
> Con *Fondi se* o una foratura, altri 816 documenti con forme vere (colore medio entro 2,1) e 1401 riquadri di colore pieno (quote e colori tutti giusti).

> [!IMPORTANT]
> Le formule sono state verificate con un documento di prova con i 27 metodi, liberi e ritagliati, con trasparenze diverse: lo scarto massimo dai valori attesi è di 3 su 255 (*Dissolvi* escluso, i puntini sono casuali). Dieci metodi sono stati verificati anche su tutte le coppie di grigi: massimo 1. Chi tocca una formula ripete la verifica.

### 7.3 Un documento nuovo

```csharp
//Sfondo bianco
Documento d = Documento.Nuovo(1920, 1080, 72, "Sfondo");
//Trasparente: niente Sfondo, un livello normale vuoto
Documento t = Documento.Nuovo(1920, 1080, 72, "Livello 1", SKColors.Transparent);
```

Se la memoria non basta (`GetPixels() == IntPtr.Zero`), `Nuovo` lancia `OutOfMemoryException`, che `MainWindowViewModel.Crea` trasforma in un avviso tradotto.

### 7.4 Misure e formati

- [Modello/Misure.cs](../ARPhoto/Modello/Misure.cs): conversioni fra pixel e unità di stampa (pollici, cm, mm, punti, pica) a una risoluzione, decimali da mostrare per unità, memoria di un livello, limiti (`LatoMassimo = 30000`, `MemoriaMassima = 2 GB`).
- [Modello/FormatoDocumento.cs](../ARPhoto/Modello/FormatoDocumento.cs): il `record` che descrive un documento nuovo (misure nell'unità, risoluzione, sfondo, colore personale). È anche quello che si salva nelle impostazioni.

```csharp
FormatoDocumento a5 = new() { Larghezza = 148, Altezza = 210, Unita = UnitaMisura.Millimetri, Risoluzione = 300 };
int px = a5.LarghezzaPixel;                 //1748
double cm = Misure.Converti(1748, UnitaMisura.Pixel, UnitaMisura.Centimetri, 300);   //14,8
```

### 7.5 La cronologia

[Modello/Cronologia.cs](../ARPhoto/Modello/Cronologia.cs) tiene per ogni documento gli **stati** (`StatoCronologia`: nome, ID della funzione, stato, ora, memoria nuova) e le **istantanee** (`Istantanea`: nome, stato, ora). `Selezionato` è la voce attuale, uno stato o un'istantanea.

| Membro | Cosa fa |
|---|---|
| `Avvia(primoStato, id, nomeIstantanea)` | Primo stato (*Apri*, *Nuovo*) e, se l'opzione è accesa, la prima istantanea |
| `Esegui(nome, id, nuovo)` | Registra uno stato: in modo lineare toglie prima quelli dopo l'attuale; poi limiti e pulizia |
| `ChiudiRiga()` | La prossima operazione avrà una riga sua, anche se potrebbe continuare l'ultima |
| `VaiA(voce)` | Porta il documento a uno stato o a un'istantanea |
| `Annulla()`, `Ripeti()`, `AlternaUltimo()` | Passo indietro, avanti, alternanza fra gli ultimi due (`PuoAnnullare`, `NomeDaAnnullare`...) |
| `NuovaIstantanea(nome, origine, da)` | Istantanea del documento intero, dei livelli uniti o del livello attivo (`OrigineIstantanea`) |
| `Elimina(voce)`, `Cancella()`, `Svuota()` | Elimina una voce (in modo lineare anche quelle dopo); cancella gli stati lasciando l'attuale (annullabile); svuota senza ritorno (*Elimina dalla memoria*) |
| `ApplicaLimiti()` | Rispetta numero di stati e memoria dopo un cambio delle opzioni |
| `Cambiata` | Evento per il pannello e i menu |

Le opzioni sono statiche (`Cronologia.Opzioni`, una `OpzioniCronologia` presa dalle impostazioni): valgono per tutti i documenti. I limiti tolgono gli stati più vecchi, mai l'attuale né le istantanee; `MemoriaMassimaMB = 0` vuol dire automatica (un quarto della memoria del computer, almeno 512 MB).

**Una riga per più modifiche di seguito:** un'operazione che dice su quali `livelli` lavora può essere continuata. La successiva, con `continua: true`, cambia quella riga invece di aggiungerne una, se è della stessa funzione sugli stessi livelli e in mezzo non c'è stato altro (un'operazione, Annulla, un'istantanea). La riga dello stato salvato non si cambia mai, perché ci si deve poter tornare. Oggi la usa l'opacità (§ 9.18).

**La pulizia delle bitmap** (`Libera`) è un conteggio per raggiungibilità: si segnano le bitmap usate dallo stato del documento, dagli stati e dalle istantanee, e si liberano tutte le altre fra quelle che la cronologia conosce. Una bitmap condivisa da più stati si libera solo quando sparisce l'ultimo.

> [!NOTE]
> Il modello non dipende da Avalonia: i nomi tradotti (*Istantanea 1*) arrivano da `Cronologia.Testo`, una `Func<string, string, string>` che l'interfaccia imposta a `Lingua.Istanza.T`.

<div style="page-break-after: always;"></div>

## 8. Impostazioni, log e servizi

### 8.1 ImpostazioniService

[Servizi/ImpostazioniService.cs](../ARPhoto/Servizi/ImpostazioniService.cs) legge e scrive `%APPDATA%\ARPhoto\impostazioni.json` (gli enum come testo, grazie a `JsonStringEnumConverter`). Un file illeggibile non blocca l'app: si riparte dalle impostazioni predefinite, si scrive un avviso nel log e il file resta in una copia, `impostazioni.illeggibili.json`, perché il salvataggio successivo ci scriverebbe sopra.

| Proprietà | Contenuto |
|---|---|
| `Lingua`, `TemaScuro` | Lingua (vuota = di Windows) e tema |
| `ModoSchermo`, `ColoriTavolo`, `ColoriTavoloPersonali` | Modo schermo e colore del tavolo per ogni modo |
| `UltimaCartella` | Da dove ripartono Apri e Salva con nome |
| `OpzioniFormati` | Le ultime opzioni scelte per ogni formato di salvataggio (chiave → valore) |
| `UltimoNuovo`, `FormatiRecenti`, `PredefinitiPersonali`, `PreferitiNuovo` | Finestra Nuovo |
| `Recenti` | File recenti con l'ora di apertura |

Per aggiungere un'impostazione: una proprietà con valore predefinito in `Impostazioni`, poi `_impostazioni.Impostazioni.X = ...; _impostazioni.Salva();` dove cambia.

### 8.2 Log

Serilog è configurato da `appsettings.json`; i file vanno in `Logs`, nella cartella `Sistema.CartellaDati`. Si usa la classe statica `Log` con modelli di messaggio, mai con stringhe interpolate:

```csharp
Log.Information("Aperto {File} ({Larghezza} × {Altezza})", percorso, documento.Larghezza, documento.Altezza);
Log.Warning(ex, "Non salvato {File}", percorso);
```

### 8.3 Lavori lunghi

Leggere e scrivere immagini si fa **fuori dal thread dell'interfaccia**, con `Task.Run`, e il risultato torna al ViewModel con `await`:

```csharp
Documento documento = await Task.Run(() => LetturaImmagini.Leggi(percorso));
await Task.Run(() => SalvataggioImmagini.Salva(documento.Documento, percorso, scritto, qualita));
```

### 8.4 Gli errori

I servizi lanciano eccezioni proprie con il **messaggio già tradotto** (`ImmagineNonLeggibileException`, `ImmagineNonSalvataException`); il ViewModel le cattura e le mostra con `Avviso`. Le eccezioni di sistema (`IOException`, `UnauthorizedAccessException`, `OutOfMemoryException`…) si convertono nel servizio, con un testo che spiega all'utente cosa è successo.

<div style="page-break-after: always;"></div>

# Parte III — Le funzioni realizzate

## 9. Le funzioni, una per una

Per ogni funzione: gli ID del catalogo, i file coinvolti, come funziona e un esempio di codice. L'ordine segue la storia del progetto.

### 9.1 Telaio dell'app (fase 0)

**ID:** `file.close`, `file.closeAll`, `file.closeOthers`, `file.exit`, `help.home`, `help.roadmap`, `help.about`, `help.exportLanguage`, `view.theme`, `window.options`, `window.tools`, `window.workspace.*`, `window.panel.*`.

**File:** `Views/MainWindow.axaml(.cs)`, `ViewModels/MainWindowViewModel.cs`, `ViewModels/Dock/ARPhotoDockFactory.cs`, `Views/HomeView.axaml`, `ViewModels/Pannelli/*`, `Views/Pannelli/*`, `Styles/*`.

- La finestra ha la **barra del titolo disegnata da ARPhoto**, con il menu dentro. Avalonia 12 disegna il proprio titolo sopra il menu: è nascosto con uno stile su `WindowDrawnDecorations` in `Styles/Stili.axaml`.
- Per trascinare la finestra, la barra ha `chrome:WindowDecorationProperties.ElementRole="TitleBar"`; i controlli che ci stanno sopra (menu, pulsanti) hanno `ElementRole="User"`, altrimenti non ricevono i clic.
- La **Home** (`HomeVisibile`) copre l'area di lavoro all'avvio e quando si chiude l'ultimo documento.
- Il **tema** si alterna con `Application.RequestedThemeVariant` e si salva in `TemaScuro`.

```xml
<!--  Schema semplificato: la barra del titolo trascina la finestra, il menu sopra riceve i clic  -->
<Border chrome:WindowDecorationProperties.ElementRole="TitleBar">
   <Menu chrome:WindowDecorationProperties.ElementRole="User" ItemsSource="{Binding Menu}" />
</Border>
```

### 9.2 Vista › Modo schermo (fase 0)

**ID:** `view.screenMode.standard`, `.fullWithMenu`, `.full`, `.next` (F), `.previous` (Shift+F), `.exit` (Esc), `view.togglePanels` (Tab), `view.pasteboard.*`.

**File:** `ViewModels/MainWindowViewModel.ModoSchermo.cs`, enum `Enums/ModoSchermo.cs` e `Enums/ColoreTavolo.cs`.

Lo stato è fatto di due valori: `ModoSchermo` e `PannelliInvertiti` (il Tab). Tutto ciò che si vede ne deriva con proprietà calcolate:

```csharp
public bool SoloDocumento => (ModoSchermo == ModoSchermo.Intero) != PannelliInvertiti;
public bool BarraOpzioniMostrata => OpzioniVisibili && !SoloDocumento;
public bool SchedeNascoste => ModoSchermo == ModoSchermo.InteroConMenu && _factory.NumeroDocumenti == 1;
```

Il colore del tavolo si salva **per modo**; la finestra lo applica sostituendo la risorsa `SfondoTavolo` (`ColoreTavoloAttuale`, null = colore del tema). Il pulsante a doppia freccia di Avalonia 12 metteva la finestra a schermo intero da sé: `MainWindow.OnPropertyChanged` su `WindowState` chiama `FinestraASchermoIntero`, che riallinea il modo.

### 9.3 File › Apri… (fase 2)

**ID:** `file.open`.

**File:** `Servizi/LetturaImmagini.cs`, `MainWindowViewModel.ApriFile`, `MainWindow.axaml.cs` (finestra di scelta, trascinamento).

```mermaid
flowchart LR
   A[ApriFile percorsi] --> B{già aperto?}
   B -- sì --> C[AttivaDocumento]
   B -- no --> D[Task.Run LetturaImmagini.Leggi]
   D --> E[SKCodec decodifica BGRA]
   E --> F{orientamento EXIF?}
   F -- sì --> G[Raddrizza, Modificato = true]
   F -- no --> H[LeggiRisoluzione]
   G --> H --> I[Documento + Livello]
   I --> J[AggiungiDocumento, recenti]
   D -- errore --> K[elenco errori → un solo avviso]
```

Punti chiave di `LetturaImmagini.Leggi`:

```csharp
bool conAlfa = origine.AlphaType != SKAlphaType.Opaque;
SKImageInfo formato = new(origine.Width, origine.Height, SKColorType.Bgra8888, conAlfa ? SKAlphaType.Premul : SKAlphaType.Opaque);
//...
string nome = conAlfa ? Lingua.Istanza.F("livello.nome", 1) : Lingua.Istanza.T("livello.sfondo", "Sfondo");
Documento documento = new(pixel.Width, pixel.Height, LeggiRisoluzione(percorso))
{
   Percorso = Path.GetFullPath(percorso),
   Modificato = raddrizzata
};
documento.AggiungiLivello(new Livello(nome, pixel, sfondo: !conAlfa));
```

- `Raddrizza` usa una matrice per ognuno degli otto orientamenti EXIF.
- `LeggiRisoluzione` prova nell'ordine EXIF, JFIF, PNG (pHYs), BMP; altrimenti 72 ppi. I valori in pixel per metro si arrotondano a un decimale (150 ppi = 5906 ppm = 150,01 ppi).
- Formati: `LetturaImmagini.Formati` (PNG, JPEG, BMP, GIF, WebP), usato anche per i filtri della finestra Apri.

### 9.4 File › Apri recenti e Recenti della Home (fase 2)

**ID:** `file.recent.clear`, `file.recent.open`, `file.recent.showInFolder`, `file.recent.remove`.

**File:** `Servizi/FileRecentiService.cs`, `Servizi/MiniatureService.cs`, `ViewModels/RecenteViewModel.cs`, `MainWindowViewModel.VociRecenti`.

- `FileRecentiService` tiene al massimo 20 file (`Massimo`), il più recente per primo, e alza `Cambiato`. `MainWindowViewModel.AggiornaRecenti` riallinea le schede della Home **riusando** quelle che hanno già la miniatura.
- `MiniatureService.Miniatura(percorso)` produce un PNG di 320 px in `%LOCALAPPDATA%\ARPhoto\Miniature`, con il nome ricavato dal percorso e rifatto se il file è cambiato. Usa `LetturaImmagini.LeggiRimpicciolita`, che decodifica i JPG già ridotti (molto più veloce). `TieniSolo` cancella le miniature dei file usciti dall'elenco.
- Nel sottomenu i nomi con il trattino basso vanno raddoppiati, altrimenti diventano tasti di accesso:

```csharp
string nome = Path.GetFileName(percorso).Replace("_", "__", StringComparison.Ordinal);
Titolo = (i < 10 ? "_" : string.Empty) + i.ToString(CultureInfo.InvariantCulture) + "  " + nome,
```

### 9.5 Vista › Zoom e spostamento (fase 2)

**ID:** `view.zoomIn`, `view.zoomOut`, `view.zoomInKeypad`, `view.zoomOutKeypad`, `view.fitOnScreen`, `view.fillScreen`, `view.actualPixels`, `view.zoom200`, `view.printSize`, `view.panTemporary`, `view.panMiddleButton`, `view.zoomWheel`, `view.setZoom`, `tool.hand`, `tool.zoom`.

**File:** `ViewModels/Documenti/DocumentoViewModel.cs`, `Views/Documenti/DocumentoView.axaml(.cs)`, `Views/Documenti/CursoriVista.cs`, `ViewModels/MainWindowViewModel.Vista.cs`.

**Il modello della vista.** La vista è descritta da due cose: lo **zoom** e il **punto del documento che sta al centro del tavolo** (`CentroX`, `CentroY`). Non dipende dalla finestra: la View comunica spazio e scala dello schermo con `ImpostaVista`, e tutto il resto si calcola.

```csharp
public double Fattore => Zoom / _scala;                                   //DIP per pixel del documento
public double SinistraVista => AlPixel(_vista.Width / 2 - CentroX * Fattore);
public double AltoVista => AlPixel(_vista.Height / 2 - CentroY * Fattore);
```

Al 100% un pixel del documento è un pixel **fisico** dello schermo (per questo si divide per la scala), e l'angolo del quadro è allineato ai pixel perché resti nitido.

**Zoom tenendo fermo un punto.**

```csharp
public void ImpostaZoom(double zoom, Point? punto = null)
{
   zoom = Math.Clamp(zoom, ZoomMinimo, ZoomMassimo);
   Point p = punto ?? new Point(_vista.Width / 2, _vista.Height / 2);

   //Il punto del documento sotto p resta sotto p anche dopo lo zoom
   double fattoreNuovo = zoom / _scala;
   double docX = CentroX + (p.X - _vista.Width / 2) / Fattore;
   double docY = CentroY + (p.Y - _vista.Height / 2) / Fattore;
   CentroX = docX - (p.X - _vista.Width / 2) / fattoreNuovo;
   CentroY = docY - (p.Y - _vista.Height / 2) / fattoreNuovo;
   Zoom = zoom;
   Limita();
   NotificaVista();
}
```

**Passi.** `PassiZoom` va da 0,01 a 64; `PassoZoom` cerca il passo successivo con un margine dell'uno per mille, così da 76,92% (adatta) si va a 100% e da 100% a 150%.

**Limiti.** `Limita` tiene in vista almeno `ParteSempreInVista` (100 punti) del quadro per lato.

**Barre di scorrimento.** Il valore della barra è calcolato dal centro; quando il massimo cambia, Avalonia taglia il valore e lo rimanda indietro: mentre si avvisano i cambi, `_avvisando` fa ignorare quei ritorni. Inoltre si avvisano **prima** i massimi e **poi** le posizioni.

**Input.** `DocumentoView` gestisce rotellina (scorre, Shift orizzontale, Ctrl/Alt zoom sotto il puntatore, frazioni del touchpad = zoom continuo), trascinamento con la Mano, barra spaziatrice o tasto centrale, e lo strumento Zoom (clic = passo, trascinamento = zoom continuo). I cursori sono disegnati dalle icone in `CursoriVista`.

**Barra di stato.** `ImpostaZoomDaTesto` applica il valore scritto (`DocumentoViewModel.LeggiZoom` accetta "150", "66,7 %", "200%" nella cultura corrente o invariante); `VociZoom` costruisce il menu degli zoom pronti dal catalogo.

### 9.6 File › Salva e Salva con nome (fase 2)

**ID:** `file.save`, `file.saveAs`; per le opzioni non ancora realizzate `file.format.tiffLayers` e `file.format.pdfAdvanced` (gruppo *Formati di file* in `CatalogoComandi`), oltre a funzioni già nel catalogo (`file.info`, `edit.colorSettings`, `file.print`, `tool.pen`, `tools.defaultColors`, `image.mode.bitmap`, `image.mode.coloreIndicizzato`, `image.mode.tabellaColori`, `file.automate.batch`, `file.import.pdf`).

**File:**

| File | Cosa fa |
|---|---|
| `Enums/FormatoSalvataggio.cs` | I 21 formati |
| `Servizi/SalvataggioImmagini.cs` | `FormatoFile` (chiave, estensioni, opzioni, scrittura) e l'elenco `Formati` nell'ordine del menu; `FormatoDa`, `Salva` (file temporaneo poi spostato), `Codifica` (in memoria, anche per la stima del peso) |
| `Servizi/Salvataggio/OpzioniFormato.cs` | Il modello generico delle opzioni: `OpzioneScelta` (con `VoceScelta`), `OpzioneCasella`, `OpzioneTesto`, `OpzioneNumero` (livelli, campo, cursore), `GruppoOpzioni`, `OpzioniFormato` (avviso, `Valori`, `Applica`, `Istantanea`) |
| `Servizi/Salvataggio/Opz.cs` | Scorciatoie per costruirle: `Scelta`, `Elenco`, `Casella`, `Qualita`, `Compressione`, `Mascherino`, `Metadati`, `Velocita` |
| `Servizi/Salvataggio/ImmagineDaSalvare.cs` | I livelli uniti una volta sola in RGBA non premoltiplicato, con `Rgb(fondo)`, `Rgba4`, `Magick`, `Ridotta` |
| `Servizi/Salvataggio/FormatoPng.cs` | PNG scritto in proprio e in parallelo: filtro adattivo riga per riga, compressione a blocchi di 2 MB cuciti in un solo flusso zlib, Adam7 |
| `Servizi/Salvataggio/FormatiMagick.cs` | JPEG, MPO, JPS, WebP, TIFF, JPEG 2000, JPEG XL, AVIF con Magick.NET |
| `Servizi/Salvataggio/FormatiSemplici.cs` | BMP, Targa, PCX, PNM/PAM/PFM, Pixar, Scitex CT, IFF scritti byte per byte |
| `Servizi/Salvataggio/FormatoGif.cs`, `FormatoPsd.cs`, `FormatoEps.cs`, `FormatoPdf.cs` | GIF (tavolozze, retinature, LZW propri), PSD/PSB a livelli, EPS (PostScript livello 2, anteprima TIFF), PDF (scrittore proprio, SMask, miniatura) |
| `Views/OpzioniFormatoWindow` | La finestra generica: un DataTemplate per tipo di opzione, il peso stimato |
| `ViewModels/MainWindowViewModel.Salvataggio.cs` | Il flusso |

**Il flusso** (`MainWindowViewModel.Salva`):

1. Se il documento viene da un file in un formato scrivibile e non si è chiesto *con nome*, si riscrive lo stesso file; altrimenti si chiede il file con `RichiestaFileDaSalvare` (vince l'estensione scritta).
2. In `Task.Run` si uniscono i livelli (`ImmagineDaSalvare.Da`) e si creano le opzioni del formato.
3. Le opzioni prendono i valori salvati (`Impostazioni.OpzioniFormati[formato]`, tranne quelle legate a funzioni non realizzate) e si mostrano con `RichiestaOpzioniFormato`; confermando, si salvano i nuovi valori.
4. Si scrive con una `Istantanea()` delle opzioni, fuori dal thread dell'interfaccia; un errore diventa un avviso e `Salva` restituisce `false`.
5. `documento.SalvatoIn(percorso)` aggiorna nome, percorso e asterisco; il file va nei recenti. Per il PDF con *Apri dopo* il file si apre col programma predefinito.

**Un formato nuovo** si aggiunge con una voce in `SalvataggioImmagini.Formati`:

```csharp
new() { Formato = FormatoSalvataggio.Targa, Chiave = "targa", NomeBase = "Targa", Estensioni = ["tga", "vda", "icb", "vst"],
   Opzioni = FormatiSemplici.OpzioniTarga, Scrivi = FormatiSemplici.ScriviTarga },
```

e le sue opzioni con le scorciatoie di `Opz` (le chiavi dei testi hanno il prefisso `formati.`):

```csharp
public static OpzioniFormato OpzioniTarga(ImmagineDaSalvare immagine, string percorso) => new("Targa",
[
   new(T("tga.risoluzione", "Bit per pixel"),
      Scelta("bit", T("tga.risoluzione", "Bit per pixel"), immagine.Trasparente ? "32" : "24",
         V("16", "tga.16", "16 bit/pixel (5 bit per canale)"),
         V("24", "tga.24", "24 bit/pixel"),
         V("32", "tga.32", "32 bit/pixel (con trasparenza)")),
      Casella("rle", T("bmp.rle", "Comprimi (RLE)"), false))
]);
```

Lo scrittore riceve l'immagine e un'istantanea delle opzioni (`null` per i formati senza finestra) e restituisce i byte del file: `opzioni?.Scelta("bit")`, `opzioni?.Casella("rle")`.

Un'opzione o una voce che aspetta un'altra funzione si lega al suo ID (`Funzione = "file.info"`, o il terzo argomento di `V`): resta spenta con il suggerimento *Non ancora realizzata* e si accende da sola quando la funzione diventa `Completata`. `AttivaSe` spegne un'opzione secondo le altre (la qualità solo con la compressione JPEG, BigTIFF solo senza piramide).

**Il peso stimato:** la finestra chiama `SalvataggioImmagini.Codifica` con un'istantanea delle opzioni 300 ms dopo l'ultimo cambio, una codifica alla volta.

> [!NOTE]
> Magick.NET (pacchetto `Magick.NET-Q8-AnyCPU`, che comprende le librerie native di Windows e Linux) serve solo per i formati che Skia non scrive. Insidie: `Interlace` si imposta su `Settings`; la quantizzazione in Lab lascia i pixel in Lab (poi `ColorSpace = sRGB`); la qualità del JPEG 2000 è in decibel (`DecibelJpeg2000`); lo zlib al livello 9 del PNG è lentissimo sulle immagini grandi (≈70 s su 21 megapixel): per questo il PNG ha uno scrittore proprio.

### 9.7 Chiusura con le modifiche non salvate (fase 2)

**File:** `MainWindowViewModel.Salvataggio.cs` (`ChiudiDocumenti`, `ChiudiPerUscire`), `DocumentoViewModel.OnClose`, `Views/DomandaChiusuraWindow`, `MainWindow.OnClosing`, `Enums/RispostaChiusura.cs`.

La crocetta della scheda passa da Dock, che chiede a `OnClose` se si può chiudere. Se ci sono modifiche, la chiusura si **ferma** e si rimanda al ViewModel:

```csharp
public override bool OnClose()
{
   if (Documento.Modificato && !ChiusuraConfermata && ChiusuraDaConfermare is not null)
   {
      ChiusuraDaConfermare(this);     //→ factory → MainWindowViewModel.ChiudiDocumenti([this])
      return false;
   }

   return base.OnClose();
}
```

`ChiudiDocumenti` chiede un documento alla volta (portandolo in primo piano), rispetta Annulla, Salva (se il salvataggio fallisce si ferma), Non salvare e Non salvare nessuno; poi imposta `ChiusuraConfermata = true` e chiude. `_chiusuraInCorso` impedisce due domande insieme. Alla chiusura dell'app, `MainWindow.OnClosing` ferma la chiusura, chiama `ChiudiPerUscire` e, se va a buon fine, richiude.

### 9.8 File › Nuovo… (fase 2)

**ID:** `file.new`.

**File:** `Views/NuovoDocumentoWindow.axaml(.cs)`, `ViewModels/NuovoDocumentoViewModel.cs`, `ViewModels/PredefinitoDocumento.cs`, `ViewModels/MainWindowViewModel.Nuovo.cs`, `Modello/FormatoDocumento.cs`, `Modello/Misure.cs`, enum `UnitaMisura`, `UnitaRisoluzione`, `ContenutoSfondo`.

**Il flusso:**

```csharp
//MainWindowViewModel.Nuovo.cs
FormatoDocumento iniziale = _impostazioni.Impostazioni.UltimoNuovo ?? Predefiniti[0].Formato;
NuovoDocumentoViewModel finestra = new(iniziale, _factory.ProssimoSenzaTitolo, recenti, personali, preferiti, documentiAperti)
{
   ScegliImmagini = async () => await RichiestaFileDaAprire(_impostazioni.Impostazioni.UltimaCartella)
};

FormatoDocumento? formato = await RichiestaNuovoDocumento(finestra);
//Recenti, personali e preferiti si salvano anche se si chiude senza creare
//formato null + ImmaginiDaAprire → si aprono le immagini (Parti da un'immagine)
Crea(formato, finestra.Nome);
```

`Crea` mette il formato in cima ai recenti (al massimo `MassimoRecenti = 14`, senza doppioni secondo `StessoDocumento`) e lo ricorda come `UltimoNuovo`.

**I formati inclusi** sono in `PredefinitiDocumento` (`Rapidi`, `Stampa`, `Social`, `Web`, `ArteDigitale`, `Video`), con chiavi di traduzione `predefinito.*`. Per aggiungerne uno:

```csharp
new("stampa.a2", "A2", 420, 594, UnitaMisura.Millimetri, 300, MaterialIconKind.FileDocumentOutline, "A"),
//chiave, nome italiano, larghezza, altezza, unità, ppi, icona, sigla della serie (facoltativa)
```

e la sua traduzione `"predefinito.stampa.a2": "A2"` in `en.json`.

**Il ViewModel della finestra** espone le categorie (`CategoriaPredefiniti`, con le intestazioni non selezionabili), la ricerca, le schede (`PredefinitoDocumento` con `Tipo` Incluso/Recente/Personale/Preferito/Aperto), le impostazioni (con `Larghezza`/`Altezza` in `decimal?`, l'unità, la risoluzione, il vincolo delle proporzioni), il riepilogo (`TestoPixel`, `TestoStampa`) e l'`Errore` che spegne **Crea**. Le opzioni non ancora realizzate sono `OpzioneElenco` legate agli ID `layer.new.artboard`, `image.mode.*`, `edit.fillBackground`, `edit.assignProfile`, `view.pixelAspectRatioCorrection`: quando quelle funzioni saranno `Completata`, si accenderanno da sole.

**Il nome proposto.** `ARPhotoDockFactory.ProssimoSenzaTitolo` propone *Senza titolo-N*; il contatore avanza solo se il documento usa davvero quel nome.

### 9.9 Annulla, Ripeti e il pannello Cronologia (fase 2)

**ID:** `edit.undo` (Ctrl+Z), `edit.redo` (Ctrl+Shift+Z), `edit.toggleLast` (Ctrl+Alt+Z), `edit.purge.cronologia`, `edit.purge.tutto`, `window.panel.cronologia`; nel gruppo *Pannello Cronologia* di `CatalogoComandi`: `history.stepForward`, `history.stepBackward`, `history.newSnapshot`, `history.renameSnapshot`, `history.deleteState`, `history.deleteSnapshot`, `history.clear`, `history.newDocument`, `history.selectState`, `history.selectSnapshot`, `history.options`. Non ancora realizzate: `history.setSource` (pennello storia, fase 4), `edit.purge.appunti` (fase 3), `edit.purge.cacheVideo` (fase 9); l'opzione sulla visibilità dei livelli è quella usata da `layer.hideLayers` (§ 9.10).

Per avere qualcosa da annullare sono arrivate anche le prime operazioni sull'immagine, **Immagine › Rotazione immagine**: `image.rotation.180`, `image.rotation.90InSensoOrario`, `image.rotation.90InSensoAntiorario`, `image.rotation.riflettiQuadroOrizzontale`, `image.rotation.riflettiQuadroVerticale` (`image.rotation.arbitraria` resta per la fase 3).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/StatoDocumento.cs`, `Modello/Livello.cs` | Lo stato immutabile e i livelli (§ 7.1) |
| `Modello/Cronologia.cs` | Stati, istantanee, annulla e ripeti, limiti, pulizia delle bitmap (§ 7.5) |
| `Modello/OpzioniCronologia.cs` | Le opzioni, salvate in `Impostazioni.Cronologia` |
| `Modello/RotazioneImmagine.cs` | Rotazioni e riflessioni di tutti i livelli, in parallelo |
| `Enums/OrigineIstantanea.cs` | Documento intero, livelli uniti, livello attivo |
| `ViewModels/MainWindowViewModel.Cronologia.cs` | I comandi (`EseguiCronologia`), le finestre, i titoli dei menu *Annulla X* / *Ripeti X* |
| `ViewModels/Pannelli/CronologiaViewModel.cs` | Il pannello: righe (`VoceCronologia`), miniature, riepilogo, rinomina, menu ☰ e contestuale |
| `Views/Pannelli/CronologiaView.axaml(.cs)` | Le righe, i pulsanti in fondo, il clic destro, il doppio clic per rinominare |
| `Views/OpzioniCronologiaWindow`, `Views/NuovaIstantaneaWindow`, `Views/ConfermaWindow` | Opzioni cronologia, Nuova istantanea, la conferma di *Elimina dalla memoria* (e di Elimina livello, § 9.12) |

**Una modifica al documento** passa sempre da `Documento.Esegui`. Dal ViewModel si usa `Modifica`, che trasforma la mancanza di memoria in un avviso:

```csharp
//MainWindowViewModel.Cronologia.cs
Modifica(documento, Lingua.Istanza.T("cronologia.ruotaOrario", "Rotazione 90° orario"), funzione.Id,
   s => RotazioneImmagine.Applica(s, TipoRotazione.Orario90));
```

L'operazione riceve lo stato attuale e ne restituisce uno nuovo, con bitmap nuove per i soli livelli che cambia:

```csharp
public static StatoDocumento Applica(StatoDocumento stato, TipoRotazione tipo)
{
   bool scambia = tipo is TipoRotazione.Orario90 or TipoRotazione.Antiorario90;
   int larghezza = scambia ? stato.Altezza : stato.Larghezza;
   int altezza = scambia ? stato.Larghezza : stato.Altezza;
   Livello[] ruotati = new Livello[stato.Livelli.Count];
   //Ruota disegna su una bitmap nuova (StatoDocumento.NuovaBitmap) con Translate/RotateDegrees/Scale e BlendMode.Src
   _ = Parallel.For(0, ruotati.Length, i => ruotati[i] = stato.Livelli[i] with { Pixel = Ruota(stato.Livelli[i].Pixel, tipo, larghezza, altezza) });
   return new StatoDocumento(larghezza, altezza, stato.Risoluzione, ruotati, stato.Selezionati);
}
```

**Il flusso dello schermo:**

1. `DocumentoViewModel` avvia la cronologia alla creazione (*Nuovo* o *Apri*, con l'istantanea che porta il nome del documento) e ascolta `Documento.Cambiato`: se le dimensioni cambiano rifà la `WriteableBitmap` e ricentra la vista, poi ricompone l'immagine e lancia `ContenutoCambiato`.
2. `MainWindowViewModel.SeguiDocumentoAttivo` ascolta `ContenutoCambiato` per le dimensioni nella barra di stato e il titolo; `AggiornaDocumenti` passa il documento attivo al pannello (`_factory.Cronologia.Documento`).
3. Il pannello ascolta `Cronologia.Cambiata` e rifà le righe; le miniature delle istantanee (PNG di 80 pixel) restano in una cache per istantanea.
4. `AggiornaSpunte` chiama `AggiornaVociCronologia`, che scrive *Annulla Rotazione 90° orario* nel titolo della voce e accende o spegne Annulla, Ripeti e Passo avanti/indietro (`VoceMenu.Titolo` e `Attiva` ora notificano).

**Il pannello** chiama i comandi del catalogo con `Comando(id)`, così tastiera, menu ☰ e pulsanti fanno la stessa cosa. Il pulsante della macchina fotografica legge Alt nel `PointerPressed` in tunnel (il `Click` non porta i tasti): con Alt la finestra di Nuova istantanea si apre o si salta al contrario dell'opzione. Il clic destro seleziona la riga e apre il menu ancorato alla View, non alla riga, perché la selezione rifà le righe.

> [!TIP]
> Con il fuoco in un campo di testo (la rinomina di un'istantanea), `MainWindow.Finestra_KeyDown` lascia Ctrl+Z, Ctrl+Shift+Z e Ctrl+Alt+Z al campo.

### 9.10 Il pannello Livelli (fase 2)

**ID:** `window.panel.livelli` (F7), `layer.select`, `layer.selectAbove`, `layer.selectBelow`, `layer.selectTop`, `layer.selectBottom`, `layer.hideLayers` (Ctrl+,), `layer.showLayers`, `layer.showOnly`, `layer.panelOptions`. Metodo e riempimento sono al § 9.25. I controlli del pannello legati a funzioni non realizzate si vedono spenti.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/VisibilitaLivelli.cs` | `Imposta` (mostra o nasconde più livelli), `Solo`, `SoloQuesti` |
| `Modello/MiniaturaLivello.cs` | La miniatura di un livello, intero o ritagliato sul contenuto |
| `Enums/DimensioneMiniatura.cs`, `Enums/ContenutoMiniatura.cs` | Le scelte di Opzioni pannello |
| `ViewModels/MainWindowViewModel.Livelli.cs` | I comandi (`EseguiLivelli`), la visibilità, le voci di menu accese o spente |
| `ViewModels/Pannelli/LivelliViewModel.cs` | Le righe (`RigaLivello`), i pulsanti (`PulsanteLivelli`), il trascinamento sugli occhi, i menu |
| `ViewModels/Pannelli/OpzioniPannelloLivelli.cs` | Le opzioni, salvate in `Impostazioni.PannelloLivelli` |
| `Views/Pannelli/LivelliView.axaml(.cs)` | Le righe, l'occhio, i menu contestuali, le frecce |
| `Views/OpzioniLivelliWindow.axaml(.cs)` | La finestra Opzioni pannello |

**La selezione** (§ 9.16) si cambia con `Documento.SelezionaLivello` o `SelezionaLivelli`, non con `Esegui`: sostituisce lo stato selezionato nella cronologia (`Cronologia.Sostituisci`) senza aggiungere una riga e lancia solo `AttivoCambiato`, così l'immagine non si ricompone.

**La visibilità** è un'operazione normale, a meno che *Rendi annullabili le modifiche alla visibilità dei livelli* sia spenta:

```csharp
//MainWindowViewModel.Livelli.cs
if (Cronologia.Opzioni.VisibilitaAnnullabile)
{
   Modifica(documento, nome, idFunzione, operazione);
}
else
{
   documento.Documento.EseguiSenzaCronologia(operazione);
}
```

**Il trascinamento sugli occhi:** `PremiOcchio` decide cosa diventano i livelli (il contrario del primo), `PassaSuOcchio` aggiorna solo le righe, `RilasciaOcchio` cambia il documento in una sola operazione. Se la cattura del puntatore si perde, gli occhi tornano com'erano. La View cattura il puntatore sull'occhio premuto e trova la riga sotto dall'altezza delle righe.

**Mostra solo questo livello** ricorda la visibilità di prima in `DocumentoViewModel.VisibilitaPrima`: la seconda volta gli altri tornano com'erano; senza ricordo si mostrano tutti.

**Le miniature** stanno in una `ConditionalWeakTable<SKBitmap, Bitmap>`: la chiave è la bitmap del livello, che non cambia mai, quindi valgono anche annullando o cambiando scheda e spariscono con i pixel. Le righe si rifanno solo se cambiano pixel, nomi o numero dei livelli.

**Accendere un controllo spento:** quando la sua funzione diventa `Completata`, `PulsanteLivelli.Attivo` e `PannelloViewModel.Voce` lo accendono da soli. Le caselle di `OpzioniLivelliWindow` (`Spegni`) vanno invece collegate a mano.

### 9.11 Nuovo livello (fase 2)

**ID:** `layer.new.layer` (Ctrl+Shift+N, con la finestra), `layer.new.layerQuick` (Ctrl+Alt+Shift+N, senza).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/NuovoLivello.cs` | `OpzioniNuovoLivello`, `Aggiungi`, il posto nella pila, il nome proposto |
| `Modello/Fusione.cs` | Metodi di fusione, ritaglio, colori neutri (§ 7.2) |
| `Enums/MetodoFusione.cs`, `Enums/ColoreLivello.cs` | I 27 metodi e gli 11 colori |
| `ViewModels/NomiLivelli.cs` | Nomi tradotti e tinte delle etichette |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `AggiungiLivello(conFinestra, sotto)` |
| `Views/NuovoLivelloWindow.axaml(.cs)` | La finestra |

```csharp
//Un livello nuovo da codice, in una sola riga della cronologia
Modifica(documento, "Nuovo livello", "layer.new.layer",
   s => NuovoLivello.Aggiungi(s, new OpzioniNuovoLivello("Luci") { Metodo = MetodoFusione.Sovrapponi, RiempiNeutro = true, Ritaglio = true }));
```

**Il posto** (`Posto`): sopra il più alto dei selezionati, in cima se non ce ne sono, o sotto il più basso con `Sotto` (mai sotto lo Sfondo). Se il livello subito sopra è ritagliato, anche il nuovo lo diventa (`DentroRitaglio`): altrimenti i ritagliati cambierebbero fondo. La finestra in quel caso accende e blocca la casella.

**Il pulsante +** del pannello legge Alt e Ctrl da `ConAlt` e `ConCtrl`, che la View scrive nel `PointerPressed` in tunnel.

**PSD e PSB:** `FormatoPsd` scrive il codice del metodo (`mul `, `over`...), il ritaglio e l'etichetta (blocco `lclr`).

### 9.12 Elimina livello e livelli nascosti (fase 2)

**ID:** `layer.delete` e `layer.deleteHidden` (con la conferma), `layer.deleteQuick` (Canc e Backspace, senza).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/EliminaLivelli.cs` | `Elimina`, `Nascosti`, `Possibile`, `PossibileNascosti` |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `EliminaConDomanda(nascosti)`, `Elimina(indici, nascosti)`, i testi delle domande |
| `ViewModels/RispostaConferma.cs`, `Views/ConfermaWindow` | `ChiediSpegnibile`: la conferma con *Non chiedere più* |
| `ViewModels/Pannelli/OpzioniPannelloLivelli.cs` | `ChiediElimina`, `ChiediEliminaNascosti` |
| `Views/Pannelli/LivelliView.axaml.cs` | Il trascinamento di una riga sul cestino |

```csharp
//Senza conferma, in una sola riga della cronologia
Modifica(documento, "Elimina livello", "layer.delete", s => EliminaLivelli.Elimina(s, s.Selezionati));
```

**Le regole** (verificate su 20 casi): resta sempre almeno un livello; se vanno via tutti i selezionati lo diventa il primo rimasto sotto il più alto di loro, o sopra se era in fondo; chi era ritagliato su un livello eliminato torna libero; `Nascosti` comprende i livelli ritagliati su uno nascosto. Se non si può fare, `Elimina` restituisce lo stesso stato e non nasce nessuna operazione.

**I blocchi:** se anche uno solo dei livelli indicati ha `Tutto` (`Bloccati`), non se ne elimina nessuno e `MotivoNoElimina` ne dice il nome (§ 9.19).

**Il tasto Canc** ha un gesto senza modificatori: `MainWindow` lo tiene fra i `_tastiVista`, che non valgono mentre si scrive in un campo né sulla Home. Quando arriveranno le selezioni, con una selezione attiva Canc dovrà cancellarne il contenuto (`edit.clear`) e non il livello.

**Il trascinamento:** la riga premuta cattura il puntatore; oltre 6 punti di spostamento comincia il trascinamento e torna la selezione di prima. `SulCestino` confronta la posizione con il contenitore di `LivelliViewModel.Cestino`; `PulsanteLivelli.Bersaglio` lo colora. Lo spostamento nella pila è al § 9.17.

**Accendere un pulsante secondo il documento:** `PulsanteLivelli` ha una condizione facoltativa (`possibile`), riletta da `AggiornaAttivo`.

### 9.13 Duplica livello e Copia livelli nel documento (fase 2)

**ID:** `layer.duplicate` e `layer.copyToDocument` (con la finestra). `layer.new.viaCopy` (Ctrl+J) è *In sviluppo*: copia tutto il livello; quando ci saranno le selezioni dovrà copiare solo la parte selezionata.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/DuplicaLivelli.cs` | `Duplica` (stesso documento), `CopiaIn` (un altro), `InDocumentoNuovo`, `Scelti` (i livelli pronti da copiare), `NomeCopia`; tutti accettano più livelli |
| `ViewModels/DuplicaLivello.cs` | `RichiestaDuplica` e `SceltaDuplica`: cosa riceve e cosa restituisce la finestra |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `Duplica` (subito), `DuplicaConFinestra`, `DuplicaInNuovo`, `NomiCopie` secondo la destinazione |
| `ViewModels/Dock/ARPhotoDockFactory.cs` | `NomeNuovo`: il nome scritto o il prossimo *Senza titolo* |
| `Views/DuplicaLivelloWindow.axaml(.cs)` | La finestra, la stessa per i due comandi |
| `Views/Pannelli/LivelliView.axaml.cs` | La riga trascinata sul pulsante **+** (`SuNuovo`) |

```csharp
//Copia dei livelli selezionati di un documento in un altro: l'operazione sta nella cronologia di chi la riceve
StatoDocumento stato = origine.Documento.Stato;
IReadOnlyList<Livello> livelli = DuplicaLivelli.Scelti(stato, stato.Selezionati);
Modifica(destinazione, "Duplica livelli", "layer.duplicate", s => DuplicaLivelli.CopiaIn(s, livelli, [.. livelli.Select(l => l.Nome)], alCentro: true));
```

**Le bitmap:** nello stesso documento la copia usa la stessa bitmap dell'originale, quindi non occupa memoria finché uno dei due non cambia. Fra documenti diversi i pixel si copiano sempre: ogni `Cronologia` libera le proprie bitmap, e una in comune sparirebbe sotto l'altro documento. La bitmap nuova è grande quanto la destinazione, perciò quello che esce dai bordi si perde.

**Il nome:** `NomeCopia` riconosce il suffisso (`duplica.suffisso`, nella lingua dell'app) con un eventuale numero e prende il primo libero dopo quello: "A copia 5" → "A copia 6". In un altro documento il nome resta uguale, tranne lo Sfondo dove uno Sfondo c'è già. Con `OpzioniPannelloLivelli.AggiungiCopia` spenta resta sempre uguale.

**Il ritaglio:** la copia tiene il suo. Duplicando o inserendo un livello sotto dei ritagliati, questi restano ritagliati, e un livello arrivato da un altro documento in mezzo a loro entra nel gruppo (`NuovoLivello.DentroRitaglio`).

### 9.14 Rinomina livello (fase 2)

**ID:** `layer.rename` (F2).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/RinominaLivelli.cs` | `Possibile` (non lo Sfondo) e `Rinomina`: toglie a capo e spazi ai bordi; vuoto o uguale restituisce lo stesso stato |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `RinominaAttivo`: mostra il pannello e apre il campo; sullo Sfondo lo spiega nella barra di stato |
| `ViewModels/Pannelli/LivelliViewModel.cs` | `IniziaRinomina`, `FinisciRinomina`, `ConfermaRinomina`, `RinominaVicino` (Tab e Shift+Tab) |
| `Views/Pannelli/LivelliView.axaml(.cs)` | Il campo nella riga, il doppio clic, i tasti, il clic fuori |

```csharp
//Un nome nuovo da codice: una riga nella cronologia, o niente se il nome è vuoto o uguale
Modifica(documento, "Rinomina livello", "layer.rename", s => RinominaLivelli.Rinomina(s, s.IndiceAttivo, "Luci"));
```

**Il nome in sospeso** non si perde e non finisce nel documento sbagliato: `ConfermaRinomina` parte prima di ogni comando (`MainWindowViewModel.Esegui`), prima di chiudere documenti, quando il pannello passa a un altro documento e a ogni clic fuori dal campo (`Finestra_PointerPressed`, in tunnel sulla finestra: il tavolo e le barre non prendono il fuoco). `Rinomina` riceve il documento della riga, non quello attivo.

**Il fuoco:** il campo lo prende con priorità `Background`, perché un menu che si chiude lo rimette dov'era. Se si apre il menu del campo (Taglia, Copia, Incolla) il fuoco si perde ma la rinomina continua.

**Le righe** non si rifanno per un nome cambiato (`Aggiorna` ignora `Nome` nel confronto): il pannello non perde il punto in cui si è, e Tab può passare alla riga vicina.

**Il doppio clic** vale solo sul testo del nome, che per questo è largo quanto le sue lettere: quello sul resto della riga è libero per le Opzioni di fusione. Sullo Sfondo vale tutta la riga e apre Livello da sfondo (§ 9.15).

### 9.15 Sfondo da livello e Livello da sfondo (fase 2)

**ID:** `layer.new.backgroundFromLayer`, `layer.new.layerFromBackground`.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/SfondoLivello.cs` | `PuoDiventareSfondo`, `DaLivello`; `HaSfondo`, `DaSfondo`, `NomeProposto` ("Livello 0" o il primo numero libero) |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `SfondoDaLivello`, `LivelloDaSfondo(conFinestra)`, voci del menu accese o spente |
| `Views/NuovoLivelloWindow.axaml(.cs)` | `ChiediDaSfondo`: la finestra di Nuovo livello senza colore neutro e posizione, con il ritaglio spento |
| `Views/Pannelli/LivelliView.axaml(.cs)` | Doppio clic sulla riga dello Sfondo (con Alt senza finestra), lucchetto come pulsante |
| `ViewModels/Pannelli/LivelliViewModel.cs` | `LivelloDaSfondo`; prima voce di `VociLivello` quando lo Sfondo è attivo |

```csharp
//Il livello attivo in fondo alla pila, con le trasparenze riempite di bianco
Modifica(documento, "Sfondo da livello", "layer.new.backgroundFromLayer", s => SfondoLivello.DaLivello(s, "Sfondo", SKColors.White));
```

**I pixel:** `DaLivello` compone il livello su una bitmap piena del colore con `Fusione.Componi`, così opacità e metodo danno lo stesso risultato che si vede sul quadro. Un livello già opaco e normale tiene la sua bitmap. `DaSfondo` non tocca mai i pixel.

**Il colore** oggi è sempre bianco: quando ci saranno i colori degli strumenti (fase 4) `SfondoDaLivello` passerà quello di sfondo, e andrà cambiato anche il messaggio `livelli.sfondo.riempito`.

**La pila:** i ritagliati sul livello attivo scendono con lui; se è lui a essere ritagliato, si libera e gli altri del gruppo restano sul loro fondo.

**Il suggerimento del lucchetto** sta sotto la riga: a sinistra la coprirebbe e ne prenderebbe il doppio clic.

### 9.16 Selezione di più livelli (fase 2)

**ID:** `layer.addAboveToSelection` (Alt+Shift+]), `layer.addBelowToSelection` (Alt+Shift+[), `select.allLayers` (Ctrl+Alt+A), `select.deselectLayers`. I comandi di prima (`layer.selectAbove`, `layer.duplicate`, `layer.delete`, `layer.hideLayers`…) lavorano ora su tutti i selezionati.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/SelezioneLivelli.cs` | `Alterna`, `Intervallo`, `Tutti`, `Vicino`, `Estendi`: danno i posti da selezionare, senza toccare il documento; con `mostrati` passano solo dai livelli che il filtro fa vedere (§ 9.22) |
| `Modello/StatoDocumento.cs` | `Selezionati`; `IndiceAttivo` ne è il più alto |
| `Modello/Documento.cs` | `SelezionaLivelli`: come `SelezionaLivello`, senza una riga in cronologia |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `Selezionati`, `MotivoNoElimina`, titoli al plurale delle voci |
| `ViewModels/Pannelli/LivelliViewModel.cs` | `Seleziona`, `Alterna`, `SelezionaFinoA` (con l'ancora di Shift), `Deseleziona`, `SegnaTrascinate`; `RigaLivello.Attivo`, `Unico`, `Trascinata` |
| `Views/Pannelli/LivelliView.axaml(.cs)` | Clic con Ctrl e Shift, clic nel vuoto, trascinamento del gruppo, Shift+frecce |

```csharp
//Una funzione nuova sui livelli selezionati: può non essercene nessuno
Modifica(documento, "Mostra", "layer.showLayers", s => s.ConLivelli(
   [.. s.Livelli.Select((l, i) => s.Selezionati.Contains(i) ? l with { Visibile = true } : l)]));
```

> [!IMPORTANT]
> **Un comando nuovo sui livelli usa `Selezionati`**, non `IndiceAttivo`, e la sua voce di menu si spegne se è vuoto. `IndiceAttivo` serve solo a ciò che riguarda un livello alla volta (Rinomina, Sfondo da livello), e può essere -1.

**L'ancora** di Shift è l'ultima riga scelta senza Shift; se non è più selezionata si parte dal livello attivo. Quando la pila cambia si dimentica.

**Il clic su una riga di un gruppo** la lascia sola al rilascio, non alla pressione: fino a quel momento può diventare un trascinamento di tutto il gruppo.

**Le copie di più livelli** vanno insieme sopra il più alto. Se così finissero in mezzo a un gruppo di ritaglio altrui, si mettono sopra il gruppo.

**L'annullamento:** la selezione sta nello stato, quindi Annulla e Ripeti riportano quella dello stato in cui si torna.

### 9.17 Disponi e trascinamento delle righe (fase 2)

**ID:** `layer.arrange.portaInPrimoPiano` (Ctrl+Shift+]), `.portaAvanti` (Ctrl+]), `.portaIndietro` (Ctrl+[), `.portaInFondo` (Ctrl+Shift+[), `.inverti`; `layer.moveTo` per lo spostamento con il mouse (come comando mostra il pannello).

**File:**

| File | Cosa fa |
|---|---|
| `Enums/Disposizione.cs` | `PrimoPiano`, `Avanti`, `Indietro`, `InFondo`, `Inverti` |
| `Modello/DisponiLivelli.cs` | `Disponi`, `Sposta`, `Copia`, `Possibile`, `Spostabili`; le regole del ritaglio stanno in `Metti` |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `Disponi`, `Riordina`, `MotivoNoDisponi`, voci del menu accese o spente |
| `ViewModels/Pannelli/LivelliViewModel.cs` | `ProvaPosto` e `FermaAnteprima`, `InTrascinamento` |
| `ViewModels/Documenti/DocumentoViewModel.cs` | `MostraAnteprima`: il quadro mostra uno stato che non è ancora del documento |
| `Views/Pannelli/LivelliView.axaml(.cs)` | Linea (`Indicatore`), riquadro (`Fantasma`), scorrimento ai bordi, Alt ed Esc |

**Un posto** è lo spazio fra due livelli, contato dal basso: 0 sotto tutti, `Livelli.Count` in cima.

```csharp
//Un livello sopra gli altri; lo stesso stato, senza righe in cronologia, se non cambia niente
StatoDocumento nuovo = DisponiLivelli.Sposta(stato, stato.Selezionati, stato.Livelli.Count);
```

**Le regole** (verificate su 134 casi):

- I livelli indicati si riuniscono nel loro ordine e diventano i selezionati. Avanti va sopra il vicino del più alto, Indietro sotto quello del più basso.
- Chi arriva fra un fondo e i suoi ritagliati, o fra due ritagliati, entra nel ritaglio. Chi era ritagliato lo resta solo se è ancora sopra il suo fondo.
- Se si sposta un fondo, i suoi ritagliati rimasti fermi si liberano.
- Inverti scambia i posti e ognuno porta con sé il suo ritaglio.
- Lo Sfondo non si muove; il posto 0 diventa 1 se c'è lui.

**Le differenze volute** (10 casi): un gruppo sparso si riunisce sempre, anche se è già in cima o in fondo; un fondo messo fra i suoi ex ritagliati resta libero; Inverti non lascia un ritagliato in fondo alla pila; sotto lo Sfondo si finisce subito sopra di lui, invece che niente.

**L'anteprima** è un'immagine sola, senza passare dal documento:

```csharp
//Il quadro mostra lo stato di prova; null torna a quello vero
documento.MostraAnteprima(DisponiLivelli.Sposta(documento.Documento.Stato, indici, posto));
```

`ProvaPosto` restituisce `null` se lì non cambia niente (la linea non compare), altrimenti se il livello entrerebbe ritagliato (la linea rientra). La composizione va in coda con priorità `Background` e conta solo l'ultimo posto, così il trascinamento resta fluido. `DocumentoCambiato` toglie da sé l'anteprima.

> [!IMPORTANT]
> `MostraAnteprima` serve a ogni comando che si vede prima di confermarlo. Chi la accende la spegne anche quando si annulla; le bitmap dello stato di prova devono essere quelle del documento, perché la cronologia non le conosce e non le libera.

**I tasti durante il trascinamento** si ascoltano dalla finestra, in discesa: Alt sposta il fuoco sul menu, e il pannello non riceverebbe più Esc. Finché `InTrascinamento` è vero, Esc non esce dallo schermo intero (`PuoUscireDaSchermoIntero`).

**Il doppio clic:** dopo Ctrl+clic o Shift+clic il clic seguente conta come primo, altrimenti selezionare e subito trascinare aprirebbe la rinomina.

### 9.18 Opacità dei livelli (fase 2)

**ID:** `layer.setOpacity` (come comando porta nel campo del pannello). I tasti numerici non sono nel catalogo: li legge la finestra.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/PercentualeLivelli.cs` | Le regole comuni a opacità e riempimento, nelle istanze `Opacita` e `Riempimento`: `Imposta`, `Valore`, `Comune`, `Leggi` (il testo scritto), `DaCifre` |
| `Modello/AspettoLivelli.cs` | `Modificabili`: i selezionati senza lo Sfondo e senza quelli con il blocco `Tutto` |
| `Modello/Cronologia.cs`, `Documento.cs` | La riga che continua (§ 7.5) |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `ImpostaPercento`, `TastoPercento`, `CambiaAspetto`, `MotivoNoAspetto`, gli strumenti di pittura |
| `ViewModels/Pannelli/CampoNumerico.cs` | Il valore in prova: `Campo`, `Cursore`, `Prova`, `Passo`, `Conferma`, `Annulla` |
| `ViewModels/Pannelli/CampoPercento.cs` | Il `CampoNumerico` delle percentuali dei livelli |
| `ViewModels/Pannelli/LivelliViewModel.cs` | I due campi, `Opacita` e `Riempimento`; `ConfermaInSospeso` |
| `Views/Pannelli/CampoNumericoView.axaml(.cs)` | Campo, etichetta che si trascina, tendina con il cursore |
| `Views/MainWindow.axaml.cs` | `Cifra`: i numeri della tastiera e del tastierino |

**Prova, poi conferma.** Cursore, frecce, rotella ed etichetta chiamano `CampoNumerico.Prova`: il valore sta in `_prova` e si vede con `MostraAnteprima`, ma il documento non cambia. `Conferma` fa una sola operazione con il valore in prova o quello scritto; `Annulla` torna indietro.

```csharp
//Da un controllo nuovo del pannello: si prova quanto serve, si conferma una volta
vm.Opacita.Prova(65);
vm.Opacita.Conferma();
```

> [!IMPORTANT]
> Quello che si sta scrivendo nel pannello va confermato prima di ogni altra cosa: lo fa `ConfermaInSospeso` (nome, opacità e riempimento), chiamato da `Esegui` e da `ChiudiDocumenti` con `ConfermaPannelli` (§ 9.29), dal clic altrove e dal cambio di scheda. Un campo nuovo del pannello va aggiunto lì.

**Le regole:**

- Tutti i selezionati prendono lo stesso valore; con valori diversi si parte dal più alto.
- Frecce ±1 e Shift ±10 partono dal numero scritto, anche se non è confermato; la rotella vale solo con il fuoco nel campo.
- Una cifra vale le decine, due entro 700 ms il numero intero; con tre contano le ultime due.
- Dal pannello le modifiche di seguito sugli stessi livelli sono una riga di cronologia; ogni numero da tastiera ha la sua, e la seconda cifra corregge quella della prima (`ChiudiRiga` alla prima cifra).
- Con gli strumenti di `_strumentiPittura` i numeri non toccano il livello: quando gli strumenti arriveranno (fase 4) vanno passati a loro.

**Le differenze volute:** nessuna finestra di errore per un valore fuori misura, solo un messaggio nella barra di stato; il campo resta acceso anche con un livello nascosto; lo Sfondo non diventa da solo un livello quando si premono i numeri; Esc non lascia una riga in cronologia; con opacità diverse c'è un trattino invece del valore del più alto.

**Ctrl+Z nel campo:** il campo non ha un annullamento suo (`IsUndoEnabled="False"`), che rimetterebbe testi vecchi: `AnnullaNelCampo` toglie ciò che è in sospeso o chiama `edit.undo`.

**Il suggerimento** è di tutto il gruppo (`GruppoOpacita`) e sta alla sua sinistra: messo sul solo campo coprirebbe l'etichetta e ne prenderebbe i clic.

### 9.19 Blocca livelli (fase 2)

**ID:** `layer.lockLayers` (la finestra), `layer.toggleLockAll` (Ctrl+/), `layer.toggleLock` (/), `layer.toggleLockTransparency`, `layer.toggleLockImage`, `layer.toggleLockPosition`, `layer.toggleLockNesting`, `layer.unlock` (il lucchetto della riga).

**File:**

| File | Cosa fa |
|---|---|
| `Enums/BlocchiLivello.cs` | `[Flags]`: `Trasparenza` 1, `Immagine` 2, `Posizione` 4, `Annidamento` 8, `Tutto` 16 |
| `Modello/BlocchiLivelli.cs` | `Vale`, `Di`, `Comune`, `ComuneProprio`, `Imposta`, `Commuta`, `CommutaUltimi`, `Sblocca` |
| `Modello/Livello.cs` | `Blocchi`, i blocchi scritti nel livello |
| `Modello/EliminaLivelli.cs`, `AspettoLivelli.cs`, `DuplicaLivelli.cs` | Rispettano `Tutto`; `senzaBlocchi` per Ctrl+J su un livello |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `ComandiBlocco`, `CambiaBlocchi`, `BloccaConFinestra`, `MotivoNoBlocchi`, `_ultimiBlocchi` |
| `ViewModels/NomiLivelli.cs` | Nomi, spiegazioni e icone dei blocchi |
| `ViewModels/Pannelli/LivelliViewModel.cs` | I cinque pulsanti (`PulsanteLivelli` con `Acceso` e `Misto`), `RigaLivello.Lucchetto` |
| `Views/BloccaLivelliWindow.axaml(.cs)` | La finestra, con caselle a tre stati |
| `Servizi/Salvataggio/FormatoPsd.cs` | Il blocco `lspf` di PSD e PSB |

> [!IMPORTANT]
> **Uno strumento nuovo chiede prima `BlocchiLivelli.Vale`**, non guarda `Livello.Blocchi`: solo `Vale` sa che `Tutto` comprende gli altri, che `Immagine` comprende la trasparenza e che lo Sfondo ha blocchi suoi.

```csharp
//Prima di dipingere
if (BlocchiLivelli.Vale(livello, BlocchiLivello.Immagine))
{
   return; //E un messaggio che dice perché
}

//Si dipinge, ma solo dove il livello non è vuoto
bool soloSulPieno = BlocchiLivelli.Vale(livello, BlocchiLivello.Trasparenza);
```

**Che cosa ferma ogni blocco.** Le regole vengono da circa 240 casi provati. Quelle con (*) servono alle funzioni future:

| Blocco | Ferma | Lascia fare |
|---|---|---|
| `Trasparenza` | (*) Riempire o dipingere dove è vuoto; i filtri non escono dai bordi | Cancellare e filtrare i pixel che ci sono |
| `Immagine` | Unisci sotto verso quel livello, Unisci maschera di ritaglio (§ 9.20); (*) pittura, riempimento dei pixel, cancellazione, filtri, regolazioni distruttive | Opacità, metodo, spostamento |
| `Posizione` | (*) Sposta e trasforma | Unisci sotto |
| `Annidamento` | (*) Entrare o uscire da soli da tavole e cornici | Tutto il resto |
| `Tutto` | Elimina (anche fra i nascosti), opacità, riempimento, metodo di fusione, Unisci sotto in tutti e due i sensi; (*) stili, maschere, oggetti avanzati, e ciò che fermano gli altri | Vedi sotto |

Nessun blocco ferma nome, etichetta, visibilità, ordine, ritaglio, copie, gruppi, Sfondo da livello, rotazione e misure di tutta l'immagine, Unisci visibili, Unisci livelli selezionati, Unisci immagine.

**I blocchi si sommano.** `Tutto` è un bit a parte: i parziali restano scritti sotto e tornano quando si toglie. `Comune` dice se un blocco vale per tutti (`true`), nessuno (`false`) o alcuni (`null`, il pulsante con il bordo); `ComuneProprio` conta solo quelli messi apposta e serve alla finestra.

**Il tasto /** toglie tutto e ricorda in `_ultimiBlocchi` i blocchi del livello più alto; la volta dopo li rimette. Il ricordo vale fino alla chiusura dell'app.

**PSD e PSB:** `lspf` è un intero a 32 bit: 1 trasparenza, 2 immagine, 4 posizione, 8 annidamento, `0x80000000` tutto; lo Sfondo ha 13. Il bit 0 dei flag del livello segna la trasparenza protetta. Verificato byte per byte.

**Le scelte:** un pulsante cambia solo il suo blocco e lascia gli altri di ogni livello; i blocchi diversi si vedono; l'opacità di una selezione mista cambia i livelli liberi invece di fermarsi; con lo Sfondo selezionato insieme ad altri i blocchi vanno agli altri; Ctrl+/ non perde i parziali; un messaggio nella barra di stato invece di una finestra di errore; nessuna riga in cronologia se non cambia niente.

**Invio nella finestra** conferma anche con il fuoco su una casella, come in tutte le altre (§ 5.4).

### 9.20 Unisci e timbra i livelli (fase 2)

**ID:** `layer.mergeDown` (Ctrl+E, la voce che cambia nome), `layer.mergeLayers` (fuori dal menu, per cronologia e script), `layer.mergeVisible` (Ctrl+Shift+E), `layer.flattenImage`, `layer.stampDown` (Ctrl+Alt+E), `layer.stampVisible` (Ctrl+Alt+Shift+E). Da fare con i gruppi: `layer.mergeGroup` (fase 5).

**File:**

| File | Cosa fa |
|---|---|
| `Enums/TipoUnione.cs` | `Nessuna`, `Sotto`, `Livelli`, `Ritaglio`: che cosa fa Ctrl+E adesso |
| `Modello/UnisciLivelli.cs` | `Tipo`, `Unisci`, `Timbra`, `Visibili`, `PossibileVisibili`, `UnisciVisibili`, `TimbraVisibili`, `PossibileImmagine`, `UnisciImmagine` |
| `ViewModels/MainWindowViewModel.Livelli.cs` | I comandi, `MotivoNoUnisci`, la domanda (`DomandaElenco`), `AltSullaVoce` |
| `ViewModels/Pannelli/LivelliViewModel.cs` | Le voci di ☰ e tasto destro, `TitoloUnisci`, `TitoloTimbra` |
| `ViewModels/Pannelli/OpzioniPannelloLivelli.cs`, `Views/OpzioniLivelliWindow` | `ChiediUnisciImmagine` |
| `Views/MainWindow.axaml.cs` | Alt sul clic di una voce di menu |

```csharp
//Da codice: unisce i livelli selezionati come Ctrl+E. Se non si può restituisce lo stesso stato e non nasce nessuna operazione
Modifica(documento, LivelliViewModel.TitoloUnisci(stato), "layer.mergeDown", UnisciLivelli.Unisci);
```

**Un solo comando per tre unioni.** `Tipo` guarda i livelli selezionati e decide; menu, titoli, messaggi e operazione partono tutti da lì:

```csharp
voce.Attiva = stato is not null && UnisciLivelli.Tipo(stato) != TipoUnione.Nessuna;
voce.Titolo = LivelliViewModel.TitoloUnisci(stato);
```

- Più selezionati: `Livelli`, se almeno uno è visibile e i gruppi di ritaglio sono interi (`GruppiInteri`) o sono tutti ritagliati sullo stesso fondo.
- Un fondo con ritagliati: `Ritaglio`. Con il blocco `Immagine` non può assorbirli, ma può ancora unirsi al livello sotto.
- Altrimenti `Sotto`: tutti e due visibili, `Tutto` ferma quello selezionato, `Immagine` e `Tutto` fermano quello che riceve, e quello sotto non è ritagliato se l'altro è libero.

**Le regole** (verificate su circa 230 casi di struttura e 29 confronti di pixel):

| Operazione | Resta |
|---|---|
| Sotto | Il livello che riceve, con nome, metodo, etichetta e blocchi. Opacità e riempimento passano nei pixel, tranne se l'altro era ritagliato su di lui |
| Ritaglio | Il fondo, con tutte le sue proprietà |
| Livelli | Nome e posto del più alto, tutto il resto come un livello nuovo; oppure lo Sfondo, se è selezionato e visibile |
| Visibili | Nome, etichetta e posto dell'attivo (senza selezione, del più alto); oppure lo Sfondo, se è visibile |
| Immagine | Solo lo Sfondo |

`Timbra` usa gli stessi pixel di `Unisci` e cambia solo dove li mette: nel livello che riceve, o in uno nuovo (`Inserisci`). `TimbraVisibili` riempie il livello attivo se è vuoto e non ha i blocchi `Trasparenza`, `Immagine` o `Tutto`.

**I pixel** vengono sempre da `Fusione.Componi` (§ 7.2) in una bitmap nuova. Unisci immagine mette il bianco **alla fine**, sotto a tutto:

```csharp
//Il colore va sotto alla fine: il livello più basso non deve mescolarsi con lui con il suo metodo di fusione
tela.DrawColor(colore.WithAlpha(255), SKBlendMode.DstOver);
```

Componendo sul bianco fin dall'inizio, un livello in fondo con *Differenza* o *Moltiplica* cambierebbe colore. Con cinque livelli da 21 megapixel ogni operazione resta intorno al decimo di secondo.

**Chi era ritagliato su un livello unito** resta ritagliato su quello che ne prende il posto; con Unisci visibili torna libero (`liberaOrfani`), a meno che il suo fondo sia proprio il livello che resta.

**Alt sulle voci:** Avalonia non dice a un comando con quali tasti è stato scelto, e nei menu a comparsa la finestra principale non riceve la tastiera. Un gestore di classe su `PointerReleased` di `MenuItem` accende `AltSullaVoce` prima che parta il comando, e la spegne subito dopo:

```csharp
_viewModel.AltSullaVoce = true;
Dispatcher.UIThread.Post(() => _viewModel.AltSullaVoce = false, DispatcherPriority.Background);
```

**Le scelte:** un timbro nuovo va sopra tutto il gruppo di ritaglio, mai in mezzo, perché i ritagliati sopra cambierebbero fondo; un livello ritagliato su un fondo nascosto non conta come visibile, perché il risultato non si vedrebbe; Timbra ha voci sue in tutti i menu; la domanda di Unisci immagine elenca i livelli che si perdono; quando non si può, la barra di stato dice perché.

### 9.21 Colore del livello (fase 2)

**ID:** `layer.setLabelColor`, una funzione sola con dodici voci. Chiamata da sola mostra il pannello Livelli.

**File:**

| File | Cosa fa |
|---|---|
| `Enums/ColoreLivello.cs` | `Nessuno` e gli undici colori |
| `Modello/ColoreLivelli.cs` | `Modificabili`, `Possibile`, `Comune`, `Imposta` |
| `ViewModels/NomiLivelli.cs` | Nomi (`Colore`) e tinte (`Pennello`) |
| `ViewModels/Pannelli/LivelliViewModel.cs` | `VociColore`, `AggiornaVoceColore`; `RigaLivello.Etichetta` |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `ImpostaColore` |
| `ViewModels/VoceMenu.cs`, `Views/MainWindow.axaml` | `Tinta` (il campione al posto dell'icona), `Parziale` (il trattino) |
| `Servizi/Salvataggio/FormatoPsd.cs` | Il blocco `lclr` di PSD e PSB |

```csharp
Modifica(documento, "Colore livello: Rosso", "layer.setLabelColor", s => ColoreLivelli.Imposta(s, ColoreLivello.Rosso));
```

**Le voci** nascono tutte da `VociColore(stato, scegli)`: di fila nel menu dell'occhio, in un sottomenu altrove. I menu del pannello si rifanno a ogni apertura; quelle del menu Livello restano, e `AggiornaVociLivelli` le riallinea con `AggiornaVoceColore`. `Comune` dà la spunta (`true`), niente (`false`) o il trattino (`null`).

> [!TIP]
> Una voce di menu con un campione di colore si fa con `VoceMenu.Tinta`; una che vale solo per una parte dei livelli selezionati con `Parziale`.

**Il tasto destro sull'occhio** seleziona la riga, se non lo è già: i colori vanno ai livelli selezionati, e così si vede quali sono. Il clic sinistro continua a non toccare la selezione.

**Le righe del pannello** non si rifanno quando cambia solo il colore: `Aggiorna` lo esclude dal confronto e `RigaLivello.Livello` avvisa `Etichetta` e `ConEtichetta`.

**PSD e PSB:** `lclr` è un numero da 0 a 11, in un ordine diverso da quello dell'enum (viola 6, grigio 7, verde acqua 8, indaco 9, magenta 10, fucsia 11). Verificato su tutti i valori, nei due formati.

**Le scelte:** lo Sfondo non prende il colore e non ferma gli altri livelli selezionati; il nome in cronologia dice quale colore; nessun blocco lo ferma; il colore che c'è già non aggiunge una riga.

### 9.22 Filtro dei livelli (fase 2)

**ID:** `layer.filter`, `select.findLayers` (Ctrl+Alt+Shift+F), `select.isolateLayers`. Il primo, chiamato come comando, mostra la riga del filtro e, se c'è una scelta, la accende o la spegne.

**File:**

| File | Cosa fa |
|---|---|
| `Enums/CriterioFiltro.cs`, `TipoLivello.cs`, `AttributoLivello.cs` | I criteri, i tipi (sommabili), gli attributi |
| `Modello/FiltroLivelli.cs` | Il filtro, immutabile: `Attivo`, `Mostra`, `Mostrati`, `Selezione`, `Isola`, `Ha` |
| `ViewModels/Pannelli/LivelliViewModel.Filtro.cs` | Gli elenchi, l'interruttore, i comandi, `TogliNascosti` |
| `ViewModels/Pannelli/VoceFiltro.cs` | Una voce o un pulsante; spenta finché la funzione da cui dipende non è `Completata` |
| `ViewModels/Documenti/DocumentoViewModel.cs` | `Filtro` e `Mostrati`: ogni documento ha i suoi |
| `Modello/SelezioneLivelli.cs`, `DisponiLivelli.cs` | Il parametro `mostrati`; `PostoFraRighe` per le righe trascinate |

```csharp
//I posti dei livelli che si vedono, dal basso
FiltroLivelli filtro = new() { Criterio = CriterioFiltro.Colore, Colore = ColoreLivello.Verde };
IReadOnlyList<int> mostrati = filtro.Mostrati(stato);
```

**Il filtro non tocca il documento:** riguarda solo le righe, non aggiunge stati alla cronologia e non si salva. La riga visibile o nascosta è invece un'opzione (`Impostazioni.PannelloLivelli.MostraFiltro`).

> [!IMPORTANT]
> Con il filtro `Righe` ha meno elementi della pila. Per il posto di un livello si usa sempre `RigaLivello.Indice`, per contarli `Stato.Livelli.Count`, mai `Righe`.

**La selezione:** `Aggiorna` chiama prima di tutto `TogliNascosti`, che toglie dalla selezione i livelli fuori dall'elenco. Vale quindi dopo ogni comando, senza codice in più. Un comando nuovo che **sceglie** dei livelli passa `mostrati` a `SelezioneLivelli`; uno che li **modifica** lavora sulla pila intera.

**L'isolamento** ricorda gli `Id` dei livelli da nascondere, non di quelli da mostrare: così i livelli nuovi e le copie si vedono. `Livello.Id` resta con `with`, e si rinnova creando un `Livello` da capo.

**Il trascinamento:** fra due righe vicine possono esserci livelli nascosti. `PostoFraRighe` mette chi sale subito sotto la riga di sopra e chi scende subito sopra quella di sotto.

**"Vuoto"** guarda tutti i pixel una volta sola per bitmap e ricorda la risposta in una `ConditionalWeakTable`: circa 25 ms per 21 megapixel, poi niente.

**Aggiungere un tipo o un attributo:** quando arriva la sua funzione, `VoceFiltro` lo accende da sola; restano da scrivere il caso in `FiltroLivelli.TipoDi` o `Ha`, e per un criterio nuovo i suoi controlli nella View.

**Le scelte:** le parole del nome valgono in ogni ordine e senza accenti; la barra di stato dice quando dei livelli perdono la selezione; il riepilogo in basso ricorda il filtro anche con la riga nascosta; se non corrisponde niente un pulsante fa rivedere tutto.

### 9.23 Pulizia livelli (fase 2)

**ID:** `layer.cleanup`. Si chiama dalla scopa del pannello, dal menu ☰ e dal tasto destro sulla riga; non è nel menu Livello, quindi sta in `CatalogoComandi`.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/PulisciLivelli.cs` | `Prepara` (il piano), `Applica`, `Liberati`; `OpzioniPulizia`, `VocePulizia`, `PianoPulizia` |
| `Modello/DescriviLivello.cs` | Che cosa c'è in un livello: forma, tinta, posto sul quadro |
| `Enums/FormaContenuto.cs`, `TintaContenuto.cs` | Le forme e i colori riconosciuti |
| `ViewModels/NomiLivelli.cs` | `Contenuto` (dalla descrizione al nome tradotto), `Automatico` (il nome è uno di quelli dati da ARPhoto) |
| `ViewModels/PuliziaLivelliViewModel.cs`, `Views/PuliziaLivelliWindow` | La finestra e le righe da correggere |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `PulisciConFinestra`, evento `RichiestaPulizia` |

```csharp
//Prima il piano, che la finestra mostra e l'utente corregge; poi una sola operazione
PianoPulizia piano = PulisciLivelli.Prepara(stato, opzioni, NomiLivelli.Automatico, NomiLivelli.Contenuto);
Modifica(documento, "Pulizia livelli", "layer.cleanup", s => PulisciLivelli.Applica(s, piano.Voci));
```

**Il flusso:** `PulisciConFinestra` chiede la finestra con l'evento; il ViewModel rifà il piano a ogni scelta e tiene le righe per posto e nome proposto, così caselle tolte e nomi corretti non si perdono cambiando *Applica a*. Alla conferma tornano le voci scelte e le opzioni da ricordare (`Impostazioni.PuliziaLivelli`). Senza voci lo stato è lo stesso e la cronologia non cambia.

**Le regole** stanno tutte in `Prepara`:

- vuoto è quello di `FiltroLivelli.Ha(livello, AttributoLivello.Vuoto)`: contano solo i pixel, non visibilità, opacità o nome;
- un blocco qualsiasi, anche parziale, protegge il livello; lo Sfondo non si tocca mai;
- su tutto il documento si rinominano solo i nomi automatici, in italiano, in inglese e nella lingua di adesso; sui selezionati anche gli altri;
- se sono tutti vuoti resta il più alto;
- si lavora sulla pila intera, anche con il filtro acceso.

`Applica` cambia prima i nomi e poi elimina con `EliminaLivelli.Elimina`, che decide anche la selezione e libera i livelli ritagliati su un fondo eliminato. `Liberati` li conta prima, per avvisare.

**Riconoscere il contenuto:** `DescriviLivello.Descrivi` guarda al massimo 160 × 160 punti della parte che contiene qualcosa, quindi il tempo non dipende dal documento: sei livelli da 21 megapixel, ricerca dei vuoti compresa, in circa 55 ms. La risposta si ricorda per bitmap in una `ConditionalWeakTable`. Nell'ordine: fotografia o disegno (quanti colori, quanto cambiano da un punto al vicino), sfumatura, forma semplice (confronto dei punti pieni con rettangolo, ellisse, triangolo e contorno), altrimenti *Disegno* con la sua tinta. Se intorno alla forma ci sono pixel quasi invisibili, che ne allargherebbero i bordi, il campione si rifà solo sulla parte piena.

**Aggiungere un modo di dare i nomi:** `Prepara` riceve la funzione `nome`, quindi un modello che riconosce il soggetto si collega lì, senza toccare le regole. Nella finestra la voce *Soggetto riconosciuto* c'è già, spenta e legata a `select.subject`. Quando arrivano i testi, i gruppi e le forme, "vuoto" va esteso in `FiltroLivelli.Ha` e il nome di un testo può essere il testo stesso.

**Le scelte:** l'elenco si vede e si corregge prima di applicare; nessun limite al numero di livelli; niente servizi in rete; due nomi uguali si distinguono con il posto sul quadro prima che con un numero.

### 9.24 Aggiornamenti (fase 1)

**ID:** `help.updates`. Si apre dal menu Aiuto e dal pulsante della barra del titolo, che compare quando c'è una versione nuova.

**File:**

| File | Cosa fa |
|---|---|
| `Servizi/Aggiornamenti/AggiornamentiService.cs` | `Cerca` (l'ultima versione pubblicata), `Scarica` (file, impronta, preparazione), `AvviaInstallazione` |
| `Servizi/Aggiornamenti/Installatore.cs` | La sostituzione dei file, il riavvio e il ritorno alla versione di prima |
| `Servizi/Aggiornamenti/VersionePubblicata.cs` | Numero, novità nelle due lingue, file e impronta |
| `Enums/StatoAggiornamento.cs`, `ControlloAggiornamenti.cs` | A che punto è; che cosa fare all'avvio |
| `ViewModels/AggiornamentiViewModel.cs`, `Views/AggiornamentiWindow` | Lo stato, che vive quanto l'app, e la finestra |
| `ViewModels/MainWindowViewModel.Aggiornamenti.cs` | Controllo all'avvio, `RiavviaAggiornato` |

**Il flusso:**

```mermaid
sequenceDiagram
   participant V as ARPhoto vecchio
   participant I as ARPhoto nuovo, dalla cartella Aggiornamenti
   participant N as ARPhoto nuovo, al suo posto
   V->>V: Cerca, Scarica, controlla l'impronta
   V->>I: --installa-aggiornamento (all'uscita)
   I->>I: aspetta la chiusura, sostituisce i file
   I->>N: avvia
   N->>I: finestra aperta (file "avviata")
   N->>N: toglie i file .precedente e quelli scaricati
```

Un exe unico carica le sue librerie dal proprio file mentre lavora: rinominarlo mentre è aperto le romperebbe. Per questo la sostituzione la fa la **versione nuova**, avviata senza finestra dalla cartella di preparazione quando la vecchia è già uscita. `Program.Main` la riconosce dal primo argomento, prima di creare l'Host:

```csharp
if (args.Length > 0 && args[0] == Installatore.Comando)
{
   Environment.ExitCode = Installatore.Esegui(args);
   return;
}
```

`Sostituisci` copia prima tutto accanto (`.nuovo`), poi scambia i nomi e tiene i file di prima come `.precedente`. Se lo scambio fallisce, o se ARPhoto riavviato si chiude prima di aprire la finestra, `Ripristina` rimette i file di prima; la versione finisce in `Impostazioni.VersioneSaltata`, così non si riprova a ogni avvio. I file che non sono nel pacchetto (`Logs`, `Lingue`) non si toccano; `appsettings.json` viene sostituito.

Un AppImage aperto senza FUSE si estrae in una cartella temporanea, che dipende dal contenuto del file, e la cancella alla chiusura. Chi installa e il programma riaperto sono lo stesso file: `SenzaFuse` dà a ognuno la sua cartella, altrimenti il primo toglierebbe le librerie al secondo.

**Le regole:**

- senza impronta SHA-256, o con un'impronta diversa, non si installa niente;
- si aggiornano solo l'exe unico e l'AppImage in una cartella scrivibile (`Programma`, `PuoInstallare`): una copia compilata dai sorgenti apre la pagina;
- all'avvio gli errori vanno solo nel registro;
- gli argomenti di `Installatore` li scrive la versione vecchia e li legge la nuova: non vanno cambiati.

**Le novità nella lingua di ARPhoto.** `VersionePubblicata.Novita(lingua)` dà il testo italiano a chi usa l'italiano e quello inglese a tutti gli altri; se uno dei due manca, l'altro. Cambiando lingua la finestra aperta si aggiorna.

L'impronta arriva da GitHub insieme al file: protegge da uno scaricamento rovinato, non da chi prendesse il controllo del repository.

**Provarlo senza pubblicare:** si compilano due versioni con `-p:Version=`, si mette lo ZIP della nuova in un server locale con un JSON come quello di GitHub (`tag_name`, `html_url`, `body`, `assets` con `name`, `size`, `digest`, `browser_download_url`) e si avvia la vecchia con la variabile d'ambiente `Aggiornamenti__Indirizzo`, che passa anche al programma riavviato. Il registro dell'installazione è `Logs/Aggiornamento.log`.

### 9.25 Metodo di fusione dal pannello e riempimento (fase 5)

**ID:** `layer.setBlendMode` (come comando apre l'elenco), `layer.setFill` (porta nel campo). I tasti li legge la finestra.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/AspettoLivelli.cs` | Chi può cambiare (`Modificabili`, `Possibile`), `MetodoComune`, `ImpostaMetodo`, `MetodoVicino` |
| `Modello/PercentualeLivelli.cs`, `ViewModels/Pannelli/CampoPercento.cs`, `Views/Pannelli/CampoNumericoView` | Il riempimento, con lo stesso codice dell'opacità (§ 9.18) |
| `Modello/Fusione.cs` | `FormulaRiempimento` e l'uniform `pieno` |
| `ViewModels/Pannelli/LivelliViewModel.Metodo.cs` | `VociMetodo`, `MetodoScelto`, `ProvaMetodo`, `FermaProvaMetodo` |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `CambiaAspetto`, `TastoMetodo`, `TastoMetodoVicino` |
| `ViewModels/NomiLivelli.cs` | Le lettere dei metodi e le spiegazioni (`fusione.<metodo>.descrizione`) |
| `Servizi/Salvataggio/FormatoPsd.cs` | Il riempimento nel blocco `iOpa` |

**L'elenco prova la voce prima di sceglierla.** Il puntatore o le frecce chiamano `ProvaMetodo`, che mostra uno stato non confermato; alla chiusura `FermaProvaMetodo` lo toglie. Il documento cambia solo quando cambia `MetodoScelto`:

```csharp
StatoDocumento prova = AspettoLivelli.ImpostaMetodo(stato, metodo);
Anteprima(prova == stato ? null : prova);
```

**Un'altra percentuale dei livelli** si aggiunge con un'istanza di `PercentualeLivelli` e un `CampoPercento`; regole, tasti e controlli sono già pronti:

```csharp
public static PercentualeLivelli Riempimento { get; } = new(l => l.Riempimento, (l, v) => l with { Riempimento = v });
```

**Le formule del riempimento** `f`, con `b` sotto e `s` sopra:

| Metodo | Formula |
|---|---|
| Colore brucia | `brucia(b, 1 - f(1 - s))` |
| Lineare brucia | `b - f(1 - s)` |
| Colore scherma | `scherma(b, f·s)` |
| Lineare scherma | `b + f·s` |
| Luce vivida | `vivida(b, 0.5 + f(s - 0.5))` |
| Luce lineare | `b + f(2s - 1)` |
| Miscela dura (`f` < 1) | `(b - f(1 - s)) / (1 - f)` |
| Differenza | `abs(b - f·s)` |

Il colore del livello va verso il neutro del metodo, e dove c'è qualcosa sotto l'effetto ha peso intero. L'alfa finale è `ab + as·f·(1 - ab)`; per un livello ritagliato resta `ab`. Con gli altri metodi, *Dissolvi* compreso, il riempimento si moltiplica con l'opacità.

> [!IMPORTANT]
> Verificate su 134 confronti: 121 entro 3 su 255. Gli altri 13 sono pochi punti (al massimo lo 0,6%) di *Colore più scuro*, *Colore più chiaro*, *Dividi* e *Tonalità*, che con il riempimento non hanno formule nuove. Chi tocca una formula ripete la verifica.

**Le scelte:** Unisci sotto porta il riempimento nei pixel e lo rimette al 100%, così l'immagine non cambia; se il livello unito era ritagliato sull'altro, il fondo lo tiene. Con gli strumenti di `_strumentiPittura` i tasti non toccano il livello.

> [!NOTE]
> `Fusione.Presente` salta i livelli con il riempimento a 0. Fanno eccezione quelli con la foratura o con ritagliati che si mescolano da soli (§ 9.31), e quelli con effetti, che si vedono anche senza contenuto (§ 9.32).

**Un limite:** con BlocNum acceso, Shift e un numero del tastierino arrivano ad Avalonia come Fine, Freccia giù e così via. Per il riempimento valgono solo i numeri in alto.

### 9.26 Gruppi di livelli (fase 5)

**ID:** `layer.new.group`, `layer.new.groupFromLayers`, `layer.groupLayers` (Ctrl+G), `layer.ungroupLayers` (Ctrl+Shift+G), `layer.mergeGroup`; fuori dai menu `layer.setExpanded`, `layer.expandAllGroups`, `layer.collapseAllGroups`.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/GruppiLivelli.cs` | Crea, raggruppa, separa, elimina solo il gruppo; `Contenuto`, `Contenitori`, `Principali`, `ConContenuto`, `Visibile` |
| `Modello/AlberoLivelli.cs` | La pila come albero (`NodoLivello`), per chi sposta livelli, e ritorno alla lista |
| `Modello/Fusione.cs` | `Disegna` ricorsiva, *Attraversa*, ritagliati su un gruppo (`NellaForma`) |
| `Enums/RispostaGruppo.cs`, `Views/ConfermaWindow` | La domanda di Elimina gruppo |
| `Views/NuovoLivelloWindow` | `ChiediGruppo`: nome, colore, metodo, opacità |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `AggiungiGruppo`, `Raggruppa`, `Separa`, `UnisciGruppo`, `ApriGruppi`, `EliminaGruppo` |
| `ViewModels/Pannelli/LivelliViewModel.cs`, `Views/Pannelli/LivelliView` | Freccia, cartella, rientro, trascinamento dentro e fuori |
| `Servizi/Salvataggio/FormatoPsd.cs` | I gruppi nel blocco `lsct` |

**La pila resta una lista.** Un gruppo è un `Livello` con `Gruppo = true`, senza pixel suoi (una bitmap 1 × 1 condivisa). Il contenuto è il tratto di livelli subito sotto di lui con `Profondita` maggiore, quindi ogni indice continua a valere:

```csharp
foreach (int i in GruppiLivelli.Contenuto(stato, indiceGruppo))
{
   Livello dentro = stato.Livelli[i];
}
```

**Chi sposta, aggiunge o toglie livelli passa dall'albero**, che tiene in regola profondità e ritaglio:

```csharp
AlberoLivelli albero = AlberoLivelli.Da(stato);
NodoLivello nodo = albero.Nodi[indice];
nodo.Togli();
padre.Inserisci(posto, [nodo]);
return albero.Stato(stato, [nodo]);
```

**Regole per un comando nuovo:**

- Con un gruppo selezionato si lavora su `Principali` (senza i livelli già compresi in un gruppo scelto) o su `ConContenuto`, secondo il comando.
- Un livello si vede se lo dice `GruppiLivelli.Visibile`, non il solo `Livello.Visibile`: contano anche i gruppi che lo contengono.
- Per i blocchi si chiede `BlocchiLivelli.Vale(stato, indice, blocco)`: *Tutto* su un gruppo vale per il contenuto. Un gruppo ha solo Annidamento e Tutto.
- I metodi si leggono da `AspettoLivelli.Metodi` (27) o `MetodiGruppo` (con `Attraversa`), mai dall'enum.
- Aprire e chiudere non è un'operazione: `Documento.ApriGruppi` non aggiunge righe alla cronologia.

**Comporre un gruppo.** Con *Attraversa* al 100% il contenuto si disegna direttamente su ciò che c'è sotto; sotto il 100% si fa la via di mezzo fra l'immagine prima e dopo il gruppo. Con gli altri metodi il gruppo si compone in un `SaveLayer` isolato e poi si fonde. *Dissolvi* ha una superficie a parte, perché i puntini restino fermi sul documento.

> [!IMPORTANT]
> Verificato su 27 documenti con gruppi annidati, ritagliati, con metodi e opacità diverse: scarto massimo di 3 su 255. Chi tocca `Disegna` ripete la verifica.

**Nel PSD** un gruppo occupa due record: la riga del gruppo (`lsct` 1 se aperto, 2 se chiuso) e la chiusura `</Layer group>` (3) sotto il contenuto. *Attraversa* è `pass` dentro il blocco `lsct`.

**Le scelte:** la domanda di Elimina gruppo non si può spegnere, perché è una scelta e non una conferma. Un gruppo fatto da un solo livello resta aperto, da più livelli nasce chiuso. Unire un gruppo vuoto dà un livello vuoto.

### 9.27 Livelli collegati (fase 5)

**ID:** `layer.linkLayers` (collega o scollega), `layer.selectLinked`; fuori dai menu `layer.toggleLink` (disattiva e riattiva).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/CollegaLivelli.cs` | `Collega`, `Scollega`, `Attiva`, `Compagni`, `ConCollegati`, `Pulisci` |
| `Modello/Livello.cs` | `Collegamento` (0 = nessuno), `CollegamentoDisattivato` |
| `Modello/StatoDocumento.cs` | Ogni stato nuovo toglie i collegamenti rimasti con un livello solo |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `Collega`, `SelezionaCollegati`, `CommutaCollegamento` |
| `ViewModels/Pannelli/LivelliViewModel.cs`, `Views/Pannelli/LivelliView` | Pulsante, catena sulla riga (`Catena`, `CatenaDelGruppo`, `Scollegato`), Shift e Alt+clic |
| `Servizi/Salvataggio/FormatoPsd.cs` | Risorse `0x0402` e `0x0430` |

**Un collegamento è un numero.** I livelli con lo stesso `Collegamento` sono collegati; i numeri li dà `CollegaLivelli.Nuovo()` e non si ripetono fra documenti. Non serve tenerli in ordine: eliminando o unendo livelli, `StatoDocumento` chiama `Pulisci` e chi resta solo perde il suo.

**Chi sposta, trasforma o allinea lavora su `ConCollegati`**, non sui soli `Selezionati`:

```csharp
IReadOnlyList<int> daSpostare = CollegaLivelli.ConCollegati(stato, stato.Selezionati);
```

L'elenco comprende i livelli indicati e quelli che li seguono. Un livello con il collegamento disattivato non porta nessuno e non segue nessuno. Restano a chi chiama il contenuto dei gruppi (`GruppiLivelli.ConContenuto`) e i blocchi: se un collegato ha la posizione bloccata, lo spostamento va rifiutato.

**Le copie** (`DuplicaLivelli.Copie`): di un livello solo tiene il numero dell'originale; più copie insieme, un gruppo o un altro documento prendono numeri nuovi. Una copia nasce sempre con il collegamento attivo.

**Nel PSD** la risorsa `0x0402` ha un numero a 16 bit per ogni riga, compresa quella che chiude un gruppo (0 = non collegato); la `0x0430` un byte per riga, 0 se il collegamento è disattivato. Si scrivono solo se c'è almeno un collegamento.

**Le scelte:** la selezione dei collegati non aggiunge una riga alla cronologia, come ogni altra selezione. Nel pannello la catena compare solo per i livelli selezionati e i loro compagni; i livelli di un gruppo collegato l'hanno attenuata, tranne quando il collegamento del gruppo è disattivato.

### 9.28 Maschera di livello (fase 5)

**ID:** nel menu `layer.layerMask.mostraTutto`, `.nascondiTutto`, `.daTrasparenza`, `.elimina`, `.applica`, `.disattiva`, `.scollega`, `.edit`, `.moveTo`, `.options`; `view.layerMask` (solo la maschera), `layer.toggleMaskOverlay` (`\`); fuori dai menu `channel.target.layerMask` (`Ctrl+\`) e `channel.target.composite` (`Ctrl+2`). Da fare con le selezioni: `.mostraSelezione`, `.nascondiSelezione` e `select.loadLayerMask`, `select.addLayerMask`, `select.subtractLayerMask`, `select.intersectLayerMask`.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/MascheraLivello.cs` | La maschera: `Pixel` (un byte per punto), `Fuori` (il grigio oltre il quadro), `Disattivata`, `Scollegata`; densità e sfumatura al § 9.29 |
| `Modello/MascheraLivelli.cs` | `Aggiungi`, `Elimina`, `Applica`, `Disattiva`, `Scollega`, `Sposta`, chi può (`Aggiungibili`, `Eliminabili`, `Applicabili`, `Spostabile`), `Attiva`, `Mostra` |
| `Modello/Fusione.cs` | La maschera nella composizione (`Foglio`) |
| `ViewModels/Documenti/DocumentoViewModel.Maschera.cs` | Su che cosa si lavora (`MascheraAttiva`) e come si vede (`VistaMaschera`) |
| `ViewModels/MainWindowViewModel.Maschere.cs` | Comandi, domande, voci di menu accese e spente |
| `ViewModels/Pannelli/LivelliViewModel.Maschera.cs`, `Views/Pannelli/LivelliView` | Seconda miniatura, catena, clic, trascinamento |
| `ViewModels/Domanda.cs`, `Views/ConfermaWindow` | Domanda con una o due risposte oltre ad Annulla |
| `Views/OpzioniMascheraWindow` | Colore e opacità della sovrapposizione, con la prova sul quadro |
| `Servizi/Salvataggio/FormatoPsd.cs` | Il canale della maschera |

**La maschera fa parte del livello** e segue le regole dello stato immutabile (§ 7.1): la sua bitmap non si modifica mai sul posto, la cronologia la possiede e la libera come i pixel. Chi crea livelli con `with` la porta con sé; chi cambia dimensioni o posto dei pixel deve cambiare anche lei (`RotazioneImmagine`, `MascheraLivelli.In` per la copia in un altro documento).

```csharp
MascheraLivello? maschera = MascheraLivelli.Attiva(livello);   //null se non c'è o è disattivata
Modifica(documento, nome, id, s => MascheraLivelli.Aggiungi(s, TipoMaschera.MostraTutto, nomeSfondo));
```

**Bersaglio e vista non sono nel documento.** Stanno in `DocumentoViewModel`, legati all'`Id` del livello: non aggiungono righe alla cronologia e non segnano il documento come modificato. Uno strumento che dipinge guarda `MascheraAttiva` per sapere se lavora sui pixel o sulla maschera. Con `VistaMaschera` diversa da *Immagine* il quadro si compone come sempre e poi passa da `MascheraLivelli.Mostra`; salvataggio e miniature non la vedono mai.

**La composizione.** La maschera moltiplica l'alfa del livello; per un gruppo isolato, quella del risultato. Un gruppo che *attraversa* è diverso: dove la maschera è grigia si vede una via di mezzo fra l'immagine **prima** e **dopo** il gruppo (`FraPrimaEDopo`). Gli strati della tela non lasciano rileggere che cosa c'era prima, quindi solo in quel caso `Foglio` disegna su superfici separate.

**Da trasparenza** rende opachi i pixel. Il colore dei punti che erano del tutto trasparenti è quello che la bitmap conserva: non se ne può ricavare un altro.

**Nel PSD** la maschera è il canale -2 del livello, ridotto al rettangolo in cui è diversa da `Fuori`; nei dati della maschera ci sono il rettangolo, il grigio esterno e i bit *scollegata* (1) e *disattivata* (2). Quella di un gruppo sta nella riga del gruppo.

**Le domande** passano da `RichiestaDomanda` con una `Domanda`: titolo, testo, una o due risposte e, se `Spegnibile`, *Non chiedere più*. Con questa casella si ricorda anche la risposta (`ApplicaMascheraTolta`).

> [!IMPORTANT]
> La composizione con le maschere è stata verificata su 16 documenti di prova (livelli, gruppi isolati e che attraversano, ritaglio, riempimento, metodi diversi, maschere disattivate): scarto massimo 1 su 255 (*Dissolvi* escluso, i puntini sono casuali). Chi tocca `Foglio` o `Disegna` ripete la verifica.

### 9.29 Proprietà della maschera (fase 5)

**ID:** fuori dai menu `layer.layerMask.density`, `.feather` (portano il fuoco nel campo del pannello), `.invert`, `.resetProperties`; `image.adjustments.inverti` (`Ctrl+I`) inverte la maschera quando si lavora su di lei, mentre sui pixel resta da fare con le regolazioni.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/MascheraLivello.cs` | `Densita`, `Sfumatura`, `Sfumata`; `Visti` e `Densi`; `ConSfumatura`, `ConPixel`, `Copia` |
| `Modello/ProprietaMaschera.cs` | `Densita`, `Sfumatura`, `Inverti`, `Ripristina` sulle maschere dei livelli selezionati; limiti, arrotondamento e lettura dei numeri scritti |
| `Modello/SfumaMaschera.cs` | La sfocatura |
| `ViewModels/Pannelli/ProprietaViewModel.cs`, `Views/Pannelli/ProprietaView` | Il pannello: miniatura, campi, pulsanti, menu ☰, prova sul quadro |
| `ViewModels/Pannelli/CampoNumerico.cs`, `Views/Pannelli/CampoNumericoView` | Il campo con etichetta e cursore, comune a tutti i pannelli |
| `ViewModels/Pannelli/CampoMaschera.cs` | Densità e sfumatura come `CampoNumerico` |
| `ViewModels/MainWindowViewModel.Maschere.cs` | Comandi, `CambiaProprietaMaschera`, `ConfermaPannelli` |
| `Servizi/Salvataggio/FormatoPsd.cs` | I parametri della maschera |

**I grigi non cambiano.** `Pixel` resta la maschera com'è stata fatta; densità e sfumatura dicono solo come si vede. Chi compone, mostra o applica una maschera legge `Visti` (i grigi sfumati) e poi passa da `Densi` (il grigio che si vede per ognuno dei 256, `null` se la densità è piena); chi la modifica o la salva legge `Pixel`.

```csharp
SKBitmap grigi = maschera.Visti;       //sfumati, se c'è la sfumatura
byte[]? densi = maschera.Densi;        //null: densità 100, i grigi valgono così
MascheraLivello nuova = maschera.ConPixel(pixel, fuori);   //rifà anche la copia sfumata
```

> [!IMPORTANT]
> Chi cambia i pixel di una maschera usa `ConPixel`, mai `with { Pixel = … }`: la copia sfumata resterebbe quella vecchia. `Sfumata` è una bitmap dello stato come le altre: `StatoDocumento.Bitmap` la elenca e la cronologia la libera.

**La densità** attenua il nero dopo la sfumatura: `255 − (255 − grigio) × densità / 255`, con la densità da 0 a 255.

**La sfumatura** è una gaussiana con quella deviazione, fatta con tre medie mobili per direzione: il tempo non dipende dal raggio (da 60 a 115 ms su 21 megapixel). La larghezza della media può avere una parte frazionaria, così valgono anche i decimali.

**Ai bordi del quadro** ogni riga e ogni colonna continua con il suo primo e il suo ultimo grigio (`Linee.Prolunga`). `Fuori` non c'entra: serve ai file, a chi porta la maschera in un documento più grande e agli effetti di un livello la cui trasparenza non dà la forma. Una maschera di un solo grigio quindi resta com'è, con qualunque sfumatura. Le medie lasciano fuori dal calcolo i punti più esterni, perciò il prolungamento va scritto in tutti e due gli spazi di lavoro.

**La prova sul quadro.** Muovendo il cursore arrivano più valori di quanti se ne possano calcolare: `ProprietaViewModel.Anteprima` tiene solo l'ultimo e lo calcola con priorità bassa, dopo i movimenti del mouse già arrivati. Le bitmap delle prove non sono nella cronologia: le libera il pannello.

**Confermare prima di altro.** `ConfermaPannelli` conferma ciò che è in sospeso nei pannelli Livelli e Proprietà; lo chiamano `Esegui`, i tasti dei livelli e `ChiudiDocumenti`; al cambio di scheda ogni pannello conferma i suoi, quando riceve il documento nuovo. Un pannello nuovo con campi da confermare si aggiunge lì.

**Un numero in un altro pannello** è una classe che eredita da `CampoNumerico`: dice limiti, passo, testo, come si prova e come si applica. Tasti, rotellina, etichetta da trascinare e cursore li dà `CampoNumericoView`. Con `CursoreInVista` il cursore sta sotto il campo invece che in una tendina; `DaCursore` e `InCursore` danno una corsa non lineare, come quella della sfumatura.

**Nel PSD** i dati della maschera hanno anche il bit 16, che annuncia i parametri: un byte che dice quali ci sono (1 densità, 2 sfumatura), la densità in un byte e la sfumatura in un `double` big endian. Il canale contiene i grigi originali.

> [!NOTE]
> La composizione con densità e sfumatura è stata verificata ridisegnando 304 file (288 PSD e 16 PSB) con un programma esterno: quattro maschere che toccano i bordi, `Fuori` nero e bianco, su livelli, gruppi, riempimenti e ombre, anche invertite, ruotate, applicate e con la densità a metà. Scarto massimo 2 su 255, e 7 con una sfumatura di 2,5 pixel: sotto i 5 pixel qui la gaussiana è quella esatta. Senza sfumatura i file hanno gli stessi byte di prima. A 21 megapixel la sfumatura richiede circa 70 millisecondi, con qualunque raggio.

### 9.30 Maschera di ritaglio (fase 5)

**ID:** `layer.createClippingMask` (Livello, ☰, tasto destro sulla riga, `Ctrl+Alt+G`) e, fuori dai menu, `layer.releaseClippingMask`. La voce è una sola: `AggiornaVociLivelli` le dà il titolo dell'uno o dell'altro con `LivelliViewModel.TitoloRitaglio`.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/RitaglioLivelli.cs` | `Sotto`, `Ritagliabile`, `Creabile`, `Rilasciabile`, `Crea`, `Rilascia` |
| `ViewModels/MainWindowViewModel.Livelli.cs` | `Ritaglia` per i livelli selezionati, `CommutaRitaglio` per una riga |
| `ViewModels/Pannelli/LivelliViewModel.cs` | `ProvaRitaglio` (che cosa farebbe il clic su un bordo), `PuoRitagliare`, `TitoloRitaglio`, `MotivoNoRitaglio` |
| `Views/Pannelli/LivelliView.axaml.cs` | Alt sul bordo: `Bordo`, `MostraBordo`, `BordoPremuto`, `RilasciaBordo` |
| `Views/Pannelli/CursoreRitaglio.cs` | I due puntatori |

**Il dato** è solo `Livello.Ritaglio`: il fondo non è scritto da nessuna parte, è il primo non ritagliato sotto, nello stesso gruppo. Per questo `Rilascia` libera anche i ritagliati sopra (`AlberoLivelli.RitagliatiSopra`): lasciati com'erano, cambierebbero fondo.

```csharp
int sotto = RitaglioLivelli.Sotto(stato, indice);   //salta un gruppo con tutto il suo contenuto; -1 se non c'è
Modifica(documento, nome, id, s => RitaglioLivelli.Crea(s, s.Selezionati));
```

> [!IMPORTANT]
> Il ritaglio di livelli che ci sono già si cambia solo con `RitaglioLivelli`, che conosce i casi impossibili: gruppi, Sfondo, livello più basso della pila o di un gruppo. Chi sposta, aggiunge o toglie livelli continua a passare da `AlberoLivelli`, che lo rimette a posto (§ 9.26).

**Il bordo.** `Bordo` cerca una riga che finisce entro 4 punti dal puntatore. Con il solo Alt il bordo viene prima dei pulsanti della riga (catena, freccia del gruppo, miniature); la colonna dell'occhio resta all'occhio. Premendo si ricorda la riga sopra, e si agisce al rilascio: se nel frattempo il puntatore si è spostato è cominciato il trascinamento di una copia. Alt premuto o lasciato a mouse fermo aggiorna puntatore e linea dai tasti della finestra.

**I puntatori** si disegnano con `RenderTargetBitmap` alla scala dello schermo e si tengono da parte per scala: un cursore fatto con un'immagine non si ingrandisce da solo.

**Le righe restano quelle.** Cambiando solo il ritaglio il pannello aggiorna `Ritagliato` e `Fondo` senza rifare l'elenco (`PerLaRiga` non guarda il ritaglio): così il puntatore resta sulla stessa riga e un secondo clic torna indietro.

**Con il filtro** due righe vicine possono non esserlo nella pila: `ProvaRitaglio` confronta `Sotto` con la riga che si vede e, se il fondo è nascosto, dà il motivo invece di ritagliare.

> [!NOTE]
> Le regole sono state verificate su 114 selezioni di prova, la composizione su 5 documenti salvati in PSD e in PSB e riaperti: scarto massimo 1 su 255.

### 9.31 Stile livello: Opzioni di fusione (fase 5)

**ID:** `layer.layerStyle.opzioniDiFusione` (Livello › Stile livello, ☰, tasto destro sulla riga, pulsante Stile, doppio clic sulla riga). Gli altri `layer.layerStyle.*` sono gli effetti (§§ 9.32–9.39) e le loro copie (§ 9.40): nella finestra e nel menu del pulsante si vedono spenti e si accendono da soli quando il catalogo li dà per `Completata`.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/FusioneAvanzata.cs`, `Modello/SoglieFusione.cs` | I dati: canali, foratura, caselle, soglie di Fondi se |
| `Enums/Foratura.cs`, `CanaliFusione.cs`, `CanaleFondiSe.cs` | Le scelte |
| `Modello/StileLivello.cs` | `OpzioniFusione` (tutto ciò che c'è nella pagina), `Possibile`, `Imposta` |
| `Modello/Fusione.Avanzata.cs` | La composizione dei livelli con opzioni avanzate |
| `ViewModels/StileLivelloViewModel.cs` | La finestra, l'esempio, `Descrivi` per il segno della riga |
| `ViewModels/MainWindowViewModel.StileLivello.cs` | Il flusso: anteprima, conferma, motivo quando non si può |
| `Views/StileLivelloWindow.axaml(.cs)`, `Views/BarraSoglie.cs` | La finestra e la barra con i cursori divisibili |
| `Servizi/Salvataggio/FormatoPsd.cs` | Soglie e blocchi delle opzioni |

**Il dato** è `Livello.Avanzata`, immutabile, con `FusioneAvanzata.Predefinita` per un livello nuovo. `Avanzata.Cambiata` decide segno e filtro.

```csharp
OpzioniFusione opzioni = OpzioniFusione.Di(livello) with
{
   Riempimento = 0,
   Avanzata = livello.Avanzata with { Foratura = Foratura.Profonda }
};
documento.MostraAnteprima(StileLivello.Imposta(stato, indice, opzioni));                            //durante la prova
Modifica(documento, nome, "layer.layerStyle.opzioniDiFusione", s => StileLivello.Imposta(s, indice, opzioni));   //una sola volta, con OK
```

**La composizione.** I livelli senza opzioni avanzate (`Semplice`) seguono la strada di sempre, e il loro risultato non cambia di un punto. Gli altri passano da `Avanzato`: si preparano a parte i pixel, la forma e, se serve, ciò che si scopre, poi un programma SkSL li unisce a ciò che c'è sotto. Le regole:

| Opzione | Regola |
|---|---|
| Canali esclusi | Resta il valore premoltiplicato di sotto; l'alfa è il massimo dei due |
| Soglie | Nero `(v − da + 1) / (a − da + 1)`, bianco `(a − v + 1) / (a − da + 1)`, tenuti fra 0 e 1 e arrotondati in basso a 1/255. Si prende il minore dei due; il maggiore, se il nero supera il bianco. Grigio = `(4915 R + 9667 G + 1802 B + 8192) / 16384` |
| Soglie del livello sottostante | Dove sotto è trasparente non contano; dentro una maschera di ritaglio contano per intero. Con i ritagliati non insieme velano anche loro: `coperto` le porta alla fine, in `ConForma`. Per un gruppo che attraversa il suo contenuto si prepara con `SenzaSoglieSotto()`, altrimenti conterebbero due volte |
| Soglie del livello sottostante, in un gruppo che attraversa con effetti o foratura | Velano anche gli effetti, la traccia e il buco: arrivano alla fine per tutto (`soglieAllaFine`), e il contenuto si prepara senza. Le soglie del gruppo stesso e il riempimento velano invece solo il contenuto |
| Soglie *Questo livello* di un gruppo che attraversa | Guardano i colori del gruppo già mescolati con quello che c'è sotto, con i ritagliati e gli effetti interni se ne fanno parte, non quelli del gruppo da solo |
| Soglie del livello con gli otto metodi del § 9.25 | Agiscono come il riempimento, punto per punto: `pieno · mostrato(s)` ammorbidisce il colore (`ElementoConSoglie`, `LivelloPienoConSoglie`, con `MescolaTratti`). Quelle di sotto agiscono sempre come l'opacità |
| *La trasparenza dà forma al livello* spenta, con gli otto metodi del § 9.25 | La trasparenza del livello non è più un bordo: agisce come il riempimento, anche al 100%, e ammorbidisce il colore. La forma è tutta la maschera, o tutto il quadro, e `min(s.a / f, 1)` si moltiplica con riempimento e soglie nello stesso `ElementoConSoglie`. Con gli altri metodi, senza foratura, effetti o ritagliati separati, il risultato non cambia |
| Soglie di un livello in *Dissolvi* | Velano i puntini, non li scelgono: quali punti si vedono lo dicono opacità, riempimento e trasparenza, e le soglie dicono quanto |
| Foratura | Il livello si mescola con ciò che si scopre, e il risultato prende il posto di ciò che c'era, secondo forma × opacità. Le soglie nascondono i pixel, non il buco. In *Dissolvi* anche il buco è a puntini, gli stessi della forma |
| Che cosa si scopre | `Fori`: lo Sfondo visibile, o la trasparenza. In un gruppo che attraversa la superficiale si ferma sotto il gruppo; un gruppo che si unisce da solo ferma tutte e due |
| Ritagliati non insieme | Il fondo si mescola come se non avesse bordi, sopra vanno i ritagliati, e la forma del fondo si applica alla fine |
| Gruppo che attraversa, con ritagliati, soglie, foratura o riempimento sotto 100 | Il contenuto si mescola con ciò che c'è sotto e poi si tolgono i bordi (`GruppoPieno`). Dove un livello del gruppo copre in parte, con metodi come *Moltiplica* il colore sta a metà fra quello mescolato e il suo, tanto più quanto il foglio è scoperto: il peso è (1 - foglio) × (1 - livello), solo dove sotto al gruppo c'è qualcosa, e per un gruppo o un livello con opzioni avanzate opacità e maschera non contano (`NelFoglio`, `incontro`). Con gli otto metodi del § 9.25 e il riempimento del livello al 100% resta quello mescolato (`ConIncontro`) |
| Livello senza effetti sopra e senza foratura, con un metodo diverso da *Normale* e *Dissolvi*, dentro uno di questi gruppi | Il colore si calcola direttamente (`ColoriSulFoglio`, `ColoriNelFoglio`). `parte` è quanto il livello copre; con gli otto metodi del § 9.25 è invece quanto il colore si ammorbidisce (riempimento, soglie *Questo livello*, trasparenza che non dà la forma), e la forma con l'opacità arriva alla fine. Con `unione` = foglio + `parte` × (1 - foglio) il colore si mescola con `x` = sotto + (dietro - sotto) / `unione`, cioè con quello del foglio riportato a tutta la copertura dei due, ammorbidito di `parte` / `unione`; poi si divide con il colore del livello, che pesa `parte` × (1 - `unione`). Con gli altri metodi, per un gruppo o un livello con canali esclusi o soglie di sotto, opacità e maschera arrivano alla fine. Gli otto metodi passano di qui solo se qualcosa ammorbidisce il colore (`ConColoriSulFoglio`); con riempimento, soglie e trasparenza al massimo la formula dà lo stesso colore mescolato di sempre |
| Gruppo con un altro metodo, anche *Normale*, dentro uno di questi gruppi che attraversano | Il contenuto si mescola con quello che c'è sotto al gruppo di fuori, senza contare i livelli che ha accanto; poi si tolgono i bordi e l'insieme li copre con il metodo del gruppo (`Fori.Base`, `SullaBase`). Resta un'unione a sé se ha riempimento sotto 100, soglie, foratura, effetti o ritagliati suoi (`ComeSeAttraversasse`). Da fuori e da dentro i ritagliati contano anche se sono nascosti (`HaRitagliati`) |
| Canali esclusi e soglie del livello sottostante, di un livello o di un gruppo dentro uno di questi gruppi che attraversano | L'insieme si prepara su un foglio vuoto, e quello che c'è sotto al gruppo serve solo a mescolare i colori. Le soglie guardano il foglio, cioè i livelli del gruppo che vengono prima: dove non ce ne sono non nascondono niente. Un canale escluso resta com'era sul foglio, nero dove il foglio era vuoto (`SulFoglio`, `Fori.Dentro`) |
| Traccia con *Sovrastampa* e soglie del livello sottostante, dentro uno di questi gruppi | Le soglie velano anche la forza della traccia, come fuori dai gruppi (§ 9.33), ma guardano il foglio: con il livello sopra dentro la forma, com'era prima di lui fuori. Il livello si disegna prima sul foglio da solo, per ricordare quanto è coperto ogni strato, poi con quello che c'è sotto al gruppo, che si toglie dai colori prima di guardarli (`VelaturaTraccia`, `InizioVelatura`). Gli strati si riusano nello stesso ordine: chi aggiunge un passaggio alla traccia deve farlo uguale in tutti i disegni |
| Tracce, e livello con effetti e un metodo suo, dentro uno di questi gruppi (`ConColoriDelGruppo`) | Il livello e ogni traccia si disegnano come se non avessero bordi, e ognuno si mescola con la stessa formula della riga qui sopra dei livelli senza effetti (`Colpito`, `MescolaSulFoglio`): `parte` è il riempimento del livello o l'opacità della traccia, con ogni metodo; forma e opacità del livello arrivano alla fine. Serve sapere quanto copre già quello che c'è dietro (`ColoriDelGruppo`): il foglio, più le ombre e i bagliori sotto il livello e, per una traccia con *Sovrastampa*, il livello e le tracce più basse. Vale anche per le parti che uno smusso prepara a parte (`ParteTraccia`): la sua luce si aggiunge dopo, sui colori già mescolati. La via di mezzo di `NelFoglio` allora non si usa |
| Via di mezzo di un livello con effetti che fora, o in *Dissolvi* (`ConIncontro`) | Sono i casi che restano con `NelFoglio`. Con il riempimento a 100 gli effetti la tolgono al livello; una traccia con uno di quei metodi e l'opacità sotto 100 la rimette |
| Soglie *Questo livello* di un gruppo che attraversa, dentro uno di questi gruppi che attraversano | Guardano i colori mescolati con quello che c'è sotto anche quando il gruppo si ridisegna da solo, per i bordi di quello di fuori: la prima volta i colori si ricordano (`Mescolati`, `Ricorda`). Per questo il contenuto si mescola prima di disegnare i bordi. Anche la forma da cui escono ombre, tracce e bagliori del gruppo di fuori si prepara così (`ConSoglieMescolate`, `Mista`, `ComponiDaSolo`): dipende da tutta la pila, e si rifà se cambia un livello sotto |

> [!TIP]
> Un gruppo che attraversa, con tutto in *Normale*, dà lo stesso risultato se si unisce da solo: `TuttoNormale` lo riconosce e sceglie la strada veloce (21 megapixel: 31 ms invece di 890).

**Tempi** su 21 megapixel e tre livelli: canali o Fondi se 315 ms, foratura 530, ritagliati non insieme 550. Senza opzioni avanzate sono quelli di prima.

**Gli altri comandi.** `UnisciLivelli` applica ai pixel le opzioni di chi arriva e lascia a chi riceve le sue; con più livelli insieme il risultato ha quelle predefinite, un gruppo unito quelle del gruppo. Un comando nuovo che crea un `Livello` da capo decide che cosa farne.

**Nel PSD** le soglie stanno nei 40 byte degli intervalli di fusione (grigio, rosso, verde, blu, ognuno per il livello e per ciò che c'è sotto); le altre opzioni nei blocchi `brst` (canali esclusi), `knko` (foratura), `infx`, `clbl`, `tsly`, `lmgm`, `vmgm`.

**La barra** è un controllo disegnato: `BarraSoglie` non sa niente del livello, ha solo `Soglie`, `Canale` e i due colori. Con Alt il cursore intero si divide, e si muove la metà dalla parte in cui si va.

> [!IMPORTANT]
> `Fusione.Presente` non salta più un livello con il riempimento a 0 se buca, o se dà la forma a ritagliati che si mescolano da soli. Lo stesso vale per un livello con effetti (§ 9.32).

> [!NOTE]
> Verificata su 152 documenti di prova: la maggior parte entro 2 su 255, quasi tutti entro 6. Restano differenze più grandi, su pochi punti dei bordi sfumati, con due metodi diversi da *Normale* sovrapposti dentro un gruppo che attraversa e con forature una dentro l'altra (fino a 19 su 255; oltre solo in qualche punto isolato). 216 composizioni senza opzioni avanzate sono identiche a prima, byte per byte.

### 9.32 Gli effetti di livello: Sovrapposizione colore (fase 5)

**ID:** `layer.layerStyle.sovrapposizioneColore` (menu, pulsante Stile, finestra), `layer.setEffectsVisible` (occhi e *Disattiva effetti di livello*), `layer.setEffectsExpanded` (freccia). È il primo effetto, e porta ciò che serve agli altri.

**File:**

| File | Cosa fa |
|---|---|
| `Enums/TipoEffetto.cs` | I tipi, nell'ordine in cui si disegnano: il primo sta più in alto |
| `Modello/EffettiLivello.cs` | `EffettoLivello`, `SovrapposizioneColore`, `EffettiLivello` |
| `Modello/Fusione.Effetti.cs` | Come si disegnano |
| `Modello/StileLivello.cs` | `OpzioniFusione.Effetti`, `ImpostaEffetti` per occhi e cestino |
| `ViewModels/StileLivelloViewModel.Effetti.cs` | La pagina, i colori recenti, i valori predefiniti |
| `ViewModels/MainWindowViewModel.StileLivello.cs` | Apertura sulla pagina giusta, occhi, eliminazione, freccia |
| `ViewModels/Pannelli/LivelliViewModel.Effetti.cs` | `RigaEffetto`, i menu *fx* |
| `Views/SceltaColoreWindow` | Il colore, con la prova sul quadro |
| `Servizi/Salvataggio/FormatoPsd.Effetti.cs` | Il blocco `lfx2` |

**Il dato** è `Livello.Effetti`: un elenco immutabile, dal più alto al più basso, più l'interruttore di tutti (`Visibili`). Ogni effetto è un `record` con `Acceso`, `Metodo`, `Opacita` e i valori suoi. L'elenco accetta più copie dello stesso tipo (§ 9.40): `Con` sostituisce la prima.

```csharp
SovrapposizioneColore blu = SovrapposizioneColore.Iniziale with { Colore = new SKColor(30, 90, 220), Opacita = 0.6 };
EffettiLivello effetti = livello.Effetti.Con(blu);          //al posto di quello dello stesso tipo, o al posto che gli spetta
Modifica(documento, nome, "layer.layerStyle.sovrapposizioneColore", s => StileLivello.ImpostaEffetti(s, indice, effetti));
```

`Vuoto` dice se ce ne sono, `SiVedono` se almeno uno cambia l'immagine: il filtro usa il primo, la composizione il secondo. Un effetto con opacità 0 non conta, tranne una Traccia senza *Sovrastampa*: prende comunque il posto del livello, e lì si vede quello che c'è sotto.

**La composizione** ha due strade:

| Quando | Come |
|---|---|
| L'effetto fa solo da tinta dei pixel (`SoloTinta`): livello in *Normale* con riempimento 100, oppure *Fondi effetti interni come gruppo* | Un filtro di colore, insieme al livello: su 21 megapixel non costa quasi niente |
| Gli altri casi | Il livello si mescola con ciò che c'è sotto come se non avesse bordi, sopra vanno gli effetti (`DisegnaEffetti`), e alla fine tutto prende la forma del livello (§ 9.31) |

- L'opacità del livello vale anche per gli effetti, il riempimento no. L'opacità *dell'effetto* agisce come un riempimento: con gli otto metodi del § 9.25 ammorbidisce la tinta.
- *Fondi se* del livello nasconde i suoi pixel, non gli effetti; quello del livello sottostante nasconde tutti e due.
- `Fusione.Presente` tiene un livello con il riempimento a 0 se i suoi effetti si vedono.

**Chi crea o unisce livelli** decide che cosa fare degli effetti. `UnisciLivelli`: chi riceve tiene i suoi e il suo riempimento; quelli di chi arriva, e di un gruppo unito, entrano nei pixel. Le righe aperte o chiuse (`Livello.EffettiAperti`) si cambiano con `Documento.ApriEffetti`, che come `ApriGruppi` non crea uno stato.

**Nel pannello** `RigaLivello.Altezza` comprende le righe degli effetti, `AltezzaRiga` è solo quella del livello: chi trascina o cerca il bordo fra due righe sceglie quella giusta. Mentre la finestra è aperta la riga mostra gli effetti in prova (`ProvaEffetti`).

**Il colore** si sceglie con `SceltaColoreWindow.Scegli(proprietaria, iniziale, prova, titolo)`: con `prova` la finestra chiama a ogni cambio, mostra *Nuovo* e *Attuale* e con Annulla rimette il colore di partenza.

**Nelle impostazioni:** `SovrapposizioneColore` (i valori predefiniti, `null` se sono quelli originali) e `ColoriRecenti` (dieci).

**Nel PSD** il blocco `lfx2` è un descrittore: `masterFXSwitch` per l'interruttore di tutti e un oggetto `SoFi` con `enab`, `Md  `, `Clr ` e `Opct`. Con più copie il blocco è `lmfx` (§ 9.40).

**Aggiungere un effetto:** i tipi ci sono già tutti in `TipoEffetto`; servono un record derivato da `EffettoLivello`; il disegno in `Fusione.Effetti` (e che cosa ne pensa `SoloTinta`), o come ai §§ 9.33–9.39 se esce dal bordo; la pagina nella finestra; l'oggetto in `FormatoPsd.Effetti`; lo stato `Completata` nel catalogo, che accende voci di menu, elenco della finestra e filtro.

> [!NOTE]
> Verificato su 220 documenti PSD e 64 PSB. Nei casi confrontabili punto per punto lo scarto è entro 3 su 255, tranne cinque con un massimo fra 4 e 7: un gruppo che attraversa con effetto, e *Fondi se* con gli effetti uniti ai pixel. Quattordici casi con *Dissolvi*, che è casuale, sono confrontati solo per colore medio. 1200 composizioni senza effetti sono identiche a prima, byte per byte.
>
> Tempi su 21 megapixel, tre livelli: senza effetti 10 ms come prima; con una sovrapposizione in *Normale* 11, in *Moltiplica* 41; su un livello in *Moltiplica* 435, con il riempimento a 0 418, in *Dissolvi* 457.

### 9.33 La Traccia (fase 5)

**ID:** `layer.layerStyle.traccia` (menu, pulsante Stile, finestra, filtro). È il primo effetto che esce dai pixel del livello.

**File:**

| File | Cosa fa |
|---|---|
| `Enums/PosizioneTraccia.cs` | `Esterna`, `Interna`, `Centrata` |
| `Modello/EffettiLivello.cs` | Il record `Traccia` |
| `Modello/FormaTraccia.cs` | `Copertura` (un byte per punto) e la forma del bordo |
| `Modello/Fusione.Tracce.cs` | Prepara la pila, tiene in memoria le forme, disegna il bordo |
| `Views/ColoreEffettoView` | La riga del colore con i recenti, comune alle pagine degli effetti |
| `Servizi/Salvataggio/FormatoPsd.Effetti.cs` | L'oggetto `FrFX` |

```csharp
Traccia bordo = Traccia.Iniziale with { Dimensione = 20, Posizione = PosizioneTraccia.Centrata, Colore = SKColors.White };
Modifica(documento, nome, "layer.layerStyle.traccia", s => StileLivello.ImpostaEffetti(s, indice, s.Livelli[indice].Effetti.Con(bordo)));
```

**La forma.** `FormaTraccia.Crea` allarga la trasparenza del livello con una distanza a passi: 1 in orizzontale e verticale, √2 in diagonale, √5 al salto del cavallo. Per una dimensione `z` il passo vale `65280 / (z + 1)`, così l'ultimo pixel sfuma. *Esterna* allarga la forma di `z`, *Interna* il suo contrario, *Centrata* metà e metà. Le distanze si calcolano in due passate, a fasce in parallelo e con istruzioni vettoriali. Il risultato è:

| Campo | Contenuto |
|---|---|
| `Forma` | La forma del livello |
| `Unione` (U) | Il livello e il suo bordo insieme |
| `Resto` (e) | Quanto del livello resta scoperto; il bordo è `U - e` |

**La composizione.** `Fusione.Componi` e `Fusione.Riduci` chiamano `Prepara`, che cerca le tracce:

| Quando | Come |
|---|---|
| Livello e traccia in *Normale*, senza opzioni che li distinguano (`InUno`) | Diventano un livello solo, già con il bordo, e la composizione prosegue come sempre |
| Gli altri casi | Il livello si mescola come se non avesse bordi (§ 9.31), poi `ApplicaTraccia` unisce il bordo |

Per ogni punto, con `d` ciò che c'è sotto, `P` il livello mescolato, `S` la tinta, `o` l'opacità della traccia e `op` quella del livello:

```text
risultato = d·(1 - U·op) + op·(e·P + c·mix(q, metodo(S, q), o))      c = U - e
q = d senza Sovrastampa, fra d e P con Sovrastampa
```

- Con *Sovrastampa* la traccia segue anche l'opacità del livello, come opacità e non come riempimento: `mix(q, metodo(S, q), o)` conta per `op`. Con *Differenza*, *Lineare scherma* e gli altri metodi in cui `o` agisce come riempimento le due cose danno colori diversi. In `UnisciTraccia` il valore arriva al programma in `sovrastampa`.
- Se il livello è in *Dissolvi* `op` decide solo quali punti si vedono, alla fine: `sovrastampa` vale 1, altrimenti l'opacità conterebbe due volte. Per una parte preparata prima, con il rilievo, lo dice `aPuntini`.
- Una traccia in *Dissolvi* sceglie i puntini con la sua opacità soltanto. Con *Sovrastampa* l'opacità del livello vela poi i puntini scelti: non ne toglie.
- In *Dissolvi* la forma sceglie fra il livello e quello che ha intorno, ombra compresa: velare anche i colori conterebbe due volte la trasparenza del livello.
- Se il livello in *Dissolvi* ha *Fondi livelli ritagliati come gruppo* spento, i puntini dell'opacità e della trasparenza valgono per lui e per i ritagliati insieme e li sceglie `ConForma`, alla fine; quelli del riempimento valgono solo per i suoi pixel e li sceglie prima `PienoAPuntini`. Lo stesso programma serve a ogni livello in *Dissolvi* con effetti.
- Una *Centrata* con *Sovrastampa* e un metodo diverso da *Normale* si mescola a parte con `d` e con `P`, e solo dopo si uniscono i due colori (`Dividi`, che toglie anche i calcoli inutili in quel caso, comprese le soglie se non c'è *Fondi se*). Vale a ogni opacità: unendo prima i due sfondi, dove il livello è semitrasparente il colore sarebbe un altro.
- Con una soglia di *Fondi se* del livello sottostante (`ConSoglieSotto`) la *Centrata* si divide con ogni metodo, anche in *Normale* e in *Dissolvi*, e si divide pure la sua forza: verso `d` la vela la soglia guardata su `d` (con le ombre e i bagliori esterni, se ci sono), verso `P` quella guardata sul livello. Una media sola delle due darebbe un colore sbagliato sui punti semitrasparenti.

- `d` è ciò che sta sotto anche se il livello buca: la foratura vale per il livello, non per il suo bordo.
- Con *La maschera di livello nasconde gli effetti* la forma si calcola senza maschera, e la maschera moltiplica tutto alla fine.
- Le forme restano in memoria accanto alla bitmap del livello (`ContenutoDi`): cambiando colore o opacità non si rifanno. Spariscono con la bitmap.
- Nelle miniature la dimensione si riduce in proporzione.

**L'anteprima.** `MainWindowViewModel.StileLivello` tiene solo l'ultimo valore provato e compone quando l'interfaccia ha finito con gli eventi in coda: trascinando il cursore non si accumulano calcoli già superati.

> [!WARNING]
> `DocumentoViewModel.AggiornaImmagine` compone con l'immagine bloccata. Un'attesa sul thread dell'interfaccia (per esempio `Parallel.For`) lascia passare i ridisegni della finestra, che a loro volta aspettano l'immagine: il programma si blocca. Per questo la composizione sta dentro `Dispatcher.UIThread.DisableProcessing()`.

**Un altro effetto che esce dal bordo** (le ombre del § 9.34, i bagliori del § 9.35) segue la stessa strada: la sua forma si calcola in `Prepara`, da `ContenutoDi`, e si disegna accanto ad `ApplicaTraccia`; non può passare da `SoloTinta`. La pagina usa `ColoreEffettoView` e i pulsanti dei predefiniti in fondo, che ci sono già.

**Nelle impostazioni:** `Traccia` (i valori predefiniti, `null` se sono quelli originali).

**Nel PSD** l'oggetto `FrFX` ha `enab`, `Styl` (`OutF`, `InsF`, `CtrF`), `PntT` (`SClr`), `Md  `, `Opct`, `Sz  `, `Clr ` e `overprint`.

> [!NOTE]
> Verificato su circa 305 documenti PSD e 23 PSB: scarto entro 3 su 255, tranne pochi punti con *Colore più scuro*, *Colore più chiaro* e *Saturazione* (al massimo lo 0,3%), i pixel semitrasparenti con *Fondi se* (fino a 5, e fino a 8 con *Sovrastampa*) e la sfumatura del bordo di una *Centrata* larga 60 (4). *Dissolvi* è confrontato per colore medio. 1000 composizioni senza effetti o con la sola Sovrapposizione colore sono identiche a prima, byte per byte.
>
> Tempi su 21 megapixel: cambiando la dimensione da 45 a 62 ms, anche a 250 pixel; con la forma già pronta 30 ms; con una traccia in *Moltiplica* al 60% 584 ms.

### 9.34 Le ombre e la luce globale (fase 5)

**ID:** `layer.layerStyle.ombraEsterna`, `layer.layerStyle.ombraInterna` (menu, pulsante Stile, finestra, filtro), `layer.layerStyle.globalLight` (Livello › Stile livello, tasto destro sugli effetti).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/EffettiLivello.cs` | `Ombra`, con `OmbraEsterna` (ha anche `Fora`) e `OmbraInterna` |
| `Modello/LuceGlobale.cs` | Angolo e altezza del documento, conversione fra angolo e spostamento |
| `Modello/FormaOmbra.cs` | La forma sfumata, non ancora spostata |
| `Modello/Fusione.Ombre.cs` | Come si disegnano |
| `ViewModels/StileLivelloViewModel.Ombre.cs` | La pagina, una per tutte e due, e il trascinamento sul quadro |
| `ViewModels/LuceGlobaleViewModel.cs`, `Views/LuceGlobaleWindow` | La finestra Luce globale |
| `Views/Quadrante.cs` | Il cerchio dell'angolo, con l'altezza se serve |
| `Views/SoloQuadro.cs` | Con la finestra dello stile aperta risponde solo il quadro |
| `Servizi/Salvataggio/FormatoPsd.Effetti.cs` | Gli oggetti `DrSh` e `IrSh` |

```csharp
OmbraEsterna ombra = OmbraEsterna.Iniziale with { Distanza = 40, Dimensione = 30 };
Modifica(documento, nome, "layer.layerStyle.ombraEsterna", s => StileLivello.ImpostaEffetti(s, indice, s.Livelli[indice].Effetti.Con(ombra)));
Modifica(documento, nome, "layer.layerStyle.globalLight", s => s.ConLuce(new LuceGlobale(130, 30)));
```

**La luce** è `StatoDocumento.Luce`, quindi Annulla e le istantanee la seguono. Ogni ombra ha il suo `Angolo` e una copia di quello comune, `AngoloGlobale`: il costruttore di `StatoDocumento` la tiene uguale alla luce. Così chi compone riceve solo i livelli e non deve conoscere il documento, e un livello copiato altrove prende da solo la luce d'arrivo. La luce si cambia con `ConLuce`. `RotazioneImmagine` gira sia gli angoli propri sia la luce.

**La forma.** `FormaOmbra.Crea` allarga la trasparenza del livello di `arrotonda(dimensione · estensione)` pixel con le distanze del § 9.33, poi la sfuma con due medie quadrate di seguito, larghe il resto. L'ombra interna fa lo stesso con il contrario della forma, e si vede solo dentro il livello. Lo spostamento è di pixel interi e si applica disegnando: cambiando angolo o distanza la forma non si rifà. È più grande del quadro di `Margine` punti per lato.

**La composizione**

| Quando | Come |
|---|---|
| Ombra esterna sotto un livello che la copre del tutto, o che non la fora | Si disegna prima del livello, che poi si compone come sempre |
| Ombra esterna sotto un livello semitrasparente che la fora | Il livello si mescola con ciò che c'è senza l'ombra, che si vede solo fuori dalla sua forma |
| Ombra interna in un livello in *Normale* senza opzioni che li distinguano | Entra nei pixel insieme alle altre tinte |
| Con una traccia, o con le opzioni avanzate | Insieme al bordo, in `ApplicaTraccia` e in `Avanzato` |

- Contorno e anti-alias si applicano alla forma, come al § 9.35.
- Il riempimento non tocca le ombre, l'opacità del livello sì.
- *Fondi effetti interni come gruppo* non comprende l'Ombra interna.
- Un ritagliato con un'ombra esterna non diventa un livello solo (`InUno`): la sua ombra si vede solo dentro il fondo, e non si può disegnare prima di lui.
- La grana del disturbo sta ferma rispetto al quadro: spostando l'ombra non si muove.
- Gli effetti in *Normale* si stendono con `PennelloEffetto`, che ha un programma suo: la tela farebbe i conti a 8 bit, arrotondando sempre per eccesso, e con sei o sette effetti l'errore arriva a cinque livelli su 255. Un effetto nuovo passa da `Stendi`, non da `Pennello`.
- Se un livello ha più ombre dello stesso tipo se ne disegna una sola.

**La finestra non è modale.** Per trascinare l'ombra il quadro deve ricevere il mouse, quindi `StileLivelloWindow` si apre con `Mostra(proprietaria)`, che si può attendere come `ShowDialog`. `SoloQuadro` mette un velo trasparente sopra la finestra principale e i pannelli staccati: lascia passare trascinamento e rotellina sul quadro, il resto riporta davanti lo stile. Scorciatoie, chiusura e file trascinati li ferma `MainWindow` finché c'è `_soloQuadro`. Un altro effetto che si sposta con il mouse passa da `InizioTrascinamento` e `Trascina` del ViewModel. `SoloQuadro` serve anche alla scelta del colore di un riempimento (§ 9.44): parla con la finestra attraverso `IScelteSulQuadro`.

**Un angolo in un campo.** `Angolo_ValueChanged` riporta il numero scritto fra −179 e 180: 360 diventa 0. Lo cambia nel campo, dopo l'evento, perché un binding non rilegge un valore che nel ViewModel è rimasto uguale.

**Nelle impostazioni:** `OmbraEsterna` e `OmbraInterna` (i valori predefiniti, `null` se sono quelli originali).

**Nel PSD** gli oggetti `DrSh` e `IrSh` hanno `enab`, `Md  `, `Clr `, `Opct`, `uglg`, `lagl`, `Dstn`, `Ckmt`, `blur`, `Nose`, `AntA` e `TrnS`; `layerConceals` c'è solo nel primo. La luce del documento sta nelle risorse `0x040D` (angolo) e `0x0419` (altezza).

> [!NOTE]
> Verificato su 758 documenti PSD e 16 PSB: scarto entro 3 su 255 tranne in 30 PSD e in un PSB. Sono singoli punti con *Colore più scuro* e *Colore più chiaro* (fino a 32), *Fondi se* del livello (4–6), gruppi che attraversano con contenuto semitrasparente in metodi diversi da *Normale* (4–8) e pochi casi a 4. *Dissolvi* è confrontato per colore medio. 1800 composizioni senza effetti, con la Sovrapposizione colore o con la Traccia sono identiche a prima, byte per byte.
>
> Tempi su 21 megapixel: cambiando la dimensione di un'ombra esterna da 29 a 65 ms, anche a 250 pixel; trascinandola 17 ms; ombra interna da 45 a 101 ms; due ombre e una traccia 153 ms; su un livello in *Moltiplica* 686 ms.

### 9.35 I bagliori e i contorni (fase 5)

**ID:** `layer.layerStyle.baglioreEsterno`, `layer.layerStyle.baglioreInterno` (menu, pulsante Stile, finestra, filtro); `layer.layerStyle.contours.new`, `.delete`, `.load`, `.save` (nel menu ☰ dell'elenco dei contorni; come comandi aprono la finestra Contorni, che avrà un ingresso proprio con *Cerca comando*).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/EffettiLivello.cs` | `EffettoSfumato` (ciò che ombre, bagliori e finitura lucida hanno in comune, con `Contorno` e `AntiAlias`), `Bagliore`, `BaglioreEsterno`, `BaglioreInterno` |
| `Modello/Contorno.cs`, `Modello/ContorniInclusi.cs` | La curva e i 17 contorni inclusi |
| `Modello/FormaOmbra.cs` | La forma, morbida o precisa, e `Contorna`, che le applica intervallo e curva |
| `Modello/Fusione.Ombre.cs` | Come si disegnano |
| `Servizi/FileContorni.cs` | I file `.shc` |
| `ViewModels/StileLivelloViewModel.Bagliori.cs` | La pagina, una per tutti e due, e il contorno di ogni pagina |
| `ViewModels/ElencoContorniViewModel.cs`, `Views/ElencoContorniView`, `Views/ContorniWindow` | L'elenco |
| `ViewModels/ModificaContornoViewModel.cs`, `Views/ModificaContornoWindow`, `Views/GraficoContorno.cs` | La finestra dove si disegna una curva |
| `Views/ContornoEffettoView`, `Views/MiniaturaContorno.cs` | La riga *Contorno* di una pagina e il disegno piccolo |
| `Views/MenuComparsa.cs` | Un menu aperto da una tendina: <kbd>Esc</kbd> chiude solo lui |
| `Servizi/Salvataggio/FormatoPsd.Effetti.cs` | Gli oggetti `OrGl` e `IrGl`, e `TrnS` di ogni effetto con un contorno |

```csharp
Contorno anelli = new("Anelli", [new(0, 0), new(85, 255), new(170, 0), new(255, 255)]);
BaglioreEsterno luce = BaglioreEsterno.Iniziale with { Dimensione = 60, Tecnica = TecnicaBagliore.Preciso, Contorno = anelli, AntiAlias = true };
Modifica(documento, nome, "layer.layerStyle.baglioreEsterno", s => StileLivello.ImpostaEffetti(s, indice, s.Livelli[indice].Effetti.Con(luce)));
```

**Il contorno** è immutabile, e due con gli stessi punti sono uguali anche con nomi diversi: per questo chi cambia solo il nome deve notificarlo da sé. Fra due angoli passa una spline naturale, tagliata fra 0 e 255; prima del primo punto e dopo l'ultimo il valore resta il loro. I nomi di quelli inclusi cominciano con `ContorniInclusi.Segno` e si traducono con `ContorniInclusi.Testo`.

**La forma.** *Più morbida* è la stessa delle ombre. *Precisa* parte dalla forma allargata di `arrotonda(dimensione · estensione)` e scende in linea retta con la distanza dal bordo, su ciò che resta della dimensione.

**Dalla forma alla luce** (`FormaOmbra.Contorna`), per ogni punto con valore `m` da 0 a 255:

```text
x = min(255, m · 100 / intervallo)      con intervallo sotto 100 e una curva che parte da 0, x < 1 vale 0
x = 255 − x                             solo con Origine Centro
v = curva(x)
v = min(v, 25/3 · m)                    solo per gli effetti esterni, se la curva non parte da 0
```

Con una sfumatura `v` sceglie un colore: § 9.36.

- L'ultima riga fa finire un effetto esterno dove finisce la sua forma: altrimenti una curva che parte alta riempirebbe il quadro.
- Con l'anti-alias `v` è la media di nove letture fra il punto e i suoi vicini a destra e in basso: si interpola `m`, e la curva si applica a ogni lettura. Con la curva lineare e l'intervallo a 100 non c'è niente da ammorbidire e il calcolo si salta.
- Un'ombra ha sempre l'intervallo a 100.

**La composizione.** Dal basso: Ombra esterna, Bagliore esterno, livello, Sovrapposizione pattern, Sovrapposizione sfumatura, Sovrapposizione colore, Finitura lucida (§ 9.38), Bagliore interno, Ombra interna, Traccia. Lo smusso (§ 9.39) sta sopra gli altri effetti dalla sua parte del bordo, e anche sopra la Traccia.

- Il Bagliore esterno è sempre forato dal livello; quello interno si vede solo dentro.
- *Fondi effetti interni come gruppo* comprende il Bagliore interno.
- Un'ombra che il livello non fora, insieme a un Bagliore esterno, si applica due volte (`ConOmbraDoppia`), come con una Traccia esterna o centrata. Con la Traccia interna, che sta tutta dentro il livello, si applica una volta sola.

**L'elenco dei contorni** è uno per tutto il programma, nelle impostazioni: `Contorni` (`null` finché è quello incluso) e `VistaContorni`. I valori predefiniti sono `BaglioreEsterno` e `BaglioreInterno`.

**Un altro effetto con un contorno** deriva da `EffettoSfumato`: la riga *Contorno* della pagina è `<v:ContornoEffettoView />`, e nel PSD basta `d.Contorno("TrnS", …)` (la Finitura lucida usa `MpgS`). Lo smusso ha un contorno senza essere un `EffettoSfumato`: `ContornoEffettoView` cambia solo il nome della riga. Anche il contorno del rilievo (`ProfiloRilievo`) si sceglie da lì.

**Un menu dentro una tendina** è un `MenuComparsa`, non un `MenuFlyout`: con quello normale <kbd>Esc</kbd> arriva fino al pulsante Annulla della finestra (chiudendosi, `MenuComparsa` ridà i tasti a chi l'ha aperto, così anche un secondo <kbd>Esc</kbd> chiude solo la tendina), e per l'arrotondamento dell'altezza possono comparire le frecce per scorrere.

**Nel PSD** `OrGl` e `IrGl` hanno `enab`, `Md  `, `Clr `, `Opct`, `GlwT` (`SfBL` o `PrBL`), `Ckmt`, `blur`, `Nose`, `ShdN`, `AntA`, `TrnS` (`ShpC`) e `Inpr`; `glwS` (`SrcE` o `SrcC`) c'è solo nel secondo.

> [!NOTE]
> Verificato su 920 documenti PSD: scarto entro 5 su 255 in tutti tranne nove. Sono singoli punti con *Colore più scuro* e *Colore più chiaro* (fino a 97, un punto su mille), *Miscela dura* (11), *Fondi se* insieme agli effetti interni come gruppo (9) e gruppi che attraversano (6). *Dissolvi* e la grana sono confrontati per colore medio. 63 di quei documenti salvati anche in PSB danno gli stessi pixel. 2600 composizioni senza effetti, con Sovrapposizione colore, Traccia o ombre a contorno lineare sono identiche a prima, byte per byte, e così 600 file PSD e PSB.
>
> Tempi su 21 megapixel: Bagliore esterno da 83 a 125 ms, anche a 250 pixel; interno da 120 a 161 ms; cambiando solo intervallo, contorno o opacità da 69 a 88 ms; un'ombra con contorno 79 ms.

### 9.36 Le sfumature (fase 5)

**ID:** `layer.layerStyle.sovrapposizioneSfumatura` (menu, pulsante Stile, finestra, filtro); `gradient.presets.new`, `.edit`, `.importGrd`, `.reset` (nel menu ☰ dell'elenco; come comandi aprono la finestra dell'elenco, che avrà un ingresso proprio con *Cerca comando*).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/Gradiente.cs` | `Gradiente` (punti di colore e di opacità, morbidezza, oppure `Rumore`) e `StesuraSfumatura` (gradiente, passaggi, stile, angolo, scala, spostamento…) |
| `Modello/GradientiInclusi.cs` | Le sfumature incluse, divise in gruppi |
| `Modello/RampaSfumatura.cs` | I 4097 colori di una sfumatura, secondo il metodo dei passaggi |
| `Modello/StesaSfumatura.cs` | Il colore di ogni punto del quadro, secondo lo stile |
| `Modello/Fusione.Sfumature.cs` | Come la usano la sovrapposizione, la traccia e i bagliori |
| `Modello/FormaTraccia.cs` (`Esplosione`) | Quanto si è avanti lungo la larghezza di una traccia |
| `Servizi/FileSfumature.cs` | I file `.grd` |
| `ViewModels/StileLivelloViewModel.Sfumature.cs`, `Views/SfumaturaEffettoView` | I comandi di una sfumatura, uguali nella sua pagina, in quella della Traccia e nella finestra di un riempimento (`ISceltaSfumatura`, § 9.45) |
| `ViewModels/ElencoSfumatureViewModel.cs`, `Views/ElencoSfumatureView.cs` | L'elenco: quello che cambia rispetto all'elenco a gruppi del § 9.37 |
| `ViewModels/ModificaSfumaturaViewModel.cs`, `Views/ModificaSfumaturaWindow`, `Views/BarraSfumatura.cs` | La finestra che ne modifica una |

```csharp
Gradiente tramonto = new("Tramonto", [new(0, new(58, 28, 113)), new(2048, new(215, 109, 119)), new(4096, new(255, 175, 123))]);
StesuraSfumatura stesa = new() { Gradiente = tramonto, Stile = StileSfumatura.Radiale, Scala = 120 };
Modifica(documento, nome, "layer.layerStyle.sovrapposizioneSfumatura",
   s => StileLivello.ImpostaEffetti(s, indice, s.Livelli[indice].Effetti.Con(new SovrapposizioneSfumatura { Stesura = stesa })));
```

**Dai punti ai colori.** I posti vanno da 0 a `Gradiente.Lunghezza` (4096). `RampaSfumatura.Di` calcola la tabella una volta per gradiente e metodo e la tiene finché il gradiente vive. *Classico* unisce i valori dei canali, *Lineare* la luce, *Percettivo* i colori in Oklab, con una spline smorzata dalla morbidezza; *Uniforme* ha una curva sua, che la ignora; *Strisce* non unisce.

**Dove si stende.** Il riquadro è quello dei pixel del livello coperti almeno per metà, o tutto il documento se *Allinea al livello* è spento, se il livello è un gruppo o se *La trasparenza dà forma al livello* è spenta (§ 9.31). Per una traccia si allarga quanto lei. Gli estremi della linea cadono su pixel interi.

**Le sfumature strette.** In un bagliore, e nello stile *Esplosione forma*, pochi pixel attraversano tutti i colori: ogni posto della tabella diventa la media dei suoi vicini (`RampaSfumatura.Larga`), da ogni parte per `255 / N` livelli, senza uscire dagli estremi.

```text
bagliore      N = arrotonda(2 · pixel su cui svanisce · arrotonda(intervallo · 2,55) / 255);   0 = nessuna media
traccia       N = larghezza, o la parte intera della sua metà se è centrata
```

La media vale per i colori se i punti di colore sono più di due, e per l'opacità se lo sono quelli di opacità.

**I bagliori** (`DisegnaBagliore`): il valore di `Contorna` sceglie il posto, da 255 = inizio a 0 = fine.

- L'opacità non supera `25/3 · m` (§ 9.35), così un bagliore esterno finisce dolcemente.
- Con due soli punti di opacità, 100 e 0, l'opacità è il valore stesso: il bagliore svanisce come con un colore solo (`RampaSfumatura.Diretta`).

**La traccia** usa lo stesso programma di quella a tinta unita (`Programma` sostituisce la tinta). Con gli otto metodi in cui l'opacità agisce come riempimento, anche l'opacità della sfumatura lo fa, punto per punto (`MescolaTratti`).

**La composizione.** La sovrapposizione sta sopra i pixel e sotto la Sovrapposizione colore, e fa parte degli effetti interni come gruppo.

**L'elenco** è uno per tutto il programma, nelle impostazioni: `Sfumature` (`null` finché è quello incluso) e `VistaSfumature`. I nomi di quelle incluse cominciano con `GradientiInclusi.Segno`.

**Nel PSD** la sovrapposizione è l'oggetto `GrFl`; traccia e bagliori hanno `Grad` al posto di `Clr `. Il file `.grd` contiene gli stessi oggetti: lo legge e lo scrive lo stesso `Descrittore`. Una sfumatura a disturbo nel PSD si scrive a punti; nel `.grd` resta com'è.

> [!NOTE]
> 910 casi confrontati, in PSD e in PSB, con un programma esterno: tutti gli stili, i passaggi, i metodi, angoli, scale, posizioni e misure, contorni, gruppi, ritagli, trasparenze. 872 entro 5 livelli su 255. Gli altri: *Percettivo*, *Lineare* e *Uniforme* fra colori molto diversi (fino a 16, in media meno di 1); un solo pixel accanto al centro dello stile *Ad angolo*; *Colore più scuro* e *più chiaro* dove due colori hanno la stessa luminosità (al massimo l'1% dei pixel). Con *Dissolvi* cambia la grana, e una sfumatura mezza trasparente dà meno puntini. Tempi a 21 megapixel, pila intera: sovrapposizione da 39 a 58 ms secondo lo stile, 92 in *Moltiplica*; traccia 31, esplosione 33; bagliori 34 e 37; senza effetti 10. Senza una sfumatura l'immagine e i file sono identici, byte per byte, a prima.

<div style="page-break-after: always;"></div>

### 9.37 I pattern (fase 5)

**ID:** `layer.layerStyle.sovrapposizionePattern` (menu, pulsante Stile, finestra, filtro); `pattern.presets.new`, `.edit`, `pattern.rename`, `.delete`, `.import`, `.export` (nel menu ☰ dell'elenco; come comandi aprono la finestra dell'elenco, che avrà un ingresso proprio con *Cerca comando*).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/Pattern.cs` | `Pattern` (nome, disegno, identità) e `Mattonella` (i pixel) |
| `Modello/PatternInclusi.cs` | I pattern inclusi, disegnati dal codice la prima volta che servono |
| `Modello/StesuraPattern.cs` | Come si stende: angolo, scala, inizio, collegamento |
| `Modello/StesaPattern.cs`, `Modello/IStesa.cs` | Il colore di ogni punto; `IStesa` è ciò che ha in comune con `StesaSfumatura` |
| `Servizi/FilePattern.cs`, `Servizi/Descrittori.cs` | I file `.pat`, e i descrittori che usano con PSD e `.grd` |
| `Servizi/ArchivioPattern.cs` | I pattern nelle impostazioni, con i disegni in file PNG |
| `ViewModels/StileLivelloViewModel.Pattern.cs`, `Views/PatternEffettoView` | I comandi di un pattern, uguali nella sua pagina, in quella della Traccia, nella Texture del rilievo e nella finestra di un riempimento (`ISceltaPattern`, § 9.46) |
| `ViewModels/ElencoGruppiViewModel.cs`, `Views/ElencoGruppiView`, `Views/ElencoGruppiWindow` | L'elenco a gruppi, in comune con le sfumature |
| `ViewModels/ElencoPatternViewModel.cs`, `Views/ElencoPatternView.cs` | Quello che l'elenco dei pattern ha di suo |

```csharp
Pattern puntini = new("Puntini", 8, 8, colori);      //BGRA non premoltiplicati, riga per riga
StesuraPattern stesa = new() { Pattern = puntini, Scala = 200, Angolo = 45 };
Modifica(documento, nome, "layer.layerStyle.sovrapposizionePattern",
   s => StileLivello.ImpostaEffetti(s, indice, s.Livelli[indice].Effetti.Con(new SovrapposizionePattern { Stesura = stesa })));
```

**Il pattern** è immutabile, e due con gli stessi pixel sono uguali anche con nomi diversi. La sua identità (`Id`, un Guid) viene dai pixel: lo stesso disegno ha sempre la stessa, in ogni file. I colori **non sono premoltiplicati**, perché opacità e colori si mescolano per conto loro; per questo un punto trasparente prende il colore dei vicini (`SenzaAloni`), altrimenti ingrandendo comparirebbe un bordo scuro.

**La scala.** Finché è al 50% o meno il disegno si dimezza, fino a tre volte (ogni punto è la media di quattro); quello che resta mescola i quattro punti più vicini. Una misura dispari prima si raddoppia, altrimenti la ripetizione avrebbe un salto. Al 100% senza angolo si copiano i pixel.

```text
scala 100    pixel copiati                      scala 30    dimezzato una volta, poi al 60%
scala 250    quattro punti, passo 1 / 2,5       scala 5     dimezzato tre volte, poi al 40%
```

**L'angolo** gira il disegno attorno al suo inizio, in senso antiorario, con il passo esatto: non ci sono righe di giunta.

**L'inizio** (`InizioX`, `InizioY`) è in pixel del documento, e si arrotonda. Il trascinamento sul quadro lo sposta. Ruotando o riflettendo il documento (`Girata`) gira anche il disegno: un pattern incluso perde così il suo nome, perché non è più lui.

**La composizione.** La sovrapposizione sta sopra i pixel e sotto la Sovrapposizione sfumatura, e fa parte degli effetti interni come gruppo. La traccia usa lo stesso programma di quella con una sfumatura.

**L'elenco a gruppi** (`ElencoGruppiViewModel`, `ElencoGruppiView`) fa ricerca, gruppi, viste, tastiera, menu, nomi liberi e *Ripristina*. Un elenco nuovo ne deriva: nel ViewModel dice quali voci sono incluse, come si registrano e che cosa fa una scelta; nella View disegna la miniatura e crea, legge e salva. I testi hanno le stesse chiavi con un prefisso diverso (`sfumature.`, `patterns.`).

> [!WARNING]
> Aprendo una finestra, la tendina con l'elenco si chiude e perde il suo contesto: i metodi della View ricevono l'elenco come parametro, e non leggono `DataContext`.

**Nelle impostazioni** `Pattern` (`null` finché l'elenco è quello incluso) ha solo nomi e identità. I disegni stanno in `Pattern/<identità>.png` accanto alle impostazioni, si leggono quando servono, e si cancellano quando nessuna voce e nessun valore predefinito li usa più. I nomi di quelli inclusi cominciano con `PatternInclusi.Segno`.

**Nei file.** Nel PSD la sovrapposizione è l'oggetto `patternFill` (`enab`, `Md  `, `Opct`, `Ptrn` con nome e identità, `Angl`, `Scl `, `Algn`, `phase`), e la traccia ha `PntT` = `Ptrn`. I disegni stanno una volta sola, tutti insieme, nel blocco `Patt` in fondo ai livelli. Un `.pat` (`8BPT`) contiene gli stessi blocchi, e i gruppi in coda (`8BIMphry`). Si leggono in RGB, a tavolozza, in grigi, in quadricromia e in Lab, a 8 e 16 bit; si scrivono in RGB a 8 bit, con l'opacità se serve.

> [!NOTE]
> 554 casi confrontati, in PSD e in PSB (gli stessi pixel), con un programma esterno: metodi, scale da 1 a 1000, angoli, posizioni, trasparenze, tracce, gruppi, ritagli, forature, soglie. Senza rotazione tutti entro 6 livelli su 255, tranne 0,3% dei punti con *Colore più scuro* e *più chiaro* (due colori con la stessa luminosità), 0,1% con *Dividi* e un caso con *Fondi se* (9). Con un angolo il disegno può essere spostato di un pixel o poco più: l'altro programma arrotonda il posto di ogni ripetizione, ARPhoto no. *Dissolvi* è confrontato per colore medio. Tempi a 21 megapixel, pila intera: 42–62 ms al 100%, 59–88 con scala o angolo, 85 in *Moltiplica*; traccia 30, con un angolo 58; sfumatura 48, colore 11, senza effetti 10. Senza un pattern l'immagine e i file sono identici, byte per byte, a prima.

### 9.38 La Finitura lucida (fase 5)

**ID:** `layer.layerStyle.finituraLucida` (menu, pulsante Stile, finestra, filtro).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/EffettiLivello.cs` | `Finitura`, che deriva da `EffettoSfumato` (`Estensione` e `Disturbo` non li usa) |
| `Modello/FormaOmbra.cs` | `Passata`, la sfumatura passata dal contorno, e `Lucida`, la differenza fra le due copie |
| `Modello/Fusione.Ombre.cs` | `SagomaFinitura`, con ciò che si tiene in memoria |
| `Modello/Fusione.Effetti.cs`, `Modello/Fusione.Tracce.cs` | Il suo posto fra gli effetti interni |
| `ViewModels/StileLivelloViewModel.Finitura.cs` | La pagina, il trascinamento e il predefinito |
| `Servizi/Salvataggio/FormatoPsd.Effetti.cs` | L'oggetto `ChFX` |

```csharp
Finitura seta = Finitura.Iniziale with { Colore = SKColors.White, Metodo = MetodoFusione.Scolora, Distanza = 40, Dimensione = 60 };
Modifica(documento, nome, "layer.layerStyle.finituraLucida", s => StileLivello.ImpostaEffetti(s, indice, s.Livelli[indice].Effetti.Con(seta)));
```

**La forma.** `S` è la trasparenza del livello sfumata come per le ombre (§ 9.34), senza estensione e con 16 bit per punto; `(dx, dy)` lo spostamento che dà `LuceGlobale.Spostamento` con l'angolo e la distanza dell'effetto:

```text
C = contorno(S)                                  con l'anti-alias la media di nove letture (§ 9.35)
v = | C(x − dx, y − dy) − C(x + dx, y + dy) |
v = 255 − v                                      con Inverti; poi si tronca all'intero
```

- Il contorno passa **prima** della differenza: una curva e la sua capovolta danno quindi lo stesso disegno.
- La differenza di due valori vicini è piccola: con 8 bit le pieghe larghe farebbero dei gradini, per questo si resta a 16 fino alla fine.
- Una distanza di 0 non ha senso (le due copie sarebbero uguali): il minimo è 1.
- `Lucida` è grande come il quadro, senza margine: la finitura si vede solo sui pixel del livello.

**In memoria** restano la sfumatura, quella passata dal contorno e l'ultima differenza: cambiando angolo o distanza, anche trascinando, si rifà solo quest'ultima; cambiando colore, metodo o opacità niente.

**La composizione.** Sta sopra la Sovrapposizione colore e sotto il Bagliore interno, e fa parte degli effetti interni come gruppo. L'angolo è suo: la luce globale non lo cambia, ma ruotando o riflettendo il documento gira anche lui (`RotazioneImmagine`).

**Nelle impostazioni:** `Finitura`, i valori predefiniti (`null` se sono quelli originali).

**Nel PSD** `ChFX` ha `enab`, `Md  `, `Clr `, `AntA`, `Invr`, `Opct`, `lagl`, `Dstn`, `blur` e `MpgS` (il contorno, `ShpC`).

> [!NOTE]
> 1043 casi confrontati, in PSD e in PSB (gli stessi pixel), con un programma esterno: metodi, opacità, angoli, distanze, dimensioni, tutti i contorni inclusi con e senza anti-alias, *Inverti*, riempimento, soglie, forature, maschere, ritagli, gruppi, insieme agli altri effetti. 1019 punto per punto: tutti entro 6 livelli su 255, tranne due casi con *Fondi se* (9), 0,1% dei punti con *Colore più scuro* e *più chiaro* (due colori con la stessa luminosità) e uno con *Miscela dura*, che ha solo due uscite per canale e su una soglia può scegliere l'altra (5% dei punti). *Dissolvi*, che è casuale, è confrontato per colore medio (24 casi). 3000 casi senza finitura, immagine e file PSD e PSB, sono identici a prima, byte per byte.
>
> Tempi a 21 megapixel, pila intera: con i valori originali 93–106 ms, in *Normale* 36–53, su un livello in *Moltiplica* 626–638; cambiando angolo, distanza, dimensione, contorno o *Inverti* 88–109, cambiando solo l'opacità 86–89. Bagliore interno 90–102, sovrapposizione colore 12, senza effetti 11.

### 9.39 Lo Smusso ed effetto rilievo (fase 5)

**ID:** `layer.layerStyle.smussoEdEffettoRilievo` (menu, pulsante Stile, finestra, filtro), `layer.layerStyle.bevel.contour` (sottovoce Contorno), `.texture` (sottovoce Texture) e `.stroke` (stile Rilievo traccia).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/EffettiLivello.cs` | `SmussoRilievo`, il suo contorno, `ProfiloRilievo`, e la sua texture, `TramaRilievo`; `ParteSmusso`, le luci o le ombre da una parte del bordo |
| `Enums/StileSmusso.cs`, `Enums/TecnicaSmusso.cs` | Le scelte |
| `Modello/FormaRilievo.cs` | `Altezze`, il rilievo, `Contorna`, la forma delle pendenze, `Chiari` e `ConTrama`, la texture, `Illumina`, quanta luce prende, e `Su`, il rilievo sulla sola traccia |
| `Modello/Fusione.Rilievi.cs` | Le parti da disegnare, ciò che si tiene in memoria, il rilievo sopra la Traccia |
| `Modello/LuceGlobale.cs` | `Su` tiene aggiornata anche la copia dello smusso, angolo e altezza |
| `ViewModels/StileLivelloViewModel.Smusso.cs` | La pagina e il predefinito |
| `ViewModels/StileLivelloViewModel.Profilo.cs` | La pagina Contorno |
| `ViewModels/StileLivelloViewModel.Trama.cs` | La pagina Texture |
| `Servizi/Salvataggio/FormatoPsd.Effetti.cs` | L'oggetto `ebbl` |

```csharp
SmussoRilievo scolpito = SmussoRilievo.Iniziale with { Tecnica = TecnicaSmusso.ScalpelloNetto, Dimensione = 40, Profondita = 200 };
Modifica(documento, nome, "layer.layerStyle.smussoEdEffettoRilievo", s => StileLivello.ImpostaEffetti(s, indice, s.Livelli[indice].Effetti.Con(scolpito)));
```

`Metodo` e `Opacita` di `SmussoRilievo` sono quelli delle luci; le ombre hanno `MetodoOmbre` e `OpacitaOmbre`. Un effetto si vede anche con le sole ombre: lo dice `EffettiLivello`, non la sola `Opacita`.

**Le altezze** `H`, da 0 a 65535, dipendono solo dalla forma, dalla larghezza `r` e dalla tecnica. `r` è la dimensione; con *Rilievo* e *Rilievo a cuscinetto* la sua metà arrotondata.

| Tecnica | `H` |
|---|---|
| *Morbida* | La trasparenza sfumata due volte, con peso triangolare largo `r` (almeno 2): `FormaOmbra.Sfuma` |
| *Scalpello netto* | La distanza dal bordo in linea retta, da `r` pixel fuori a `r` dentro: `FormaTraccia.Distanze`, un pixel semitrasparente conta come una frazione |
| *Scalpello morbido* | Come il netto, ma un pixel semitrasparente è già in parte salito, o sceso |

**La luce.** `L` è la direzione della luce, `k` la pendenza:

```text
k = max(1, r · profondità / 100)                 negativa con Giù
g = k · pendenza di H sui nove punti intorno     (tre righe e tre colonne, diviso 6)
v = (Lz − gx·Lx − gy·Ly) / √(1 + gx² + gy²)      fra 0 e 1; in piano vale Lz
v = contorno(v)                                  256 passi, valori interi; con l'anti-alias la media di nove letture
v = v sfumata su «Attenua» pixel
luci  = 255 · (v − Lz) · 255 / ⌊255 · (1 − Lz)⌋
ombre = 255 · (Lz − v) / Lz
```

- Con *Rilievo a cuscinetto*, fuori dal livello `k` cambia segno.
- Fuori dal livello, con un contorno o con un'altezza diversa da 30°, luci e ombre non superano `H · 25 / 3`: dove il rilievo finisce un contorno che non parte da zero lascerebbe un gradino.
- Le altezze continuano fuori dal quadro per 18 punti: servono alla pendenza e ad *Attenua*.

**Il contorno del rilievo** (`ProfiloRilievo`: acceso, curva, anti-alias, intervallo) cambia le altezze prima della luce. La curva si legge con 255 passi e valori con la virgola (`Contorno.Uscita`); `H` va da 0 a 1:

```text
R = max(1, ⌊(intervallo · 255 + 50) / 100⌋)
Smusso esterno               x = min(1, H · 255 / R)
Smusso interno               x = 1 − (1 − H) · 255 / R      sotto 0 la curva continua in linea retta
Rilievo, Rilievo a cuscinetto  x = H                          l'intervallo non conta
```

- Con l'anti-alias la luce di ogni punto è la media di nove, lette a distanza di un terzo di pixel: è la media delle luci, non delle altezze.
- Se la curva non parte da zero, fuori dal livello vale il limite qui sopra.

```csharp
SmussoRilievo cornice = SmussoRilievo.Iniziale with { Dimensione = 40, Profilo = new ProfiloRilievo(Acceso: true, ContorniInclusi.Tutti[5], AntiAlias: true, Intervallo: 80) };
```

**La texture** (`TramaRilievo`: accesa, stesura del pattern, profondità, inverti) si somma alle altezze dopo il contorno, su tutta la superficie, anche dove è piana:

```text
g  = ⌊0,30·R + 0,59·G + 0,11·B + 0,5⌋, poi sul bianco secondo la trasparenza          da 0 a 255
H' = H − g / 255 · profondità / 100                                                   + con «Inverti»
```

- `Pattern.Grigio` è il disegno già in grigi, che si fa una volta sola. Il posto e la scala sono quelli di `StesaPattern` con `aPassi`: i quattro punti si mescolano in 256 passi interi, e il risultato è un numero intero. Una differenza di un solo grigio è un gradino che prende luce.
- Conta anche la profondità dello smusso: `k` moltiplica tutte le pendenze.
- Fuori dal livello, con la texture accesa vale sempre il limite `H · 25 / 3`, anche con profondità 0.
- Con l'anti-alias del contorno le nove letture passano solo dalla curva: la texture resta quella del punto.
- L'angolo della stesura resta 0. Ruotando o riflettendo il documento gira il disegno (`StesuraPattern.Girata`).

```csharp
SmussoRilievo cuoio = SmussoRilievo.Iniziale with { Trama = new TramaRilievo(Accesa: true, new StesuraPattern { Pattern = pattern, Scala = 150 }, Profondita: 60) };
```

**Il rilievo traccia** (`StileSmusso.Traccia`) usa le altezze dello stile che sta dalla parte della traccia: *Smusso esterno* se è esterna, *Smusso interno* se è interna, *Rilievo* se è centrata. Lo traduce `ParteSmusso.Di`, che senza una traccia non dà nessuna parte; ogni parte è segnata con `SuTraccia`. Una traccia con opacità 0 vale lo stesso: si vede il solo rilievo; con *Sovrastampa* invece non c'è, e il rilievo nemmeno.

La traccia si prepara a parte come se coprisse ogni punto, le si disegna sopra il rilievo, e solo dopo se ne prende quanta ce n'è (`Fusione.ApplicaConRilievo`, l'immagine `accesa` di `UnisciTraccia`). Limitare invece il rilievo alla forma della traccia lo farebbe contare due volte sui bordi sfumati. Con *Sovrastampa* e la traccia centrata le immagini sono due: una mescolata con quello che c'è sotto, una con il livello. Quando tutto è in Normale lo stesso lavoro si fa prima, in `Unito` (`Accosta`). Qui il rilievo non ha un limite dove finisce la pendenza: un contorno di lucentezza copre tutta la traccia.

**In memoria** (`MemoriaRilievo`, accanto alla bitmap) restano le altezze, le stesse passate dal contorno, i grigi della texture, le altezze con lei sopra, l'ultimo rilievo illuminato e quello limitato alla traccia: cambiando luce, profondità, lucentezza o *Attenua* si rifà solo da lì in poi; cambiando colori, metodi e opacità niente.

**La composizione.** Lo smusso si disegna come quattro ombre: luci e ombre, dentro e fuori. Quelle dentro stanno sopra gli altri effetti interni, quelle fuori sopra Ombra esterna e Bagliore esterno.

- Con una **Traccia** il rilievo copre anche lei. `ApplicaConRilievo` prepara a parte quello che si vede dove c'è il livello e quello che si vede fuori, mette su ognuno il suo rilievo e solo dopo li mescola secondo la forma del livello.
- In quale delle due parti sta la traccia dipende dalla posizione: *Esterna* solo fuori, *Interna* solo dentro, *Centrata* in tutte e due, che partono dal livello già unito al fondo. Lo dice `RilievoSopra(livello, fuori)`.
- Lo stile *Rilievo* segue la strada della traccia centrata anche senza traccia. Con *Normale*, *Moltiplica*, *Scolora*, *Luce intensa* ed *Esclusione* il risultato non cambia, e si usa quella più veloce.
- Un'ombra che il livello non fora, insieme a un effetto che invece fora, si vede due volte (`ConOmbraDoppia`). Le parti esterne dello smusso contano fra quelli che forano, tranne con lo stile *Rilievo*.
- La luce propria gira con il documento (`RotazioneImmagine`); l'altezza resta.

**Nelle impostazioni:** `Smusso`, i valori predefiniti (`null` se sono quelli originali).

**Nella finestra** una sottovoce è una `VoceStile` con `diChi`: la sua casella non accende un effetto ma una parte dello smusso (`AccendiProfilo`, `AccendiTrama`), e la pagina cambia lo smusso. `ContornoEffettoView` e `PatternEffettoView` sono le stesse delle altre pagine; nella Texture non c'è l'angolo (`ConAngoloPattern`). `Nota` è la riga sotto la pagina: dice che manca la traccia.

**Nel PSD** `ebbl` ha 22 voci: i tre valori di luci e ombre (`hglM`, `hglC`, `hglO`, `sdwM`, `sdwC`, `sdwO`), `bvlT` (tecnica), `bvlS` (stile), `uglg`, `lagl`, `Lald`, `srgR` (profondità), `blur`, `bvlD` (direzione), `TrnS`, `antialiasGloss`, `Sftn`, `useShape` e `useTexture`. Con il contorno acceso ne ha altre tre dopo `useShape`: `MpgS` (la curva), `AntA` e `Inpr` (l'intervallo). Con la texture accesa ne ha sei dopo `useTexture`: `invertTexture`, `Algn`, `Scl `, `textureDepth`, `Ptrn` e `phase` (l'inizio, in pixel); il disegno sta nel blocco `Patt` con gli altri (§ 9.37). Il rilievo traccia è `strokeEmboss`.

> [!NOTE]
> 2327 casi del rilievo semplice, in PSD e in PSB (gli stessi pixel), di cui 2280 punto per punto: 2198 entro 6 su 255. Gli altri: contorni di lucentezza ripidi (fino a 22, quasi sempre su meno dell'1% dei punti, al massimo sul 10% con scarti fino a 9), *Colore più scuro* e *Colore più chiaro* (soglia, fino a 74 sullo 0,5% dei punti), altezze sopra 70° (10), Traccia centrata con *Sovrastampa* (8).
>
> 3374 casi con il contorno del rilievo o con il rilievo traccia, in PSD (136, scelti in ogni gruppo, anche in PSB: gli stessi pixel), di cui 3290 punto per punto: 3196 entro 6. Gli altri: contorni ripidi, soprattutto con un intervallo di 0 o 1 e con curve a gradini (fino a 74, su meno del 2% dei punti; con scarti fino a 11 al massimo sul 5%), *Colore più scuro* e *Colore più chiaro* nella traccia (soglia, fino a 159 sullo 0,1% dei punti). Con *Dissolvi* si confronta il colore medio: con il livello in *Dissolvi*, un effetto fuori dal bordo e niente sotto, è più trasparente fino a 9 su 255. Un livello senza contorno né rilievo traccia dà gli stessi byte di prima.
>
> 4003 casi con la texture, in PSD (132, scelti in ogni gruppo, anche in PSB: gli stessi pixel), di cui 3919 punto per punto: 3419 entro 6. Gli altri: contorni di lucentezza ripidi (fino a 15, al massimo sull'11% dei punti), contorni del rilievo disegnati a mano e ripidi (fino a 22, su poco più dell'1%), pattern semitrasparenti con profondità alta (fino a 47, su meno del 2%), Traccia centrata con *Sovrastampa* (fino a 10, sul 24%), *Colore più scuro* e *Colore più chiaro* (soglia, fino a 156 su meno dell'1%); negli altri casi fino a 15, al massimo sul 6% dei punti. Un livello senza texture dà gli stessi byte di prima.
>
> A 21 megapixel: circa 140 ms con i valori iniziali, trascinando un cursore e con il contorno acceso (240 cambiando l'intervallo con l'anti-alias), 265 con *Rilievo* e *Rilievo a cuscinetto*, 515 con il livello in *Moltiplica*. Con la texture i tempi sono gli stessi; cambiandone la profondità 150, trascinandola 155, cambiandone la scala 180. Il rilievo traccia: 160 con la traccia interna, poco meno di un secondo con quella esterna o centrata, come ogni rilievo che esce dal livello insieme a una traccia. `SenzaTraccia` è l'ultimo passo di chi non ha una traccia: ripete gli stessi arrotondamenti di `ConTraccia` con meno calcoli.

### 9.40 Più copie dello stesso effetto (fase 5)

**ID:** `layer.layerStyle.replace` (apre la finestra sugli effetti che il livello ha già). Le copie non hanno un comando loro: si fanno nella finestra.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/EffettiLivello.cs` | `AmmetteCopie`, `CopieMassime` (dieci), `ConCopie` |
| `Modello/Fusione.Copie.cs` | Più tracce sullo stesso livello |
| `ViewModels/StileLivelloViewModel.Elenco.cs` | L'elenco: aggiungere, spostare, togliere, menu, righe ricordate |
| `Servizi/Salvataggio/FormatoPsd.Effetti.cs` | Il blocco `lmfx` |

**Il dato** è lo stesso di prima: `EffettiLivello` è un elenco dal più alto al più basso, e due effetti dello stesso tipo stanno vicini. `Di(tipo)` e `Con(effetto)` guardano **solo la prima copia**: chi lavora su una riga precisa ne usa il posto nell'elenco, e chi disegna li scorre tutti.

**Nella finestra** una riga è una `VoceStile` che tiene il suo effetto in `Valore` (e quello con cui è partita in `Iniziale`). Le pagine non scrivono nel livello: chiamano `Con(effetto)`, che mette l'effetto nella riga scelta e rifà l'elenco da tutte le righe accese (`DalleRighe`).

| Metodo | Cosa fa |
|---|---|
| `Duplica` | Una riga nuova sopra questa, con lo stesso `Valore` |
| `Sposta` | Scambia i **valori** di due righe vicine dello stesso tipo. Le righe restano dove sono: spostandole, l'elenco perderebbe la selezione |
| `Togli`, `TogliSpenti`, `MostraTutti`, `RipristinaElenco` | Il cestino e il menu |
| `DaRicordareElenco` | I tipi delle righe, da scrivere in `Impostazioni.ElencoEffetti` (`null` = una riga per effetto) |

**Le tracce.** Con una sola non cambia niente: la strada è quella del § 9.33. Con più di una, `Fusione.Copie` tiene separate le due parti di ogni punto, quella dove c'è il livello e quella fuori (`ParteTraccia`):

1. in ognuna le tracce si stendono dalla più bassa, come se coprissero l'intero punto;
2. alla fine le due parti si uniscono secondo la forma del livello.

| Caso | Regola |
|---|---|
| Nessuna ha *Sovrastampa* | Ogni traccia si mescola con ciò che c'è **sotto il livello** e prende il posto delle altre |
| Almeno una ce l'ha | Vale per tutte: ognuna si mescola con quelle sotto di lei. Conta la traccia che da quella parte arriva più lontano (`PiuLarga`): il suo bordo dà la forma di tutta la pila, e l'opacità del livello si applica solo a lei. Anche le soglie di *Fondi se* del livello sottostante tolgono forza solo a lei, e guardano i colori che copre davvero, con le tracce sotto di lei |
| *Rilievo traccia* | Per il rilievo le tracce sono una sola (`TracceInsieme`). Una esterna insieme a una interna o centrata: decide quella che esce di più dal livello (la centrata per metà della sua dimensione) o, a parità, la più alta. Se è esterna, il rilievo è il suo, visto anche dentro (`TracceMiste`); se è centrata, è quello di una centrata sola |

Se tutto è in *Normale* la pila diventa un livello solo, come con una traccia (`ConPiuTracce`).

**Ombre, colori e sfumature** si disegnano una dopo l'altra, dalla più bassa. Le forme restano in memoria una per copia: la chiave comprende il posto, e quelle delle copie tolte si buttano.

**Nel PSD** un livello con copie ha il blocco `lmfx` al posto di `lfx2`: gli effetti ripetibili sono in liste (`frameFXMulti`, `dropShadowMulti`, `innerShadowMulti`, `solidFillMulti`, `gradientFillMulti`), dalla copia più alta. Un livello senza copie si scrive come prima.

> [!NOTE]
> 1785 casi con più copie, in PSD (135, scelti in ogni gruppo, anche in PSB: gli stessi pixel), di cui 1749 punto per punto: 1674 entro 6 su 255. Gli altri: *Colore più scuro* e *Colore più chiaro* (soglia, fino a 140 su poco più dell'1% dei punti), *Saturazione* (fino a 35, sotto l'1%), la traccia di un gruppo che attraversa e ha contenuto sfumato (una colonna di punti, 0,7%), sfumature ad angolo sul taglio (quattro punti), dieci ombre o dieci sfumature insieme (arrotondamenti); negli altri casi fino a 12. Con *Dissolvi* si confronta il colore medio: entro 4. Un livello senza copie dà gli stessi byte di prima, su 4800 composizioni.
>
> Una traccia sola con *Sovrastampa* e l'opacità del livello sotto 100 segue la stessa regola (§ 9.33). 630 casi: 370 punto per punto, 362 entro 4 su 255; gli altri 8 (fino a 21) sono una *Centrata* insieme a uno *Smusso interno*, e un gruppo che attraversa. 260 con *Dissolvi*, per colore medio. Su 15.983 composizioni cambiano solo quelle con *Sovrastampa* e opacità sotto 100. A 21 megapixel una *Centrata* in *Differenza* al 70% passa da 747 a 437 ms.
>
> La stessa *Centrata* con l'opacità a 100: 320 casi punto per punto, 288 entro 6 (prima 145). Gli altri: con uno *Smusso* interno o esterno (fino a 28), *Colore più scuro* e *Colore più chiaro* (soglia, fino a 135 su poco più dell'1% dei punti), un gruppo che attraversa (12), *Fondi se* (8). A 21 megapixel, in *Differenza*, da 714 a 420 ms.
>
> A 21 megapixel, con una, due, tre e dieci copie: tracce esterne in *Normale* 34, 81, 73 e 162 ms; ombre esterne 67, 125, 184 e 590; ombre interne 80, 131, 182 e 530; colori 11, 12, 14 e 21; sfumature 38, 49, 61 e 140. Tracce in *Moltiplica* 517 con una, 895 con due, 1107 con tre. *Rilievo traccia* con due tracce: 2,2 secondi. Cambiando una traccia su tre 75, trascinando un'ombra su tre 187.

### 9.41 Copiare, spostare, nascondere e scalare gli stili (fase 5)

**ID:** `layer.layerStyle.copiaStileLivello`, `incollaStileLivello`, `cancellaStileLivello`, `clearDisabled`, `clearAllDisabled`, `nascondiTuttiGliEffetti`, `showAllEffects`, `scalaEffetti`, `transferEffects`. `creaLivello` è nel § 9.42.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/StileCopiato.cs` | Lo stile messo da parte, e come si unisce a un livello (`Su`, `Unisci`) |
| `Modello/GestioneStile.cs` | Incolla, cancella, togli gli spenti, sposta; quando ogni comando è possibile |
| `Modello/ScalaEffetti.cs` | Le misure che si moltiplicano, con i loro limiti |
| `Modello/StatoDocumento.cs` | `EffettiNascosti`, l'interruttore di tutto il documento |
| `ViewModels/MainWindowViewModel.GestioneStile.cs` | I comandi, i messaggi, l'apertura di Scala effetti |
| `ViewModels/ScalaEffettiViewModel.cs`, `Views/ScalaEffettiWindow` | La finestra |
| `ViewModels/Pannelli/LivelliViewModel.Effetti.cs`, `Views/Pannelli/LivelliView.axaml.cs` | Righe attenuate, menu, trascinamento |

**Le operazioni sono funzioni pure**: ricevono uno `StatoDocumento` e ne danno uno nuovo, senza sapere dell'interfaccia. Se non cambia niente restituiscono lo stesso oggetto, e la Cronologia non cresce.

```csharp
StileCopiato stile = StileCopiato.Di(stato.Livelli[da]);
Modifica(documento, nome, id, s => GestioneStile.Incolla(s, stile));
```

Chi può cambiare lo dice `GestioneStile.Modificabile`: non lo Sfondo, non un livello con il blocco *Tutto*. I comandi saltano gli altri, e `CambiaStili` scrive nella barra di stato quanti sono cambiati.

**Incollare** (`StileCopiato.Su`):

| Parte | Regola |
|---|---|
| Opzioni di fusione | Si sostituiscono tutte |
| Metodo | *Attraversa* su un livello diventa *Normale*. *Normale* copiato da un livello, su un gruppo diventa *Attraversa*, a meno che il gruppo sia già in *Normale*; copiato da un gruppo (`DaGruppo`) resta *Normale* |
| Effetti, su un livello che non ne ha | Copia esatta, con gli occhi |
| Effetti, su un livello che ne ha | Per tipo e per posto: una copia accesa sostituisce quella allo stesso posto o si aggiunge, una spenta non fa niente. L'occhio di tutti resta quello del livello |
| Luce globale | Quella del documento d'arrivo: ci pensa il costruttore di `StatoDocumento` |

**Spostare** (`GestioneStile.Sposta`): con `posto` negativo passano tutti e sostituiscono quelli dell'altro livello; uno solo passa da `EffettiLivello.ConAggiunto`, che lo accende e lo mette sopra le copie dello stesso tipo. `null` vuol dire che ce ne sono già dieci. Durante il trascinamento la View chiede `PuoSpostareEffetti` per colorare il bersaglio, e usa lo stesso timer di scorrimento delle righe.

**Nascondere tutto** non tocca gli occhi. `StatoDocumento.EffettiNascosti` è un dato del documento, e il costruttore lo scrive in ogni livello (`EffettiLivello.NascostiOvunque`), come fa con la luce globale: chi compone guarda solo il livello, con `DaDisegnare`. Così anche unire, appiattire e le miniature danno lo stesso risultato del quadro. `NascostiOvunque` non fa parte del confronto fra due elenchi di effetti.

> [!IMPORTANT]
> Chi crea uno `StatoDocumento` da capo, senza partire da un altro, deve passare anche `EffettiNascosti`. Chi disegna un effetto chiede `DaDisegnare`, mai solo `Visibili`.

**Scalare**: `ScalaEffetti.Scala` ha un ramo per tipo. Un effetto nuovo con una misura in pixel, o una misura nuova in uno che c'è già, va aggiunto lì. Il conto è `valore × percento / 100`, al pixel più vicino, a metà in su. La finestra prova il risultato con `MostraAnteprima` e parte sempre dai valori iniziali, così gli arrotondamenti non si sommano.

**Nel PSD** l'interruttore è la risorsa `0x0412`, un byte: 0 se gli effetti sono nascosti. Gli effetti si scrivono comunque, con i loro occhi, mentre l'immagine unita del file è senza.

> [!NOTE]
> Confronto con un programma esterno attraverso i PSD: 28 stili incollati su 12 livelli e gruppi, 16 percentuali da 1 a 1000 per ogni stile, cancella, togli gli spenti (dei selezionati e di tutti) e nascondi. Valori: 917 livelli, 859 uguali in tutto. Le altre 58 sono limiti dei campi (*Attenua* fermo a 16, distanza della finitura almeno 1), la densità della maschera su livelli che non ne hanno una, e il metodo dei passaggi di un bagliore con sfumatura, che l'altro programma perde incollando su un livello con effetti e ARPhoto conserva. Pixel: 888 immagini, 811 entro 4 su 255. Le altre hanno quelle stesse cause o un pattern ruotato (§ 9.37); una sola è diversa per la composizione, che questa funzione non cambia: un gruppo con foratura superficiale, soglie, canali esclusi e una traccia.
>
> Con gli effetti visibili 4800 composizioni, miniature e file sono identici, byte per byte, a prima.

### 9.42 Trasformare gli effetti in livelli (fase 5)

**ID:** `layer.layerStyle.creaLivello`.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/CreaLivelli.cs` | Quando si può (`Possibile`), quanti effetti sono accesi, e la pila nuova (`Applica`) |
| `Modello/Fusione.Livelli.cs` | `Fusione.Dipingi`: ogni effetto diventa un'immagine grande come il documento |
| `Enums/ParteEffetto.cs` | Le venti parti che possono diventare un livello: ombre e luci di ogni smusso, traccia interna ed esterna, gli altri effetti |
| `ViewModels/MainWindowViewModel.GestioneStile.cs` | `CreaDagliEffetti`: avviso, operazione, messaggio; `NomeCreato` |

`Applica` è una funzione pura. I nomi li dà chi chiama, perché dipendono dalla lingua:

```csharp
Modifica(documento, titolo, id, s => CreaLivelli.Applica(s, (parte, copia) => NomeCreato(livello.Nome, parte, copia)));
```

**L'ordine dei livelli** (dall'alto): `Sopra`, il rilievo che copre insieme il livello e quello che ha intorno; `Dentro`, ritagliati sul livello, sopra i ritagliati che ha già; il livello senza effetti; `Fuori`. Si inseriscono con `AlberoLivelli`, quindi valgono anche dentro i gruppi e per i gruppi.

**Perché l'immagine resta la stessa.** Componendo, un effetto interno si mescola con il livello già unito a quello che ha sotto, e la forma vale alla fine per tutto (§ 9.31). È quello che fa un livello ritagliato quando *Fondi livelli ritagliati come gruppo* è spento, perciò `Applica` lo spegne sul livello. Resta acceso solo se tutti gli effetti interni facevano già parte dei suoi pixel (`EffettiInsieme`).

| Dato del livello creato | Valore |
|---|---|
| `Riempimento` | L'opacità dell'effetto |
| `Opacita` | Quella del livello di partenza se non è ritagliato su di lui, altrimenti 1 |
| `TrasparenzaForma` | Spenta, tranne nelle tracce: con i metodi che trattano il riempimento a modo loro la trasparenza di un'ombra agisce così |
| `Avanzata` | Canali e soglie del livello sottostante, copiati ai livelli non ritagliati |
| `Visibile` | Falso se gli effetti non si vedevano |

**Gli effetti esterni si alleggeriscono.** Un effetto non si vede sotto il suo livello, neppure se questo è trasparente; un livello sì. `Alleggerisci` scorre gli effetti esterni dall'alto e tiene, punto per punto, `resta` (la parte che spetta agli effetti più bassi) e `passa` (quanto si vede attraverso i livelli sopra): ogni immagine si moltiplica per `resta / passa`. Con *Normale* il risultato è esatto; con gli altri metodi lo è dove il livello è opaco, e quasi sui bordi sfumati. `Attraversato` dice quanto passa attraverso il livello; con i metodi diversi da *Normale* lo calcola `Cambiato`: quanto il colore finale segue quello che c'è sotto. In *Moltiplica* è il colore del livello, in *Scolora* il suo contrario, in *Luce intensa* `2 · min(v, 1 − v)`, in media fra i tre canali; negli altri metodi è 1. Si moltiplica per quello che lasciano vedere gli effetti interni in *Normale*.

L'ombra che il livello non fora non si alleggerisce, tranne sotto un gruppo che attraversa: il suo contenuto si mescola con quello che c'era prima dell'ombra. Dove si vede due volte (`ConOmbraDoppia`) `Strato.Doppia` ne tiene conto.

**Quando il livello ha già dei ritagliati** e un metodo suo, o il riempimento sotto 100, spegnere *Fondi livelli ritagliati come gruppo* cambierebbe i loro colori. `CreaLivelli.Sciolti` lo riconosce: gli effetti interni non si ritagliano, e `Dipingi` li limita con la forma del livello, come fa per un livello ritagliato. Non vale se fra loro c'è una sovrapposizione o una traccia interna: sui bordi trasparenti l'errore sarebbe più grande.

**Una traccia interna trasparente** o con un metodo suo, senza *Sovrastampa*, prende il posto dei pixel del livello. Il livello creato ha per questo la foratura superficiale (`Fora`). Se anche i suoi colori sono trasparenti serve una maschera con la forma della traccia, e in `Fusione.Avanzata.Ritagliati` un ritagliato con la foratura e *La trasparenza dà forma al livello* spenta buca con tutta la maschera, non solo dove ha dei pixel.

**Il rilievo** è una coppia sola di livelli sopra tutto; si divide in interno ed esterno (`diviso`) se il livello è semitrasparente in *Normale*, se la maschera nasconde gli effetti o se ci sono soglie sul livello sottostante. *Rilievo traccia* con una traccia esterna si ritaglia su quella traccia.

> [!IMPORTANT]
> Un effetto nuovo va aggiunto a `ParteEffetto` (le luci subito dopo le loro ombre), a `ParteDi` e a `Dipingi`, e i nomi in `creaLivelli.parte.<parte>` nelle due lingue. Le immagini si disegnano con metodo *Normale* e opacità 1: metodo e opacità vanno nel livello.

> [!NOTE]
> Confronto con un programma esterno attraverso i PSD: 1099 documenti, con ogni tipo di effetto e le sue varianti in 35 contesti (opacità, metodi, maschere, ritagli, gruppi, canali, soglie, foratura). Livelli, nomi, ordine e metodi sono uguali in 978; negli altri 121 la differenza è voluta: i ritagliati nuovi vanno sopra quelli che c'erano, e il rilievo si divide. L'immagine cambia di più di 3 su 255 in 324 documenti; nell'altro programma in 618, e di solito molto di più. ARPhoto è più lontano dall'originale in una quindicina: uno di quattro livelli su 255 in un punto solo, gli altri in *Dissolvi*, dove i puntini sono casuali e dove un'ombra quasi trasparente perde un po' di tinta, perché i pixel premoltiplicati a 8 bit non la conservano.
>
> Riaprendo nell'altro programma i 1099 PSD con i livelli creati, 1065 sono uguali entro 4 a quello che mostra ARPhoto. Tolti quelli in *Dissolvi*, la differenza più grande è 14. Un campione di 19 PSB dà gli stessi pixel dei PSD.
>
> A 21 megapixel un'ombra diventa un livello in circa 0,4 secondi, undici livelli insieme in 0,8.

### 9.43 Gli stili (fase 5)

**ID:** `style.presets.apply`, `.new`, `.edit`, `.importAsl`, `.exportAsl`, `.reset`; `window.panel.stili`; `layer.layerStyle.makeDefault`, `.defaultFor`.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/StilePronto.cs` | `StilePronto` (nome, effetti, opzioni di fusione, risoluzione) e `OpzioniStile` |
| `Modello/StiliInclusi.cs` | I 34 stili inclusi in sei gruppi, e `GruppoStili` |
| `Modello/LimitiEffetti.cs` | Riporta nei loro limiti i valori letti da un file |
| `Modello/GestioneStile.cs` | `Applica` dà lo stile ai livelli; `SottoPunto` trova quello che si vede in un punto |
| `Servizi/FileStili.cs` | I file `.asl` |
| `Servizi/ArchivioStili.cs` | Gli stili nelle impostazioni |
| `ViewModels/ElencoStiliViewModel.cs` | L'elenco, i recenti, `UsoStili` |
| `ViewModels/Pannelli/StiliViewModel.cs`, `Views/Pannelli/StiliView.axaml` | Il pannello |
| `ViewModels/MainWindowViewModel.Stili.cs` | I comandi, la prova sul quadro, i valori predefiniti |
| `ViewModels/StileLivelloViewModel.Stili.cs` | La pagina Stili della finestra |
| `Views/ElencoStiliView.cs`, `MiniaturaStile.cs`, `NuovoStileWindow.axaml` | L'elenco a video, le miniature, la finestra Nuovo stile |

**Lo stile.** È un `record` immutabile. `Effetti` e `Opzioni` possono mancare, e quello che manca non tocca il livello; se mancano tutti e due è lo stile vuoto, che riporta il livello com'era da nuovo.

```csharp
public sealed record StilePronto(string Nome, EffettiLivello? Effetti, OpzioniStile? Opzioni, double Risoluzione = StilePronto.RisoluzioneBase)
{
   public Livello Su(Livello livello, double risoluzione, bool unisci) { … }
}
```

`Su` è l'unico posto dove uno stile entra in un livello: scala le misure con `ScalaEffetti` secondo la risoluzione del documento, e con `unisci` usa la stessa regola di *Incolla stile livello* (`StileCopiato.Unisci`). L'operazione è una sola:

```csharp
CambiaStili(documento, nome, "style.presets.apply", s => GestioneStile.Applica(s, s.Selezionati, stile, unisci));
```

**Un elenco solo.** `ElencoStiliViewModel` deriva da `ElencoGruppiViewModel` (§ 9.37). Lo tiene il pannello, e la finestra Stile livello lo prende in prestito: cambia `Uso`, cioè che cosa fanno il clic (`Applica`), il passaggio del puntatore (`Prova`) e *Nuovo stile* (`DaSalvare`), e chiudendosi lo restituisce (`PrendiStili`, `LasciaStili`). Con `Applica` a `null`, nella finestra che mette in ordine l'elenco, un clic sceglie soltanto.

**L'elenco a gruppi** ha alcune possibilità in più, che ogni elenco accende con le sue proprietà: `Trascinabile` (riordino e più voci evidenziate), `ConRecenti`, `ConRicerca`, `PuoCreare`. Sfumature e pattern restano com'erano. Le voci che la ricerca nasconde perdono l'evidenziazione (`TogliNascoste`): altrimenti *Elimina* o *Nuovo gruppo* agirebbero su voci che non si vedono.

**Trascinare** passa da `DragDrop` con un formato interno, `VociTrascinate`. Lo accettano l'elenco stesso, `LivelliView` e `DocumentoView`, che trova il livello con `GestioneStile.SottoPunto`.

**La prova sul quadro** usa `DocumentoViewModel.MostraAnteprima`, dopo una sosta di 120 millesimi di secondo e con `SoloUltima`, che salta quelle superate. Dopo un clic i recenti cambiano ordine e sotto il puntatore fermo arriva un altro stile: con `_datoQui` si aspetta che il puntatore si muova prima di provare ancora.

**Le miniature** sono disegnate da `Fusione` su una forma di prova, una per volta fuori dal thread dell'interfaccia, e restano in memoria finché esiste lo stile.

**Gli stili inclusi** hanno per nome una chiave, e il testo viene dalle lingue (`stileIncluso.*`). Nelle impostazioni si scrive solo la chiave: uno stile corretto in una versione nuova arriva anche a chi ha cambiato l'elenco. I pattern stanno dove quelli del loro elenco; `ArchivioPattern.Aggiorna` cancella un disegno solo se non lo usa più nessuno, né l'elenco dei pattern né uno stile.

**Il file `.asl`** è *big endian*: firma `8BSL`, i pattern, poi per ogni stile due descrittori (il nome con l'identificativo, e il contenuto) e in coda il blocco `8BIMphry` con i gruppi. Si legge e si scrive con `Servizi/Descrittori`. A che cosa badare:

- un valore che manca è quello di un livello nuovo, non zero;
- il nome di un metodo può essere lungo o di quattro lettere, secondo l'età del file;
- `LimitiEffetti.Sano` passa su tutto quello che si legge.

> [!IMPORTANT]
> Un effetto nuovo, o un valore nuovo di un effetto, va aggiunto anche a `FileStili` (lettura e scrittura), a `LimitiEffetti` e, se è una misura in pixel, a `ScalaEffetti`. Se usa un pattern, anche a `StilePronto.PatternDi` e ad `ArchivioStili.Pattern`.

> [!NOTE]
> Confronto con un programma esterno. Dei 34 stili inclusi passati da un `.asl`, 32 sono uguali entro 8 livelli su 255, a 72 e a 150 ppi; lo stesso con i PSD, a 72 e a 300 ppi. Un campione di cinque PSB sta entro 7. Restano fuori *Tizzone* e *Gessetto*, che usano il *Disturbo*: i puntini sono casuali e cadono in altri posti.
>
> Chi non usa gli stili ottiene gli stessi byte di prima: 10.995 composizioni, con i loro PSD e PSB.

### 9.44 I livelli di riempimento: Tinta unita (fase 5)

**ID:** `layer.newFillLayer.tintaUnita`, `layer.contentOptions`, `layer.rasterize.riempimento`, `.livello`, `.tuttiILivelli`.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/RiempimentoLivello.cs` | Il contenuto: `RiempimentoLivello` (`Dipingi`) e `TintaUnita` |
| `Modello/RiempimentoLivelli.cs` | `Nuovo`, `Cambia`, `Senza`, `Rasterizza`, e su quali livelli si può (`Modificabili`, `Rasterizzabili`) |
| `ViewModels/MainWindowViewModel.Riempimento.cs` | I comandi, la prova, i messaggi |
| `ViewModels/SceltaTintaViewModel.cs` | Il colore che si sceglie, i recenti, il contagocce |
| `ViewModels/IScelteSulQuadro.cs`, `Views/SoloQuadro.cs` | Una finestra che riceve il mouse dal quadro |
| `Views/SceltaColoreWindow` | La stessa finestra degli effetti, con i recenti e il contagocce se riceve una `SceltaTintaViewModel` |
| `ViewModels/Pannelli/ProprietaViewModel.cs` | Il colore nelle Proprietà |
| `Servizi/Salvataggio/FormatoPsd.cs` | Il contenuto nei PSD e PSB |

**Il contenuto accanto ai pixel.** `Livello.Contenuto` dice che cosa contiene il livello, e `Pixel` è il suo disegno, grande quanto il documento. Chi compone, mostra o salva legge `Pixel` come per ogni altro livello e non sa nulla dei riempimenti:

```csharp
public abstract record RiempimentoLivello
{
   public SKBitmap Dipingi(int larghezza, int altezza, MascheraLivello? maschera);   //misura e dipinge
   public abstract SKBitmap Dipingi(int larghezza, int altezza, SKRectI su);
   public virtual SKRectI Misurato(int larghezza, int altezza, MascheraLivello? maschera);
   public virtual RiempimentoLivello Girato(TipoRotazione tipo, int larghezza, int altezza);   //le misure sono quelle di prima
   public virtual bool ConTrasparenza { get; }
   public virtual SKBitmap InPiccolo(int lato);   //la miniatura nella riga del livello
}

public sealed record TintaUnita(SKColor Colore) : RiempimentoLivello { … }
```

I due cambiano sempre insieme. Chi cambia misura al documento o porta il livello in un altro richiama `Dipingi` (`RotazioneImmagine`, `DuplicaLivelli`); chi dà al livello pixel diversi mette `Contenuto` a `null`. Cambiando più riempimenti insieme la bitmap è una sola, condivisa.

**I pixel non si toccano.** `BlocchiLivelli.Vale` risponde vero per *Trasparenza* e *Immagine* anche senza un blocco, quindi *Unisci sotto*, i timbri e i prossimi pennelli si fermano da soli. `BlocchiLivelli.Messo` conta invece solo i blocchi scritti nel livello: serve ai pulsanti del pannello e al salvataggio.

**La prova.** Il livello che si sta creando si vede anche nei pannelli, ma il documento non cambia finché non si conferma:

```csharp
documento.MostraInCorso(prova, quadro);   //pannelli e quadro; il quadro può mostrare altro, come l'immagine scoperta
documento.MostraInCorso(null, null);      //torna il documento
```

`DocumentoViewModel.Visto` è lo stato da mostrare: quello in corso o, di solito, quello del documento. I pannelli leggono `Visto` e ascoltano `VistoCambiato`; i comandi leggono sempre `Documento.Stato`. La bitmap di ogni prova si libera quando arriva la successiva, e `SoloUltima` salta quelle superate. Maschera e identificativo del livello restano gli stessi da una prova all'altra, o il pannello vedrebbe ogni volta un livello nuovo.

**Il mouse sul quadro.** `SoloQuadro` (§ 9.34) lavora ora con qualunque finestra e con un `IScelteSulQuadro`: `PremiQuadro`, `TrascinaQuadro`, `RilasciaQuadro` e il `Puntatore`. Lo realizzano `StileLivelloViewModel`, per trascinare gli effetti, e `SceltaTintaViewModel`, per il contagocce, che legge l'immagine composta senza il riempimento (`RiempimentoLivelli.Senza`): altrimenti prenderebbe il proprio colore.

**In PSD e PSB** il livello ha i suoi pixel, i bit `0x18` nei contrassegni (i pixel non sono il contenuto) e il blocco `8BIMSoCo`, prima del nome: la versione 16 e un descrittore con il colore. Senza quei bit il file si apre lo stesso, ma come livello di pixel.

**Come si aggiunge un riempimento** (l'esempio completo è la sfumatura, § 9.45; il più breve il pattern, § 9.46):

1. un `record` che deriva da `RiempimentoLivello`, con il suo `Dipingi` e, se servono, `Misurato`, `Girato` e `ConTrasparenza`;
2. il comando in `EseguiRiempimento` e le condizioni in `AggiornaVociRiempimento`;
3. il ramo in `CambiaContenuto`, che apre la finestra giusta;
4. la sezione in `ProprietaView`, derivata da `ProprietaRiempimentoViewModel` se il contenuto ha un angolo e una scala, e `InPiccolo` se la miniatura della riga è diversa dal disegno intero;
5. il blocco del PSD in `FormatoPsd.Contenuto`;
6. se le misure dipendono dal documento, che cosa succede ruotandolo.

> [!NOTE]
> Confronto con un programma esterno, su 125 file: 27 metodi in quattro contesti, colori, maschere, blocchi, rotazione e quattro PSB. Tutti si riaprono come livelli di riempimento con il loro colore; 110 su 125 sono uguali entro 4 livelli su 255 dopo averli fatti ridisegnare. Gli altri sono *Dissolvi*, casuale, pochi punti di metodi con soglie nette, e una maschera con la sfumatura, per una differenza ai bordi del quadro che è stata poi corretta (§ 9.29).
>
> Chi non usa i riempimenti ottiene gli stessi byte di prima: 59 PSD confrontati.

### 9.45 I livelli di riempimento: Sfumatura (fase 5)

**ID:** `layer.newFillLayer.sfumatura`; `layer.contentOptions` la riconosce dal contenuto.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/RiempimentoLivello.cs` | `RiempimentoSfumatura`, con una `StesuraSfumatura` (§ 9.36) |
| `Modello/Gradiente.cs` | In `StesuraSfumatura`: `Spostata`, `Girata`, `SulDocumento` e i limiti della scala di un riempimento |
| `Modello/RiempimentoLivelli.cs` | `Cambia` (un contenuto a partire da quello di ogni livello), `SulDocumento`, `Rimisurato`, `Simili` |
| `ViewModels/ISceltaSfumatura.cs` | Quello che serve a `SfumaturaEffettoView`: lo danno la finestra degli effetti e quella del riempimento |
| `ViewModels/SceltaSfumaturaViewModel.cs`, `Views/SfumaturaRiempimentoWindow` | La finestra, con il trascinamento sul quadro |
| `ViewModels/Pannelli/ProprietaRiempimentoViewModel.cs`, `CampoStesura.cs` | Quello che la sfumatura e il pattern hanno in comune nelle Proprietà: i livelli, l'angolo, la scala, la prova |
| `ViewModels/Pannelli/ProprietaSfumaturaViewModel.cs`, `Views/Pannelli/ProprietaSfumaturaView` | Le opzioni della sfumatura |
| `ViewModels/Pannelli/CampioneRiempimento.cs` | La miniatura nella riga del livello, ricordata per contenuto |

**Su che cosa si misura.** Con *Allinea al livello* il riquadro è quello dei punti in cui la maschera arriva almeno a metà (128), senza contare densità e sfumatura; lo dà `MascheraLivelli.Visibile`. Se la maschera manca, è disattivata, nasconde tutto o lascia vedere quello che è oltre il quadro, vale tutto il documento. I pixel dipendono quindi dalla maschera, e chi la cambia passa da `MascheraLivelli.Cambia`, che chiama `RiempimentoLivelli.Rimisurato`: ridipinge solo se il riquadro è diverso.

```csharp
SKRectI su = contenuto.Misurato(larghezza, altezza, maschera);
SKBitmap pixel = contenuto.Dipingi(larghezza, altezza, su);
```

**Oltre il quadro.** Un riempimento continua fuori dal quadro, o come la sua maschera: ombre, bagliori, smussi, finitura e traccia non disegnano una cornice lungo i bordi. Anche questo lo fa `ConFormaIntera`, per i riempimenti pieni che hanno uno di quegli effetti.

**Dove è trasparente.** Un riempimento ha la forma della sua maschera anche dove i colori sono trasparenti: la trasparenza vela solo il contenuto, come un *Riempimento* che cambia da un punto all'altro. È quello che succede a un livello con `TrasparenzaForma` spenta, quindi `Fusione.ConFormaIntera` la spegne prima di comporre, senza toccare il documento. Conta per gli effetti, per gli otto metodi in cui il riempimento ammorbidisce il colore, per *Dissolvi* e per le forature. `Fusione.Rasterizzato` la spegne davvero quando serve, così l'immagine resta la stessa.

**La prova** è `ProvaRiempimento`, in `MainWindowViewModel.Riempimento.cs`, comune a tutti i riempimenti: riceve come cambia lo stato, mostra l'ultima scelta e libera le bitmap delle altre. Con più livelli, le Proprietà cambiano solo la voce toccata:

```csharp
RiempimentoLivelli.Cambia(stato, indici, c => new RiempimentoSfumatura(((RiempimentoSfumatura)c).Stesura with { Angolo = angolo }));
```

**In PSD e PSB** il blocco è `8BIMGdFl`: la versione 16 e il descrittore che usano anche gli effetti. Una sfumatura con più di 100 colori, o più di 100 opacità, farebbe perdere il riempimento a chi apre il file: `RampaSfumatura.ConMenoPunti` tiene i 100 che contano di più, partendo dagli estremi e aggiungendo ogni volta il punto più lontano da quello che si vedrebbe senza di lui. Serve alle sfumature a disturbo, che si scrivono con 129 punti, e vale anche per gli effetti.

> [!NOTE]
> Confronto con un programma esterno, su 473 file: stili, angoli, scale da 1 a 1000, spostamenti, maschere, rotazioni, passaggi, 27 metodi in due contesti, effetti, ritagli, forature, gruppi e dieci PSB. Tutti si riaprono come riempimenti sfumatura; dopo averli fatti ridisegnare la geometria è uguale entro 3 livelli su 255. Fuori restano *Dissolvi*, casuale; pochi punti di metodi con soglie nette; i passaggi diversi da *Classico* con punti medi spostati (fino a 15, come negli effetti); il taglio netto di *Ad angolo* e i bordi delle *Strisce*, per meno di un pixel; il disturbo, che ha meno punti.
>
> Il resto dà gli stessi byte di prima: 102 documenti confrontati, immagine e PSD. A 21 megapixel la sfumatura si dipinge in 7–30 ms, secondo lo stile.

### 9.46 I livelli di riempimento: Pattern (fase 5)

**ID:** `layer.newFillLayer.pattern`; `layer.contentOptions` lo riconosce dal contenuto.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/RiempimentoLivello.cs` | `RiempimentoPattern`, con una `StesuraPattern` (§ 9.37), e la regola dell'origine |
| `Modello/RiempimentoLivelli.cs` | `AllOrigine`, per ogni livello dalla sua maschera |
| `ViewModels/ISceltaPattern.cs` | Quello che serve a `PatternEffettoView`: lo danno la finestra degli effetti e quella del riempimento |
| `ViewModels/SceltaPatternViewModel.cs`, `Views/PatternRiempimentoWindow` | La finestra, con il trascinamento sul quadro |
| `ViewModels/Pannelli/ProprietaPatternViewModel.cs`, `Views/Pannelli/ProprietaPatternView` | Le opzioni nelle Proprietà |

**Che cosa è diverso dalla sfumatura.** Il disegno si stende contando dall'angolo del documento: i pixel non dipendono dalla maschera, e `Misurato` resta quello di base. La maschera conta solo quando si sceglie *Allinea all'origine*, che scrive l'inizio una volta per tutte:

```csharp
//Collegato: l'angolo della parte che la maschera lascia vedere; altrimenti quello del documento
public static SKPointI Origine(StesuraPattern stesura, MascheraLivello? maschera) =>
   stesura.Collegato && MascheraLivelli.Visibile(maschera) is SKRectI visibile ? visibile.Location : default;
```

**Girando il quadro** gira anche il disegno (`Pattern.Girato`) e si sposta l'inizio, che dipende dalle misure del documento: per questo `Girato` le riceve. L'immagine resta la stessa di un livello di pixel girato, punto per punto quando l'angolo è 0.

**La miniatura** nella riga non è il quadro rimpicciolito, dove il disegno diventerebbe un grigio: `InPiccolo` mostra una ripetizione, con il suo angolo ma non con la sua scala.

**L'ultimo pattern** sta in `Impostazioni.RiempimentoPattern`. Il suo disegno può essere un file della cartella `Pattern`, quindi si cambia con `ArchivioPattern.Aggiorna`, che cancella i file che nessuno usa più; `ArchivioPattern.Usati` conta anche lui.

**In PSD e PSB** il blocco è `8BIMPtFl`: la versione 16 e un descrittore con il nome e l'identità del pattern, l'angolo, la scala, il collegamento e l'inizio in pixel. Il disegno va nel blocco `Patt` insieme a quelli degli effetti (`FormatoPsd.Pattern`).

> [!NOTE]
> Confronto con un programma esterno su 649 documenti PSD e PSB (scale da 1 a 1000, 27 metodi, 11 effetti, maschere, rotazioni, ritagli, forature, gruppi), più 140 per gli effetti lungo i bordi del quadro. Senza angolo un disegno pieno è uguale entro 1–3 livelli su 255, a ogni scala e posizione, e con gli effetti entro 8. Restano fuori: *Dissolvi*, che sorteggia i punti; pochi punti di *Colore più scuro* e *Colore più chiaro*, dove due colori quasi pari si scambiano; i disegni girati, che là hanno giunte seghettate fra una mattonella e l'altra (§ 9.37); la giunta di un disegno ingrandito che è pieno da una parte e trasparente dall'altra. A 21 megapixel il disegno si stende in 4–34 ms.

<div style="page-break-after: always;"></div>

### 9.47 I livelli di regolazione: Luminosità/contrasto (fase 5)

**ID:** `layer.newAdjustmentLayer.luminositaContrasto`, `layer.setAdjustment`, `layer.adjustment.auto`, `.reset`, `.legacy`, `.autoSelect`, `window.panel.regolazioni`, `adjustment.addMask`, `.clip`, `.listView`. Restano da fare `adjustment.presets.*`. La regolazione Livelli è nel § 9.48, il cambio di tipo nel § 9.49, le Curve nel § 9.50, l'Esposizione nel § 9.51, la Vividezza nel § 9.52, Tonalità/saturazione nel § 9.53, Bilanciamento colore nel § 9.54, Bianco e nero nel § 9.55, il Filtro fotografico nel § 9.56, il Miscelatore canale nel § 9.57, Ricerca colore nel § 9.58, Inverti nel § 9.59, Posterizza nel § 9.60, Soglia nel § 9.61, Mappa sfumatura nel § 9.62, Colore selettivo nel § 9.63, Luce nel § 9.64, Colore e vividezza nel § 9.65, Chiarezza e rimozione foschia nel § 9.66, Grana nel § 9.67, Trasformazione OpenColorIO nel § 9.68.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/RegolazioneLivello.cs` | `RegolazioneLivello`, un `RiempimentoLivello` che dà un filtro di colore, e `LuminositaContrasto` con le sue tabelle e i valori automatici |
| `Modello/RegolazioneLivelli.cs` | Quali sono selezionate e modificabili; i toni di quello che c'è sotto |
| `Modello/Fusione.Regolazioni.cs` | Come una regolazione entra nell'immagine |
| `ViewModels/MainWindowViewModel.Regolazioni.cs` | I comandi e le opzioni ricordate (`OpzioniRegolazioni`) |
| `ViewModels/Pannelli/RegolazioniViewModel.cs`, `Views/Pannelli/RegolazioniView` | Il pannello Regolazioni |
| `ViewModels/Pannelli/ProprietaRegolazioneViewModel.cs`, `CampoRegolazione.cs`, `Views/Pannelli/ProprietaRegolazioneView` | I valori nelle Proprietà |
| `Servizi/Salvataggio/FormatoPsd.cs` | I blocchi nei PSD e PSB |

**Un contenuto senza colori.** Una regolazione sta in `Livello.Contenuto` come un riempimento, e ne eredita maschera, blocchi, rotazione e copia fra documenti. I suoi pixel sono pieni e non si vedono mai: danno solo la forma agli effetti. Sono uguali per tutte, quindi una bitmap basta per tutto il documento (`Pronti`).

```csharp
public abstract record RegolazioneLivello : RiempimentoLivello
{
   public abstract bool Neutra { get; }                       //lascia i colori come sono
   public abstract RegolazioneLivello Ripristinata { get; }   //i valori di partenza
   public abstract SKColorFilter Filtro();                    //il cambio dei colori
}
```

`ToString()` di un record scrive tutte le sue proprietà pubbliche, e una dello stesso tipo, come `Ripristinata`, lo farebbe richiamare senza fine. Per questo `RegolazioneLivello` riscrive `PrintMembers` e la lascia fuori; in una regolazione nuova, un valore calcolato dello stesso tipo si scrive come metodo (`TonalitaColori.InUso()`, e fuori dalle regolazioni `FusioneAvanzata.SenzaSoglieSotto()`).

**Nella composizione** `Fusione` prende l'immagine già fatta, la ricolora con `Filtro` rendendola opaca (`Regolati`) e la disegna come il colore di un livello ritagliato su quello che c'è. Metodo, opacità, maschera, canali e soglie valgono così senza altro codice, e la trasparenza di sotto non cambia. Casi particolari:

- **gruppo che attraversa e si prepara a parte** (riempimento sotto 100, effetti, livelli ritagliati, soglie, foratura): `RegolaIlGruppo` toglie i colori che c'erano sotto, cambia solo il contenuto del gruppo e li rimette;
- **effetti con un metodo, in quel gruppo**: il contenuto è da solo sul foglio, ma il colore dell'effetto deve mescolarsi anche con quello che c'è sotto, come per ogni altro livello del gruppo. Lo fa `mescolaNelSolo`, che usa la stessa via di mezzo (`mescolaSulFoglio`) e del risultato tiene solo la parte del gruppo. Ci passano le tinte e tutto ciò che va da `Stendi` (`StendiNelGruppo`), tranne il rilievo, che guarda solo il gruppo, e la traccia (`Colpito`, con `ColoriDelGruppo.DaSolo`);
- **regolazione che nel gruppo non ha niente sotto** (`ConLivelliPrima`): se i suoi effetti sono solo colori, il primo si mescola con il nero. Con una sfumatura, un'ombra, un bagliore, una foratura, o se il gruppo ha effetti suoi, vale la regola di sopra;
- **ombra che non si fora**: sta sotto la regolazione, e viene ricolorata anche lei;
- **foratura**: si ricolora quello che si scopre;
- **effetti della regolazione**: si vedono anche dove sotto è trasparente.

**La luminosità** è una tabella di 256 valori: una retta dal nero ai mezzi toni e poi una curva di Hermite fino al bianco. Scurire è la funzione inversa, cercata per bisezione; oltre 100 la salita si ripete. **Il contrasto** sposta ogni tono di una parabola che è zero nel nero, nel bianco e a metà. Il **modo precedente** somma un valore a tutti i toni e li allarga intorno a 127. Le tabelle si calcolano una volta e restano in memoria.

**Auto** (`Automatica`) cerca i due valori che portano media e scarto dell'istogramma verso quelli di una foto equilibrata, con una penalità per i punti che diventano bianchi o neri e per i valori lontani da zero. L'istogramma si legge da una copia di 1024 pixel di lato al massimo, pesata con la maschera. La regola è di ARPhoto: altri programmi possono dare valori diversi.

**Lo stato precedente** lo tiene `ProprietaRegolazioneViewModel`: i valori che c'erano quando il livello è stato selezionato. `Ripristina` torna lì e, se ci è già, ai valori di partenza.

**In PSD e PSB** il livello ha il riquadro e i canali vuoti, i bit `0x18` nei contrassegni e il blocco `brit`; nel modo attuale anche `CgEd`, un descrittore con i valori veri.

**Come si aggiunge una regolazione:**

1. un `record` che deriva da `RegolazioneLivello`, con il suo `Filtro`: una tabella per canale o, se un canale dipende dagli altri, un programma per punto (§ 9.52); se dipende da tutta l'immagine, si prepara in `Fusione.ConLuci` (§§ 9.64 e 9.66);
2. nel catalogo lo stato `Completata` e l'icona, in `NomiRegolazioni` nome, simbolo e valori di partenza (`Neutra`): si accendono i pulsanti, i menu e la voce di *Sostituisci regolazione*;
3. il ramo in `EseguiRegolazioni`;
4. i campi in `ProprietaRegolazioneViewModel` (un `CampoRegolazione` per ogni numero) e nella sua View; se ha valori pronti, file o contagocce, in un ViewModel a parte che deriva da `ParteRegolazioneViewModel` (§ 9.51) ed entra in `ProprietaRegolazioneViewModel.Parti`. Se lavora un canale alla volta deriva invece da `CanaliRegolazioneViewModel` (§ 9.50), che aggiunge canali e istogramma;
5. il blocco del PSD in `FormatoPsd.Regolazione`.

> [!NOTE]
> Confronto con un programma esterno su 1292 PSD (valori nei due modi, 27 metodi, maschere, ritagli, forature, canali, soglie, gruppi, 11 effetti, con e senza trasparenza): 1116 entro 4 livelli su 255 e 1230 entro 8. Restano fuori *Dissolvi*, che sorteggia i punti; pochissimi punti di *Miscela dura*, *Dividi*, *Colore più scuro* e *Colore più chiaro*; qualche punto dei quadri senza sfondo (fino a 17); e, solo se la regolazione non ha niente sotto nel suo gruppo, due effetti di colore insieme e i quadri senza sfondo, dove le differenze sono grandi.
>
> Chi non usa le regolazioni ottiene gli stessi byte di prima: 4800 documenti a caso confrontati. A 21 megapixel una regolazione aggiunge circa 25 ms, tre circa 70.

### 9.48 La regolazione Livelli (fase 5)

**ID:** `layer.newAdjustmentLayer.livelli`, `layer.adjustment.autoOptions`, `.showClipping`, `.channel.rgb`, `.channel.red`, `.channel.green`, `.channel.blue`, `.dropper.black`, `.dropper.gray`, `.dropper.white`, `.preset.save`, `.preset.delete`, `.preset.load`, `.preset.export`. `auto`, `reset` e `autoSelect` sono quelli del § 9.47.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/LivelliTonali.cs` | `ToniCanale` (i cinque valori di un canale, la tabella) e `LivelliTonali` (quattro canali, il filtro, gli otto valori pronti) |
| `Modello/ToniSotto.cs`, `RegolazioneLivelli.Toni` | I toni di quello che il livello ha sotto, in grigio e per canale |
| `Modello/ToniAutomatici.cs` | `OpzioniToni`, i quattro modi di *Auto* e i contagocce |
| `Modello/PredefinitoToni.cs` | Un valore pronto dell'utente, in `OpzioniRegolazioni.PredefinitiToni` |
| `Servizi/FileToni.cs` | I file `.alv`; gli stessi byte vanno nel PSD |
| `ViewModels/MainWindowViewModel.LivelliTonali.cs` | I comandi |
| `ViewModels/Pannelli/CanaliRegolazioneViewModel.cs`, `VoceCanaleToni.cs`, `VoceContagocce.cs`, `Views/Pannelli/CanaliRegolazioneView` | Quello che i Livelli hanno in comune con le Curve (§ 9.50): canali e istogramma. Valori pronti, file e contagocce sono nella base di tutte (§ 9.51) |
| `ViewModels/Pannelli/ToniRegolazioneViewModel.cs`, `Views/Pannelli/ToniRegolazioneView` | Le maniglie e i cinque campi dei Livelli |
| `Views/BarraToni.cs` | Istogramma e maniglie |
| `ViewModels/OpzioniToniViewModel.cs`, `Views/OpzioniToniWindow` | Le opzioni di *Auto* |

**Il nome.** Nel programma «livelli» sono già gli strati del documento. Nel codice questa regolazione è `LivelliTonali`, i suoi valori sono `Toni…` e le chiavi `regolazione.livelli.*` e `opzioniToni.*`.

**La tabella** di un canale ha tre passaggi, e ognuno arrotonda a un numero intero: il taglio fra nero e bianco, la gamma, l'uscita. Prima cambia il canale, poi si applica la tabella di tutti insieme. Unire i passaggi in un conto solo darebbe valori diversi di 1.

```csharp
int tagliato = (int)Arrotonda(Math.Clamp((v - Nero) * (double)Massimo / (Bianco - Nero), 0, Massimo));
tabella[v] = (byte)Arrotonda(UscitaNero + (mezzi[tagliato] * (double)(UscitaBianco - UscitaNero) / Massimo));
```

Con una gamma sopra 1 la potenza partirebbe dal nero quasi in verticale: vicino al nero la sostituisce una curva di Hermite, che si raccorda con lei per altezza e pendenza.

**Le maniglie** non hanno valori loro: `BarraToni` prende dal ViewModel i `CampoRegolazione` e li prova e conferma come fanno i campi. Per questo una maniglia trascinata, un numero scritto e la rotellina seguono la stessa strada, limiti compresi. Mentre si trascina, <kbd>Alt</kbd> ed <kbd>Esc</kbd> si ascoltano dalla finestra: <kbd>Alt</kbd> può portare il fuoco al menu, e la barra non riceverebbe più i tasti.

**I punti tagliati** sono un altro filtro della stessa regolazione: `LivelliTonali.Taglio`, che esiste solo nello stato di prova e non entra mai nel documento.

**L'istogramma** si misura fuori dai momenti di lavoro (`DispatcherPriority.Background`) su una copia di 1024 pixel di lato al massimo. `RegolazioneLivelli.StessiToni` dice se si può tenere quello che c'è: cambiando solo i valori della regolazione, quello che ha sotto non cambia.

**I contagocce** sono un `IScelteSulQuadro`, come la finestra Stile livello, ma senza finestra: `DocumentoViewModel.Scelte` li collega al quadro. Prendono il colore da `RegolazioneLivelli.ImmagineSotto`, l'immagine com'è prima della regolazione. Si spengono con <kbd>Esc</kbd>, cambiando livello, documento o strumento.

**Auto** lavora sui toni con le opzioni di `OpzioniToni`: il taglio per i tre canali insieme o per ognuno, i colori medi delle parti più scure e più chiare, oppure un taglio prudente con la gamma che avvicina la media a metà. *Luminosità e contrasto* e *Trova i colori scuri e chiari* seguono regole di ARPhoto: altri programmi possono dare valori diversi.

**Lo stato precedente** si ricorda per `RegolazioneLivelli.Chiave`, non per il solo `Livello.Id`: una copia ha lo stesso numero dell'originale, e si distinguono contando quante ce ne sono sotto.

**Il file `.alv`** è di 630 byte: la versione, 29 gruppi di cinque numeri a 16 bit (nero, bianco, uscita del nero, uscita del bianco, gamma per 100), di cui servono i primi quattro, e altri 33 neutri dopo la sigla `Lvls`. Nel PSD è il blocco `levl`, riempito fino a 632.

> [!NOTE]
> Confronto con un programma esterno su 578 PSD (valori, 27 metodi in quattro contesti, gruppi, ritagli, maschere, 9 effetti, canali, forature e soglie, due regolazioni insieme): 458 entro 4 livelli su 255 e 535 entro 8. Gli altri 43: *Dissolvi*, che sorteggia i punti; *Miscela dura*, *Dividi*, *Colore più scuro*, *Colore più chiaro*, *Tonalità* e *Saturazione*, dove un arrotondamento di un livello può cambiare molto il colore di un punto; tre casi con la soglia di sotto e uno senza sfondo. I 52 PSB danno gli stessi punti dei PSD.
>
> A 21 megapixel una regolazione aggiunge circa 25 ms, tre circa 65; l'istogramma ne chiede 120, in sottofondo.

### 9.49 Sostituisci regolazione (fase 5)

**ID:** `layer.replaceAdjustment`.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/RegolazioneLivelli.cs` | `Sostituibili` (quali livelli) e `Sostituisci` (lo stato nuovo) |
| `ViewModels/Pannelli/NomiRegolazioni.cs` | `VoceSostituisci` (il sottomenu), `Neutra` (la regolazione di una funzione, con i valori di partenza), `Automatico` (il nome è quello dato da ARPhoto) |
| `ViewModels/MainWindowViewModel.Regolazioni.cs` | `SostituisciRegolazione`: l'operazione, i messaggi, le Proprietà |

**Il menu** è uno, fatto da `NomiRegolazioni.VoceSostituisci` per la riga del livello, il ☰ dei Livelli e quello delle Proprietà. Una voce che `Neutra` non conosce è spenta, e si accende da sola quando la regolazione viene realizzata.

**La sostituzione** cambia solo `Contenuto`, con `RiempimentoLivelli.Cambia`, e il nome se era automatico. Tutto il resto del `Livello` è lo stesso `record`, quindi un attributo nuovo dei livelli si conserva senza altro codice. Le regolazioni si trattano dal basso, così i numeri dei nomi salgono con la pila.

```csharp
if (prima.Contenuto is RegolazioneLivello vecchia && vecchia.GetType() != nuova.GetType())
{
   string nome = automatico(vecchia, prima.Nome) ? NuovoLivello.NomeProposto(stato, modelloNome) : prima.Nome;
   stato = RiempimentoLivelli.Cambia(stato, [indice], nuova);
   stato = stato.ConLivelli([.. stato.Livelli.Select((l, i) => i == indice ? l with { Nome = nome } : l)]);
}
```

**Il nome automatico** si riconosce dal testo, nella lingua di adesso, in italiano e in inglese, anche con «copia» in fondo: il livello non ricorda chi l'ha scritto.

**Lo stato precedente** delle Proprietà riparte dai valori nuovi: lo fa `ProprietaRegolazioneViewModel.Ricorda` quando il tipo è cambiato.

**Il primo campo** prende il fuoco con `DispatcherPriority.ContextIdle`: con un contagocce acceso, il pulsante che aveva il fuoco sparisce insieme ai campi di prima, e con una priorità più alta il testo del campo nuovo non restava selezionato.

**Dato da solo, senza una scelta** (`Esegui` con l'ID), il comando mostra le Proprietà e dice dove si sceglie.

> [!NOTE]
> Controllato in un programma esterno un PSD con tre regolazioni sostituite (una in un gruppo e nascosta, una ritagliata con opacità, riempimento e densità, una con metodo ed effetti): tipi, nomi, valori e attributi sono giusti. Ridisegnato là, il 99,9% dei punti è uguale o diverso di 1 su 255, e il massimo è 4.

### 9.50 La regolazione Curve (fase 5)

**ID:** `layer.newAdjustmentLayer.curve`, `layer.adjustment.channel.reset`, `layer.adjustment.curve.points`, `.pencil`, `.smooth`, `.reflect`, `.onImage`, `.autoOnImage`, `.light`, `.ink`, `.quarterGrid`, `.tenthGrid`, `.overlays`, `.histogram`, `.baseline`, `.intersection`, `.channelBackground`, `curves.presets.save`, `.load`, `.delete`. I comandi di canali, contagocce, valori pronti e *Auto* sono quelli del § 9.48.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/CurvaCanale.cs` | La curva di un canale, a punti o disegnata a mano: valori, tabella e tutte le modifiche. Immutabile |
| `Modello/CurveTonali.cs` | `CurveTonali`: quattro curve, il filtro, i nove valori pronti, *Auto* e contagocce |
| `Modello/PuntiTagliati.cs` | Il filtro che mostra i punti tagliati, in comune con i Livelli |
| `Modello/PredefinitoCurve.cs` | Una curva salvata dall'utente, in `OpzioniRegolazioni.PredefinitiCurve` |
| `Servizi/FileCurve.cs` | I file `.acv` e `.amp` e il blocco del PSD |
| `ViewModels/Pannelli/CanaliRegolazioneViewModel.cs`, `Views/Pannelli/CanaliRegolazioneView` | La base in comune con i Livelli |
| `ViewModels/Pannelli/CurveRegolazioneViewModel.cs`, `OpzioniCurve.cs`, `Views/Pannelli/CurveRegolazioneView` | Punti scelti, prova e conferma, strumenti, strumento sull'immagine, come si vede il grafico |
| `Views/GraficoCurve.cs` | Il grafico: disegno, mouse e tasti |
| `ViewModels/MainWindowViewModel.Curve.cs` | I comandi delle sole curve |

**La curva a punti** è una spline cubica naturale (derivata seconda zero ai due capi). Fuori dai capi il valore resta quello del capo. Si arrotonda solo alla fine, e prima cambia il canale, poi la curva di tutti insieme.

```csharp
public byte[] Tabella() => _tabella ??= [.. Valori.Select(v => (byte)Math.Clamp(Math.Floor(v + 0.5), 0, Massimo))];
```

I punti sono da 2 a 16, con ingressi tutti diversi. **La curva a mano** è una `Mappa` di 256 valori, senza punti. Una curva è o l'una o l'altra:

| Metodo | Che cosa fa |
|---|---|
| `ConPunto`, `Senza`, `Sposta` | Aggiunge, toglie, muove i punti. Un punto non passa mai i suoi vicini |
| `Disegnata` | Il segno della matita fra due posti; una curva a punti diventa prima una mappa |
| `Ammorbidita` | Tre medie di 11 toni; oltre i bordi i valori si riflettono intorno al capo, che così resta fermo |
| `Riflessa` | Scambia ingresso e uscita. Se due punti finirebbero sullo stesso ingresso li allontana di 4 |
| `InPunti` | I punti di una curva a punti vicina alla mappa |
| `DaToni`, `Estremi` | Il passaggio da e verso i cinque valori dei Livelli, per *Auto* e contagocce |

**La base in comune.** `CanaliRegolazioneViewModel` aggiunge canali, istogramma e colori dei contagocce a `ParteRegolazioneViewModel` (§ 9.51), che tiene valori pronti, file e contagocce. Il resto lo chiede a chi deriva:

```csharp
protected abstract bool Sua(RegolazioneLivello regolazione);
protected abstract IReadOnlyList<byte[]> Tabelle(RegolazioneLivello valori);
protected abstract RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore, OpzioniToni opzioni);
public abstract RegolazioneLivello Leggi(string percorso);
```

I comandi dei canali lavorano su `ProprietaRegolazioneViewModel.ACanali`, senza sapere se sono Livelli o Curve; quelli di valori pronti e contagocce su `Parte`, che comprende l'Esposizione.

**Provare e confermare.** Il grafico non cambia mai il documento da solo. `Prova(curva, posti)` mostra la curva sul quadro e nel grafico; `Conferma` la scrive, `AnnullaProva` torna indietro. `Mostrata` comprende anche il valore che si sta provando in *Ingresso* o *Uscita*, così campi e grafico si muovono insieme. I punti scelti sono posti nell'elenco: se la curva cambia per altre vie (*Auto*, un contagocce, *Annulla*) `Aggiorna` li dimentica, a meno che siano cambiati solo loro.

**I tasti.** <kbd>Canc</kbd> ed <kbd>Esc</kbd> sono anche della finestra, che li ascolta prima dei controlli. `MainWindow.Finestra_KeyDownTastiVista` chiede prima a `GraficoCurve.PrendeTasto`: con il fuoco nel grafico <kbd>Canc</kbd> è sempre suo, anche senza punti scelti, altrimenti premuto due volte eliminerebbe il livello.

**Lo strumento sull'immagine** è un `IScelteSulQuadro` come i contagocce. Il tono di un colore, con tutti i canali insieme, è la sua luminanza (0,30 · 0,59 · 0,11) dopo le curve di ogni canale. Un punto a 4 toni o meno si riusa, altrimenti se ne aggiunge uno. Trascinando, un tono vale un punto dello schermo a ogni zoom.

**Luce o inchiostro** è solo un modo di mostrare: `AMostrato` e `DaMostrato` traducono i numeri, `GraficoCurve.X` e `Y` girano gli assi. Il modello conserva sempre toni da 0 a 255.

**I file.** `.acv` ha la versione, cinque curve (l'ultima neutra) e per ogni punto prima l'uscita e poi l'ingresso, a 16 bit. `.amp` ha 256 byte per canale. Se una curva è a mano si propone `.amp`, che le tiene tutte.

**In PSD e PSB** il blocco è `curv`: un segno (0 a punti, 1 a mano), i canali cambiati e le loro curve, poi gli stessi dati dopo la sigla `Crv `. Se un canale è a mano, diventano mappe anche gli altri.

> [!NOTE]
> Confronto con un programma esterno. Tabelle: 69.888 valori di 91 curve, tutti uguali; uguali anche *Ammorbidisci*, i blocchi `curv` e i nove file `.acv`. I colori di 406 PSD (valori, 26 metodi, maschere, ritagli, gruppi, effetti, canali, soglie, più regolazioni insieme): 260 entro 4 livelli su 255 e 302 entro 8.
>
> Le altre differenze vengono dai colori sotto, che possono arrivare diversi di 1: una curva ripida ingrandisce quell'1, anche fino a 255 dove passa da nero a bianco. Tenendo conto di quel ±1, tutti i 90 casi di soli valori coincidono, e degli altri 316 restano fuori 27, con lo 0,05% dei punti: quasi tutti con due curve una sull'altra e un livello mezzo trasparente in mezzo, o con *Colore più scuro* e *Colore più chiaro*. I 50 PSB di prova danno gli stessi punti dei PSD.
>
> *Auto* con *Luminosità e contrasto* segue una regola di ARPhoto: altri programmi possono dare punti diversi.

### 9.51 La regolazione Esposizione (fase 5)

**ID:** `layer.newAdjustmentLayer.esposizione`. Valori pronti, contagocce, *Auto* e *Ripristina* hanno i comandi dei §§ 9.47 e 9.48.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/EsposizioneLuce.cs` | I tre valori, la tabella, i contagocce, *Auto* e i quattro valori pronti |
| `Modello/PredefinitoEsposizione.cs` | Un valore pronto dell'utente, in `OpzioniRegolazioni.PredefinitiEsposizione` |
| `Servizi/FileEsposizione.cs` | I file `.eap`; gli stessi byte vanno nel PSD |
| `ViewModels/Pannelli/ParteRegolazioneViewModel.cs` | La base delle regolazioni con valori pronti, file e contagocce |
| `ViewModels/Pannelli/EsposizioneRegolazioneViewModel.cs`, `Views/Pannelli/EsposizioneRegolazioneView` | I tre campi |
| `ViewModels/MainWindowViewModel.LivelliTonali.cs` | `EseguiToni`: i comandi di tutte le parti; `EseguiCanali`: quelli dei soli canali |

**La tabella** è una, uguale per i tre canali. Un colore diventa luce con la potenza 563/256, il numero dei profili colore vicino a 2,2; la luce si moltiplica per due a ogni stop, si sposta, prende la gamma e torna colore:

```csharp
double posto = Math.Pow(Math.Clamp((_luce[v] * volte) + Spostamento, 0, 1), potenza) * Passi;
int passo = Math.Min((int)posto, Passi - 1);
tabella[v] = (byte)Math.Floor(((_colore[passo] + ((_colore[passo + 1] - _colore[passo]) * (posto - passo))) * Massimo) + 0.5);
```

Il ritorno si legge fra due di 4096 passi: vicino al nero la potenza inversa salirebbe quasi in verticale, e la retta fra due passi la frena. Con i valori di partenza la tabella è l'identità, scritta a parte. I valori si tengono arrotondati a 2, 4 e 2 decimali, quelli che si leggono nei campi.

**I contagocce** risolvono la stessa formula, con gli altri due valori come sono (`DalColore`):

| Contagocce | Conto |
|---|---|
| Nero | spostamento = −(canale più scuro) · 2^esposizione, arrotondato per difetto |
| Bianco | esposizione = log₂((1 − spostamento) / canale più chiaro), per eccesso |
| Grigio | esposizione = log₂((0,18^gamma − spostamento) / luce del punto), con i pesi 0,2225 · 0,7169 · 0,0606 |

Se il conto non esiste (un punto senza luce) `DalColore` dà `null`, e `Rifiuta` scrive il messaggio nella barra di stato. Altri programmi fanno un conto più semplice, e il punto cliccato non diventa davvero nero, grigio o bianco.

**Auto** porta a 0,18 la media logaritmica della luce, così una lampada in una stanza buia non conta più della stanza, e si ferma quando l'uno per cento dei punti di un canale diventerebbe bianco. È una regola di ARPhoto.

**La parte in comune.** `ParteRegolazioneViewModel` nasce da quello che Livelli e Curve avevano già: elenco dei valori pronti, valori salvati, lettura e scrittura dei file, contagocce sul quadro, campi da confermare. Chi deriva dice i suoi valori:

```csharp
protected abstract RegolazioneLivello Neutri { get; }
protected abstract IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti { get; }
protected abstract RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore);
public abstract RegolazioneLivello Leggi(string percorso);
```

La View dei valori pronti e dei contagocce è `CanaliRegolazioneView`: se `Canali` è vuoto i cerchi non si vedono.

**I cursori.** `CampoRegolazione` ha due proprietà nuove: `Neutro` è il valore a metà del cursore, anche quando i limiti non sono simmetrici come nella gamma, e `Curva` dice quanto va piano lì vicino (1 = sempre uguale). Con 2, nell'esposizione, il primo ventesimo di corsa dal centro vale 0,05 stop, l'ultimo quasi due.

**Il file `.eap`** è di 14 byte: la versione a 16 bit e tre numeri con la virgola a 32 bit (esposizione, spostamento, gamma), con il byte più alto per primo. Nel PSD è il blocco `expA`, riempito fino a 16.

> [!NOTE]
> **Confronto con un programma esterno.** Tabella dei toni contro 114 casi misurati: 59 toni diversi su 29.184, tutti di 1. PSD fatti ridisegnare: 438. I 50 di soli valori sono tutti entro 1; in tutto 236 sono entro 4 e 283 entro 8. Molte differenze più grandi vengono da ±1 nei colori di sotto, che vicino al nero la formula ingrandisce: spostando di ±1 i colori che entrano in ogni regolazione, 347 file su 438 sono dentro del tutto e fuori resta lo 0,3% dei punti (*Dissolvi*, che sorteggia, *Miscela dura*, dove si arriva a 255, *Luce puntiforme*, *Colore più chiaro* e qualche sfumatura). Valori riletti uguali in tutte le 556 regolazioni; 55 PSB uguali ai PSD punto per punto. 4.800 documenti a caso senza regolazioni danno gli stessi byte di prima. Una regolazione su 21 megapixel costa 28 millisecondi, contro 6 del solo Sfondo.

### 9.52 La regolazione Vividezza (fase 5)

**ID:** `layer.newAdjustmentLayer.vividezza`. *Auto*, *Ripristina* e la scelta del campo hanno i comandi del § 9.47; valori pronti, file e contagocce non ci sono. *Versione del colore*, nel ☰, è nel § 9.65.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/VividezzaColori.cs` | I due valori, il filtro e *Auto*. Il testo di `Vivi` serve anche a Colore e vividezza (§ 9.65) |
| `Modello/ToniSotto.cs`, `RegolazioneLivelli.cs` | `Intensita`: quanti punti hanno ogni intensità di colore, per *Auto* |
| `ViewModels/Pannelli/ProprietaRegolazioneViewModel.cs`, `Views/Pannelli/ProprietaRegolazioneView` | I due campi |
| `Servizi/Salvataggio/FormatoPsd.cs` | Il blocco `vibA` |

**Il filtro.** Le altre regolazioni cambiano un canale senza guardare gli altri, e bastano tre tabelle. Qui il rosso dipende anche da verde e blu: il conto si fa per ogni punto, con un programma di Skia in `Filtro()`. `Fusione.Regolazioni` lo usa come una tabella e non cambia.

```csharp
public override SKColorFilter Filtro()
{
   VividezzaColori valori = NeiLimiti();
   if (valori.Neutra)
   {
      return SKColorFilter.CreateTable(_piena, _uguali, _uguali, _uguali);
   }

   using SKRuntimeEffectUniforms numeri = new(_programma.Value)
   {
      ["v"] = valori.Vividezza / (float)Massimo,
      ["s"] = valori.Saturazione / (float)Massimo
   };
   return _programma.Value.ToColorFilter(numeri);
}
```

Una regolazione nuova che mescola i canali si fa allo stesso modo. Il programma riceve colori premoltiplicati e deve dare un colore con opacità 1: la trasparenza la rimette `Fusione`.

**La vividezza** lavora in quantità di luce, con la potenza 563/256 dell'Esposizione. `alto` e `basso` sono il canale più chiaro e il più scuro, `saturo` è (alto − basso) / alto. Il conto trova un `alto` e un `basso` nuovi, e il canale di mezzo tiene il suo posto fra i due: così la tinta non cambia. Tre freni la rallentano:

| Freno | Dove |
|---|---|
| `piena` | Nelle ombre: sotto un sedicesimo della luce scende fino a zero |
| (1 − saturo) | Sui colori già vivi, quando aumenta |
| `pelle` | Sulle tinte fra il rosso e l'arancio, solo quando aumenta; pieno fra 0 e 30 gradi, finisce a 45 e a 300 |

**La saturazione** viene dopo: `x = grigio + (x − grigio) · (1 + s)`, con grigio = 0,288 · rosso + 0,712 · verde. Il blu non conta, quindi un blu pieno a −100 diventa nero.

**Auto** è una regola di ARPhoto: porta l'intensità media dei colori a metà strada fra com'è e 0,62, con una vividezza da −50 a 70. Sotto 0,03 l'immagine è quasi senza colori e resta com'è. I punti quasi neri non contano: lì il colore è solo rumore.

**Nel PSD** il blocco è un descrittore con due interi, `vibrance` e `Strt`; un valore a zero non si scrive.

> [!NOTE]
> **Confronto con un programma esterno.** Con la sola vividezza il filtro è entro 1 livello (2 per pochi punti, quando aumenta) su tutti i colori provati; alzando molto la saturazione si arriva a 4 o 5, sui canali che finiscono a zero. PSD fatti ridisegnare: 444. I 50 di soli valori sono tutti entro 2; in tutto 196 sono entro 4 e 266 entro 8. Molte differenze più grandi vengono da ±1 nei colori di sotto: spostando di ±1 i colori che entrano in ogni regolazione, 338 file su 444 sono dentro del tutto e fuori resta lo 0,3% dei punti (soprattutto *Dissolvi*, che sorteggia, e *Miscela dura*, dove si arriva a 255). Valori riletti uguali in tutte le 558 regolazioni; 56 PSB uguali ai PSD punto per punto. 4.800 documenti a caso senza regolazioni danno gli stessi byte di prima. Una regolazione su 21 megapixel costa circa 160 millisecondi, contro 31 dell'Esposizione: qui il conto si fa per ogni punto.

### 9.53 La regolazione Tonalità/saturazione (fase 5)

**ID:** `layer.newAdjustmentLayer.tonalitaSaturazione` e, nel gruppo *Pannello Tonalità/saturazione*, `layer.adjustment.hue.cyans`, `.blues`, `.magentas`, `.colorize`, `.prominent`, `.onImage`, `.autoOnImage`, `.dropper`, `.dropperAdd`, `.dropperSubtract`, `.invertRange`, `.resetRange`. Le prime quattro scelte (tutte, rossi, gialli, verdi) usano i comandi dei canali, `layer.adjustment.channel.rgb`, `.red`, `.green`, `.blue`, quindi gli stessi tasti.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/TonalitaColori.cs` | I valori, i filtri, i valori pronti, *Auto* e `ConDopo` (dal colore voluto ai valori) |
| `Modello/ValoriTinta.cs`, `BandaTinte.cs`, `TintaHsl.cs` | I tre numeri; una fascia con i limiti e il colore da cui parte; un colore come tinta, saturazione e luminosità |
| `Modello/IntervalloTinte.cs` | I quattro limiti di una fascia, in gradi, e come cambiano trascinandoli o con i contagocce |
| `Modello/TintePrevalenti.cs` | Le sei fasce intorno alle tinte più presenti |
| `Modello/PredefinitoTonalita.cs`, `Servizi/FileTonalita.cs` | Un valore pronto dell'utente; i file `.ahu` e il blocco del PSD |
| `ViewModels/Pannelli/TonalitaRegolazioneViewModel.cs`, `VoceFascia.cs`, `Views/Pannelli/TonalitaRegolazioneView` | Fasce, campi, colori di prima e di dopo, strumenti sull'immagine |
| `Views/BarraTinte.cs` | La doppia barra con i limiti da trascinare |
| `ViewModels/MainWindowViewModel.Tonalita.cs` | `EseguiTonalita`: i comandi |

**Il filtro** è un programma per punto come quello della Vividezza (§ 9.52), ma lavora con numeri interi da 0 a 255 e arrotonda a ogni passo. La tinta è un posto su una ruota di 1530: 255 passi per ognuno dei sei tratti fra due colori pieni. Nell'ordine: la luminosità di tutte le tinte sui tre canali, la luminosità della fascia, la rotazione, la saturazione, che allarga o stringe la distanza fra il canale più chiaro e il più scuro senza muovere il loro punto medio.

**Le fasce.** Quello che una fascia aggiunge dipende solo dalla tinta del punto. Per questo non si calcola nel programma: `Tabella` lo prepara per i 1530 posti, sommando tutte le fasce, e il programma lo legge come un'immagine di una riga.

```csharp
using SKImage tabella = Tabella(bande, Guadagno(tutte.Saturazione));
using SKShader posti = tabella.ToRawShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp);
using SKRuntimeEffectChildren figli = new(programma) { ["fasce"] = posti };
return programma.ToColorFilter(numeri, figli);
```

Così sei fasce costano come una. `ToRawShader` serve a leggere i numeri come sono, senza conversioni di colore. Se una regolazione nuova ha un conto che dipende da un numero solo, conviene farlo allo stesso modo.

**Colora** ha un programma suo: la luce del punto (metà fra il canale più chiaro e il più scuro), quanto colore ci sta, e i tre canali della tinta scelta, letti da `_tratto`.

**I limiti.** Un `IntervalloTinte` è di quattro gradi da 0 a 359 e può passare per lo zero. I metodi `Con…` partono sempre dai limiti di quando si è premuto e dallo spostamento totale, così tornando indietro col mouse si torna dov'era. Una proprietà di un `record` non deve restituire lo stesso `record`: scrivendolo come testo si richiamerebbe senza fine; per questo `Inversi()` è un metodo.

**Il pannello.** `TonalitaRegolazioneViewModel` deriva da `ParteRegolazioneViewModel` senza i suoi tre contagocce (`conContagocce: false`) e ha strumenti propri, `StrumentoTinte`. I tre campi lavorano sulla fascia scelta; i loro limiti cambiano con *Colora*. Sotto il cursore di un `CampoNumerico` c'è una striscia se `Colori` non è `null`; in `CampoRegolazione` la dà `Striscia`, e `NeutroDi` dice il valore a metà quando cambia. *Predefinito* si legge solo se anche i limiti delle fasce sono quelli di partenza, anche quando l'immagine non cambia.

**Auto** è una regola di ARPhoto: porta l'intensità media dei colori a metà strada fra com'è e 0,62, con una saturazione da −40 a 30.

**I colori principali** vengono da un istogramma delle tinte di quello che c'è sotto, pesato con quanto ogni punto è colorato. Si prendono i picchi lontani almeno 36 gradi; se sono meno di sei, le altre fasce vanno in mezzo ai vuoti più grandi. Dove due fasce si toccano una scende mentre l'altra sale.

**Il file `.ahu`** è di 100 byte: la versione a 16 bit (2), un byte che dice se colora, uno vuoto, poi numeri interi a 16 bit con il byte più alto per primo: i tre valori di *Colora*, con la tinta da −180 a 180, i tre di tutte le tinte, e per ogni fascia i quattro limiti e i tre valori. Nel PSD è il blocco `hue2`, con in fondo il colore di partenza di ogni fascia: 136 byte.

> [!NOTE]
> **Confronto con un programma esterno.** La formula è uguale su 361 casi di *Colora* e, senza *Colora*, lo è in 1019 casi su 1022, con gli altri entro 1 livello; con le fasce, su 1,2 milioni di colori, lo è in 61 casi su 76, e negli altri la differenza massima è 3. Dei 456 PSD ridisegnati di là, 234 restano entro 4 livelli e 398 entro 8. Le differenze grandi stanno dove il metodo ha una soglia: con *Miscela dura* cambia tutto un canale quando la somma passa per 255, con *Colore più scuro* si sceglie l'altro colore quando le due luminosità sono quasi uguali. *Dissolvi* ha una grana diversa, con gli stessi colori medi.

### 9.54 La regolazione Bilanciamento colore (fase 5)

**ID:** `layer.newAdjustmentLayer.bilanciamentoColore` e, nel gruppo *Pannello Bilanciamento colore*, `layer.adjustment.balance.shadows`, `.midtones`, `.highlights`, `.preserveLuminosity`, `.resetRange`. I comandi dei canali `layer.adjustment.channel.red`, `.green` e `.blue` scelgono ombre, mezzi toni e luci, quindi con <kbd>Alt</kbd>+<kbd>3</kbd>, <kbd>4</kbd> e <kbd>5</kbd>; `.reset` rimette a zero la fascia che si vede.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/BilanciamentoColore.cs` | `SpostamentoColori` (tre valori), le tre fasce, le tabelle, i valori pronti, i contagocce e *Auto* |
| `Modello/PredefinitoBilanciamento.cs`, `Servizi/FileBilanciamento.cs` | Un valore pronto dell'utente; i file `.arbc` e il blocco del PSD |
| `Enums/FasciaToni.cs`, `ViewModels/Pannelli/VoceFasciaToni.cs` | Ombre, mezzi toni e luci; il loro pulsante |
| `ViewModels/Pannelli/BilanciamentoRegolazioneViewModel.cs`, `Views/Pannelli/BilanciamentoRegolazioneView` | Le Proprietà |
| `ViewModels/MainWindowViewModel.Bilanciamento.cs` | `EseguiBilanciamento`: i comandi |
| `Modello/ToniSotto.cs`, `RegolazioneLivelli.cs` | `QuasiGrigi`: il colore medio dei punti quasi grigi, per *Auto* |

**Le tabelle.** Ogni canale cambia senza guardare gli altri, come nei Livelli, e la sua tabella è proprio quella di un `ToniCanale` (§ 9.48): le ombre spostano il nero, le luci il bianco, i mezzi toni la gamma. `Toni` trova i tre numeri di un canale:

```csharp
return MantieniLuminosita
   ? (Alto(Ombre) - ombre, mezzi - ((Alto(Mezzitoni) + Basso(Mezzitoni)) / 2), ToniCanale.Massimo - (luci - Basso(Luci)))
   : (Math.Max(0, -ombre), mezzi + ((ombre + luci) / 2), ToniCanale.Massimo - Math.Max(0, luci));
```

| | Con *Mantieni luminosità* | Senza |
|---|---|---|
| Nero | Quanto il canale resta indietro rispetto al più alto dei tre | Il valore, se è negativo |
| Bianco | Scende di quanto il canale supera il più basso dei tre | Scende del valore, se è positivo |
| Mezzi toni | Il valore, contato dal centro fra il più alto e il più basso | Il valore, più metà della somma di ombre e luci |

Il numero dei mezzi toni diventa gamma con `2^(numero / 100)`, arrotondata a due decimali. Se il nero raggiunge il bianco la tabella è un gradino. Le tabelle si ricordano per questi tre numeri, non per i nove valori: trascinando un cursore se ne rifanno al massimo tre.

**I contagocce.** `SenzaDominante` cerca i valori di una sola fascia che rendono grigio un colore, tenendo ferme le altre due. `Cerca` prova tutti i grigi da 0 a 255: per ognuno prende, canale per canale, il valore che ci arriva più vicino, e sceglie il grigio con meno colore residuo, poi quello più vicino alla luce di partenza, poi quello con i valori più piccoli. Con *Mantieni luminosità* le ombre possono solo scurire e le luci solo schiarire, e un canale deve restare fermo. Se fra i canali restano più di 3 livelli il risultato è `null`, e il pannello lo dice.

**Auto** è una regola di ARPhoto. `RegolazioneLivelli.Toni` divide i toni in tre parti uguali e in ognuna fa la media dei punti in cui i canali distano meno di 64 livelli, pesata di più dove distano meno; non contano i toni entro 8 livelli dal nero e dal bianco. Una fascia in cui questi punti, contati con il loro peso, sono meno del 5% dell'immagine resta a zero: così un solo oggetto poco colorato non passa per una dominante. Poi la stessa ricerca dei contagocce rende grigie le tre medie, con valori fino a ±50, per tre giri: ogni fascia sposta un po' anche le altre.

**Il file `.arbc`** è un JSON di ARPhoto, perché per questa regolazione non c'è un formato comune: `bilanciamentoColore` è la versione (1), poi `ombre`, `mezzitoni` e `luci`, ognuna con `rosso`, `verde` e `blu`, e `mantieniLuminosita`. Nel PSD il blocco `blnc` è di 20 byte: nove numeri interi a 16 bit con il byte più alto per primo, un byte per *Mantieni luminosità* e uno vuoto.

> [!IMPORTANT]
> Un `record` che finisce nelle impostazioni deve avere un costruttore solo, o uno segnato con `[JsonConstructor]`: con due il file si scrive ma non si rilegge. Per questo i record `Predefinito…` si creano dai valori con il metodo `Di`. Un tipo nuovo nelle impostazioni si prova salvandolo e riavviando ARPhoto.

> [!NOTE]
> **Confronto con un programma esterno.** Su 390 tabelle, 375 sono uguali; nelle altre 15 cambiano di 1 livello 16 toni in tutto. Dei 462 PSD ridisegnati di là, 381 restano entro 4 livelli e 429 entro 8, e i valori riletti sono uguali in tutti. Le differenze grandi stanno dove il metodo ha una soglia: con *Miscela dura* cambia tutto un canale quando la somma passa per 255, con *Colore più scuro* e *Colore più chiaro* si sceglie l'altro colore quando le due luminosità sono quasi uguali. *Dissolvi* ha una grana diversa, con gli stessi colori medi.

<div style="page-break-after: always;"></div>

### 9.55 La regolazione Bianco e nero (fase 5)

**ID:** `layer.newAdjustmentLayer.biancoENero` e, nel gruppo *Pannello Bianco e nero*, `layer.adjustment.bw.tint`, `.onImage` e `.autoOnImage`. I comandi `layer.adjustment.channel.red`, `.green`, `.blue` e `layer.adjustment.hue.cyans`, `.blues`, `.magentas`, cioè da <kbd>Alt</kbd>+<kbd>3</kbd> ad <kbd>Alt</kbd>+<kbd>8</kbd>, portano al campo di un colore: gli stessi tasti che altrove scelgono canali e fasce.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/BiancoENero.cs` | I sei valori, la tinta, il filtro, *Auto*, i valori pronti e le tinte pronte |
| `Modello/PredefinitoBiancoENero.cs`, `Servizi/FileBiancoENero.cs` | Un valore pronto dell'utente; i file `.blw` e il blocco del PSD |
| `ViewModels/Pannelli/BiancoENeroRegolazioneViewModel.cs`, `VoceTintaPronta.cs`, `Views/Pannelli/BiancoENeroRegolazioneView` | Le Proprietà e lo strumento sull'immagine |
| `ViewModels/MainWindowViewModel.BiancoENero.cs` | `EseguiBiancoENero`: i comandi |
| `Modello/ToniSotto.cs`, `RegolazioneLivelli.cs` | `Colori`: quanti punti ha ogni colore, per *Auto* |

**Il grigio.** Ogni colore si divide in tre parti: un grigio, alto quanto il canale più scuro; un po' di un colore fatto da due canali (giallo, ciano o magenta); un po' di uno fatto da un canale solo (rosso, verde o blu). Il grigio resta, le altre due si moltiplicano per il valore del loro colore:

```csharp
double somma = basso + (((secondo * (double)Peso(valori[(int)dueCanali - 1])) + (primo * (double)Peso(valori[(int)uno - 1]))) / Parti);
```

`secondo` è la distanza fra il canale più scuro e quello di mezzo, `primo` quella fra quello di mezzo e il più chiaro. I pesi sono in 4096 parti, troncati. Un canale dipende dagli altri, quindi il filtro è un programma per punto come quello della Vividezza (§ 9.52). `Cambiato` fa lo stesso conto in C#, e serve a *Auto* e alle verifiche.

**La tinta** è un colore a tonalità, saturazione e luminosità. `Tinte` prepara i 256 colori che prendono i grigi: toglie al colore la sua luce (30% di rosso, 59% di verde, 11% di blu) e aggiunge a ogni grigio quello che resta; dove un canale uscirebbe dai limiti il colore si spegne in proporzione, così la luce non cambia. Dipende dal solo grigio, quindi sta in una tabella che il filtro legge come figlio (§ 9.53). I filtri sono due, con e senza tabella.

**I valori pronti** cambiano solo i sei colori. Per questo `ParteRegolazioneViewModel` ha due metodi che chi deriva può cambiare:

```csharp
protected override bool StessiPronti(RegolazioneLivello pronto, RegolazioneLivello altro) => pronto is BiancoENero a && altro is BiancoENero b && a.StessiValori(b);
protected override RegolazioneLivello DaPronto(RegolazioneLivello adesso, RegolazioneLivello pronto) => ((BiancoENero)adesso).ConValoriDi((BiancoENero)pronto);
```

`StessiPronti` dice se l'elenco deve mostrare quel nome, `DaPronto` che cosa succede scegliendolo. Se un valore pronto salvato dall'utente è identico in tutto, tinta compresa, l'elenco mostra il suo nome. Questa regolazione cambia l'immagine anche con i valori di partenza: `Neutra` è sempre falsa, e la voce *Predefinito* si riconosce confrontando i valori, non da `Neutra`.

**Lo strumento sull'immagine.** `Prevalente` dà il colore che pesa di più in un punto, cioè la più grande fra `primo` e `secondo`. Un punto dello schermo è un'unità del valore, qualunque sia lo zoom.

**Auto** è una regola di ARPhoto. `Automatica` cerca i sei valori, fra 0 e 130, con cui i grigi si distribuiscono meglio dal nero al bianco: confronta la loro somma progressiva con una retta e aggiunge una penalità per chi si allontana dai valori di partenza. Prova un valore alla volta, con passi da 16 a 1. Lavora sui colori contati da `ToniSotto.Colori`, non sui punti: a 21 megapixel, con la lettura dell'immagine, costa circa 95 millisecondi. Un'immagine senza colori torna ai valori di partenza.

**I campi.** `CampoRegolazione` ha la proprietà nuova `Unita` (`%` o `°`), che si vede accanto al numero e che chi scrive può mettere o no.

**Il file `.blw`** è un descrittore (`Servizi/Descrittori`) dopo un numero di versione a 32 bit: i sei valori interi, `useTint`, `tintColor` in rosso, verde e blu, e `bwPresetKind` (1 per i valori di partenza, 4 per gli altri). Nel PSD lo stesso descrittore sta nel blocco `blwh`.

> [!NOTE]
> **Confronto con un programma esterno.** Il filtro contro 47 casi misurati: 2.191 canali diversi su 2.820.000, tutti di 1; i grigi sono identici. PSD fatti ridisegnare: 461; 350 sono entro 4 livelli e 418 entro 8. Spostando di ±1 i colori che entrano in ogni regolazione, 359 file sono dentro del tutto e fuori resta lo 0,3% dei punti: *Dissolvi*, che sorteggia, pochi punti di *Miscela dura*, *Colore più scuro* e *Colore più chiaro*, dove si passa una soglia, e differenze di pochi livelli altrove. Valori riletti uguali in tutte le 575 regolazioni; 58 PSB uguali ai PSD punto per punto; un file `.blw` salvato da ARPhoto dà di là gli stessi punti dei valori scritti a mano. 4.800 documenti a caso senza Bianco e nero danno gli stessi byte di prima. A 21 megapixel una regolazione costa 72 millisecondi, 80 con la tinta, contro 6 del solo Sfondo.

<div style="page-break-after: always;"></div>

### 9.56 La regolazione Filtro fotografico (fase 5)

**ID:** `layer.newAdjustmentLayer.filtroFotografico` e, nel gruppo *Pannello Filtro fotografico*, `layer.adjustment.photo.color`, `.opposite` e `.preserveLuminosity`. Il contagocce è `layer.adjustment.dropper.gray`, lo stesso dei Livelli.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/FiltroFotografico.cs` | Colore, densità e luminosità, il filtro, il contagocce, *Auto* e i venti filtri pronti |
| `Modello/PredefinitoFiltro.cs`, `Servizi/FileFiltro.cs` | Un valore pronto dell'utente; i file `.arph` e il blocco del PSD |
| `ViewModels/Pannelli/FiltroRegolazioneViewModel.cs`, `Views/Pannelli/FiltroRegolazioneView` | Le Proprietà |
| `ViewModels/MainWindowViewModel.Filtro.cs` | `EseguiFiltro`: i comandi |

**Il colore** è in Lab con il bianco D50, a due decimali, come nei PSD. Un filtro pronto può essere più intenso di quello che lo schermo mostra: `Colore` dà il più vicino, e serve solo a farlo vedere. `ConColore` va da un colore dello schermo a Lab; il ritorno dà lo stesso colore, senza scarti.

**Il conto** lavora sulla luce, non sui numeri dei canali: il colore passa da sRGB alle tre parti della luce (XYZ), ognuna perde quello che il filtro trattiene, e si torna indietro.

```csharp
double[] resta = [.. Luce.Select(f => 1 - quanto + (quanto * f))];
```

`Luce` dice quanto passa di ogni parte, da 0 in su: un colore troppo intenso darebbe una parte negativa, che vale zero. I tre passaggi sono una sola matrice 3 × 3 (`Matrice`), quindi il filtro è un programma per punto con tre righe di numeri (§ 9.52). I programmi sono due: con *Mantieni luminosità* il secondo toglie al risultato la sua luce (30% di rosso, 59% di verde, 11% di blu) e gli rende quella di prima; dove un canale uscirebbe dai limiti il colore si spegne in proporzione. `Cambiato` fa lo stesso conto in C#, per il contagocce e le verifiche.

> [!NOTE]
> La radice della scheda grafica è approssimata: fra `Filtro` e `Cambiato` può esserci uno scarto di 1, e di qualche livello in più vicino ai limiti, dove una differenza piccola cambia quanto si spegne il colore.

**Il contagocce** risolve il conto al contrario. `SenzaDominante` cerca il filtro con cui le tre parti della luce scendono alla più scarsa. La densità resta quella che c'è; sale, un punto alla volta, solo se con quella servirebbe un filtro impossibile. **Auto** (`Automatica`) fa la stessa cosa con il colore medio di `ToniSotto.QuasiGrigi` (§ 9.54), senza badare a quanto ogni fascia è chiara.

**Nella base delle regolazioni** (`ParteRegolazioneViewModel`) ci sono tre cose nuove:

- `contagocce`, nel costruttore, è l'elenco di quelli che servono: `null` per tutti e tre, `[]` per nessuno. Con uno solo `ContagocceInRiga` è falsa, e la View lo mette accanto al valore che cambia;
- `ConPredefinito`, falsa quando i valori di partenza sono già uno di quelli pronti: qui sono il *Filtro caldo (85)*;
- `CampioneDi` dà il colore da mostrare accanto a un valore pronto nell'elenco (`VoceMenu.Tinta`).

I filtri pronti cambiano solo il colore, con `StessiPronti` e `DaPronto` (§ 9.55).

**Il file `.arph`** è un JSON:

```json
{ "filtroFotografico": 1, "chiarezza": 67, "a": 32, "b": 120, "densita": 25, "mantieniLuminosita": true }
```

Nel PSD il blocco `phfl` ha 20 byte: versione 2, spazio del colore 7 (Lab), i tre valori in centesimi, un quarto a zero, la densità a 32 bit e la luminosità.

> [!NOTE]
> **Confronto con un programma esterno.** Il filtro contro 70 tavole di colori: senza *Mantieni luminosità* lo scarto massimo è 1; con la luminosità supera 1 al più nello 0,4% dei colori, vicino ai limiti. PSD fatti ridisegnare: 456; 311 sono entro 4 livelli e 392 entro 8. Spostando di ±1 i colori che entrano in ogni regolazione, 334 file sono dentro del tutto e fuori resta lo 0,5% dei punti, quasi tutti nei file con *Dissolvi*, che sorteggia, o con *Miscela dura*, *Colore più scuro* e *Colore più chiaro*, dove si passa una soglia. Valori riletti uguali in tutte le 667 regolazioni; 57 PSB uguali ai PSD punto per punto. Il confronto vale con il profilo sRGB: in un documento senza profilo l'altro programma può usare quello del monitor e dare colori un po' diversi. Il contagocce, provato su 20.000 colori, trova un filtro per 19.996 e lascia al massimo 2 livelli di differenza fra i canali. 3.000 file `.arph` rovinati: nessuna eccezione imprevista. 4.800 documenti a caso senza regolazioni danno gli stessi byte di prima. A 21 megapixel una regolazione costa 150 millisecondi, 91 senza *Mantieni luminosità*, contro 6 del solo Sfondo.

<div style="page-break-after: always;"></div>

### 9.57 La regolazione Miscelatore canale (fase 5)

**ID:** `layer.newAdjustmentLayer.miscelatoreCanale` e, nel gruppo *Pannello Miscelatore canale*, `layer.adjustment.mixer.monochrome` e `.normalize`. I canali usano `layer.adjustment.channel.red`, `.green`, `.blue` e `.reset`, gli stessi dei Livelli; il contagocce è `layer.adjustment.dropper.gray`.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/MiscelaCanale.cs` | Di che cosa è fatto un canale: tre parti e la costante, in centesimi; `Totale` e `Normalizzata` |
| `Modello/MiscelatoreCanale.cs` | Le tre miscele e il monocromatico, il filtro, il contagocce, *Auto* e le miscele pronte |
| `Modello/PredefinitoMiscela.cs`, `Servizi/FileMiscela.cs` | Una miscela pronta dell'utente; i file `.cha`, uguali al blocco `mixr` del PSD |
| `ViewModels/Pannelli/MiscelatoreRegolazioneViewModel.cs`, `Views/Pannelli/MiscelatoreRegolazioneView` | Le Proprietà |
| `ViewModels/MainWindowViewModel.Miscelatore.cs` | `EseguiMiscelatore`: i comandi |

**Il conto** è a numeri interi. Ogni percentuale diventa un numero di 1024esimi, troncato e non arrotondato; il risultato si arrotonda una volta sola:

```csharp
private static int Parte(int centesimi) => centesimi * Parti / 100;

private static byte Mescola(MiscelaCanale m, SKColor c) => (byte)Math.Clamp(Math.Floor(Somma(m, c.Red, c.Green, c.Blue) + 0.5), 0, byte.MaxValue);
```

Un canale dipende dagli altri, quindi il filtro è un programma per punto come nella Vividezza (§ 9.52): tre prodotti fra la riga del canale e il colore. I numeri interi restano esatti anche con la virgola della scheda grafica, e `Filtro` e `Cambiato` danno sempre lo stesso colore.

**Il monocromatico** è una casella, ma le tre miscele ci sono sempre, uguali fra loro: `Con` le cambia insieme. Così chi compone non deve distinguere i due casi, e tornando ai colori non si perde niente. `ConMonocromatico` parte da 40, 40 e 20 se i canali sono diversi; se sono uguali l'immagine è già grigia, e la miscela resta.

**Porta a 100%** (`Normalizzata`) divide per il totale e arrotonda; i centesimi che mancano vanno alle parti che hanno perso di più. Dà `null` se il totale è zero o negativo, o se una parte uscirebbe da ±200.

**Il contagocce** (`SenzaDominante`) moltiplica ogni miscela per un numero, quello che porta il canale alla luce del punto, e prova i centesimi vicini per avvicinarsi di più. Dà `null` se un canale lì è nero o servirebbe una parte fuori dai limiti. **Auto** (`Automatica`) a colori fa lo stesso con il colore medio di `ToniSotto.QuasiGrigi` (§ 9.54); in grigio prova le miscele a passi di 5, poi quelle attorno alla migliore, e tiene quella che distribuisce meglio i toni di `ToniSotto.Colori` senza allontanarsi troppo da quella di partenza.

**Nelle Proprietà** il canale scelto resta anche in monocromatico, dove `Canale` dà `Rgb` e il cerchio è uno. Il totale segue anche i valori che si stanno provando: ascolta `Cursore` dei campi. Il contagocce cambia tutti i canali, quindi sta nella loro riga: `ContagocceInRiga` ora si può ridefinire.

**Il file `.cha`** ha 44 byte, a 16 bit con il byte alto per primo: versione 1, monocromatico, poi quattro righe di cinque numeri (rosso, verde, blu, un quarto canale a zero, costante). In monocromatico conta solo la prima riga. Un file che usa il quarto canale è di un'immagine CMYK, e `FileMiscela` lo rifiuta.

> [!NOTE]
> **Confronto con un programma esterno.** Il filtro contro 38 tavole di colori, 119,5 milioni di valori: nessuna differenza. PSD fatti ridisegnare: 442; i 98 con una sola regolazione semplice sono uguali punto per punto, 371 sono entro 4 livelli e 383 entro 8. Spostando di ±1 i colori che entrano in ogni regolazione, 371 file sono dentro del tutto e fuori resta lo 0,5% dei punti, quasi tutti nei file con *Dissolvi*, che sorteggia, o con *Miscela dura*, *Colore più scuro* e *Colore più chiaro*, dove si passa una soglia; negli altri sono 620 su 3 milioni. Valori riletti uguali in tutte le 685 regolazioni; 56 PSB uguali ai PSD punto per punto. Il conto lavora sui numeri dei canali, quindi non dipende dal profilo; il confronto è fatto assegnando sRGB ai file. Il contagocce, provato su 20.000 colori, trova una miscela per 19.404 e lascia al massimo 3 livelli di differenza fra i canali, di solito nessuno o 1. 200.000 miscele portate a 100%: totale sempre giusto e parti nei limiti. 3.000 file `.cha` rovinati: nessuna eccezione imprevista. 4.800 documenti a caso senza regolazioni danno gli stessi byte di prima. A 21 megapixel una regolazione costa circa 55 millisecondi, contro 6 del solo Sfondo.

<div style="page-break-after: always;"></div>

### 9.58 La regolazione Ricerca colore (fase 5)

**ID:** `layer.newAdjustmentLayer.ricercaColore` e, nel gruppo *Pannello Ricerca colore*, `layer.adjustment.lookup.previous`, `.next`, `.dither`, `.dataOrder` e `.tableOrder`. Tabelle pronte, salvate e file usano gli stessi comandi delle altre regolazioni.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/ContenutoTabella.cs` | I numeri di una tabella: la griglia, le curve d'ingresso e d'uscita, e `Colore`, il conto fatto in C# |
| `Modello/TabellaColori.cs` | Una tabella con il suo nome e il suo file: immutabile, uguale a un'altra se lo è il contenuto del file. Prepara le immagini che legge il filtro |
| `Modello/RicercaColore.cs` | La regolazione: tabella, dithering, i due ordini, il filtro |
| `Modello/TabelleIncluse.cs` | Le 18 tabelle pronte, calcolate dal codice la prima volta che servono: nel programma non c'è nessun file |
| `Servizi/FileTabelle.cs` | Legge cube, 3dl, csp, look, 1dls e 3dls e scrive i cube. Il tipo si riconosce dal contenuto |
| `Servizi/ProfiloColore.cs` | Legge i profili ICC astratti e device link e scrive il device link che va nel PSD |
| `Modello/PredefinitoRicerca.cs`, `Servizi/ArchivioTabelle.cs` | Le tabelle salvate: nome e ordini nelle impostazioni, il file nella cartella `Tabelle` accanto |
| `ViewModels/Pannelli/RicercaRegolazioneViewModel.cs`, `Views/Pannelli/RicercaRegolazioneView`, `ViewModels/MainWindowViewModel.Ricerca.cs` | Le Proprietà e i comandi |

**Il conto.** La griglia ha pochi colori, di solito 33 per lato. Un colore cade in un cubetto fra otto nodi, ma se ne usano quattro: quelli del tetraedro che lo contiene, scelto guardando quale canale è più avanti. Così un grigio dipende solo da nodi grigi e resta grigio:

```csharp
x = (1.0 - alto) * nodo(i) + (alto - mezzo) * nodo(i + primo) + (mezzo - basso) * nodo(i + secondo) + basso * nodo(i + 1.0);
```

Il filtro è un programma per punto (§ 9.52) che legge due immagini a virgola mobile: una con i nodi, stesi riga dopo riga, e una con le curve. Le parole `INGRESSO`, `NODI` e `USCITA` del programma diventano vero o falso prima di compilarlo, così ogni tabella fa solo i passi che ha.

**Il dithering** ha bisogno di sapere dove sta il punto, e un filtro di colore non lo sa. Per questo `RegolazioneLivello` ha un metodo nuovo, `Applica`, che riceve i colori da cambiare come `SKShader`: di norma ci passa sopra `Filtro`, qui invece usa un programma che legge anche la posizione. `Fusione` chiama sempre `Applica`. Il rumore dipende solo dal punto, quindi la stessa immagine dà sempre gli stessi byte, ed è uguale per i tre canali: un grigio non prende colore.

**I profili.** Un *device link* va da RGB a RGB e diventa subito una tabella. Un profilo *astratto* lavora in Lab o in XYZ: si prepara una griglia di 65 per lato passando da sRGB al suo spazio e ritorno. I profili per altri colori, per esempio CMYK, si rifiutano.

**Nel PSD** il blocco `clrL` contiene un descrittore con il file originale della tabella e un profilo device link con gli stessi colori: chi apre il PSD disegna con quello, e senza non applicherebbe niente. Lo scrive `ProfiloColore.Scrivi`, con numeri a virgola mobile e la stessa griglia della tabella, fino a 129 per lato.

> [!WARNING]
> Un'immagine dei nodi si crea una volta sola e resta della tabella: tutti gli stati della cronologia la condividono, e nessuno la libera a mano.

> [!NOTE]
> **Confronto con un programma esterno.** 18 file di prova, uno o più per ogni tipo di tabella e di profilo, su una tavola di 524.288 colori: le tabelle e i device link hanno uno scarto massimo di 1 livello, sia dal file sia dal profilo scritto nel PSD. Fanno eccezione tre casi, dove ARPhoto segue il file: i limiti `DOMAIN` di un cube, che l'altro programma non guarda; un csp a una dimensione, dove un canale tutto pieno gli diventa zero; i profili astratti, che lui calcola con una tabella più grossolana (un profilo che non cambia niente sposta i suoi colori fino a 8 livelli, i nostri di nessuno). PSD fatti ridisegnare: 528; i 142 con una sola tabella, con e senza dithering, hanno uno scarto massimo di 1; in tutto 439 file sono entro 4 livelli e 466 entro 8. Spostando di ±1 i colori che entrano in ogni regolazione, 436 file sono dentro del tutto e fuori resta lo 0,9% dei punti, quasi tutti nei file con profili astratti, con *Dissolvi*, che sorteggia, o con *Miscela dura*, *Colore più scuro* e *Colore più chiaro*, dove si passa una soglia; negli altri sono 1.132 su 3,1 milioni. Tipo, dithering, ordini e file riletti uguali in tutte le 735 regolazioni; 66 PSB uguali ai PSD punto per punto. 3.000 file rovinati: nessuna eccezione imprevista. 4.800 documenti a caso senza regolazioni danno gli stessi byte di prima. A 21 megapixel una regolazione costa circa 200 millisecondi, con o senza dithering, e 360 se ha anche le curve, contro 6 del solo Sfondo. I file `.1dls` e `.3dls` si leggono come elenchi di numeri, ma non è stato possibile confrontarli: non si sono trovati esempi pubblici.

<div style="page-break-after: always;"></div>

### 9.59 La regolazione Inverti (fase 5)

**ID:** `layer.newAdjustmentLayer.inverti` e, nel gruppo *Pannello Inverti*, `layer.adjustment.invert.all`, `.lightness` e `.colors`. `image.adjustments.inverti` (`Ctrl+I`) è un altro comando: inverte la maschera su cui si lavora (§ 9.29).

**File:**

| File | Cosa fa |
|---|---|
| `Enums/ParteInvertita.cs` | Che cosa si rovescia: `Tutto`, `Luminosita`, `Colori` |
| `Modello/InversioneColori.cs` | La regolazione: filtro, conto in C# e la stessa inversione come tabella |
| `ViewModels/MainWindowViewModel.Inverti.cs` | I tre comandi |
| `ViewModels/Pannelli/ProprietaRegolazioneViewModel.cs` | Le tre scelte (`InvertiTutto`, `InvertiLuminosita`, `InvertiColori`) e le voci del menu |

È la regolazione più semplice: una scelta e nessun numero, quindi non ha un ViewModel suo. Con M e m, il canale più alto e il più basso di un colore:

```text
Tutto        c' = 255 − c
Luminosita   c' = c + 255 − M − m      la luminosità (M + m) / 2 si rovescia, la tinta resta
Colori       c' = M + m − c            la tinta si rovescia, la luminosità resta
```

Rovesciare la luminosità e poi i colori è rovesciare tutto, e ogni scelta ripetuta due volte dà i colori di partenza. *Tutto* è una tabella per canale; le altre due guardano tutti e tre i canali, quindi il filtro è un programma per punto (§ 9.52). `Neutra` è sempre falsa: la regolazione cambia l'immagine appena nasce.

**Nel PSD** *Tutto* è il blocco `nvrt`, vuoto. Per le altre due non c'è un blocco: `InTabella` ne fa una tabella di 9 colori per lato, scritta come Ricerca colore (`clrL`, § 9.58) con il dithering spento. Bastano così pochi nodi perché dentro ogni tetraedro il canale più alto e il più basso sono sempre gli stessi, quindi il conto è una retta e la tabella non perde niente.

**Una regolazione senza Auto** lo dice in `ProprietaRegolazioneViewModel.PuoAuto` e spiega perché in `SuggerimentoAuto`: il pulsante si spegne, e il comando scrive lo stesso testo nella barra di stato.

> [!NOTE]
> **Confronto con un programma esterno.** L'inversione intera è uguale in tutti i 524.288 colori di una tavola, e le altre due danno gli stessi colori con il filtro, con il conto in C# e con la tabella scritta nel PSD. PSD fatti ridisegnare: 510, con 732 regolazioni di tutti e tre i tipi. I 33 con una o due inversioni su un fondo pieno sono identici, i 9 su un livello trasparente entro 1. In tutto 428 file sono entro 4 livelli e 449 entro 8. Spostando di ±1 i colori che entrano in ogni regolazione, 433 file sono dentro del tutto e fuori resta lo 0,6% dei punti, quasi tutti con *Dissolvi*, che sorteggia, o con *Miscela dura*, *Colore più scuro* e *Colore più chiaro*, dove si passa una soglia; negli altri 435 file sono 830 su 3 milioni. Le regolazioni si rileggono tutte del tipo giusto; 64 PSB uguali ai PSD punto per punto.
>
> Chi non usa le regolazioni ottiene gli stessi byte di prima: 4800 documenti a caso confrontati. A 21 megapixel la composizione dura circa 30 ms con *Tutto*, 45 con le altre due scelte e 100 con le tre insieme (6 il solo Sfondo).

<div style="page-break-after: always;"></div>

### 9.60 La regolazione Posterizza (fase 5)

**ID:** `layer.newAdjustmentLayer.posterizza`. Nessun comando suo: ha due numeri e basta. `image.adjustments.posterizza`, che cambierà i pixel, è un'altra funzione, ancora da fare.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/PosterizzaColori.cs` | La regolazione: `Gradini`, `Morbidezza`, la tabella e la stessa tabella come curva |
| `ViewModels/Pannelli/ProprietaRegolazioneViewModel.cs` | I due campi, la scala di grigi (`Scala`) e quanti colori restano (`QuantiColori`) |
| `ViewModels/Pannelli/CampoRegolazione.cs` | `InProporzione`, il cursore che dà spazio ai valori piccoli |

Nel codice i livelli di Posterizza si chiamano `Gradini`, perché «livelli» sono gli strati. Con n gradini un tono v da 0 a 255 finisce nel gradino k, e tutte le divisioni sono fra interi:

```text
k  = v · n / 256
v' = k · 255 / (n − 1)
```

**La morbidezza** m (0–100) allarga il passaggio a cavallo del bordo b fra due gradini. Il tono sta nel suo centro, e il passaggio è una retta:

```text
p = (v + 0,5) · n / 256        b = p arrotondato
s = (p − b) · 100 / m + 0,5    fra 0 e 1
v' = (b − 1 + s) · 255 / (n − 1)
```

È sempre una tabella uguale per i tre canali, quindi il filtro è `SKColorFilter.CreateTable`. `Neutra` è sempre falsa: anche con 255 gradini qualche tono si sposta di 1.

**Il cursore in proporzione.** Da 2 a 255, un cursore a passi uguali lascia ai primi venti valori un quattordicesimo della corsa. Con `CampoRegolazione.InProporzione` il valore è `minimo · (massimo / minimo) ^ (posto / 100)`, e gliene lascia quasi metà. Vale solo se il minimo è sopra zero.

**La virgola nei campi interi.** `CampoRegolazione.Segni` la accetta sempre: «7,6» si arrotonda a 8. Se il tasto fosse ignorato, nel campo resterebbe 76.

**La scala di grigi** è una sfumatura con due fermi per ogni tratto di toni uguali. Si rifà quando un campo cambia `Cursore`, che avviene anche mentre si prova un valore non ancora confermato.

**Nel PSD** il blocco è `post`: i gradini in due byte e due byte vuoti. La morbidezza non c'è, e allora `InCurve` dà una curva a mano (§ 9.50) con la stessa tabella, scritta nel blocco `curv`.

> [!NOTE]
> **Confronto con un programma esterno.** Le tabelle da 2 a 255 livelli coincidono, tranne 90 toni su 65.024 che di là sono più bassi di 1: lì il conto ha la virgola mobile, e per esempio con 38 livelli il bianco diventa 254. Qui il bianco resta 255. Tavole di 524.288 colori con 2, 3, 4, 5, 7, 16 e 200 livelli: scarto 0. In 45 documenti con una regolazione sola lo scarto massimo è 1. Su 513 PSD con metodi, opacità, maschere, gruppi e più regolazioni, 304 restano entro 4 e 340 entro 8: negli altri uno scarto di 1 in un conto intermedio attraversa la soglia di un gradino e diventa un gradino intero, su meno dell'1% dei punti. Le 726 regolazioni rilette hanno gli stessi valori, e 65 PSB danno gli stessi colori dei PSD.

<div style="page-break-after: always;"></div>

### 9.61 La regolazione Soglia (fase 5)

**ID:** `layer.newAdjustmentLayer.soglia`. Nessun comando suo. `image.adjustments.soglia`, che cambierà i pixel, è un'altra funzione, ancora da fare.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/SogliaColori.cs` | La regolazione: `Soglia`, il filtro e il valore automatico |
| `ViewModels/Pannelli/ToniMisurati.cs` | I toni sotto la regolazione selezionata, misurati una volta; li usano anche Livelli e Curve |
| `ViewModels/Pannelli/ProprietaRegolazioneViewModel.cs` | Il campo, `IstogrammaSoglia` e `NeroEBianco` |
| `Views/BarraToni.cs` | `ConLinea`: la linea nell'istogramma, che si sposta anche premendo lì |

**Il conto** è fra numeri interi, con i canali r, g, b da 0 a 255:

```text
luce  = (4915·r + 9667·g + 1802·b + 8192) / 16384   senza decimali
bianco se luce >= soglia, altrimenti nero
```

I pesi sono 30%, 59% e 11% in sedicimillesimi (2¹⁴). La somma più grande è sotto 2²⁴, quindi un `float` la tiene esatta, e il filtro (`SKRuntimeEffect`) dà lo stesso risultato del conto fra interi. I decimali 0,30, 0,59 e 0,11 invece sbagliano lo 0,5% dei colori, quelli che cadono proprio a metà fra due toni: qui un tono di differenza è un punto bianco al posto di uno nero.

`Neutra` è sempre falsa: anche con la soglia a 1 i colori spariscono.

**Auto** prende l'istogramma dei grigi di `RegolazioneLivelli.Toni` e prova tutte le soglie. Con p₀ e p₁ le parti dei punti sotto e sopra, e m₀ e m₁ le loro medie, tiene quella con il valore più grande di

```text
p₀ · p₁ · (m₁ − m₀)²
```

In un vuoto fra due gruppi di toni il valore è lo stesso per molte soglie: si prende quella in mezzo. Con un tono solo non c'è niente da separare, `Automatica` dà `null` e il valore resta.

**L'istogramma.** `ToniMisurati` è quello che prima stava in `CanaliRegolazioneViewModel`: misura quando l'interfaccia è libera, tiene il risultato finché `StessiToni` dice che sotto non è cambiato niente, e avvisa chi lo mostra. Una regolazione nuova con un istogramma ne crea uno suo:

```csharp
_toniSoglia = new(() => _pannello.Documento, () => ConSoglia, () => OnPropertyChanged(nameof(IstogrammaSoglia)));
```

e lo svuota con `Dimentica` quando non si vede più, altrimenti terrebbe in vita uno stato vecchio del documento.

**La barra** è la stessa dei Livelli, con la sola maniglia `Nero` e `ConLinea`. Il campo ha `ConCursore = false`, perché lo muove la maniglia.

**Nel PSD** il blocco è `thrs`: la soglia in due byte e due byte vuoti.

> [!NOTE]
> **Confronto con un programma esterno.** La luminosità è stata ricavata da una tavola di 524.288 colori ridisegnata con tutte le 255 soglie: il filtro dà gli stessi byte in tutte. Su 513 PSD con metodi, opacità, maschere, gruppi, effetti e più regolazioni, i 45 con le regolazioni sole hanno uno scarto massimo di 1; in tutto 313 restano entro 4. Negli altri uno scarto di un tono sotto la soglia fa passare un punto da nero a bianco. Spostando di ±1 i colori di partenza e di ±3 le soglie, 462 file stanno del tutto dentro l'intervallo e fuori resta lo 0,8% dei punti: quasi tutti nei file con *Dissolvi*, che sorteggia, o con *Miscela dura*, *Colore più scuro* e *Colore più chiaro*, che hanno una soglia loro. Negli altri file sono 477. Le 717 soglie rilette hanno gli stessi valori, e 65 PSB danno gli stessi colori dei PSD. 4.800 documenti a caso senza regolazioni danno gli stessi byte di prima. A 21 megapixel una Soglia costa circa 43 millisecondi, contro 6 del solo Sfondo.

<div style="page-break-after: always;"></div>

### 9.62 La regolazione Mappa sfumatura (fase 5)

**ID:** `layer.newAdjustmentLayer.mappaSfumatura`, `layer.adjustment.gradient.edit`, `.previous`, `.next`, `.reverse`, `.dither`. `image.adjustments.mappaSfumatura`, che cambierà i pixel, è un'altra funzione, ancora da fare.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/MappaSfumatura.cs` | La regolazione: `Gradiente`, `Metodo`, `Inverti`, `Dithering`, il filtro e i valori automatici |
| `ViewModels/Pannelli/MappaRegolazioneViewModel.cs` | Che cosa si vede nelle Proprietà, la sfumatura prima e dopo, le voci del menu ☰ |
| `Views/Pannelli/MappaRegolazioneView.axaml` | L'istogramma, la barra, la tendina con l'elenco, i passaggi e le due caselle |
| `Views/IstogrammaToni.cs` | Un istogramma solo da guardare, senza maniglie |
| `ViewModels/MainWindowViewModel.Mappa.cs` | I comandi, e l'evento `RichiestaGradiente` che apre la finestra della sfumatura |

La sfumatura, i suoi metodi, l'elenco e la finestra sono quelli degli effetti (§ 9.36): qui non c'è niente di nuovo da mantenere.

**Il conto** trova il posto lungo la sfumatura, da 0 a 4096, da numeri interi:

```text
posto = (4934·r + 9705·g + 1809·b + 512) / 1024   senza decimali
con Inverti:  posto = 4096 − posto
```

Sono i soliti 30%, 59% e 11%, ma con le frazioni di tono: due colori con la stessa luminosità intera possono finire in posti diversi. La somma sta sotto 2²⁴, quindi un `float` la tiene esatta. Il colore si legge poi in una tabella di 4097 punti fatta con `RampaSfumatura.Di(gradiente, metodo).Valori`, tenuta in memoria finché vive la rampa:

```csharp
return float3(sfumatura.eval(float2((inverti > 0.5 ? 4096.0 - posto : posto) + 0.5, 0.5)).rgb);
```

L'opacità della sfumatura non conta, e la tabella la mette sempre a 1; il pannello la toglie anche dalla barra (`Piena`) e lo dice con una riga.

**Il dithering** dipende dal posto del punto, quindi ridefinisce `Applica` come Ricerca colore (§ 9.58). Il rumore è lo stesso per i tre canali, così un grigio resta un grigio, e cambia solo da che parte si arrotonda: un colore che sta già su un valore intero non si muove.

**Auto** (`Automatica`) porta il primo colore al tono più scuro che c'è e l'ultimo al più chiaro, senza contare lo 0,1% dei punti per parte; quelli in mezzo tengono le proporzioni. Sposta solo i `Posto` dei punti, quindi il risultato è una sfumatura normale, si salva e si modifica come le altre. Ripeterlo non cambia niente. Una sfumatura a disturbo, che non ha punti, resta com'è.

**La sfumatura prima e dopo** (`Scorri`) segue l'ordine di `ElencoSfumatureViewModel.Voci`. Una cambiata a mano o con *Auto* non è più uguale a nessuna di quelle dell'elenco: si riparte da quella con lo stesso nome. Più passaggi di seguito restano una riga sola della cronologia.

**Più mappe insieme:** `Inverti`, `Dithering` e `MetodoScelto` leggono il valore con `Comune`, che dà `null` se le mappe selezionate sono diverse. Così la casella mostra il trattino e si può scegliere anche il valore che ha già la più alta; la barra mostra lei (`Invertita`).

**Nel PSD** il blocco è `grdm`, versione 3: inverti e dithering, il metodo in quattro lettere (`Perc`, `Lnr `, `Gcls`, `Smoo`, `GIMs`), il nome, i colori, le opacità e la morbidezza. I punti sono al massimo 100 per tipo (`ConMenoPunti`), e un disturbo diventa una sfumatura a punti con il metodo Classico (`ConPunti`), perché il suo caso è solo di ARPhoto.

> [!NOTE]
> **Confronto con un programma esterno.** Il posto è stato ricavato da una tavola di 524.288 colori: nessuno scarto. Con i cinque metodi, la morbidezza a zero e la sfumatura invertita il colore finale ha uno scarto massimo di 1. 513 PSD scritti da ARPhoto e ridisegnati là: le 720 mappe si rileggono con gli stessi valori, 309 file sono entro 4 livelli e 336 entro 8. Allargando di 1 i colori d'ingresso, 423 file stanno del tutto dentro l'intervallo; restano fuori 28.616 punti su 3.545.856 (0,8%), per quattro quinti nei documenti con Dissolvi, Miscela dura, Colore più scuro e Colore più chiaro. Degli altri 6.016, 4.898 vengono dalle sfumature a disturbo, che nel file hanno 100 punti, e 738 dal dithering, che là è a caso. Dei 65 PSB, 64 sono uguali ai PSD; l'altro ha il dithering. Un file senza profilo si vede là un po' diverso (fino a 15 livelli) con *Percettivo*, *Lineare* e *Uniforme*, perché quei passaggi sono calcolati nello spazio di lavoro di quel programma: per il confronto si è assegnato sRGB. 4.800 documenti a caso senza regolazioni danno gli stessi byte di prima. A 21 megapixel la mappa costa circa 60 ms (6 il solo Sfondo).

### 9.63 La regolazione Colore selettivo (fase 5)

**ID:** `layer.newAdjustmentLayer.coloreSelettivo`, `layer.adjustment.selective.whites`, `.neutrals`, `.blacks`, `.absolute`, `.onImage`, `.autoOnImage`. Per le sei tinte valgono i comandi che ci sono già, `layer.adjustment.channel.*` e `layer.adjustment.hue.*`, con gli stessi tasti; per azzerare un gruppo `layer.adjustment.channel.reset`. `image.adjustments.coloreSelettivo`, che cambierà i pixel, è un'altra funzione, ancora da fare.

**File:**

| File | Cosa fa |
|---|---|
| `Enums/GruppoColori.cs` | I nove gruppi, nell'ordine in cui si vedono e si scrivono nei file |
| `Modello/InchiostriColore.cs` | Ciano, magenta, giallo e nero di un gruppo, da −100 a 100 |
| `Modello/ColoreSelettivo.cs` | La regolazione: nove `InchiostriColore` e `Assoluto`, il filtro, i valori pronti e automatici |
| `Modello/PredefinitoSelettivo.cs` | Un valore salvato, con i soli gruppi cambiati |
| `Servizi/FileSelettivo.cs` | I file `.asv` |
| `ViewModels/Pannelli/SelettivoRegolazioneViewModel.cs`, `VoceGruppoColori.cs` | Le Proprietà, che derivano da `ParteRegolazioneViewModel`, e i nove cerchi |
| `ViewModels/MainWindowViewModel.Selettivo.cs` | I comandi |

**Quanto un colore appartiene a un gruppo** (`Pesi`) dipende dal suo canale più alto, da quello di mezzo e dal più basso:

```text
tinta del canale più alto (rossi, verdi, blu)              alto − mezzo
tinta opposta al più basso (gialli, cianici, magenta)      mezzo − basso
bianchi                                                    2·basso − 255, se è positivo
neri                                                       255 − 2·alto, se è positivo
neutri                                                     255 − (|2·alto − 255| + |2·basso − 255|) / 2
```

Quindi un punto ha al massimo quattro gruppi: due tinte, i neutri, e i bianchi o i neri.

**Quanto cambia un canale** dipende dal suo inchiostro e dal nero, uniti da `InchiostriColore.Coperto`:

```text
p = ((100 + c)·(100 + k) − 10000 + 50) / 100       arrotondato verso il basso
```

In *Assoluto* il canale si sposta di p centesimi di 255, in *Relativo* di p centesimi dell'inchiostro che ha già, cioè 255 − tono. Ogni spostamento è un numero intero e si ferma al nero e al bianco; poi si pesa con il gruppo, si sommano tutti, e solo alla fine si divide per 255 e si arrotonda. `Cambiato` fa lo stesso conto per un colore solo: serve ai cerchi, ad *Auto* e alle prove.

**Il filtro** è un `SKRuntimeEffect` senza tabelle. Per ogni punto sceglie prima i numeri dei suoi quattro gruppi e poi fa quattro conti, invece di farne nove:

```csharp
s += (alto - mezzo) * clamp(floor(k * (x.r == alto ? n[0] : x.g == alto ? n[2] : n[4]) + …), -x, w)
```

Se cambiano solo le tinte, o solo bianchi, neutri e neri, `Filtro` usa un programma con la sola metà che serve (`_tinte`, `_toni`, altrimenti `_tutto`). Il numeratore è già diviso, e l'aggiunta `o[]` tiene il risultato lontano dai numeri interi, dove un `float` potrebbe troncare dalla parte sbagliata.

**Lo strumento sull'immagine** chiede a `Prevalente` il gruppo del punto: la tinta che pesa di più, oppure bianchi, neutri o neri se il colore è quasi grigio o se si tiene Shift. Il trascinamento cambia il *Nero* di quel gruppo.

**Auto** (`Automatica`) parte dai colori quasi grigi di `ToniSotto.QuasiGrigi`, come il Bilanciamento colore (§ 9.54), e cerca gli inchiostri di neri, neutri e bianchi che li riportano al grigio, al massimo 40 per parte. Le tinte e il metodo non cambiano, e ripeterlo dà gli stessi valori.

**I file `.asv`** e il blocco `selc` del PSD hanno gli stessi 84 byte: versione 1, metodo (0 relativo, 1 assoluto) e dieci gruppi di quattro numeri a 16 bit, il primo sempre a zero. `FileSelettivo` rifiuta un file di un'altra misura, un'altra versione, un metodo sconosciuto o un valore fuori dai limiti.

> [!NOTE]
> **Confronto con un programma esterno.** Il filtro contro 115 tavole di colori, nei due metodi: nessuno scarto su 116.662.272 valori. 513 PSD scritti da ARPhoto e ridisegnati là: le 720 regolazioni si rileggono con gli stessi valori; 99 file identici, 399 entro 4 livelli e 442 entro 8; i 45 semplici hanno uno scarto massimo di 2, e i 36 con la sola regolazione su un fondo pieno nessuno. Allargando di 1 i colori d'ingresso, 408 file stanno dentro l'intervallo con una tolleranza di 2; restano fuori 24.705 punti su 3.545.856 (0,7%): 22.593 nei documenti con Dissolvi, che sorteggia i punti, 872 in quelli con Miscela dura, Colore più scuro e Colore più chiaro, 1.240 negli altri. I 65 PSB sono uguali ai PSD. 4.800 documenti a caso senza regolazioni danno gli stessi byte di prima. A 21 megapixel la regolazione costa circa 120 ms (6 il solo Sfondo), tre circa 320.

### 9.64 La regolazione Luce (fase 5)

**ID:** `layer.newAdjustmentLayer.light`, `layer.adjustment.light.latest`, `.brightness`, `.legacy` (la *Versione della luce*). `Auto`, *Ripristina* e gli altri sono quelli di tutte le regolazioni (§ 9.47).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/LuceImmagine.cs` | La regolazione: sei valori, il passaggio a Luminosità/contrasto e ritorno, i valori automatici |
| `Modello/ContoLuce.cs` | I conti per un tono, in `double` |
| `Modello/ScenaLuce.cs` | Com'è l'immagine sotto: i numeri da cui dipendono i conti, e i punti intorno a ognuno |
| `Modello/ProgrammaLuce.cs` | Gli stessi conti per Skia, con due tabelle |
| `ViewModels/MainWindowViewModel.Luce.cs` | I tre comandi della versione |

I sei campi non hanno valori pronti né file, quindi stanno in `ProprietaRegolazioneViewModel`.

**Una regolazione che guarda l'immagine intera.** Le altre cambiano un colore sapendo solo quel colore. Questa deve sapere com'è tutta l'immagine, e `Fusione` compone a strisce: una striscia da sola darebbe un risultato diverso dalla sua vicina. Perciò prima di dividere il lavoro `Fusione.ConLuci` scorre la pila dal basso, misura quello che c'è sotto ogni Luce e mette nel livello una copia con i conti pronti:

```csharp
nuovi[i] = livello with { Contenuto = valori with { Pronta = new(valori, scena) } };
```

`Pronta` vive solo durante la composizione, mai nel documento. Una regolazione nuova che dipende dall'immagine intera si prepara lì, mai dentro una striscia. Chi deve anche sapere dove si trova un punto riscrive `Applica(colori, quadro)`: `quadro` è il posto dell'immagine intera, vera o in miniatura.

**La scena** (`ScenaLuce`) si misura su una copia con il lato lungo di 256 punti, sempre la stessa, e per questo l'immagine e le miniature danno gli stessi colori. Sono sei posti dell'istogramma (0,02%, 0,1%, 1%, 25%, 75% e 99%), il canale più scuro, la media, la distanza fra i canali e la parte in ombra. I punti trasparenti non contano. Una scena già misurata si ricorda finché i livelli sotto sono gli stessi: trascinando un cursore non si misura di nuovo. Quello che c'è sotto lo dà `RegolazioneLivelli.Sotto`, che tiene conto di gruppi chiusi e ritagli: di un livello ritagliato conta solo il suo fondo, ma se il fondo è un'altra regolazione, che non ha pixel suoi, conta tutto quello che c'è sotto anche a lei.

**I punti intorno** servono a *Luci* e *Ombre*. `Dintorni` è un filtro che segue i bordi (*guided filter*): per ogni zona calcola due numeri, *volte* e *più*, e i dintorni di un punto sono `volte · stop + più`. Così la copia piccola basta anche per un'immagine grande, e i bordi restano netti senza aloni.

**I conti** (`ContoLuce`) lavorano sulla luce misurata in stop, con una scala che si allunga vicino al bianco. L'ordine è fisso:

```text
luci e ombre → bianchi in su → esposizione → bianchi in giù → neri → contrasto
```

| Valore | Da che cosa dipende |
|---|---|
| Esposizione, Bianchi in giù, Neri in su | Solo dal punto |
| Contrasto | Dal suo perno: la media dei toni, misurata fra il più scuro e il più chiaro |
| Bianchi in su | Dai toni più chiari e da quanto l'immagine è colorata |
| Neri in giù | Dai toni più scuri, com'erano dopo l'esposizione (`SpintaNeri`): se mancano tolgono molta più luce |
| Luci, Ombre | Dalla scena e dai punti intorno |

`GuardaLaScena` e `GuardaIVicini` dicono che cosa serve, e se non serve non si misura niente.

**Il programma** (`ProgrammaLuce`) passa a uno spazio di colori più largo, cambia il canale più alto e il più basso e rimette quello di mezzo in proporzione: la tinta non si sposta. I passaggi diventano due tabelle, una per luce e una per stop; quelli che non servono si tolgono dal testo del programma, e gli altri si uniscono dove si può.

**La versione della luce** usa `RegolazioneLivelli.Converti`, da cui passa ora anche *Sostituisci regolazione*: è come sostituire, ma la regolazione nuova può prendere qualcosa dalla vecchia. Uno stop vale 50 di luminosità.

**Auto** (`Automatica`) lavora sull'istogramma: prima l'esposizione, con prudenza, poi luci e ombre se sono tante, il contrasto se è poco, e alla fine i due estremi.

**Nel PSD** il blocco `brit` è di otto zeri e i valori sono nel descrittore `CgEd`, con `brightnessMode` uguale a `brightnessModeLight`.

> [!NOTE]
> **Confronto con un programma esterno.** Le formule non sono scritte da nessuna parte: i numeri vengono da fotografie vere, ridisegnate là con ogni valore. È una regolazione **molto vicina, non identica**. Scarto medio, in livelli su 255: esposizione di uno stop 1,6; contrasto a 50 circa 1,6 e a 100 fino a 4,4; neri 0,2–2,9; bianchi a 50 circa 2 e a 100 fino a 7; luci e ombre a 50–60 da 1,1 a 4,9 e a 100 da 2,8 a 5. Molti valori forti insieme arrivano a 10–13. Il caso peggiore è una foto quasi senza toni scuri con due stop in più e i neri a −90: 27.
>
> 513 PSD ridisegnati là: le 727 regolazioni si rileggono con gli stessi valori, e i 65 PSB sono uguali ai PSD. Nei 488 file senza Dissolvi, che sorteggia i punti, lo scarto medio di un file è 0,9 in quello di mezzo, sotto 5,4 in nove su dieci, e sopra 10 in 14.
>
> 4.800 documenti a caso senza regolazioni danno gli stessi byte di prima. A 21 megapixel la sola esposizione costa circa 160 ms (6 il solo Sfondo), sei valori insieme da 310 a 420.

> [!TIP]
> Per ricavare un conto da un altro programma servono immagini diverse fra loro. Le prime foto di prova avevano tutte sotto una scala dal nero al bianco: avevano quindi sempre un nero e un bianco pieni, e nascondevano che i *Neri* dipendono dall'immagine.

### 9.65 La regolazione Colore e vividezza (fase 5)

**ID:** `layer.newAdjustmentLayer.colorVibrance`, `layer.adjustment.color.whiteBalance` (il contagocce del bianco), `.latest`, `.legacy`, `.vibrance` (la *Versione del colore*). Il modo precedente è anche `layer.adjustment.legacy`. *Auto*, *Ripristina*, valori pronti, file e contagocce sono quelli di tutte le regolazioni (§§ 9.47 e 9.48).

**File:**

| File | Cosa fa |
|---|---|
| `Modello/ColoreVividezza.cs` | La regolazione: quattro valori e il modo, i valori pronti, il bianco da un colore, *Auto*, il passaggio a Vividezza e ritorno |
| `Modello/ProgrammaColore.cs` | I conti: la luce della scena, i guadagni del bianco, il programma per Skia |
| `Modello/PredefinitoColore.cs`, `Servizi/FileColore.cs` | I valori salvati e i file `.arcv` |
| `ViewModels/Pannelli/ColoreRegolazioneViewModel.cs`, `Views/Pannelli/ColoreRegolazioneView.axaml` | Le Proprietà |
| `ViewModels/MainWindowViewModel.Colore.cs` | I tre comandi della versione |

Il risultato dipende solo dal colore del punto, non dai vicini né dal resto dell'immagine: basta un `Filtro`, e `Fusione` non cambia.

**I conti** (`ProgrammaColore`) hanno sempre quest'ordine:

```text
colori larghi → luce della scena → bianco → saturazione → vividezza → luce dell'immagine
```

| Passaggio | Come |
|---|---|
| Luce della scena | Una fotografia è stata resa per lo schermo: i mezzi toni sono stati alzati e le luci compresse. `Scala()` dice di quanti stop, per ogni tono. Come in `ProgrammaLuce` (§ 9.64), la curva cambia il canale più alto e il più basso e rimette in proporzione quello di mezzo |
| Bianco | Tre guadagni su tre canali che somigliano a quelli dell'occhio (`_bianco`). Dopo, il più basso dei tre colori di un grigio non è cambiato: così i chiari non si tagliano |
| Saturazione | Ogni canale si allontana dal grigio. Il grigio sta fra la luce della scena e quella resa (`Resa`) |
| Vividezza | `VividezzaColori.Vivi`, lo stesso testo della regolazione Vividezza (§ 9.52), ma sulla luce della scena. Prima i valori sotto zero si tagliano |

**Da temperatura e tinta al bianco.** I due numeri descrivono un bianco vero: la temperatura il calore di un corpo che emette luce, in mired (`_mired`), la tinta quanto la luce è lontana da quella linea (`_distanze`). Con tutti e due a zero è la luce D50. I due assi non si influenzano, e bastano undici punti per ognuno, uniti da una `Curva` che non sale né scende più di loro:

```csharp
double[] altro = Per(_occhio, Bianco(_aMired.In(temperatura), _aDistanza.In(tinta)));
```

**Il contagocce** fa la strada al contrario (`PerGrigio`): dal colore ai guadagni che lo rendono grigio, dai guadagni al bianco, dal bianco ai due numeri. Non cerca per tentativi. Se il colore è troppo carico i valori si fermano ai limiti.

**Auto** (`Automatica`) prende i colori quasi grigi (`ToniSotto.QuasiGrigi`), trova per ognuno il bianco e fa la media. Poi la accorcia con una tangente iperbolica: vicino a zero toglie i tre quarti della dominante, e oltre 30 non va. La vividezza è quella di `VividezzaColori.Automatica`.

**Il modo precedente** compone due filtri: prima temperatura e tinta con i conti nuovi, poi la Vividezza com'è sempre stata. Senza temperatura e tinta resta il filtro di Vividezza, e l'immagine è identica byte per byte.

```csharp
return SKColorFilter.CreateCompose(fuori, dentro);
```

**Nel PSD** il blocco è `vibA`, lo stesso di Vividezza, con in più `temperature`, `tint` e `useLegacy`. I valori a zero non si scrivono, e **senza `useLegacy` vale il modo precedente**: per questo il blocco di Vividezza non cambia.

> [!WARNING]
> Nei descrittori un codice di quattro lettere si scrive senza la lunghezza davanti, un nome intero con la lunghezza. `tint` ha quattro lettere ma è un nome intero: scritto come un codice, chi legge il file ignora la tinta senza dire niente. `Descrittore.Tinta` è l'eccezione. Prima di scrivere una chiave nuova di quattro lettere, guarda come sta in un file vero.

> [!NOTE]
> **Confronto con un programma esterno.** Le formule non sono scritte da nessuna parte: i numeri vengono da 36.000 colori e 2.000 grigi ridisegnati là con ogni valore. È una regolazione **molto vicina, non identica**. Scarto medio, in livelli su 255: temperatura 1,3–1,5 a 20, 2,4–2,9 a 60, 3 a 100 e 4,9 a −100; tinta 0,7 a 20, 1,5 a 60, 2,4–2,6 a 100; vividezza da 0,7 a 2,4; saturazione da 0,4 a 1,5. I grigi stanno entro 0,6 con valori normali, e con vividezza e saturazione non cambiano. Lontani sono solo i colori quasi puri, che escono da quelli dello schermo: lì si arriva a 20 e oltre. La combinazione meno precisa è saturazione in su con vividezza in giù (3,4).
>
> 513 PSD ridisegnati là: le 722 regolazioni si rileggono con gli stessi valori, e i 65 PSB sono uguali ai PSD. Nei 494 file senza Dissolvi, che sorteggia i punti, lo scarto medio di un file è 0,6 in quello di mezzo, sotto 2,1 in nove su dieci, e al massimo 5,6. Una foto da 21 megapixel salvata dall'app: scarto medio 0,6, massimo 10.
>
> 4.800 documenti a caso senza regolazioni danno gli stessi byte di prima. A 21 megapixel un livello costa circa 300 ms (6 il solo Sfondo), tre livelli 1.430.

### 9.66 La regolazione Chiarezza e rimozione foschia (fase 5)

**ID:** `layer.newAdjustmentLayer.clarityDehaze`. *Auto*, *Ripristina*, valori pronti e file sono quelli di tutte le regolazioni (§§ 9.47 e 9.48). Contagocce non ne ha.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/ChiarezzaFoschia.cs` | La regolazione: due valori, i valori pronti, *Auto* |
| `Modello/VeloFoschia.cs` | Quanto velo c'è in ogni zona, e di che colore è l'aria |
| `Modello/ZoneChiarezza.cs` | Di quanto si sposta ogni tono in ogni zona, e la curva finale |
| `Modello/ProgrammaChiarezza.cs` | I conti per Skia |
| `Modello/CopiaPiccola.cs` | La copia di 256 punti su cui si misura, e le somme veloci in una finestra (`Somme`), in comune con `ScenaLuce` |
| `Modello/PredefinitoChiarezza.cs`, `Servizi/FileChiarezza.cs` | I valori salvati e i file `.arcf` |
| `ViewModels/Pannelli/ChiarezzaRegolazioneViewModel.cs`, `Views/Pannelli/ChiarezzaRegolazioneView.axaml` | Le Proprietà |

Il risultato dipende dai punti vicini e dall'immagine intera, quindi la strada è quella di Luce (§ 9.64): `Fusione.ConLuci` misura la scena prima delle strisce e mette nel livello una copia con `Pronta`; `Applica(colori, quadro)` sa dove si trova ogni punto. `Filtro()` da solo non cambia niente, perché un colore senza un'immagine intorno non ha né contrasto né foschia.

L'ordine è fisso:

```text
colori larghi → foschia → chiarezza → colori dello schermo
```

**La foschia** (`VeloFoschia`). In una fotografia nitida quasi ogni zona ha un punto con un canale vicino al nero; la foschia lo schiarisce. Il canale più scuro intorno a un punto dice quindi quanto velo c'è:

1. il **colore dell'aria** è la media dei punti dove anche il canale più scuro è molto chiaro (lo 0,3%);
2. il canale più scuro, diviso per l'aria, passa per una tabella (`_togli` o `_aggiungi`) che dice quanto velo togliere o mettere;
3. un filtro che segue i bordi trasforma il velo in due numeri per zona, *volte* e *più*: così dalla copia piccola si passa all'immagine intera senza aloni.

**La chiarezza** (`ZoneChiarezza`). Ogni tono si allontana da quelli che ha intorno, misurati in stop. Di quanto dipende dal tono, quindi non basta una sfocatura: per sedici toni si calcola lo spostamento in ogni zona, e il programma legge i due più vicini. Quattro toni stanno nei quattro canali di un'immagine, e le cinque immagini sono una sotto l'altra. Sopra zero si sommano otto raggi, da 2 a 400 punti su 480; sotto zero ce n'è uno solo. Una differenza di molti stop è un bordo e conta poco.

Sopra zero, alla fine, una curva con sei posti rimette i toni dove l'immagine li ha: i suoi valori vengono da diciotto misure (`_misure`). Il programma la calcola come una retta che cambia pendenza quattro volte (`Pieghe`).

**Tutte e due insieme.** La chiarezza rafforza la foschia, tolta o aggiunta (`Forza`), e quando è sotto zero ne toglie di meno dalle parti chiare. Le zone della chiarezza si misurano sulla copia già cambiata (`VeloFoschia.Su`), che fa gli stessi conti del programma: **chi cambia una formula la cambia in tutti e due i posti**.

**Quando si ricalcola.** Senza foschia le zone dipendono solo dal verso della chiarezza, e `ScenaLuce.Zone` le tiene: trascinando il cursore non si rifanno. Con la foschia si rifanno a ogni valore.

**Auto** (`Automatica`) guarda i toni di grigio che ci sono sotto. Se i più scuri sono lontani dal nero toglie foschia, fino a 60; se i toni di mezzo sono vicini fra loro dà chiarezza, fino a 30. Sceglie a passi di cinque, e non va mai sotto zero.

**Nel PSD** il blocco è `clrd`, un descrittore con `clarity` e `dehaze`. I valori a zero non si scrivono.

> [!NOTE]
> **Confronto con un programma esterno.** Le formule non sono scritte da nessuna parte: i numeri vengono da circa 115 immagini ridisegnate là. È una regolazione **vicina, non identica**, e fra tutte è la meno precisa. Scarto medio, in livelli su 255, e fra parentesi di quanto la regolazione cambia l'immagine: chiarezza 50, 2,8 (4,3); chiarezza 100, 5,3 (8,3); chiarezza −100, 1,6 (2,6); foschia 50, 3,3 (15,8); foschia 100, 7,1 (36,4); foschia −50, 3,2 (21,8); foschia −100, 6,2 (46,1); tutte e due insieme, 9,4 (31). Il punto debole è la curva finale della chiarezza: dove metà immagine è nera o bianca piena lo scarto medio arriva a 14–37.
>
> 513 PSD ridisegnati là: le 709 regolazioni si rileggono con gli stessi valori, e i 65 PSB sono uguali ai PSD. Nei 490 file senza Dissolvi, che sorteggia i punti, lo scarto medio di un file è 1,6 in quello di mezzo e sotto 6,1 in nove su dieci; in 12 supera 10, e il peggiore arriva a 29. Quasi tutti hanno la foschia oltre 80 su colori quasi puri; gli altri hanno sopra un metodo che ingrandisce le differenze, come Dividi o Luce lineare. Una foto da 21 megapixel salvata dall'app con chiarezza 40 e foschia 35: scarto medio 7,7 su un cambiamento di 16,9, massimo 63.
>
> 4.800 documenti a caso senza regolazioni e 600 con Luce danno gli stessi byte di prima. A 21 megapixel la chiarezza costa circa 270 ms, la foschia 220, tutte e due 435, tre livelli 890 (6 il solo Sfondo).


### 9.67 La regolazione Grana (fase 5)

**ID:** `layer.newAdjustmentLayer.grain`, `layer.adjustment.grain.newPattern` (*Nuovo disegno*). *Ripristina*, valori pronti e file sono quelli di tutte le regolazioni (§§ 9.47 e 9.48). *Auto* e contagocce non ne ha.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/GranaImmagine.cs` | La regolazione: tre valori, il seme, i valori pronti |
| `Modello/TesseraGrana.cs` | Il disegno dei punti: un quadrato che si ripete, ricavato dal seme |
| `Modello/ProgrammaGrana.cs` | I conti per Skia |
| `Modello/PredefinitoGrana.cs`, `Servizi/FileGrana.cs` | I valori salvati e i file `.argn` |
| `ViewModels/Pannelli/GranaRegolazioneViewModel.cs`, `Views/Pannelli/GranaRegolazioneView.axaml` | Le Proprietà |

**Un caso che si ripete uguale.** Una grana sorteggiata a ogni disegno sfarfallerebbe a ogni movimento del cursore, e il file salvato sarebbe diverso dal quadro. Perciò i punti dipendono solo dal *seme*, un numero che sta nella regolazione: stesso seme, stessi punti, su ogni computer. I numeri a caso li fa `TesseraGrana.ACaso` con un conto scritto lì, e non con `Random`, che può cambiare da una versione di .NET all'altra.

**Le due grane.** Ci sono due disegni, e la *Ruvidità* `r` li mescola:

```text
grana = (1 − r) · fine + r · morbida        fra −1 e 1
```

| Grana | Come si fa | Com'è |
|---|---|---|
| `morbida` | Un rumore a campana, un po' sfocato | Macchie irregolari |
| `fine` | La differenza fra due sfocature dello stesso rumore | Punti fitti, senza macchie |

Quanto sfocare, e con che forza, dipende dalla *Dimensione* e dalla diagonale dell'immagine (`Grandezza`); i numeri fra una misura e l'altra si leggono da una tabella. Ogni disegno è un quadrato senza giunte, di 1024 punti il primo e di 896 il secondo: insieme si ripetono solo ogni 7168 punti. Gli ultimi dodici restano in memoria, quindi trascinando *Quantità* e *Ruvidità* non si rifà niente.

**Il conto** (`ProgrammaGrana`). La grana si somma ai tre canali in uno spazio di colori più largo, quello di *Luce* (§ 9.64), così anche un rosso pieno ha i suoi punti:

```csharp
x + grana * clamp(min(x, 1.0 - x) * 20.0, 0.0, 1.0)
```

L'ultima parte la spegne nell'ultimo 5% prima del nero e del bianco.

**Il posto dei punti.** La regolazione riscrive `Applica(colori, quadro)`: il disegno parte dall'angolo in alto a sinistra del `quadro`, non da quello della striscia, e le strisce combaciano. In una miniatura il `quadro` è piccolo, ma i punti devono essere quelli dell'immagine vera: `Fusione.ConLuci` scrive le misure vere in `Misura`, che nel documento non c'è mai. Lì il disegno si legge ridotto (`TesseraGrana.Ridotta`), con la media dei punti che cadono in uno solo: la grana si indebolisce come farebbe riducendo l'immagine finita.

**Il seme non è un valore.** Chi sceglie dei valori pronti, salvati o di un file tiene i suoi punti. Per questo `GranaRegolazioneViewModel` confronta i valori senza guardarlo (`Stessi`) e riscrive due passaggi:

```csharp
protected override RegolazioneLivello DaPronto(RegolazioneLivello adesso, RegolazioneLivello pronto) =>
   (GranaImmagine)pronto with { Seme = ((GranaImmagine)adesso).Seme };

protected override RegolazioneLivello DaSalvato(RegolazioneLivello adesso, RegolazioneLivello salvato) => DaPronto(adesso, salvato);
```

`DaSalvato` è nuovo in `ParteRegolazioneViewModel`: una regolazione con qualcosa che appartiene al livello lo conserva da lì.

**Nel PSD** il blocco è `grnA`, un descrittore con `grainAmount`, `grainSize`, `grainRoughness` e `grainSeed`. I tre valori uguali a quelli di partenza (0, 25, 50) non si scrivono; il seme sì, sempre.

> [!NOTE]
> **Confronto con un programma esterno.** Forza, grandezza, mescolanza, spazio dei colori e zone escluse sono state misurate là; i numeri a caso no, quindi **i punti cadono in posti diversi** e il confronto si fa sulla distribuzione. Su 79 grigi, da 256×256 a 8000×6000, la forza differisce in media dello 0,1% e al massimo dello 0,8%, e la somiglianza fra un punto e il suo vicino è la stessa entro 0,007. Fra una misura e l'altra la tabella è interpolata: su una foto da 21 megapixel lo scarto è 0,5%.
>
> 513 PSD ridisegnati là: le 729 regolazioni si rileggono con gli stessi valori, e i 65 PSB sono uguali ai PSD. Per ogni punto dei 498 file senza Dissolvi si sono calcolati media e scarto con 24 semi di ARPhoto: il ridisegno si allontana dalla media quanto ci si aspetta da un seme in più (varianza 0,997 volte l'attesa nel file di mezzo, 0,996 per un altro disegno di ARPhoto).
>
> 4.800 documenti a caso senza regolazioni danno gli stessi byte di prima. A 21 megapixel una grana costa circa 165 ms, tre 475 (6 il solo Sfondo).

> [!TIP]
> Due immagini a caso non si confrontano punto per punto. Si disegna la propria con molti semi, si calcolano media e scarto di ogni punto, e si guarda se l'altra ci sta dentro come ci sta un seme in più.

### 9.68 La regolazione Trasformazione OpenColorIO (fase 5)

**ID:** `layer.newAdjustmentLayer.openColorIO` e, nel gruppo *Pannello Trasformazione OpenColorIO*, `layer.adjustment.ocio.flip`, `.dither`, `.loadConfig`, `.defaultConfig`, `.loadCdl` e `.exportCdl`. *Ripristina*, valori pronti e file sono quelli di tutte le regolazioni (§§ 9.47 e 9.48). *Auto* e contagocce non ne ha.

**File:**

| File | Cosa fa |
|---|---|
| `Modello/TrasformazioneOcio.cs`, `Modello/ValoriCdl.cs`, `Enums/TipoTrasformazione.cs` | La regolazione: configurazione, tipo e scelte di ogni tipo, valori pronti |
| `Modello/Ocio/NodoYaml.cs`, `ConfigurazioneColore.cs`, `ErroreConfigurazione.cs` | Leggono una configurazione: il testo YAML, poi spazi, ruoli, schermi, visioni, aspetti e trasformazioni con nome |
| `Modello/Ocio/CatenaColore.cs` | Scioglie una scelta in operazioni da fare una dopo l'altra |
| `Modello/Ocio/OperazioneColore.cs`, `OperazioneCurva.cs`, `FunzioniAces.cs`, `UscitaAces.cs` | Le operazioni: matrici, limiti, logaritmi, curve, griglie, rese ACES 1.x e 2.0. Ognuna sa dare il suo contrario |
| `Modello/Ocio/TrasformazioniPronte.cs`, `Assets/Ocio/` | Le trasformazioni che una configurazione chiama per nome, e le tre configurazioni incluse |
| `Modello/Ocio/ContoPronto.cs`, `ProgrammaOcio.cs` | Gli stessi conti ridotti a pochi passi, e il programma per Skia |
| `Servizi/FileConfigurazioni.cs`, `FileTrasformazioni.cs`, `FileOcio.cs`, `Modello/PredefinitoOcio.cs` | File `.ocio` e `.ocioz`, tabelle e correzioni CDL, valori `.arox`, valori salvati |
| `ViewModels/Pannelli/OcioRegolazioneViewModel.cs`, `SceltaOcio.cs`, `Views/Pannelli/OcioRegolazioneView.axaml`, `ViewModels/MainWindowViewModel.Ocio.cs` | Le Proprietà e i comandi |

**Nessuna libreria nativa.** I conti sono scritti in C#: lo stesso codice va su Windows e su Linux, e il pacchetto non cresce. Il prezzo è che un tipo di trasformazione mai scritto qui dà `TipoErrore.TrasformazioneSconosciuta`, e il pannello lo dice. Per aggiungerne uno: un'operazione nuova che deriva da `OperazioneColore`, con il suo `Inversa`, e un ramo in `CatenaColore`.

**Dalla configurazione ai colori.** Ogni scelta passa per tre forme:

```text
TrasformazioneOcio  →  CatenaColore        →  ContoPronto           →  ProgrammaOcio
le scelte              tutte le operazioni    pochi passi, pronti      il filtro di Skia
```

Una catena può avere venti operazioni, e qualcuna (le rese ACES) è troppo lunga da rifare per ogni punto. `ContoPronto.Di` la accorcia così:

1. Le operazioni si dividono, dove si può, in matrici e curve per canale (`Semplici`): queste restano **esatte**.
2. Si cerca l'ultima operazione che mescola i canali senza essere una matrice. Se non c'è, il conto è finito: matrici di seguito diventano una, e così le curve.
3. Se c'è, tutto quello che sta prima, lei compresa, diventa una **griglia** di 86 nodi per lato: un valore a 8 bit su tre cade su un nodo. I nodi si scrivono con una radice, scelta fra tre provandole su 3.000 colori.

```csharp
int primo = Array.FindLastIndex(tutte, o => !o.PerCanale && o is not OperazioneMatrice) + 1;
```

I punti delle curve stanno fitti vicino allo zero, dove le curve degli schermi sono più ripide: una tabella a passi uguali lì sbagliava anche di decine di livelli.

**Il contrario di una griglia** non ha una formula: `OperazioneGriglia.Cerca` parte dall'ingresso che dà il colore più vicino (`Partenze`, un indice preparato una volta) e ci si avvicina a passi. Una tabella intera può volere alcuni secondi; per questo il pannello prepara i conti in un altro thread, e dopo 700 ms lo scrive nella barra di stato.

**Due memorie.** `TrasformazioneOcio` tiene gli ultimi conti pronti. La chiave contiene solo le scelte del suo tipo: cambiare *Visione* mentre il tipo è *Spazio di colore* non fa rifare niente.

**I nomi negli elenchi** possono avere trattini bassi, che in un menu sottolineano la lettera dopo e spariscono. Un nome scritto da altri passa sempre da `VoceMenu.Letterale`.

**Nel PSD** non esiste un blocco per questa regolazione: si scrive una *Ricerca colore* (`InTabella`, § 9.58) con una griglia di 65 nodi, come profilo device link. Il file cube, che ripeterebbe gli stessi numeri in testo, non c'è: il blocco occupa un terzo.

> [!NOTE]
> **Confronto con la libreria ufficiale**, dove è stata presa anche la tabella delle trasformazioni pronte. 1.204 catene con le trasformazioni pronte, nei due versi: 1.135 hanno uno scarto sotto un millesimo; le altre sono vicino allo zero o contrari di valori HDR estremi. 319 catene con configurazioni scritte a mano, che usano ogni tipo di file e di trasformazione: 299 sotto un decimillesimo; le altre 20 sono contrari di tabelle a tre dimensioni con colori che la tabella non dà mai, dove non c'è una risposta giusta. ARPhoto prende il più vicino.
>
> Il filtro e i conti differiscono al massimo di 2 livelli, su 595 trasformazioni di 65.536 colori e nello 0,003% dei punti. Una resa ACES, che passa per la griglia, di solito è entro 1 o 2 livelli dal conto intero; al contrario lo 0,3–1,2% dei colori, quelli che lo schermo non può mostrare, se ne allontana di più.
>
> 585 PSD e 74 PSB fatti rileggere e ridisegnare da un programma esterno, con 799 regolazioni: tipo, metodo e tabella riletti uguali in tutte, PSB uguali ai PSD punto per punto. Con una sola trasformazione lo scarto dalla tabella scritta nel file è al massimo di 1 livello, di 4 con una maschera o un ritaglio. In tutto 394 PSD sono entro 4 livelli e 460 entro 8. Spostando di ±1 i colori che entrano in ogni regolazione resta fuori lo 0,9% dei punti: quasi tutti nei file con *Dissolvi*, che sorteggia, o con *Miscela dura*, *Colore più scuro* e *Colore più chiaro*, dove si passa una soglia; negli altri 511 file sono lo 0,28%.
>
> La tabella con 65 nodi, rispetto ai conti esatti di ARPhoto, sbaglia in media di 0,1 livelli. Nei casi peggiori (da ACEScct, ACEScc o ADX16 a sRGB, e le rese al contrario) l'1–1,5% dei colori se ne allontana più di 2 livelli, con punti isolati molto più lontani.
>
> 4.800 documenti a caso senza regolazioni danno gli stessi byte di prima. A 21 megapixel una trasformazione costa da 130 a 530 ms secondo i passi che ha, tre circa 720 (6 il solo Sfondo).

> [!WARNING]
> Un file `.ocioz` è un archivio scritto da altri. `FileConfigurazioni` lo apre solo dentro la sua cartella: una voce che cerca di uscirne fa rifiutare tutto il file.

<div style="page-break-after: always;"></div>

# Parte IV — Il metodo


## 10. Il processo per realizzare una funzione

Ogni funzione si realizza in una **sessione di lavoro nuova**, seguendo sempre gli stessi passi.

```mermaid
flowchart TB
   A[1. Scegliere<br>la prossima funzione] --> B[2. Studiare<br>opzioni e comportamento]
   B --> C[3. Progettare<br>modello, servizio, ViewModel, View]
   C --> D[4. Catalogo<br>stato InSviluppo → Completata]
   D --> E[5. Codice<br>ramo in Esegui o nel servizio]
   E --> F[6. Testi<br>it.json + en.json]
   F --> G[7. Compilare e provare<br>app dal vivo]
   G --> H[8. Manuali<br>utente + programmatore]
   H --> I[9. Note di lavoro]
   I --> J[10. Commit su develop<br>quando richiesto]
```

| Passo | Cosa fare | Dove |
|---|---|---|
| **1. Scegliere** | Scegliere la prossima funzione dal catalogo, seguendo le fasi. | Aiuto › Roadmap funzioni |
| **2. Studiare** | Elencare tutte le opzioni della funzione e i casi particolari; decidere cosa fare **in più** (colori recenti, ricerca, modelli locali…). | note locali |
| **3. Progettare** | Decidere dove va ogni parte: dati nel `Modello/`, file e calcoli in `Servizi/`, logica in un parziale di `MainWindowViewModel` o in un ViewModel proprio, finestra in `Views/`. Enum usati da più parti in `Enums/`. | — |
| **4. Catalogo** | Trovare l'ID (o aggiungerlo, una volta sola); a lavoro finito stato `Completata`. Comandi nuovi fuori dai menu in `CatalogoComandi`. | `Catalogo/` |
| **5. Codice** | Ramo in `Esegui` o nel metodo `EseguiArea` della parte; finestre attraverso eventi; lavori lunghi in `Task.Run`; errori con eccezioni dal messaggio tradotto. | `ViewModels/`, `Servizi/` |
| **6. Testi** | Ogni testo in `it.json` e `en.json`; poi `--esporta-lingua en` non deve trovare nulla. | `Lingue/` |
| **7. Provare** | `dotnet build`, avviare l'app, controllare la finestra e i casi limite. Le immagini di prova non si modificano: si salvano solo copie. | — |
| **8. Manuali** | Aggiornare entrambi i manuali, con le immagini nuove ([capitolo 13](#13-tenere-aggiornati-i-manuali)). | `Manuali/` |
| **9. Storico** | Annotare cosa è stato fatto e qual è la prossima funzione. | note locali, fuori dal repository |
| **10. Commit** | Solo quando richiesto, su `develop`, senza righe di attribuzione. | git |

### 10.1 Lista di controllo

- [ ] L'ID esiste una volta sola nel catalogo, con la fase giusta e stato `Completata`.
- [ ] Il comando parte da menu, scorciatoia e (se c'è) pulsante.
- [ ] Nessun testo fisso; `it.json` e `en.json` aggiornati; `--esporta-lingua en` pulito.
- [ ] Nessun nome di altri programmi nell'app, nei testi o nei commenti.
- [ ] Le View nuove hanno `x:DataType` e un ViewModel di esempio in `DatiAnteprima`.
- [ ] I lavori lunghi non bloccano l'interfaccia.
- [ ] Gli errori arrivano all'utente in un avviso chiaro e nel log.
- [ ] App provata dal vivo.
- [ ] Manuale utente e manuale del programmatore aggiornati.
- [ ] Note di lavoro aggiornate.

<div style="page-break-after: always;"></div>

## 11. Esempio completo: Mostra in Esplora file

Per vedere il processo dall'inizio alla fine, prendiamo una funzione semplice ancora da fare: **File › Mostra in Esplora file** (`file.revealInExplorer`, fase 2). Deve aprire Esplora file nella cartella del documento attivo, con il file selezionato.

> [!NOTE]
> Questo capitolo è un **esempio di metodo**: il codice mostrato non è ancora nell'applicazione. Quando la funzione verrà realizzata davvero, il capitolo diventerà la sua sezione nel [capitolo 9](#9-le-funzioni-una-per-una).

### Passo 1 — Il catalogo

La voce esiste già, `DaAnalizzare`:

```csharp
F("file.revealInExplorer", "Mostra in Esplora file", 2),
```

A lavoro finito diventa:

```csharp
F("file.revealInExplorer", "Mostra in Esplora file", 2, icona: MaterialIconKind.FolderSearchOutline, stato: StatoFunzione.Completata),
```

### Passo 2 — Il codice

La logica esiste già per le schede dei recenti: `Sistema.MostraNellaCartella(percorso)` apre il gestore di file del sistema, su Windows e su Linux. Basta richiamarla.

Il ramo in `Esegui`: un documento mai salvato non ha un file da mostrare, e lo si dice.

```csharp
case "file.revealInExplorer":
   if (_factory.DocumentoAttivo?.Percorso is string percorso)
   {
      _ = Sistema.MostraNellaCartella(percorso);
   }
   else
   {
      Messaggio = Lingua.Istanza.T("esplora.nonSalvato", "Il documento non è ancora stato salvato");
   }

   return;
```

### Passo 3 — I testi

`it.json`:

```json
"esplora.nonSalvato": "Il documento non è ancora stato salvato"
```

`en.json` (il titolo `file.revealInExplorer` c'è già, come per tutte le voci del catalogo):

```json
"esplora.nonSalvato": "The document has not been saved yet"
```

### Passo 4 — Prova

1. `dotnet build ARPhoto.sln`, poi avviare l'app.
2. Aprire un'immagine, scegliere **File › Mostra in Esplora file**: si apre la cartella con il file selezionato.
3. Creare un documento nuovo e ripetere: la barra di stato dice che non è salvato.
4. Cambiare lingua in inglese e controllare il menu.
5. `--esporta-lingua en`: nessun testo nuovo da tradurre.

### Passo 5 — Manuali e storico

- **Manuale dell'utente**, capitolo *Aprire le immagini* o *Salvare*: un paragrafo sul comando, la sua posizione nel menu e il caso del documento non salvato.
- **Manuale del programmatore**, capitolo 9: la sezione della funzione con ID, file e codice.
- **Note di lavoro**: cosa è stato fatto e la prossima funzione.

<div style="page-break-after: always;"></div>

## 12. Regole e stile del codice

### 12.1 Regole del progetto

| Regola | Perché |
|---|---|
| **Nessun riferimento ad altri programmi dentro l'app** (testi, lingue, commenti, catalogo). | ARPhoto è un prodotto a sé. |
| **Ogni funzione nasce nel catalogo**, con ID in stile comando, fase e stato. | Menu, scorciatoie, roadmap e (in futuro) script e MCP si generano da lì. |
| **Multilingua obbligatorio.** | Le lingue si aggiungono senza ricompilare. |
| **Migliorare rispetto agli originali**: in ogni area qualcosa in più. | È la ragione d'essere del progetto. |
| **I documenti si chiudono con `ChiudiDocumenti`.** | È l'unico punto che chiede delle modifiche. |
| **I lavori lunghi fuori dal thread dell'interfaccia.** | L'app non deve mai bloccarsi. |
| **Ogni modifica al documento passa da `Documento.Esegui`** e crea uno `StatoDocumento` nuovo; le bitmap di uno stato non si toccano mai sul posto. | Annulla, Ripeti e le istantanee condividono quelle bitmap. |

### 12.2 Stile

- Indentazione di **3 spazi**.
- **Nomi e commenti in italiano**: `Documento`, `ImpostaZoom`, `_avvisando`.
- Commenti `//Testo`, senza spazio dopo `//`.
- `/// <summary>` su classi e membri pubblici.
- Campi privati con `_`, proprietà osservabili con `[ObservableProperty] public partial T Nome { get; set; }`, comandi con `[RelayCommand]`.
- Valori di ritorno ignorati in modo esplicito: `_ = Directory.CreateDirectory(...)`.
- Un enum usato da più parti in `Enums/` (namespace `ARPhoto.Enums`, un file per enum); un enum di una sola area resta lì.

```csharp
/// <summary>Zoom pronti del menu accanto al campo della barra di stato</summary>
[RelayCommand]
private void ZoomPronto(double zoom) => _factory.DocumentoAttivo?.ImpostaZoom(zoom);

//Il documento attivo cambia: si segue il suo zoom
private void SeguiDocumentoAttivo()
{
   //...
}
```

### 12.3 XAML

- Ogni View con `x:DataType` e, per l'anteprima dell'IDE, un ViewModel di esempio:

```xml
<Design.DataContext>
   <x:Static Member="ant:DatiAnteprima.Finestra" />
</Design.DataContext>
```

- Risorse e classi di stile comuni in `Styles/Stili.axaml`; testi di Dock in `Styles/DockItaliano.axaml` (tradotti con le chiavi `dock.*`).
- Nessun testo fisso: `{loc:T chiave}`.

<div style="page-break-after: always;"></div>

## 13. Tenere aggiornati i manuali

I manuali stanno in `Manuali/`:

| File | Pubblico | Contenuto |
|---|---|---|
| `Manuale-utente.md` | Chi usa ARPhoto | Ogni opzione delle funzioni realizzate, con immagini e tabelle |
| `Manuale-programmatore.md` | Chi sviluppa ARPhoto | Architettura, codice delle funzioni, processo |
| `immagini/` | — | Le catture delle finestre usate da entrambi |

### 13.1 Quando

**A ogni variazione dell'applicazione**, nello stesso lavoro della modifica: funzione nuova, opzione cambiata, scorciatoia spostata, testo rinominato, comportamento corretto. Si aggiornano **entrambi** i manuali.

### 13.2 Cosa

| Cambiamento | Manuale dell'utente | Manuale del programmatore |
|---|---|---|
| Funzione nuova | Sezione nel capitolo dell'area; scorciatoie nell'Appendice A; formati e limiti nelle appendici | Sezione nel capitolo 9 (ID, file, flusso, codice); mappa dei file |
| Opzione cambiata | Tabella delle opzioni, immagine | Codice di esempio, se cambia |
| Servizio o cartella nuova | Appendice D se l'utente lo vede | Capitoli 3 e 8, Appendice A |
| Regola nuova | — | Capitolo 12 |
| Sempre | Cronologia delle edizioni, versione in copertina | Cronologia delle edizioni, versione in copertina |

### 13.3 Le immagini

- Si cattura **solo la finestra di ARPhoto** (con PrintWindow), mai il desktop: le finestre a comparsa (menu, tendine, dialoghi) sono finestre a parte dello stesso processo e si compongono sopra la principale.
- La finestra si porta a una dimensione fissa (2400 × 2000 pixel fisici) prima delle catture, così le immagini restano coerenti fra un'edizione e l'altra.
- Le immagini intere si riducono a 1600 pixel di larghezza; menu e dialoghi si ritagliano sulla loro finestra.
- Nomi in italiano, con il trattino: `nuovo-stampa.png`, `opzioni-jpeg.png` (una per formato: `opzioni-<chiave>.png`).
- Le immagini di prova non si modificano mai: per i salvataggi si usano copie.
- Nelle figure si usano solo **disegni di prova fatti apposta** (il paesaggio a cinque livelli), mai foto o lavori di altri, e non devono vedersi nomi di persone o cartelle personali.

### 13.4 Impaginazione

I manuali sono scritti come libri: frontespizio, indice con collegamenti, parti e capitoli numerati, figure numerate con didascalia, riquadri `[!NOTE]`, `[!TIP]`, `[!IMPORTANT]`, tabelle per opzioni e scorciatoie, appendici. I salti pagina (`page-break-after`) servono per l'esportazione in PDF.

<div style="page-break-after: always;"></div>

# Appendici

## Appendice A — Mappa dei file

| Percorso | Contenuto |
|---|---|
| `ARPhoto/Program.cs` | Avvio, Host, Serilog |
| `ARPhoto/App.axaml(.cs)` | Lingua e tema all'avvio, testi di Dock, `--esporta-lingua`, finestra principale |
| `ARPhoto/ViewLocator.cs` | ViewModel → View per nome |
| `ARPhoto/Anteprima/DatiAnteprima.cs` | ViewModel di esempio per l'anteprima XAML |
| `ARPhoto/Catalogo/Funzione.cs` | `Funzione`, `FaseRoadmap`, `GruppoCatalogo`, `StatoFunzione` |
| `ARPhoto/Catalogo/CatalogoFunzioni.cs` | Fasi, menu, strumenti |
| `ARPhoto/Catalogo/CatalogoComandi.cs` | Comandi fuori dai menu |
| `ARPhoto/Enums/` | `ModoSchermo`, `ColoreTavolo`, `FormatoSalvataggio`, `RispostaChiusura`, `UnitaMisura`, `UnitaRisoluzione`, `ContenutoSfondo`, `OrigineIstantanea`, `DimensioneMiniatura`, `ContenutoMiniatura`, `MetodoFusione`, `ColoreLivello`, `Disposizione`, `BlocchiLivello`, `TipoUnione`, `CriterioFiltro`, `TipoLivello`, `AttributoLivello`, `FormaContenuto`, `TintaContenuto`, `StatoAggiornamento`, `ControlloAggiornamenti`, `RispostaGruppo`, `TipoMaschera`, `VistaMaschera`, `SceltaDomanda`, `Foratura`, `CanaliFusione`, `CanaleFondiSe`, `TipoEffetto`, `StileSmusso`, `TecnicaSmusso`, `PosizioneTraccia`, `ParteEffetto` |
| `ARPhoto/Lingue/it.json`, `en.json` | Testi inclusi |
| `ARPhoto/Localizzazione/` | `Lingua`, `TExtension`, `EsportaTesti` |
| `ARPhoto/Modello/` | `Documento`, `StatoDocumento`, `Livello`, `Cronologia`, `OpzioniCronologia`, `RotazioneImmagine`, `VisibilitaLivelli`, `MiniaturaLivello`, `NuovoLivello`, `EliminaLivelli`, `DuplicaLivelli`, `RinominaLivelli`, `SfondoLivello`, `SelezioneLivelli`, `DisponiLivelli`, `AspettoLivelli`, `PercentualeLivelli`, `BlocchiLivelli`, `ColoreLivelli`, `FiltroLivelli`, `UnisciLivelli`, `PulisciLivelli`, `RegolazioneLivello`, `RegolazioneLivelli`, `LivelliTonali`, `ToniSotto`, `ToniAutomatici`, `PredefinitoToni`, `CurvaCanale`, `CurveTonali`, `PredefinitoCurve`, `PuntiTagliati`, `EsposizioneLuce`, `PredefinitoEsposizione`, `VividezzaColori`, `TonalitaColori`, `ValoriTinta`, `BandaTinte`, `IntervalloTinte`, `TintaHsl`, `TintePrevalenti`, `PredefinitoTonalita`, `DescriviLivello`, `GruppiLivelli`, `AlberoLivelli`, `CollegaLivelli`, `MascheraLivello`, `MascheraLivelli`, `RiempimentoLivello`, `RiempimentoLivelli`, `ProprietaMaschera`, `SfumaMaschera`, `RitaglioLivelli`, `Fusione` (anche `Fusione.Avanzata.cs`, `Fusione.Effetti.cs`, `Fusione.Tracce.cs`, `Fusione.Ombre.cs`, `Fusione.Rilievi.cs` e `Fusione.Livelli.cs`), `FormaTraccia`, `FormaOmbra`, `FormaRilievo`, `Contorno`, `ContorniInclusi`, `LuceGlobale`, `FusioneAvanzata`, `SoglieFusione`, `EffettiLivello`, `StileCopiato`, `GestioneStile`, `StilePronto`, `StiliInclusi`, `LimitiEffetti`, `ScalaEffetti`, `CreaLivelli`, `StileLivello`, `FormatoDocumento`, `Misure` |
| `ARPhoto/Servizi/ImpostazioniService.cs` | Impostazioni utente |
| `ARPhoto/Servizi/LetturaImmagini.cs` | Apertura dei file |
| `ARPhoto/Servizi/SalvataggioImmagini.cs` | Elenco dei formati, scrittura sicura, codifica in memoria |
| `ARPhoto/Servizi/Salvataggio/` | Opzioni dei formati e scrittori (Magick.NET e propri) |
| `ARPhoto/Servizi/FileRecentiService.cs` | Elenco dei recenti |
| `ARPhoto/Servizi/Sistema.cs` | Differenze fra Windows e Linux |
| `ARPhoto/Servizi/Aggiornamenti/` | Ricerca, scaricamento e installazione delle versioni nuove |
| `.github/workflows/pubblica.yml` | Pubblicazione automatica di una versione |
| `Pacchetti/` | `controlla-versione.sh`, `pagina-versione.md`, `novita/` (una per versione), `Licenze/`, `windows/LEGGIMI.txt` |
| `Pacchetti/linux/` | Script, scheda del programma e icona per l'AppImage |
| `ARPhoto/Servizi/MiniatureService.cs` | Miniature dei recenti |
| `ARPhoto/Servizi/LogAvalonia.cs` | Messaggi di Avalonia nel log |
| `ARPhoto/Styles/` | `Stili.axaml`, `DockItaliano.axaml` |
| `ARPhoto/ViewModels/MainWindowViewModel*.cs` | Finestra principale, per area |
| `ARPhoto/ViewModels/NuovoDocumentoViewModel.cs`, `PredefinitoDocumento.cs` | Finestra Nuovo e formati inclusi |
| `ARPhoto/ViewModels/RecenteViewModel.cs`, `VoceMenu.cs`, `GruppoStrumentiViewModel.cs` | Schede dei recenti, voci di menu, gruppi di strumenti |
| `ARPhoto/ViewModels/Domanda.cs` | Domanda con più risposte per `ConfermaWindow` |
| `ARPhoto/ViewModels/DuplicaLivello.cs` | Richiesta e scelte della finestra Duplica livello |
| `ARPhoto/ViewModels/NomiLivelli.cs` | Nomi dei metodi di fusione, dei colori, dei blocchi e del contenuto dei livelli, tinte e icone |
| `ARPhoto/ViewModels/StileLivelloViewModel*.cs` | Finestra Stile livello (§§ 9.31–9.40; la pagina Stili al § 9.43) |
| `ARPhoto/ViewModels/ScalaEffettiViewModel.cs` | Finestra Scala effetti (§ 9.41) |
| `ARPhoto/ViewModels/ElencoContorniViewModel.cs`, `ModificaContornoViewModel.cs` | L'elenco dei contorni e la finestra che ne disegna uno (§ 9.35) |
| `ARPhoto/ViewModels/LuceGlobaleViewModel.cs` | Finestra Luce globale (§ 9.34) |
| `ARPhoto/ViewModels/PuliziaLivelliViewModel.cs` | Finestra Pulizia livelli e le sue righe |
| `ARPhoto/ViewModels/AggiornamentiViewModel.cs` | Stato dell'aggiornamento, finestra e pulsante |
| `ARPhoto/ViewModels/Dock/ARPhotoDockFactory.cs` | Area di lavoro, pannelli, documenti |
| `ARPhoto/ViewModels/Documenti/DocumentoViewModel.cs` | Scheda del documento e vista (bersaglio e vista della maschera in `DocumentoViewModel.Maschera.cs`) |
| `ARPhoto/ViewModels/Pannelli/` | `PannelloViewModel`, `RoadmapViewModel`, `CronologiaViewModel`, `LivelliViewModel` (il filtro in `LivelliViewModel.Filtro.cs`, il metodo in `LivelliViewModel.Metodo.cs`, le maschere in `LivelliViewModel.Maschera.cs`), `ProprietaViewModel`, `CampoNumerico`, `CampoPercento`, `CampoMaschera`, `VoceFiltro`, `OpzioniPannelloLivelli` |
| `ARPhoto/Views/InvioConferma.cs` | Invio preme il pulsante predefinito anche da caselle, scelte ed elenchi a discesa |
| `ARPhoto/Views/ColoreEffettoView.axaml` | La riga del colore nelle pagine degli effetti (§ 9.33) |
| `ARPhoto/Views/Quadrante.cs` | Il cerchio da cui si sceglie un angolo (§ 9.34) |
| `ARPhoto/Views/ContornoEffettoView.axaml`, `ElencoContorniView.axaml`, `GraficoContorno.cs`, `MiniaturaContorno.cs`, `MenuComparsa.cs` | I contorni nelle pagine degli effetti (§ 9.35) |
| `ARPhoto/Servizi/FileContorni.cs` | I file di contorni `.shc` (§ 9.35) |
| `ARPhoto/ViewModels/ElencoSfumatureViewModel.cs`, `ModificaSfumaturaViewModel.cs` | L'elenco delle sfumature e la finestra che ne modifica una (§ 9.36) |
| `ARPhoto/Views/SfumaturaEffettoView.axaml`, `ElencoSfumatureView.cs`, `BarraSfumatura.cs`, `MiniaturaSfumatura.cs`, `ModificaSfumaturaWindow.axaml` | Le sfumature nelle pagine degli effetti (§ 9.36) |
| `ARPhoto/Servizi/FileSfumature.cs` | I file di sfumature `.grd` (§ 9.36) |
| `ARPhoto/ViewModels/ElencoGruppiViewModel.cs`, `ElencoPatternViewModel.cs` | L'elenco a gruppi, comune a sfumature e pattern, e quello dei pattern (§ 9.37) |
| `ARPhoto/Views/ElencoGruppiView.axaml`, `ElencoGruppiWindow.axaml`, `NomeVoceWindow.axaml` | L'elenco a gruppi in una tendina o nella sua finestra; il nome di una voce o di un gruppo (§ 9.37) |
| `ARPhoto/Views/PatternEffettoView.axaml`, `ElencoPatternView.cs`, `MiniaturaPattern.cs` | I pattern nelle pagine degli effetti (§ 9.37) |
| `ARPhoto/Servizi/FilePattern.cs`, `ArchivioPattern.cs`, `Descrittori.cs` | I file di pattern `.pat`, i pattern nelle impostazioni, i descrittori dei file (§ 9.37) |
| `ARPhoto/ViewModels/ElencoStiliViewModel.cs`, `Pannelli/StiliViewModel.cs` | L'elenco degli stili e il pannello che lo tiene (§ 9.43) |
| `ARPhoto/Views/ElencoStiliView.cs`, `MiniaturaStile.cs`, `NuovoStileWindow.axaml`, `Pannelli/StiliView.axaml` | Gli stili a video (§ 9.43) |
| `ARPhoto/Servizi/FileStili.cs`, `ArchivioStili.cs` | I file di stili `.asl`, gli stili nelle impostazioni (§ 9.43) |
| `ARPhoto/Views/SoloQuadro.cs`, `ViewModels/IScelteSulQuadro.cs` | Con la finestra Stile livello, o del colore di un riempimento, aperta risponde solo il quadro (§§ 9.34 e 9.44) |
| `ARPhoto/ViewModels/SceltaTintaViewModel.cs` | Il colore di un livello di riempimento, con il contagocce (§ 9.44) |
| `ARPhoto/ViewModels/SceltaSfumaturaViewModel.cs`, `ISceltaSfumatura.cs`, `Views/SfumaturaRiempimentoWindow.axaml` | La sfumatura di un livello di riempimento (§ 9.45) |
| `ARPhoto/ViewModels/SceltaPatternViewModel.cs`, `ISceltaPattern.cs`, `Views/PatternRiempimentoWindow.axaml` | Il pattern di un livello di riempimento (§ 9.46) |
| `ARPhoto/ViewModels/MainWindowViewModel.Regolazioni.cs`, `ViewModels/Pannelli/RegolazioniViewModel.cs`, `ProprietaRegolazioneViewModel.cs`, `CampoRegolazione.cs`, `NomiRegolazioni.cs`, `OpzioniRegolazioni.cs` | I livelli di regolazione: comandi, pannello e Proprietà (§ 9.47), cambio di tipo (§ 9.49) |
| `ARPhoto/Modello/LivelliTonali.cs`, `ToniSotto.cs`, `ToniAutomatici.cs`, `PredefinitoToni.cs`, `Servizi/FileToni.cs` | La regolazione Livelli: valori, istogramma, automatici, file `.alv` (§ 9.48) |
| `ARPhoto/ViewModels/MainWindowViewModel.LivelliTonali.cs`, `ViewModels/OpzioniToniViewModel.cs`, `ViewModels/Pannelli/ToniRegolazioneViewModel.cs`, `Views/BarraToni.cs`, `Views/OpzioniToniWindow.axaml`, `Views/Pannelli/ToniRegolazioneView.axaml` | La regolazione Livelli: comandi (anche delle Curve), Proprietà, istogramma con le maniglie, opzioni di Auto (§ 9.48) |
| `ARPhoto/ViewModels/Pannelli/CanaliRegolazioneViewModel.cs`, `VoceCanaleToni.cs`, `VoceContagocce.cs`, `Views/Pannelli/CanaliRegolazioneView.axaml` | Quello che Livelli e Curve hanno in comune: canali e istogramma (§ 9.50); la View serve anche all'Esposizione |
| `ARPhoto/ViewModels/Pannelli/ParteRegolazioneViewModel.cs` | Valori pronti, file e contagocce di ogni regolazione che li ha (§ 9.51) |
| `ARPhoto/Modello/EsposizioneLuce.cs`, `PredefinitoEsposizione.cs`, `Servizi/FileEsposizione.cs`, `ViewModels/Pannelli/EsposizioneRegolazioneViewModel.cs`, `Views/Pannelli/EsposizioneRegolazioneView.axaml` | La regolazione Esposizione: valori, file `.eap`, Proprietà (§ 9.51) |
| `ARPhoto/Modello/VividezzaColori.cs` | La regolazione Vividezza: valori, filtro che mescola i canali, *Auto* (§ 9.52) |
| `ARPhoto/Modello/TonalitaColori.cs`, `ValoriTinta.cs`, `BandaTinte.cs`, `IntervalloTinte.cs`, `TintaHsl.cs`, `TintePrevalenti.cs`, `PredefinitoTonalita.cs`, `Servizi/FileTonalita.cs` | La regolazione Tonalità/saturazione: valori, fasce, filtri, colori principali, file `.ahu` (§ 9.53) |
| `ARPhoto/Modello/BilanciamentoColore.cs`, `PredefinitoBilanciamento.cs`, `Enums/FasciaToni.cs`, `Servizi/FileBilanciamento.cs` | La regolazione Bilanciamento colore: valori, tabelle, contagocce e *Auto*, file `.arbc` (§ 9.54) |
| `ARPhoto/ViewModels/MainWindowViewModel.Bilanciamento.cs`, `ViewModels/Pannelli/BilanciamentoRegolazioneViewModel.cs`, `VoceFasciaToni.cs`, `Views/Pannelli/BilanciamentoRegolazioneView.axaml` | La regolazione Bilanciamento colore: comandi e Proprietà (§ 9.54) |
| `ARPhoto/Modello/BiancoENero.cs`, `PredefinitoBiancoENero.cs`, `Servizi/FileBiancoENero.cs` | La regolazione Bianco e nero: valori, tinta, filtro e *Auto*, file `.blw` (§ 9.55) |
| `ARPhoto/ViewModels/MainWindowViewModel.BiancoENero.cs`, `ViewModels/Pannelli/BiancoENeroRegolazioneViewModel.cs`, `VoceTintaPronta.cs`, `Views/Pannelli/BiancoENeroRegolazioneView.axaml` | La regolazione Bianco e nero: comandi, Proprietà e strumento sull'immagine (§ 9.55) |
| `ARPhoto/Modello/FiltroFotografico.cs`, `PredefinitoFiltro.cs`, `Servizi/FileFiltro.cs` | La regolazione Filtro fotografico: colore, filtro, contagocce e *Auto*, file `.arph` e blocco `phfl` (§ 9.56) |
| `ARPhoto/ViewModels/MainWindowViewModel.Filtro.cs`, `ViewModels/Pannelli/FiltroRegolazioneViewModel.cs`, `Views/Pannelli/FiltroRegolazioneView.axaml` | La regolazione Filtro fotografico: comandi e Proprietà (§ 9.56) |
| `ARPhoto/Modello/MiscelatoreCanale.cs`, `MiscelaCanale.cs`, `PredefinitoMiscela.cs`, `Servizi/FileMiscela.cs` | La regolazione Miscelatore canale: miscele, filtro, contagocce e *Auto*, file `.cha` e blocco `mixr` (§ 9.57) |
| `ARPhoto/ViewModels/MainWindowViewModel.Miscelatore.cs`, `ViewModels/Pannelli/MiscelatoreRegolazioneViewModel.cs`, `Views/Pannelli/MiscelatoreRegolazioneView.axaml` | La regolazione Miscelatore canale: comandi e Proprietà (§ 9.57) |
| `ARPhoto/Modello/RicercaColore.cs`, `TabellaColori.cs`, `ContenutoTabella.cs`, `TabelleIncluse.cs`, `PredefinitoRicerca.cs`, `Enums/FormatoTabella.cs` | La regolazione Ricerca colore: filtro, dithering, tabelle e quelle pronte (§ 9.58) |
| `ARPhoto/Servizi/FileTabelle.cs`, `ProfiloColore.cs`, `ArchivioTabelle.cs` | Le tabelle nei file: cube, 3dl, csp, look, 1dls, 3dls, profili ICC, e la cartella di quelle salvate (§ 9.58) |
| `ARPhoto/ViewModels/MainWindowViewModel.Ricerca.cs`, `ViewModels/Pannelli/RicercaRegolazioneViewModel.cs`, `Views/Pannelli/RicercaRegolazioneView.axaml` | La regolazione Ricerca colore: comandi e Proprietà (§ 9.58) |
| `ARPhoto/Modello/InversioneColori.cs`, `Enums/ParteInvertita.cs`, `ViewModels/MainWindowViewModel.Inverti.cs` | La regolazione Inverti: filtro, tabella per i PSD e comandi (§ 9.59) |
| `ARPhoto/Modello/PosterizzaColori.cs` | La regolazione Posterizza: gradini, morbidezza e curva per i PSD (§ 9.60) |
| `ARPhoto/Modello/SogliaColori.cs`, `ViewModels/Pannelli/ToniMisurati.cs` | La regolazione Soglia, e i toni sotto una regolazione per il suo istogramma (§ 9.61) |
| `ARPhoto/Modello/MappaSfumatura.cs`, `ViewModels/Pannelli/MappaRegolazioneViewModel.cs`, `Views/Pannelli/MappaRegolazioneView.axaml`, `Views/IstogrammaToni.cs` | La regolazione Mappa sfumatura (§ 9.62) |
| `ARPhoto/Enums/GruppoColori.cs`, `Modello/InchiostriColore.cs`, `Modello/ColoreSelettivo.cs`, `Modello/PredefinitoSelettivo.cs`, `Servizi/FileSelettivo.cs`, `ViewModels/Pannelli/SelettivoRegolazioneViewModel.cs`, `VoceGruppoColori.cs`, `Views/Pannelli/SelettivoRegolazioneView.axaml` | La regolazione Colore selettivo (§ 9.63) |
| `ARPhoto/Modello/LuceImmagine.cs`, `Modello/ContoLuce.cs`, `Modello/ScenaLuce.cs`, `Modello/ProgrammaLuce.cs`, `ViewModels/MainWindowViewModel.Luce.cs` | La regolazione Luce (§ 9.64) |
| `ARPhoto/Modello/ColoreVividezza.cs`, `Modello/ProgrammaColore.cs`, `Modello/PredefinitoColore.cs`, `Servizi/FileColore.cs`, `ViewModels/MainWindowViewModel.Colore.cs`, `ViewModels/Pannelli/ColoreRegolazioneViewModel.cs`, `Views/Pannelli/ColoreRegolazioneView.axaml` | La regolazione Colore e vividezza (§ 9.65) |
| `ARPhoto/Modello/ChiarezzaFoschia.cs`, `Modello/VeloFoschia.cs`, `Modello/ZoneChiarezza.cs`, `Modello/ProgrammaChiarezza.cs`, `Modello/CopiaPiccola.cs`, `Modello/PredefinitoChiarezza.cs`, `Servizi/FileChiarezza.cs`, `ViewModels/Pannelli/ChiarezzaRegolazioneViewModel.cs`, `Views/Pannelli/ChiarezzaRegolazioneView.axaml` | La regolazione Chiarezza e rimozione foschia (§ 9.66) |
| `ARPhoto/Modello/GranaImmagine.cs`, `Modello/TesseraGrana.cs`, `Modello/ProgrammaGrana.cs`, `Modello/PredefinitoGrana.cs`, `Servizi/FileGrana.cs`, `ViewModels/Pannelli/GranaRegolazioneViewModel.cs`, `Views/Pannelli/GranaRegolazioneView.axaml` | La regolazione Grana (§ 9.67) |
| `ARPhoto/Modello/TrasformazioneOcio.cs`, `Modello/ValoriCdl.cs`, `Modello/PredefinitoOcio.cs`, `Modello/Ocio/`, `Enums/TipoTrasformazione.cs`, `Assets/Ocio/`, `Servizi/FileConfigurazioni.cs`, `FileTrasformazioni.cs`, `FileOcio.cs`, `ViewModels/MainWindowViewModel.Ocio.cs`, `ViewModels/Pannelli/OcioRegolazioneViewModel.cs`, `SceltaOcio.cs`, `Views/Pannelli/OcioRegolazioneView.axaml` | La regolazione Trasformazione OpenColorIO (§ 9.68) |
| `ARPhoto/ViewModels/MainWindowViewModel.Tonalita.cs`, `ViewModels/Pannelli/TonalitaRegolazioneViewModel.cs`, `VoceFascia.cs`, `Views/BarraTinte.cs`, `Views/Pannelli/TonalitaRegolazioneView.axaml` | La regolazione Tonalità/saturazione: comandi, Proprietà, barra dei limiti (§ 9.53) |
| `ARPhoto/Modello/CurvaCanale.cs`, `CurveTonali.cs`, `PredefinitoCurve.cs`, `PuntiTagliati.cs`, `Servizi/FileCurve.cs` | La regolazione Curve: valori, valori pronti, file `.acv` e `.amp` (§ 9.50) |
| `ARPhoto/ViewModels/MainWindowViewModel.Curve.cs`, `ViewModels/Pannelli/CurveRegolazioneViewModel.cs`, `OpzioniCurve.cs`, `Views/GraficoCurve.cs`, `Views/Pannelli/CurveRegolazioneView.axaml` | La regolazione Curve: comandi, Proprietà, grafico (§ 9.50) |
| `ARPhoto/ViewModels/Pannelli/ProprietaRiempimentoViewModel.cs`, `CampoStesura.cs`, `CampioneRiempimento.cs` | Le parti comuni ai riempimenti nelle Proprietà e la loro miniatura (§§ 9.45 e 9.46) |
| `ARPhoto/ViewModels/Pannelli/ProprietaSfumaturaViewModel.cs`, `ProprietaPatternViewModel.cs`, `Views/Pannelli/ProprietaSfumaturaView.axaml`, `ProprietaPatternView.axaml` | La sfumatura e il pattern nelle Proprietà (§§ 9.45 e 9.46) |
| `ARPhoto/Views/BarraSoglie.cs` | La barra di Fondi se, con i cursori divisibili (§ 9.31) |
| `ARPhoto/Views/Pannelli/CursoreRitaglio.cs` | I puntatori di Alt sul bordo fra due righe dei Livelli (§ 9.30) |
| `ARPhoto/Views/FinestraPannello.cs` | Finestra di un pannello staccato: proprietario e tasti |
| `ARPhoto/Views/` | Finestre e View (`MainWindow`, `HomeView`, `NuovoDocumentoWindow`, `OpzioniFormatoWindow`, `DomandaChiusuraWindow`, `SceltaColoreWindow`, `OpzioniCronologiaWindow`, `NuovaIstantaneaWindow`, `ConfermaWindow`, `OpzioniLivelliWindow`, `OpzioniMascheraWindow`, `NuovoLivelloWindow`, `DuplicaLivelloWindow`, `BloccaLivelliWindow`, `PuliziaLivelliWindow`, `StileLivelloWindow`, `LuceGlobaleWindow`, `ModificaContornoWindow`, `NomeContornoWindow`, `ContorniWindow`, `Documenti/`, `Pannelli/`) |
| `Manuali/` | Questo manuale, il manuale dell'utente, le immagini |
| `README.md`, `README.it.md` | Presentazione del progetto, in inglese (la pagina iniziale su GitHub) e in italiano: si aggiornano insieme |
| `LICENSE` | Licenza: MIT con Commons Clause |

## Appendice B — Prefissi delle chiavi di traduzione

| Chiave | Per |
|---|---|
| `<id funzione>` (`file.new`) | Titolo della funzione |
| `menu.<slug>` (`menu.file.esporta`) | Menu e sottomenu |
| `toolgroup.<slug>` | Gruppi di strumenti |
| `comandi.<slug>` | Gruppi di comandi fuori dai menu |
| `pannello.<id>`, `.descrizione`, `.cN` | Titolo, descrizione e contenuti di un pannello |
| `fase.N.titolo`, `fase.N.descrizione` | Fasi della roadmap |
| `dock.<chiave risorsa>` | Testi di Dock |
| `predefinito.<chiave>` | Formati inclusi della finestra Nuovo |
| `nuovo.categoria.<chiave>` | Categorie della finestra Nuovo |
| `stato.<StatoFunzione>` | Stati delle funzioni |
| `opzioni.<id strumento>` | Testo della barra delle opzioni |
| `formati.<chiave>` | Opzioni dei formati di salvataggio |
| `salva.formato.<chiave>` | Nomi dei formati nella finestra Salva con nome |
| `cronologia.<chiave>` | Nomi delle operazioni, pannello Cronologia, Opzioni cronologia, Nuova istantanea |
| `livelli.<chiave>` | Pannello Livelli e Opzioni pannello |
| `filtro.<chiave>` | Filtro dei livelli: criteri, tipi, attributi (`filtro.con.`, `filtro.senza.`), messaggi |
| `pulizia.<chiave>` | Finestra Pulizia livelli e i suoi messaggi |
| `contenuto.<forma>`, `tinta.<colore>`, `posto.<riga><colonna>` | I pezzi dei nomi secondo il contenuto (§ 9.23) |
| `aggiornamenti.<chiave>` | Finestra Aggiornamenti e pulsante della barra del titolo |
| `nuovoLivello.<chiave>` | Finestra Nuovo livello |
| `duplica.<chiave>` | Finestra Duplica livello, suffisso delle copie |
| `fusione.<metodo>`, `coloreLivello.<colore>` | Metodi di fusione, colori delle etichette |
| `livelli.ritaglio.<chiave>` | Maschera di ritaglio: motivi per cui non si può e suggerimenti delle righe |
| `livelli.maschera.<chiave>`, `cronologia.maschera.<chiave>`, `opzioniMaschera.<chiave>` | Maschere: pannello e domande, righe della cronologia, finestra delle opzioni |
| `scalaEffetti.<chiave>` | Finestra Scala effetti |
| `creaLivelli.<chiave>`, `creaLivelli.parte.<parte>` | Crea livello: avviso, messaggi, nomi dei livelli |
| `effetti.<chiave>`, `luceGlobale.<chiave>` | Effetti di livello: pagina, righe del pannello, menu; finestra Luce globale |
| `contorno.<chiave>` | Contorni: nomi di quelli inclusi, elenco, finestra che li modifica |
| `sfumatura.<chiave>`, `sfumature.<chiave>` | Sfumature: nomi di quelle incluse; elenco, gruppi, finestra che le modifica |
| `patternIncluso.<chiave>`, `patterns.<chiave>` | Pattern: nomi di quelli inclusi; elenco e gruppi |
| `stileIncluso.<chiave>`, `stili.<chiave>` | Stili: nomi di quelli inclusi; elenco, gruppi e finestra Nuovo stile |
| `regolazione.<chiave>`, `regolazioni.<chiave>` | Livelli di regolazione nelle Proprietà (`regolazione.livelli.` per i Livelli e per i testi in comune, `regolazione.curve.` per le Curve, `regolazione.esposizione.` per l'Esposizione, `regolazione.vividezza` e `regolazione.saturazione.` per la Vividezza, `regolazione.tonalita.` per Tonalità/saturazione, `regolazione.bilanciamento.` per Bilanciamento colore, `regolazione.biancoNero.` per Bianco e nero, `regolazione.filtro.` per il Filtro fotografico, `regolazione.miscelatore.` per il Miscelatore canale, `regolazione.ricerca.` per Ricerca colore, `regolazione.inverti.` per Inverti, `regolazione.posterizza.` per Posterizza, `regolazione.soglia.` per Soglia, `regolazione.mappa.` per Mappa sfumatura, `regolazione.selettivo.` per Colore selettivo, `regolazione.luce.` per Luce, `regolazione.colore.` per Colore e vividezza, `regolazione.chiarezza.` per Chiarezza e rimozione foschia, `regolazione.grana.` per Grana, `regolazione.ocio.` per Trasformazione OpenColorIO); pannello Regolazioni |
| `opzioniToni.<chiave>` | Finestra Opzioni dei valori automatici |
| `riempimento.<chiave>` | Livelli di riempimento: nomi, scelta del colore, messaggi |
| `stileLivello.<chiave>`, `livelli.stile.<chiave>` | Finestra Stile livello; pulsante Stile del pannello |
| `proprieta.<chiave>` | Pannello Proprietà: campi, pulsanti, messaggi |
| `gruppo.<chiave>`, `nuovoGruppo.<chiave>`, `livelli.gruppo.<chiave>`, `livelli.eliminaGruppo.<chiave>` | Gruppi di livelli: nomi proposti, finestra, pannello, domanda di Elimina gruppo |
| `blocco.<blocco>`, `bloccaLivelli.<chiave>` | Nomi e spiegazioni dei blocchi, finestra Blocca livelli |
| `_nome` | Nome della lingua nel menu |

## Appendice C — Insidie note di Avalonia e Dock

| Problema | Soluzione |
|---|---|
| Il compilatore XAML sostituisce un `ResourceInclude` con il dizionario già caricato, e i valori dei dizionari XAML sono differiti. | Leggere i valori con `TryGetResource`, non enumerando il dizionario (vedi `EsportaTesti.Stringhe`). |
| Avalonia 12 disegna il titolo della finestra sopra il menu. | Stile su `WindowDrawnDecorations` in `Stili.axaml`. |
| La barra del titolo con uno sfondo non trascina più la finestra. | `ElementRole="TitleBar"` sulla barra, `ElementRole="User"` sui controlli sopra. |
| Il pulsante a doppia freccia di Avalonia 12 mette a schermo intero senza passare dai modi. | `MainWindow.OnPropertyChanged` su `WindowState` → `FinestraASchermoIntero`. |
| Le barre di scorrimento a due vie rimandano indietro il valore tagliato quando il massimo cambia. | `_avvisando` in `DocumentoViewModel`; avvisare prima i massimi, poi i valori. |
| Le tendine e i suggerimenti sono finestre a parte; portare in primo piano la principale chiude i riquadri a comparsa. | Nelle prove automatiche, mandare tasti e clic ai menu aperti senza cambiare primo piano. |
| Un errore interno di Dock (trascinando una scheda) chiuderebbe l'app. | `App` lo segna come gestito se la traccia contiene ` Dock.`. |
| Alt premuto da solo porta il fuoco sul menu: i tasti seguenti non arrivano più al controllo che trascina. | Ascoltarli dalla finestra con `RoutingStrategies.Tunnel` (vedi `LivelliView`). |
| In un menu a comparsa la finestra principale non riceve i tasti: Alt tenuto premuto non si vede. | Leggerlo dal clic, con un gestore di classe su `MenuItem` (§ 9.20). |
| Invio su una `CheckBox` con il fuoco la cambia, invece di premere il pulsante predefinito. | Risolto per tutte le finestre da `InvioConferma` (§ 5.4). Vale anche per i `RadioButton` e per i `ComboBox` chiusi. |
| In un pannello staccato i menu a comparsa mostrano "View non trovata", oppure i tasti non fanno niente. | È un'altra finestra: gli stili vanno in `Styles/Stili.axaml`, non in `MainWindow.axaml`, e i tasti si collegano con `AscoltaTasti` (§ 5.4). |
| Un elenco (`ComboBox`) di oggetti `ObservableObject` sotto `ViewModels` mostra "View non trovata". | Il `ViewLocator` li prende per ViewModel: serve `DisplayMemberBinding` o un `ItemTemplate`. |
| Sostituendo le voci di un `ComboBox` la scelta resta vuota, anche se la proprietà è giusta. | Mentre le voci cambiano la proprietà deve valere `null`, poi si avvisa di nuovo (`_aggiornaFiltro` in `LivelliViewModel.Filtro.cs`, `RifaiVociMetodo` al cambio di lingua). |
| Aprendo una finestra da una tendina (`Flyout`) la tendina si chiude, e il suo `DataContext` diventa `null`. | Prendere il ViewModel prima, e passarlo come parametro ai metodi che continuano dopo la finestra (`ElencoGruppiView`). |
| Un suggerimento di più righe aperto da una tendina perde l'ultima. | Una `TextBlock` con `TextWrapping="NoWrap"` per ogni riga (`ElencoGruppiView`). |
| Il trattino basso in un titolo di menu diventa tasto di accesso. | Raddoppiarlo (`__`). |
| <kbd>Canc</kbd> con il fuoco in un controllo elimina il livello: la finestra lo ascolta in `Tunnel`, prima del controllo. | Il controllo dice se il tasto è suo, e la finestra glielo chiede (`GraficoCurve.PrendeTasto`, § 9.50). |

## Appendice D — Cronologia delle edizioni

| Edizione | Novità del manuale |
|---|---|
| Gennaio 2027 | La regolazione Trasformazione OpenColorIO: § 9.68, cartella `Modello/Ocio`, `TrasformazioneOcio`, `FileConfigurazioni`, `FileTrasformazioni`, `FileOcio`, `VoceMenu.Letterale`; § 9.47, mappa dei file, licenze e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Grana: § 9.67, `GranaImmagine`, `TesseraGrana`, `ProgrammaGrana`, `FileGrana`, `ParteRegolazioneViewModel.DaSalvato`; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Chiarezza e rimozione foschia: § 9.66, `ChiarezzaFoschia`, `VeloFoschia`, `ZoneChiarezza`, `ProgrammaChiarezza`, `CopiaPiccola`, `FileChiarezza`; `RegolazioneLivelli.Sotto` con un ritaglio su una regolazione (§ 9.64); § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Colore e vividezza: § 9.65, `ColoreVividezza`, `ProgrammaColore`, `FileColore`, `VividezzaColori.Vivi`; §§ 9.47 e 9.52, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Luce: § 9.64, `LuceImmagine`, `ContoLuce`, `ScenaLuce`, `ProgrammaLuce`, `Fusione.ConLuci`, `RegolazioneLivelli.Converti`, `Applica(colori, quadro)`; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Colore selettivo: § 9.63, `ColoreSelettivo`, `InchiostriColore`, `SelettivoRegolazioneViewModel`, `FileSelettivo`, blocco `selc` del PSD; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Mappa sfumatura: § 9.62, `MappaSfumatura`, `MappaRegolazioneViewModel`, `IstogrammaToni`, blocco `grdm` del PSD; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Soglia: § 9.61, `SogliaColori`, `ToniMisurati` in comune con Livelli e Curve, `BarraToni.ConLinea`, blocco `thrs` del PSD; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Posterizza: § 9.60, `PosterizzaColori`, blocco `post` del PSD, `CampoRegolazione.InProporzione`; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Inverti: § 9.59, `InversioneColori`, blocco `nvrt` del PSD, `PuoAuto` e `SuggerimentoAuto` per le regolazioni senza *Auto*; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Ricerca colore: § 9.58, `RicercaColore` e `TabellaColori`, i file delle tabelle e i profili ICC, `RegolazioneLivello.Applica`, più tipi di file in `ParteRegolazioneViewModel.TipiDaLeggere`, blocco `clrL` del PSD; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Miscelatore canale: § 9.57, `MiscelaCanale` e `MiscelatoreCanale`, file `.cha` e blocco `mixr` del PSD, `ContagocceInRiga` virtuale in `ParteRegolazioneViewModel`; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Filtro fotografico: § 9.56, `FiltroFotografico` con un filtro che lavora sulla luce, `ConPredefinito`, `CampioneDi` e l'elenco dei contagocce in `ParteRegolazioneViewModel`, file `.arph` e blocco `phfl` del PSD; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Bianco e nero: § 9.55, `BiancoENero` con un filtro che pesa i colori e una tabella per la tinta, `StessiPronti` e `DaPronto` in `ParteRegolazioneViewModel`, `CampoRegolazione.Unita`, `ToniSotto.Colori`, file `.blw` e blocco `blwh` del PSD; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Bilanciamento colore: § 9.54, `BilanciamentoColore` sulle tabelle dei Livelli, contagocce e *Auto* che tolgono la dominante, `ToniSotto.QuasiGrigi`, file `.arbc` e blocco `blnc` del PSD; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Tonalità/saturazione: § 9.53, `TonalitaColori` con le fasce in una tabella letta dal filtro, `BarraTinte`, striscia colorata sotto i cursori, file `.ahu` e blocco `hue2` del PSD; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Vividezza: § 9.52, `VividezzaColori` con un filtro che mescola i canali, `ToniSotto.Intensita`, blocco `vibA` del PSD; § 9.47, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Esposizione: § 9.51, `EsposizioneLuce`, `ParteRegolazioneViewModel` in comune con Livelli e Curve, `CampoRegolazione.Curva`, file `.eap` e blocco `expA` del PSD; §§ 9.47, 9.48 e 9.50, mappa dei file e prefissi aggiornati. |
| Dicembre 2026 | La regolazione Curve: § 9.50, `CurvaCanale`, `CurveTonali`, `GraficoCurve`, `CanaliRegolazioneViewModel` in comune con i Livelli, file `.acv` e `.amp`, blocco `curv` del PSD; §§ 9.47 e 9.48, mappa dei file, prefissi e insidie aggiornati. |
| Dicembre 2026 | Sostituisci regolazione: § 9.49, `RegolazioneLivelli.Sostituisci`, `NomiRegolazioni.Neutra` e `VoceSostituisci`; § 9.47 (come si aggiunge una regolazione) e mappa dei file aggiornati. |
| Dicembre 2026 | La regolazione Livelli: § 9.48, `LivelliTonali`, `ToniAutomatici`, `BarraToni`, contagocce come `IScelteSulQuadro` senza finestra, file `.alv` e blocco `levl` del PSD, `RegolazioneLivelli.Chiave`, mappa dei file, prefisso `opzioniToni.`. |
| Dicembre 2026 | I livelli di regolazione, Luminosità/contrasto: § 9.47, `RegolazioneLivello`, `RegolazioneLivelli`, `Fusione.Regolazioni`, pannello Regolazioni, blocchi `brit` e `CgEd` del PSD, mappa dei file, prefissi `regolazione.` e `regolazioni.`. Poi gli effetti di una regolazione dentro un gruppo che attraversa (`StendiNelGruppo`). |
| Dicembre 2026 | Il riempimento pattern: § 9.46, `RiempimentoPattern`, `ISceltaPattern`, `ProprietaRiempimentoViewModel` e `CampoStesura` comuni alla sfumatura, `Girato` con le misure, `InPiccolo`, §§ 9.44 e 9.45 aggiornati, mappa dei file. Gli effetti di un riempimento pieno non seguono più i bordi del quadro (§ 9.45). |
| Dicembre 2026 | Il riempimento sfumatura: § 9.45, `RiempimentoSfumatura`, `Misurato` e `Rimisurato`, `ISceltaSfumatura`, `ProvaRiempimento`, `Fusione.ConFormaIntera`, 100 punti al massimo nei PSD, § 9.44 aggiornato, mappa dei file. |
| Dicembre 2026 | La sfumatura delle maschere ai bordi del quadro: § 9.29, `Linee.Prolunga`. |
| Dicembre 2026 | I livelli di riempimento, Tinta unita: § 9.44, `Livello.Contenuto`, `RiempimentoLivelli`, `DocumentoViewModel.Visto` e `MostraInCorso`, `IScelteSulQuadro`, `BlocchiLivelli.Messo`, blocco `SoCo` del PSD, § 9.34 aggiornato, mappa dei file, prefisso `riempimento.`. |
| Dicembre 2026 | Gli stili: § 9.43, `StilePronto`, `FileStili`, `ElencoStiliViewModel`, elenco a gruppi con trascinamento e recenti, mappa dei file, prefissi `stileIncluso.` e `stili.`. |
| Dicembre 2026 | Pagina delle versioni e novità in inglese e in italiano: §§ 2.2 e 9.24, `crea-pagina.sh`, `VersionePubblicata.Novita`. |
| Dicembre 2026 | Effetti disegnati senza arrotondare per eccesso: § 9.34, `PennelloEffetto`. Trasformare gli effetti in livelli, colori più vicini all'originale: § 9.42, `Cambiato`, `Sciolti`. |
| Dicembre 2026 | Trasformare gli effetti in livelli: § 9.42, `CreaLivelli`, `Fusione.Dipingi`, `ParteEffetto`, foratura dei ritagliati con la maschera, prefisso `creaLivelli.`. |
| Dicembre 2026 | Copiare, spostare, nascondere e scalare gli stili: § 9.41, `StileCopiato`, `GestioneStile`, `ScalaEffetti`, `StatoDocumento.EffettiNascosti`, risorsa `0x0412` del PSD, prefisso `scalaEffetti.`. |
| Dicembre 2026 | *Fondi se* su un livello in *Dissolvi*: le soglie velano i puntini invece di sceglierli, capitolo dei metodi di fusione e § 9.31. |
| Dicembre 2026 | Soglie del livello sottostante con i ritagliati che si mescolano da soli: § 9.31, `SenzaSoglieSotto`. |
| Dicembre 2026 | Soglie del livello con i metodi in cui il riempimento ammorbidisce il colore: § 9.31, `ElementoConSoglie`. |
| Dicembre 2026 | Trasparenza che non dà la forma, con gli stessi metodi: § 9.31, `ElementoConSoglie`. |
| Dicembre 2026 | Traccia con *Sovrastampa* e *Fondi se* del livello sottostante: §§ 9.33 e 9.40, `Dividi`. Gruppi che attraversano con gli stessi *Fondi se* e un effetto: § 9.31. |
| Dicembre 2026 | Gruppi che attraversano: *Fondi se* del gruppo stesso, e contenuto semitrasparente con i metodi del § 9.25: § 9.31, `ConIncontro`. |
| Dicembre 2026 | Gruppi in *Normale* dentro gruppi che attraversano: § 9.31, `SullaBase`. |
| Dicembre 2026 | Canali esclusi e soglie di sotto dentro gruppi che attraversano: § 9.31, `SulFoglio`, che calcola anche la via di mezzo livello per livello. |
| Dicembre 2026 | Soglie *Questo livello* di un gruppo che attraversa dentro un altro: § 9.31, `Mescolati`, `ComponiDaSolo`. |
| Dicembre 2026 | Traccia con *Sovrastampa* e soglie di sotto dentro gruppi che attraversano, e via di mezzo dei livelli con effetti: § 9.31, `VelaturaTraccia`, `ConIncontro`. |
| Dicembre 2026 | Soglie *Questo livello*, riempimento e trasparenza che non dà la forma con *Differenza* e gli altri metodi del § 9.25 dentro gruppi che attraversano: § 9.31, `ColoriSulFoglio`. |
| Dicembre 2026 | Rilievo traccia con una traccia centrata più larga di quella esterna: § 9.40, `TracceMiste`. |
| Dicembre 2026 | Tracce semitrasparenti con un metodo loro dentro gruppi che attraversano, anche più di una o con uno smusso: § 9.31, `ColoriDelGruppo`, `Colpito`. |
| Dicembre 2026 | Traccia con *Sovrastampa* su un livello con opacità sotto 100: §§ 9.33 e 9.40, `UnisciTraccia`. |
| Dicembre 2026 | Livello in *Dissolvi* con i ritagliati che si mescolano da soli, e *Centrata* con *Sovrastampa* a opacità 100: §§ 9.33 e 9.40. |
| Dicembre 2026 | *Dissolvi*: quattro sorteggi al posto di uno (`casi`, `Sorteggio`, `minimo`), e la trasparenza contata una volta sola: capitolo dei metodi di fusione e § 9.33. |
| Dicembre 2026 | Più copie dello stesso effetto: § 9.40, `Fusione.Copie`, `StileLivelloViewModel.Elenco`, blocco `lmfx`, §§ 9.31 e 9.32 aggiornati. |
| Dicembre 2026 | Texture del rilievo: § 9.39, `TramaRilievo`, `FormaRilievo.Chiari` e `ConTrama`, `Pattern.Grigio`, `StileLivelloViewModel.Trama`, § 9.37 aggiornato. |
| Dicembre 2026 | Contorno del rilievo e rilievo traccia: § 9.39, `ProfiloRilievo`, `FormaRilievo.Contorna` e `Su`, `StileLivelloViewModel.Profilo`, § 9.35 aggiornato. |
| Dicembre 2026 | Smusso ed effetto rilievo: § 9.39, `FormaRilievo`, `Fusione.Rilievi`, `StileSmusso` e `TecnicaSmusso`, §§ 9.31, 9.32 e 9.35 aggiornati. |
| Dicembre 2026 | Finitura lucida: § 9.38, `FormaOmbra.Passata` e `Lucida`, §§ 9.31, 9.32 e 9.35 aggiornati. |
| Dicembre 2026 | Sovrapposizione pattern e pattern: § 9.37, elenco a gruppi in comune con le sfumature, riempimento Pattern della Traccia, §§ 9.31, 9.35 e 9.36 aggiornati, mappa dei file, prefissi `patternIncluso.` e `patterns.`, due insidie nuove. |
| Dicembre 2026 | Sovrapposizione sfumatura e sfumature: § 9.36, riempimento Sfumatura di Traccia e bagliori, § 9.35 aggiornato, mappa dei file, prefissi `sfumatura.` e `sfumature.`. |
| Dicembre 2026 | Bagliori e contorni: § 9.35, `EffettoSfumato`, §§ 9.31–9.34 aggiornati, mappa dei file, prefisso `contorno.`. |
| Dicembre 2026 | Ombre e luce globale: § 9.34, `StatoDocumento.Luce`, finestra Stile livello non modale (`SoloQuadro`), §§ 9.31–9.33 aggiornati, mappa dei file, prefisso `luceGlobale.`. |
| Dicembre 2026 | README in inglese e in italiano: mappa dei file. |
| Dicembre 2026 | Traccia: § 9.33, composizione con l'immagine bloccata, § 9.32 aggiornato, mappa dei file. |
| Dicembre 2026 | Effetti di livello e Sovrapposizione colore: § 9.32, `Livello.Effetti`, `SceltaColoreWindow` con la prova, § 9.31 aggiornato, mappa dei file, prefisso `effetti.`. |
| Dicembre 2026 | Stile livello, Opzioni di fusione: § 9.31, `Livello.Avanzata`, composizione (§ 7.2), mappa dei file, prefisso `stileLivello.`. |
| Dicembre 2026 | Maschera di ritaglio: § 9.30, mappa dei file, prefisso `livelli.ritaglio.`. |
| Dicembre 2026 | Proprietà della maschera: § 9.29, `CampoNumerico` al posto di `CampoPercento` nei pannelli (§§ 9.18 e 9.25), mappa dei file, prefisso `proprieta.`. |
| Dicembre 2026 | Maschera di livello: § 9.28, `Livello.Maschera` (§ 7.1), composizione (§ 7.2), mappa dei file, prefissi `livelli.maschera.`, `cronologia.maschera.` e `opzioniMaschera.`. |
| Dicembre 2026 | Livelli collegati: § 9.27, `Livello.Collegamento` (§ 7.1), mappa dei file. |
| Dicembre 2026 | Gruppi di livelli: § 9.26, composizione (§ 7.2), mappa dei file, prefissi `gruppo.`, `nuovoGruppo.` e `livelli.eliminaGruppo.`. |
| Dicembre 2026 | Metodo di fusione dal pannello e riempimento: § 9.25, formule con il riempimento (§ 7.2), § 9.18 riscritto su `PercentualeLivelli` e `CampoPercento`, tasti (§ 5.4), mappa dei file, figure dei livelli rifatte. |
| Dicembre 2026 | Aggiornamenti: § 9.24, pubblicazione automatica (§ 2.2), servizi all'avvio (§ 3.2), mappa dei file, prefisso `aggiornamenti.`. |
| Dicembre 2026 | Pannelli staccati (`AscoltaTasti`, stili dei menu) e Invio sugli elenchi a discesa (§ 5.4), due insidie, figure dei livelli rifatte. |
| Dicembre 2026 | Pulizia livelli: § 9.23, mappa dei file, prefissi `pulizia.`, `contenuto.`, `tinta.` e `posto.`. |
| Dicembre 2026 | Filtro dei livelli: § 9.22, `Livello.Id` (§ 7.1), `mostrati` nella selezione (§ 9.16), due insidie degli elenchi (appendice C), mappa dei file, prefisso `filtro.`. |
| Dicembre 2026 | Colore del livello: § 9.21, `VoceMenu.Tinta` e `Parziale`, sottomenu fuori dal catalogo (§ 5.3), mappa dei file. |
| Dicembre 2026 | Unisci e timbra i livelli: § 9.20, blocchi (§ 9.19), mappa dei file, insidia di Alt nei menu a comparsa. |
| Dicembre 2026 | AppImage per Linux e `Sistema.CartellaDati` (§ 2.2). |
| Dicembre 2026 | Versione per Linux: pacchetto, `Servizi/Sistema.cs`, barra del titolo (§ 2.2). |
| Dicembre 2026 | Preparare la versione da distribuire (§ 2.2). |
| Dicembre 2026 | README del progetto; figure con soli disegni di prova (§ 13.3); processo e regole senza file locali (capitoli 10 e 12). |
| Dicembre 2026 | Invio nelle finestre di dialogo: `InvioConferma` (§ 5.4), mappa dei file. |
| Dicembre 2026 | Blocca livelli: § 9.19, `BlocchiLivelli.Vale` per gli strumenti futuri, la barra / fra le scorciatoie (§ 5.4), §§ 9.12 e 9.18 aggiornati, mappa dei file, prefissi `blocco.` e `bloccaLivelli.`, insidia di Invio sulle caselle. |
| Dicembre 2026 | Opacità dei livelli: § 9.18, la riga di cronologia che continua (§ 7.5), `ConfermaInSospeso`, numeri da tastiera (§ 5.4), mappa dei file. |
| Dicembre 2026 | Disponi e trascinamento delle righe: § 9.17, `MostraAnteprima`, mappa dei file, insidia di Alt. |
| Dicembre 2026 | Selezione di più livelli: § 9.16, `Selezionati` e `SelezionaLivelli` (§ 7.1), §§ 9.10–9.15 aggiornati, mappa dei file. |
| Dicembre 2026 | Sfondo da livello e Livello da sfondo: § 9.15, mappa dei file, prefisso `livelloDaSfondo.`. |
| Dicembre 2026 | Rinomina livello: § 9.14, mappa dei file. |
| Dicembre 2026 | Duplica livello e Copia livelli nel documento: § 9.13, mappa dei file, prefisso `duplica.`. |
| Dicembre 2026 | Elimina livello e livelli nascosti: § 9.12, mappa dei file. |
| Dicembre 2026 | Nuovo livello: § 9.11, metodi di fusione e ritaglio (§ 7.2), mappa dei file, prefissi `nuovoLivello.`, `fusione.`, `coloreLivello.`. |
| Dicembre 2026 | Pannello Livelli: § 9.10, `SelezionaLivello` ed `EseguiSenzaCronologia` (§ 7.1), mappa dei file, prefisso `livelli.`. |
| Dicembre 2026 | Annulla, Ripeti e Cronologia: stato immutabile e cronologia (§ 7.1, 7.5), § 9.9, regola di `Documento.Esegui`, mappa dei file, prefisso `cronologia.`. |
| Dicembre 2026 | PNG scritto in proprio e in parallelo (`FormatoPng`). |
| Dicembre 2026 | Salva con nome in 21 formati: § 9.6 riscritto (modello delle opzioni, scrittori, Magick.NET), mappa dei file, prefissi `formati.` e `salva.formato.`. |
| Dicembre 2026 | Prima edizione: architettura, catalogo, comandi, multilingua, modello, servizi; telaio, modo schermo, Apri, Apri recenti, zoom e vista, Salva, chiusura, Nuovo; processo di sviluppo con esempio completo; regole e manutenzione dei manuali. |

<br>

<div align="center">

— *Fine del Manuale del programmatore* —

</div>
