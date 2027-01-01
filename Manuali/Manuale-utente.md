<div align="center">

<br><br>

<img src="immagini/logo.png" width="96" alt="ARPhoto">

# ARPhoto

## Manuale dell'utente

*Guida completa all'editor di immagini*

<br>

**Versione 0.7.0** · Edizione di gennaio 2027

<br><br>

</div>

---

<div align="center">

*ARPhoto — Manuale dell'utente*<br>
Prima edizione, dicembre 2026<br>
Riferita alla versione 0.7.0 dell'applicazione

</div>

> [!NOTE]
> **Come è tenuto aggiornato questo manuale.** ARPhoto cresce una funzione alla volta. A ogni funzione nuova o cambiata, questo manuale e il *Manuale del programmatore* si aggiornano insieme: ciò che leggi qui descrive sempre l'applicazione così com'è. Le funzioni non ancora realizzate sono indicate come tali.

<div style="page-break-after: always;"></div>

## Indice

**Prefazione**
- [Come leggere questo manuale](#come-leggere-questo-manuale)

**Parte I — Primi passi**
1. [Benvenuto in ARPhoto](#1-benvenuto-in-arphoto)
2. [La schermata Home](#2-la-schermata-home)
3. [L'area di lavoro](#3-larea-di-lavoro)

**Parte II — Lavorare con i documenti**

4. [Creare un documento nuovo](#4-creare-un-documento-nuovo)
5. [Aprire le immagini](#5-aprire-le-immagini)
6. [I file recenti](#6-i-file-recenti)
7. [Salvare](#7-salvare)
8. [Chiudere i documenti e uscire](#8-chiudere-i-documenti-e-uscire)

**Parte III — Guardare l'immagine**

9. [Zoom e spostamento della vista](#9-zoom-e-spostamento-della-vista)
10. [Modi schermo e colore del tavolo](#10-modi-schermo-e-colore-del-tavolo)

**Parte IV — Personalizzare ARPhoto**

11. [Lingua, tema e pannelli](#11-lingua-tema-e-pannelli)
12. [La Roadmap delle funzioni](#12-la-roadmap-delle-funzioni)

**Parte V — Modificare l'immagine**

13. [Annullare, ripetere e la Cronologia](#13-annullare-ripetere-e-la-cronologia)
14. [Ruotare e riflettere l'immagine](#14-ruotare-e-riflettere-limmagine)
15. [I livelli](#15-i-livelli)

**Appendici**
- [A. Scorciatoie da tastiera e mouse](#appendice-a--scorciatoie-da-tastiera-e-mouse)
- [B. Formati dei file](#appendice-b--formati-dei-file)
- [C. Limiti dell'applicazione](#appendice-c--limiti-dellapplicazione)
- [D. Dove ARPhoto conserva i tuoi dati](#appendice-d--dove-arphoto-conserva-i-tuoi-dati)
- [E. Glossario](#appendice-e--glossario)
- [F. Cronologia delle edizioni](#appendice-f--cronologia-delle-edizioni)

<div style="page-break-after: always;"></div>

# Prefazione

## Come leggere questo manuale

Questo manuale accompagna chi usa ARPhoto, dal primo avvio fino alle funzioni più specifiche. I capitoli seguono il percorso naturale del lavoro: si comincia dall'interfaccia, si passa alla creazione, all'apertura e al salvataggio dei documenti, poi a come guardare l'immagine e infine a come adattare il programma alle proprie abitudini. Le appendici raccolgono in tabelle ciò che serve tenere sottomano.

### Convenzioni tipografiche

| Scrittura | Significato |
|---|---|
| **File › Salva con nome…** | Un comando di menu: si apre il menu **File** e si sceglie **Salva con nome…**. Il segno › separa menu e sottomenu. |
| <kbd>Ctrl</kbd>+<kbd>S</kbd> | Una combinazione di tasti: si tiene premuto il primo tasto e si preme il secondo. |
| *Senza titolo-1* | Un testo che compare sullo schermo così com'è scritto. |
| **Crea** | Un pulsante o un'opzione da scegliere in una finestra. |

### Riquadri

> [!TIP]
> **Suggerimento.** Un modo più rapido o più comodo per ottenere lo stesso risultato.

> [!NOTE]
> **Nota.** Un'informazione utile per capire come si comporta ARPhoto.

> [!IMPORTANT]
> **Importante.** Qualcosa da sapere per non perdere lavoro o per evitare sorprese.

### Le funzioni "non ancora realizzate"

ARPhoto nasce con l'elenco completo delle funzioni che avrà: tutte le voci di menu sono già presenti, ma molte arriveranno nelle prossime fasi di sviluppo. Una voce non ancora disponibile si riconosce facilmente:

- nel menu, passandoci sopra con il mouse compare il suggerimento *Arriva con la Fase N*;
- se la si sceglie, un avviso dice in quale fase verrà realizzata;
- nelle finestre, le opzioni non ancora disponibili si vedono spente, con lo stesso suggerimento.

Questo manuale descrive soltanto le funzioni già realizzate. Il [capitolo 12](#12-la-roadmap-delle-funzioni) spiega come vedere, in qualsiasi momento, a che punto è ogni funzione.

<div style="page-break-after: always;"></div>

# Parte I — Primi passi

## 1. Benvenuto in ARPhoto

ARPhoto è un editor di immagini per Windows e, in forma sperimentale, per Linux, pensato per lavorare sulle foto e sulla grafica con gli strumenti di un programma professionale e, in più, con funzioni personali create su misura. Ogni documento è fatto di **livelli**, il programma è disponibile in **italiano e in inglese** (e in altre lingue che si possono aggiungere senza reinstallarlo) e tutto il lavoro resta **sul tuo computer**: nessun account, nessuna immagine inviata. ARPhoto usa la rete solo per cercare e scaricare le proprie versioni nuove ([§ 11.4](#114-gli-aggiornamenti)), e il controllo si può spegnere.

### 1.1 Requisiti

| Elemento | Requisito |
|---|---|
| Sistema operativo | Windows 10 o Windows 11, a 64 bit; oppure Linux a 64 bit (x64) con interfaccia grafica, in forma sperimentale (provato su Ubuntu 24.04) |
| Memoria | 8 GB consigliati; le immagini molto grandi ne richiedono di più (vedi [Appendice C](#appendice-c--limiti-dellapplicazione)) |
| Schermo | Qualsiasi risoluzione; ARPhoto si adatta alla scala dello schermo di Windows (100%, 150%, 200%…) |
| Mouse | Consigliato con rotellina e tasto centrale; il touchpad funziona per scorrere e per lo zoom |

### 1.2 Avviare ARPhoto

ARPhoto non si installa: si scarica lo ZIP dalla [pagina delle versioni](https://github.com/Aurelio67/ARPhoto/releases/latest), lo si estrae tutto in una cartella propria (per esempio in Documenti, non in Programmi) e si apre **ARPhoto.exe**. Il programma non ha una firma digitale: se al primo avvio Windows mostra un avviso, si sceglie **Ulteriori informazioni** e poi **Esegui comunque**.

Le versioni successive arrivano da sole ([§ 11.4](#114-gli-aggiornamenti)); chi ha una versione precedente alla 0.3.0 deve sostituirla a mano una volta.

Si avvia come qualsiasi programma: con un doppio clic su **ARPhoto.exe** o sul suo collegamento. Si può anche:

- **trascinare una o più immagini** sull'icona di ARPhoto: il programma si apre e le mostra subito;
- usare **Apri con › ARPhoto** dal menu del tasto destro di Esplora file.

**Su Linux** si scarica dalla stessa pagina il file `.AppImage`: è un file solo, da non estrarre né installare. Lo si rende eseguibile dalle sue proprietà (o con `chmod +x ARPhoto-*.AppImage`) e si apre con un doppio clic; dal terminale si possono aggiungere i file da aprire. Se non parte, di solito manca una libreria di sistema: su Ubuntu 24.04 si installano con `sudo apt install fuse3 libicu74 libx11-6 libice6 libsm6 libfontconfig1`. Senza FUSE si avvia dal terminale aggiungendo `--appimage-extract-and-run`.

> [!NOTE]
> Questo manuale descrive ARPhoto su Windows. Su Linux cambia poco: il titolo e i pulsanti della finestra stanno nella barra del sistema, sopra i menu; le finestre per scegliere i file sono quelle del desktop in uso; al posto di Esplora file si apre il gestore di file del sistema.

### 1.3 Il primo avvio

La prima volta, ARPhoto sceglie da solo la **lingua di Windows**, se è tra quelle disponibili; altrimenti usa l'italiano. Il **tema** iniziale è quello scuro, il più adatto a giudicare i colori di una foto. Entrambe le scelte si cambiano in qualsiasi momento (vedi [capitolo 11](#11-lingua-tema-e-pannelli)) e vengono ricordate agli avvii successivi, insieme al modo schermo, ai colori del tavolo, all'ultima cartella usata e ai file recenti.

<div style="page-break-after: always;"></div>

## 2. La schermata Home

All'avvio ARPhoto mostra la **Home**: il punto di partenza da cui si crea un documento nuovo o si riprende il lavoro lasciato.

<p align="center">
  <img src="immagini/home.png" width="100%" alt="La schermata Home">
  <br><em>Figura 2.1 — La schermata Home con i formati pronti e i file recenti.</em>
</p>

### 2.1 Le zone della Home

**Colonna a sinistra**
- **Nuovo…** apre la finestra completa per creare un documento ([capitolo 4](#4-creare-un-documento-nuovo)).
- **Apri…** apre la scelta dei file da aprire ([capitolo 5](#5-aprire-le-immagini)).
- **Torna all'area di lavoro** compare quando ci sono documenti aperti e riporta a loro.
- **Roadmap funzioni** mostra lo stato di sviluppo di ogni funzione ([capitolo 12](#12-la-roadmap-delle-funzioni)).
- **Mie funzioni** è lo spazio riservato alle funzioni personali, che arriveranno con le prossime fasi.

**Inizia un nuovo documento**

Sei schede con i formati più usati. Un **clic** crea subito il documento, senza passare dalla finestra Nuovo:

| Scheda | Dimensioni | Risoluzione | Uso tipico |
|---|---|---|---|
| Web Full HD | 1920 × 1080 px | 72 ppi | Pagine web, presentazioni, sfondi |
| Ultra HD 4K | 3840 × 2160 px | 72 ppi | Schermi ad alta risoluzione, video |
| Post quadrato | 1080 × 1080 px | 72 ppi | Social network |
| Storia verticale | 1080 × 1920 px | 72 ppi | Storie e video verticali |
| Foto 15 × 10 cm | 1772 × 1181 px | 300 ppi | Stampa fotografica |
| A4 per la stampa | 2480 × 3508 px | 300 ppi | Documenti e volantini |

**Recenti**

Le schede dei file aperti di recente, dal più recente: per ognuno la **miniatura** (le parti trasparenti si vedono sulla scacchiera), il **nome**, il **tipo** di file, **quanto tempo fa** è stato aperto e la **cartella** in cui si trova. Un clic lo riapre. Il [capitolo 6](#6-i-file-recenti) descrive tutte le possibilità.

> [!NOTE]
> La Home torna da sola quando si chiude l'ultimo documento. Per tornarci mentre si lavora: il pulsante con la casetta all'inizio della barra delle opzioni, oppure **Aiuto › Home**.

<div style="page-break-after: always;"></div>

## 3. L'area di lavoro

Quando si apre o si crea un documento, la Home lascia il posto all'**area di lavoro**.

<p align="center">
  <img src="immagini/area-di-lavoro.png" width="100%" alt="L'area di lavoro">
  <br><em>Figura 3.1 — L'area di lavoro con un'immagine aperta.</em>
</p>

### 3.1 Le parti dell'area di lavoro

| Parte | Dove | A cosa serve |
|---|---|---|
| **Barra del titolo e dei menu** | In alto | I menu dell'applicazione e il nome del documento attivo. A destra: tema chiaro/scuro, schermo intero, riduci, ingrandisci, chiudi. Trascinandola si sposta la finestra; con un doppio clic la si ingrandisce. |
| **Barra delle opzioni** | Sotto i menu | Il nome dello strumento in uso e le sue opzioni. A destra: ricerca dei comandi, Mie funzioni, area di lavoro. |
| **Barra degli strumenti** | A sinistra | Gli strumenti, riuniti in gruppi; in fondo i colori di primo piano e di sfondo, la maschera veloce e il pulsante del modo schermo. |
| **Schede dei documenti** | Sopra l'immagine | Una scheda per ogni documento aperto. |
| **Tavolo di lavoro** | Al centro | Lo spazio in cui sta l'immagine (il *quadro*), con le barre di scorrimento. |
| **Pannelli** | A destra | Colore, Proprietà, Livelli e gli altri, in gruppi a schede. Sul bordo destro, a scomparsa, i pannelli usati meno spesso. |
| **Barra di stato** | In basso | Lo zoom (si può scrivere), le dimensioni del documento e i messaggi. |

### 3.2 Il titolo della scheda

Ogni scheda dice tutto del suo documento in una riga:

> **paesaggio.png @ 37,7% (Livello 1, RGB/8) \***

| Parte | Significato |
|---|---|
| `paesaggio.png` | Il nome del file, o *Senza titolo-N* per un documento nuovo mai salvato |
| `@ 37,7%` | Lo zoom attuale |
| `Livello 1` | Il livello selezionato; non compare quando è lo Sfondo, o se i livelli selezionati sono più di uno o nessuno |
| `RGB/8` | Metodo colore e bit per canale |
| `*` | Il documento ha modifiche non salvate |

Passando con il mouse sulla scheda si vede il **percorso completo** del file: utile quando sono aperti due file con lo stesso nome.

### 3.3 Gli strumenti

Gli strumenti sono riuniti in gruppi; un piccolo triangolo nell'angolo dell'icona indica che il gruppo ne contiene altri. Si sceglie uno strumento:

- con un **clic** sulla sua icona;
- con il **tasto** indicato nel suggerimento (per esempio <kbd>H</kbd> per la Mano, <kbd>Z</kbd> per lo Zoom);
- con <kbd>Shift</kbd> + il tasto, per passare alla variante successiva dello stesso gruppo.

In questa versione sono pronti gli strumenti **Mano** e **Zoom** ([capitolo 9](#9-zoom-e-spostamento-della-vista)); per gli altri la barra delle opzioni dice in quale fase arrivano.

### 3.4 I pannelli

I pannelli si possono **spostare** trascinandone la scheda, **staccare** in una finestra a parte, **ridurre a scomparsa** con la puntina e **chiudere** con la crocetta. Il menu **Finestra** li riapre: un pannello chiuso torna nella sua zona; quelli a scomparsa compaiono accanto al bordo. **Finestra › Area di lavoro › Ripristina Essenziali** rimette tutto com'era.

In un pannello staccato valgono gli stessi menu e gli stessi tasti della finestra principale: scorciatoie, lettere degli strumenti, numeri dell'opacità, barra spaziatrice.

In questa versione i pannelli mostrano che cosa conterranno e in quale fase verranno realizzati; quelli già funzionanti sono **Livelli** ([capitolo 15](#15-i-livelli)), **Proprietà** per le maschere (§ 15.22), **Cronologia** ([capitolo 13](#13-annullare-ripetere-e-la-cronologia)) e **Roadmap funzioni**.

<div style="page-break-after: always;"></div>

# Parte II — Lavorare con i documenti

## 4. Creare un documento nuovo

Un documento nuovo si crea in due modi:

- **dalla Home**, con un clic su una delle sei schede dei formati pronti: il documento nasce subito;
- con **File › Nuovo…** (<kbd>Ctrl</kbd>+<kbd>N</kbd>) o il pulsante **Nuovo…** della Home, che apre la finestra **Nuovo documento** con tutte le impostazioni.

<p align="center">
  <img src="immagini/nuovo.png" width="100%" alt="La finestra Nuovo documento">
  <br><em>Figura 4.1 — La finestra Nuovo documento, nella pagina Avvio rapido.</em>
</p>

La finestra ha tre colonne: a sinistra le **categorie**, al centro i **formati** della categoria scelta, a destra le **impostazioni del documento**. Si apre sempre con le impostazioni dell'ultimo documento creato.

### 4.1 Le categorie

| Categoria | Contenuto |
|---|---|
| **Avvio rapido** | La pagina iniziale: parti da un'immagine o da un documento vuoto. |
| *I tuoi predefiniti* | |
| **Recenti** | I formati degli ultimi documenti creati (fino a 14). |
| **Personali** | I formati salvati con **Salva predefinito documento**. |
| **Preferiti** | I formati segnati con la stella. |
| **Documenti aperti** | Le dimensioni dei documenti aperti in questo momento (compare solo se ce ne sono). |
| *Formati documento* | |
| **Tutti i formati** | Tutti i formati inclusi, una categoria dopo l'altra. |
| **Stampa** | Fogli A e B, buste, foto, biglietto da visita, Lettera, Legale, Tabloid. |
| **Social** | Post, storie, anteprime di link, copertine, miniature. |
| **Web e dispositivi** | Schermi, telefono, tablet, icone. |
| **Arte digitale** | Poster, cartoline, griglie, tele. |
| **Video** | Dal formato SD all'8K. |

Le righe in corsivo sono intestazioni: non si possono scegliere, e con le frecce della tastiera si saltano.

### 4.2 Avvio rapido

**Parti da un'immagine.** La zona tratteggiata apre un'immagine esistente invece di un documento vuoto: un **clic** mostra la scelta dei file (la stessa di File › Apri), oppure si **trascina** un file sulla zona. La finestra Nuovo si chiude e l'immagine si apre in una scheda.

**Parti da un documento vuoto.** Mostra i formati recenti (o, la prima volta, quelli più usati). **Mostra tutto ›** porta alla categoria Recenti completa.

### 4.3 Le schede dei formati

<p align="center">
  <img src="immagini/nuovo-stampa.png" width="100%" alt="La categoria Stampa">
  <br><em>Figura 4.2 — La categoria Stampa: le lettere A, B e C indicano la serie del foglio.</em>
</p>

Ogni scheda mostra un'**anteprima** con le proporzioni e il colore dello sfondo, le **misure** in grassetto e il **nome** sotto. Nelle serie di fogli internazionali l'anteprima porta la lettera della serie (A, B o C).

| Azione | Effetto |
|---|---|
| **Clic** su una scheda | Le sue impostazioni passano nella colonna di destra, dove si possono ritoccare prima di creare. |
| **Doppio clic** | Crea subito il documento. |
| **Stella** (compare passando sopra) | Aggiunge il formato ai Preferiti, o lo toglie. |
| **Menu "…"** (o tasto destro) | Rinomina (solo i personali); Elimina (personali) o Togli dall'elenco (recenti). |

Nelle categorie c'è anche il campo **Cerca in…**: filtra per nome e per misure. In *Tutti i formati* la ricerca vale per tutte le categorie.

### 4.4 Le impostazioni del documento

| Impostazione | Descrizione |
|---|---|
| **Nome** | Il nome della scheda. Quello proposto è *Senza titolo-N*: il numero va avanti solo se lo si usa. |
| **Unità** | Pixel, Pollici, Centimetri, Millimetri, Punti, Pica. Cambiando unità le misure si convertono, senza cambiare il documento. |
| **Larghezza** e **Altezza** | Le misure nell'unità scelta. |
| **Lucchetto** (fra le due misure) | **Vincola proporzioni**: chiuso, cambiando un lato l'altro segue nelle stesse proporzioni. |
| **Orientamento** | Le due sagome, verticale e orizzontale: scambiano larghezza e altezza. |
| **Tavole da disegno** | Non ancora realizzata (fase 2). |
| **Risoluzione** | In Pixel/pollice o Pixel/centimetro. Conta per le misure di stampa: con le unità di stampa, i pixel del documento dipendono da qui. |
| **Metodo colore** e **bit** | Colore RGB a 8 bit. Bitmap, Scala di grigio, CMYK, Lab e 16 o 32 bit si vedono spenti: arrivano con la fase 9. |
| **Contenuto dello sfondo** | Bianco, Nero, Trasparente o Personale. Con *Personale* il campione colorato accanto apre la scelta del colore. *Colore di sfondo* arriva con la fase 4. |

> [!NOTE]
> Con lo sfondo **Trasparente** il documento non ha il livello *Sfondo* ma un livello normale vuoto, *Livello 1*: lo Sfondo, per definizione, non ha trasparenza.

**Opzioni avanzate.** La sezione a scomparsa contiene **Profilo colore** e **Proporzioni pixel**. In questa versione il documento è sempre senza gestione del colore e a pixel quadrati; le altre scelte arrivano con le fasi 9 e 2.

<p align="center">
  <img src="immagini/nuovo-avanzate.png" width="80%" alt="Opzioni avanzate">
  <br><em>Figura 4.3 — Le opzioni avanzate aperte, sotto il contenuto dello sfondo.</em>
</p>

**Riepilogo.** Sotto le impostazioni, l'anteprima del documento e un riepilogo: dimensioni in pixel, megapixel, memoria occupata, proporzioni e misure di stampa. Se qualcosa non va — un lato oltre 30.000 pixel o più di 2 GB di memoria — il riepilogo lo dice e il pulsante **Crea** resta spento.

### 4.5 Salvare un formato personale

Il pulsante con il vassoio, in basso a sinistra della colonna delle impostazioni, è **Salva predefinito documento**. Si apre un riquadro con il nome proposto (*Personale 1*, *Personale 2*…) già selezionato: si scrive il nome e si preme **Salva** o <kbd>Invio</kbd>.

<p align="center">
  <img src="immagini/nuovo-salva-predefinito.png" width="100%" alt="Salva predefinito documento">
  <br><em>Figura 4.4 — Il riquadro per salvare un formato personale.</em>
</p>

Mentre il riquadro è aperto, <kbd>Invio</kbd> ed <kbd>Esc</kbd> valgono per il riquadro, non per la finestra. Il formato salvato compare in **Personali**, dove si può rinominare o eliminare dal menu "…".

### 4.6 Creare

**Crea** (o <kbd>Invio</kbd>) crea il documento in una nuova scheda; **Chiudi** (o <kbd>Esc</kbd>) chiude la finestra senza creare. In entrambi i casi le modifiche ai Preferiti, ai Personali e ai Recenti restano. Il formato creato va in cima ai Recenti e diventa il punto di partenza della prossima finestra Nuovo.

> [!TIP]
> Per un documento con le stesse misure di uno già aperto, si sceglie la categoria **Documenti aperti**: c'è una scheda per ognuno.

<div style="page-break-after: always;"></div>

## 5. Aprire le immagini

### 5.1 I modi per aprire

| Modo | Come |
|---|---|
| **File › Apri…** | <kbd>Ctrl</kbd>+<kbd>O</kbd>. La finestra di Windows riparte dall'ultima cartella usata; si possono scegliere più file insieme. |
| **Home** | Il pulsante **Apri…** o una scheda dei Recenti. |
| **Trascinamento** | Si trascinano uno o più file sulla finestra di ARPhoto. |
| **Apri recenti** | **File › Apri recenti** ([capitolo 6](#6-i-file-recenti)). |
| **Dall'esterno** | Trascinando i file sull'icona di ARPhoto, o con *Apri con* di Esplora file. |

Ogni file si apre nella sua scheda. Se un file è **già aperto**, ARPhoto non lo apre una seconda volta: porta in primo piano la sua scheda.

### 5.2 Formati che si aprono

PNG, JPEG (`.jpg`, `.jpeg`, `.jpe`, `.jfif`), BMP (`.bmp`, `.dib`), GIF e WebP. I formati in cui si salva sono 21: l'elenco completo è nell'[Appendice B](#appendice-b--formati-dei-file).

### 5.3 Cosa fa ARPhoto all'apertura

- **Livello Sfondo o Livello 1.** Un'immagine senza trasparenza (un JPG, un PNG opaco) diventa il livello *Sfondo*; un'immagine con trasparenza diventa *Livello 1*, e le parti trasparenti si vedono sulla **scacchiera** grigia e bianca.
- **Foto raddrizzate.** Le fotocamere e i telefoni salvano spesso la foto "di lato", con un'indicazione di come girarla (l'orientamento EXIF). ARPhoto la raddrizza da sé. Poiché i pixel così cambiano rispetto al file, il documento risulta **modificato** (l'asterisco nel titolo): salvando, la foto resta dritta in ogni programma.
- **Risoluzione.** ARPhoto legge la risoluzione scritta nel file (dati EXIF, JFIF, PNG o BMP). Se il file non la indica, usa 72 pixel per pollice. La si vede nella barra di stato: *3000 × 2000 px (300 ppi)*.
- **Zoom iniziale.** L'immagine si adatta allo spazio disponibile, senza superare il 100%.

### 5.4 Quando un file non si apre

Se un file non si può aprire, ARPhoto spiega perché: il file non esiste più, l'accesso è negato, il formato non è riconosciuto o il file è danneggiato, la memoria non basta, l'immagine supera il lato massimo. Quando si aprono più file insieme, gli errori arrivano in un **unico avviso** alla fine e gli altri file si aprono comunque.

<div style="page-break-after: always;"></div>

## 6. I file recenti

ARPhoto ricorda gli ultimi **20 file** aperti o salvati, con l'ora in cui sono stati aperti l'ultima volta.

### 6.1 Il menu Apri recenti

<p align="center">
  <img src="immagini/menu-recenti.png" width="70%" alt="Il sottomenu Apri recenti">
  <br><em>Figura 6.1 — File › Apri recenti.</em>
</p>

- I file sono **numerati da 0**: con il menu aperto, il tasto del numero apre il file (i primi dieci).
- Passando sopra un file, il suggerimento mostra il **percorso completo**.
- Un file che non esiste più compare **spento**, con l'indicazione che non è stato trovato.
- **Cancella elenco file recenti** svuota l'elenco.

### 6.2 I Recenti della Home

Le schede della Home ([figura 2.1](#2-la-schermata-home)) mostrano gli stessi file con la miniatura. Il **tasto destro** su una scheda offre:

| Voce | Effetto |
|---|---|
| **Apri file recente** | Apre il file (come il clic). |
| **Mostra nella cartella** | Apre Esplora file nella cartella del file, con il file selezionato. |
| **Togli dall'elenco dei recenti** | Toglie solo la voce dall'elenco: il file resta dov'è. |

> [!NOTE]
> Le miniature si preparano una alla volta, in sottofondo, e si conservano: la Home si apre subito anche con molte foto grandi. Se il file cambia, la miniatura si rifà da sola.

<div style="page-break-after: always;"></div>

## 7. Salvare

### 7.1 Salva e Salva con nome

| Comando | Tasti | Cosa fa |
|---|---|---|
| **File › Salva** | <kbd>Ctrl</kbd>+<kbd>S</kbd> | Riscrive il file da cui viene il documento, nel suo formato, dopo la finestra delle opzioni. Per un documento nuovo si comporta come Salva con nome. Se non ci sono modifiche, non scrive nulla e la barra di stato dice *Nessuna modifica da salvare*. |
| **File › Salva con nome…** | <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>S</kbd> | Apre la finestra di Windows per scegliere cartella, nome e formato. Parte dalla cartella del documento, con il formato del documento; l'elenco **Salva come** offre i 21 formati dell'appendice B, ognuno con le sue estensioni. |

Nella finestra Salva con nome **vince l'estensione scritta** nel nome: scrivendo *foto.jpg* si salva in JPEG anche se il filtro è su PNG. Senza estensione, vale il formato scelto nel filtro.

Dopo la scelta del file si apre la finestra delle **opzioni del formato** (§ 7.2). Dopo il salvataggio la scheda prende il nome del nuovo file, l'asterisco sparisce, il file va in cima ai recenti e la barra di stato conferma l'operazione.

### 7.2 La finestra delle opzioni

Ogni formato ha la sua finestra **Opzioni …**, sempre costruita allo stesso modo:

- i **riquadri** raccolgono le opzioni (Compressione, Ordine dei byte, Metadati…);
- in fondo, il **peso del file**: ARPhoto scrive davvero il file in memoria e mostra quanto peserà, ricalcolato poco dopo ogni cambio;
- un **avviso** compare quando serve: per esempio se il formato non ha trasparenza (le parti trasparenti prendono il colore del **mascherino**, bianco se non lo si cambia) o, per il GIF, quanti colori ha il documento;
- le opzioni **grigie** aspettano una funzione non ancora realizzata: passandoci sopra col mouse si legge quale e in che fase arriva.

Le scelte di ogni formato vengono **ricordate** per i salvataggi successivi.

<p align="center">
  <img src="immagini/opzioni-tiff.png" width="55%" alt="Opzioni TIFF">
  <br><em>Figura 7.1 — Le opzioni del TIFF: compressione con qualità e predittore, ordine dei pixel e dei byte, piramide, trasparenza, BigTIFF.</em>
</p>

**La qualità**, nei formati che la prevedono, si sceglie in tre modi collegati: l'elenco dei livelli pronti (Bassa, Media, Alta, Massima; un valore diverso appare come *Personalizzata*), il campo numerico e il cursore da *file più leggero* a *file più fedele*.

### 7.3 Le opzioni di ogni formato

| Formato | Opzioni |
|---|---|
| **PSD a livelli**, **PSB** | Massimizza la compatibilità (aggiunge l'immagine unita); compressione RLE o nessuna. I livelli restano livelli, con nome, metodo di fusione, opacità, ritaglio, effetti, colore dell'etichetta e visibilità. Il PSD arriva a 30.000 pixel per lato, il PSB a 300.000. |
| **AVIF** | Senza perdita o con perdita; qualità; fedeltà del colore 4:4:4, 4:2:2, 4:2:0; velocità in cinque gradi. |
| **BMP** | Windows o OS/2; profondità 16, 24 o 32 bit (1, 4 e 8 bit arrivano con i modi Bitmap e Scala colore); righe dall'alto; modi avanzati a 16 bit (X1 R5 G5 B5, A1 R5 G5 B5, R5 G6 B5, X4 R4 G4 B4, A4 R4 G4 B4) e a 32 bit (A8 R8 G8 B8, X8 R8 G8 B8). |
| **EPS** | Anteprima nessuna, TIFF 1 bit o TIFF 8 bit; codifica ASCII, ASCII85, binaria o JPEG in quattro qualità; interpolazione dell'immagine. |
| **GIF** | Tavolozza (esatta, sistema Mac OS e Windows, Web, uniforme, locale percettiva, selettiva, adattiva, precedente); numero di colori da 2 a 256; colori forzati (nessuno, bianco e nero, primari, Web); trasparenza e mascherino; retinatura (nessuna, diffusione, pattern, disturbo) con la quantità; conserva i colori esatti; interlacciato. |
| **IFF** | Piattaforma Amiga (ILBM a 24 bit) o animazione 3D (riquadri RGBA, con trasparenza). |
| **JPEG** | Mascherino; qualità da 0 a 100; linea di base, linea di base ottimizzata o progressiva; campionamento del colore (secondo la qualità, 4:4:4, 4:2:2, 4:2:0). |
| **JPEG 2000** | Senza perdita; modo veloce; qualità; ordine di caricamento (miniatura che cresce, progressivo per qualità, per colore, per posizione); trasparenza. Il file è sempre compatibile JP2; con estensione `.j2c`, `.j2k` o `.jpc` si scrive il flusso puro. |
| **JPEG stereo** (`.jps`) | Le opzioni del JPEG, più la disposizione delle due viste (affiancate, incrociate, una sopra l'altra). |
| **JPEG XL** | Senza perdita o con perdita; qualità; velocità in cinque gradi. |
| **Immagini multiple** (`.mpo`) | Le opzioni del JPEG; il file ha l'indice delle immagini richiesto dal formato. |
| **PCX**, **Pixar**, **Scitex CT** | Nessuna opzione: si scrivono subito. |
| **PDF** | Impostazioni pronte (stampa di alta qualità, qualità tipografica, file più piccolo, pixel originali); compatibilità da PDF 1.3 a 1.7; descrizione; miniatura della pagina; apri il PDF dopo il salvataggio; ricampionamento (nessuno, media, sottocampionamento, bicubica) fino a una risoluzione, per le immagini sopra un'altra; compressione nessuna, ZIP, JPEG o JPEG 2000 con la qualità. |
| **PNG** | Dimensione del file: grande (il salvataggio più rapido), media, più piccola (la predefinita: usa tutti i processori del computer, e anche un'immagine di 20 megapixel si salva in un paio di secondi); interlacciato. |
| **Portable Bit Map** | Codifica binaria o testo; il tipo segue l'estensione: `.pbm` bianco e nero, `.pgm` grigi, `.ppm`/`.pnm` colori, `.pam` colori con trasparenza, `.pfm` colori in virgola mobile. |
| **Targa** | 16, 24 o 32 bit per pixel (32 con trasparenza); compressione RLE. |
| **TIFF** | Compressione nessuna, LZW, ZIP o JPEG (con la qualità); predittore orizzontale; ordine dei pixel interfoliato o per canale; ordine dei byte PC o Macintosh; piramide di immagini; trasparenza; BigTIFF per i file oltre 4 GB. |
| **WebP** | Senza perdita o con perdita; qualità; velocità; conserva i colori sotto le parti trasparenti. |

<p align="center">
  <img src="immagini/opzioni-gif.png" width="49%" alt="Opzioni GIF">
  <img src="immagini/opzioni-pdf.png" width="49%" alt="Opzioni PDF">
  <br><em>Figura 7.2 — Le opzioni del GIF (con il numero di colori del documento) e del PDF.</em>
</p>

<p align="center">
  <img src="immagini/opzioni-jpeg.png" width="49%" alt="Opzioni JPEG">
  <img src="immagini/opzioni-bmp.png" width="49%" alt="Opzioni BMP">
  <br><em>Figura 7.3 — Le opzioni del JPEG e del BMP (le profondità grigie arrivano con i modi colore).</em>
</p>

<p align="center">
  <img src="immagini/opzioni-png.png" width="49%" alt="Opzioni PNG">
  <img src="immagini/opzioni-webp.png" width="49%" alt="Opzioni WebP">
  <br><em>Figura 7.4 — Le opzioni di PNG e di WebP.</em>
</p>

<p align="center">
  <img src="immagini/opzioni-avif.png" width="49%" alt="Opzioni AVIF">
  <img src="immagini/opzioni-jpeg2000.png" width="49%" alt="Opzioni JPEG 2000">
  <br><em>Figura 7.5 — Le opzioni di AVIF e di JPEG 2000.</em>
</p>

<p align="center">
  <img src="immagini/opzioni-eps.png" width="49%" alt="Opzioni EPS">
  <img src="immagini/opzioni-psd.png" width="49%" alt="Opzioni PSD a livelli">
  <br><em>Figura 7.6 — Le opzioni di EPS e di PSD a livelli.</em>
</p>

<p align="center">
  <img src="immagini/opzioni-targa.png" width="49%" alt="Opzioni Targa">
  <img src="immagini/opzioni-pbm.png" width="49%" alt="Opzioni Portable Bit Map">
  <br><em>Figura 7.7 — Le opzioni di Targa e di Portable Bit Map.</em>
</p>

<p align="center">
  <img src="immagini/opzioni-iff.png" width="49%" alt="Opzioni IFF">
  <img src="immagini/opzioni-jps.png" width="49%" alt="Opzioni JPEG stereo">
  <br><em>Figura 7.8 — Le opzioni di IFF e di JPEG stereo.</em>
</p>

> [!TIP]
> **In più rispetto al solito:** il PNG più piccolo che si salva in pochi secondi, il peso reale del file per ogni formato, il campionamento del colore del JPEG, il predittore del TIFF, il PSD che conserva i livelli, l'apertura del PDF appena salvato e le impostazioni pronte del PDF.

**Opzioni che arrivano più avanti** (si vedono grigie): metadati XMP, EXIF e XML (con *File › Informazioni file*), profilo ICC e gestione del colore PostScript (con *Impostazioni colore*), retino mezzetinte e funzione di trasferimento dell'EPS (con *Stampa*), dati vettoriali (con lo strumento Penna), mascherino col colore di primo piano, di sfondo o personale (con i colori di primo piano e sfondo), tavolozze principali e personali del GIF, BMP a 1, 4 e 8 bit, livelli nei TIFF, PDF modificabile, PDF/X, password e ottimizzazione per il Web.

### 7.4 Cosa viene scritto nel file

- Nei formati a immagine unica, i **livelli visibili** si uniscono in un'immagine sola, ognuno con metodo di fusione, opacità e ritaglio; PSD e PSB conservano i livelli.
- La **risoluzione** del documento viene scritta nel file, così un altro programma o la stampante sapranno le misure di stampa.
- PNG, TIFF, PSD, PSB, WebP, AVIF, JPEG XL, JPEG 2000, Targa a 32 bit, BMP a 32 bit, PAM, GIF e PDF conservano la **trasparenza**; gli altri formati mettono le parti trasparenti sul colore del mascherino.

> [!IMPORTANT]
> **Il file originale è al sicuro.** ARPhoto scrive prima un file temporaneo e solo alla fine lo mette al posto di quello vecchio. Se qualcosa va storto a metà — disco pieno, cartella protetta — il file che c'era resta intatto, e un avviso spiega l'errore.

<div style="page-break-after: always;"></div>

## 8. Chiudere i documenti e uscire

| Comando | Tasti | Effetto |
|---|---|---|
| **File › Chiudi** | <kbd>Ctrl</kbd>+<kbd>W</kbd> | Chiude il documento attivo. |
| **File › Chiudi tutto** | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>W</kbd> | Chiude tutti i documenti. |
| **File › Chiudi altri** | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>P</kbd> | Chiude tutti tranne quello attivo. |
| Crocetta della scheda | — | Chiude quel documento. |
| **File › Esci** | <kbd>Ctrl</kbd>+<kbd>Q</kbd> | Chiude ARPhoto. |

### 8.1 Le modifiche non salvate

Se un documento ha modifiche non salvate, ARPhoto lo porta in primo piano e chiede che cosa fare, **un documento alla volta**:

<p align="center">
  <img src="immagini/domanda-chiusura.png" width="65%" alt="Domanda alla chiusura">
  <br><em>Figura 8.1 — La domanda prima di chiudere un documento modificato.</em>
</p>

| Risposta | Effetto |
|---|---|
| **Salva** | Salva (come File › Salva) e poi chiude. Se il salvataggio si annulla o non riesce, il documento resta aperto. |
| **Non salvare** | Chiude perdendo le modifiche. |
| **Non salvare nessuno** | Compare quando ci sono altri documenti modificati da chiudere: li chiude tutti senza chiedere più. |
| **Annulla** | Ferma la chiusura: il documento e quelli che restavano da chiudere rimangono aperti. |

La stessa domanda arriva chiudendo ARPhoto con documenti modificati: rispondendo *Annulla* il programma resta aperto.

<div style="page-break-after: always;"></div>

# Parte III — Guardare l'immagine

## 9. Zoom e spostamento della vista

Lo zoom e lo spostamento cambiano soltanto **come si guarda** l'immagine, mai i suoi pixel.

### 9.1 I comandi del menu Vista

<p align="center">
  <img src="immagini/menu-vista.png" width="45%" alt="Il menu Vista">
  <br><em>Figura 9.1 — Il menu Vista.</em>
</p>

| Comando | Tasti | Effetto |
|---|---|---|
| **Ingrandisci** | <kbd>Ctrl</kbd>+<kbd>+</kbd> | Passo successivo dello zoom (anche con il + del tastierino). |
| **Riduci** | <kbd>Ctrl</kbd>+<kbd>-</kbd> | Passo precedente (anche con il − del tastierino). |
| **Adatta allo schermo** | <kbd>Ctrl</kbd>+<kbd>0</kbd> | Tutta l'immagine in vista, al centro. |
| **100%** | <kbd>Ctrl</kbd>+<kbd>1</kbd> | Un pixel dell'immagine per un pixel dello schermo. |
| **200%** | — | Il doppio. |
| **Dimensioni di stampa** | — | Un pollice dell'immagine diventa un pollice dello schermo, secondo la risoluzione del documento. |
| **Riempi lo schermo** | — | L'immagine riempie il tavolo: il lato corto entra tutto, l'altro può uscire. Si trova nel menu dello zoom della barra di stato. |

I passi dello zoom vanno dall'**1%** al **6400%**: 1, 2, 3, 4, 5, 6,25, 8,33, 12,5, 16,67, 25, 33,33, 50, 66,67, 100, 150, 200, 300, 400, 500, 600, 700, 800, 1200, 1600, 2400, 3200, 6400%.

> [!NOTE]
> Sopra il 100% i pixel si vedono come quadretti netti, utili per il lavoro di precisione; sotto il 100% l'immagine si rimpicciolisce in modo morbido, senza perdere i dettagli.

### 9.2 Con il mouse e la tastiera

| Gesto | Effetto |
|---|---|
| **Rotellina** | Scorre in verticale. |
| <kbd>Shift</kbd> + **rotellina** | Scorre in orizzontale. |
| <kbd>Ctrl</kbd> o <kbd>Alt</kbd> + **rotellina** | Zoom tenendo fermo il punto sotto il puntatore. Sul touchpad lo zoom è continuo. |
| **Barra spaziatrice** tenuta premuta | Diventa temporaneamente la Mano: si trascina la vista e, lasciando la barra, si torna allo strumento di prima. |
| **Barra spaziatrice** + <kbd>Ctrl</kbd> | Ingrandisci temporaneo (clic o trascinamento come lo strumento Zoom). |
| **Barra spaziatrice** + <kbd>Alt</kbd> | Riduci temporaneo. |
| **Tasto centrale** del mouse | Trascina la vista con qualsiasi strumento. |
| **Barre di scorrimento** | Sempre visibili; spostano la vista. |

Comunque si sposti la vista, dell'immagine restano sempre in vista almeno 100 punti per lato: non la si perde mai fuori dal tavolo.

### 9.3 Gli strumenti Mano e Zoom

**Mano** (<kbd>H</kbd>) — si trascina per spostare la vista. Un **doppio clic sulla sua icona** adatta l'immagine allo schermo.

**Zoom** (<kbd>Z</kbd>)

| Azione | Effetto |
|---|---|
| **Clic** | Ingrandisce di un passo, tenendo fermo il punto cliccato. |
| <kbd>Alt</kbd> + **clic** | Riduce di un passo. |
| **Trascinamento** a destra / a sinistra | Zoom continuo: a destra ingrandisce, a sinistra riduce. |
| **Doppio clic sull'icona** | Porta lo zoom al 100%. |

Il puntatore prende la forma dello strumento: la mano, la lente con il più o con il meno.

### 9.4 Lo zoom nella barra di stato

<p align="center">
  <img src="immagini/menu-zoom.png" width="45%" alt="Il menu dello zoom">
  <br><em>Figura 9.2 — Il menu degli zoom pronti, aperto dalla freccia accanto al valore.</em>
</p>

- Il **valore dello zoom** in basso a sinistra si può scrivere: si clicca, si scrive un numero (*150*, *66,7*, *200%*) e si preme <kbd>Invio</kbd>; <kbd>Esc</kbd> annulla. Dopo, la tastiera torna al documento.
- La **freccia** accanto apre gli zoom pronti: Adatta allo schermo, Riempi lo schermo, Dimensioni di stampa e le percentuali più usate, con la spunta su quella attuale.

<div style="page-break-after: always;"></div>

## 10. Modi schermo e colore del tavolo

### 10.1 I tre modi schermo

| Modo | Cosa si vede |
|---|---|
| **Modo schermo standard** | La finestra normale, con menu, barre e pannelli. |
| **Modo a schermo intero con barra dei menu** | La finestra occupa tutto lo schermo, senza bordi. Con un solo documento aperto la riga delle schede sparisce, per guadagnare spazio. |
| **Modo a schermo intero** | Solo l'immagine, su fondo nero. Il tasto destro sul tavolo offre tutti i menu. |

<p align="center">
  <img src="immagini/schermo-intero-con-menu.png" width="100%" alt="Schermo intero con barra dei menu">
  <br><em>Figura 10.1 — Il modo a schermo intero con barra dei menu, con l'avviso che indica come uscire.</em>
</p>

Si cambia modo da **Vista › Modo schermo**, dal **pulsante in fondo alla barra degli strumenti** (un clic passa al modo successivo, il tasto destro li elenca) o dalla tastiera:

| Tasto | Effetto |
|---|---|
| <kbd>F</kbd> | Modo successivo. |
| <kbd>Shift</kbd>+<kbd>F</kbd> | Modo precedente. |
| <kbd>Esc</kbd> | Torna al modo standard. |
| <kbd>Tab</kbd> | Mostra o nasconde barre e pannelli: nei modi con i menu lascia solo il documento, a schermo intero fa ricomparire tutto. |

A ogni cambio, un avviso in alto al centro dice in che modo si è e come uscirne. Il modo scelto viene ricordato al prossimo avvio.

> [!TIP]
> Anche il pulsante a doppia freccia accanto a riduci/ingrandisci/chiudi porta al modo a schermo intero con la barra dei menu: <kbd>Esc</kbd> riporta allo standard.

### 10.2 Il colore del tavolo

Il **tavolo** è lo spazio attorno all'immagine. Il suo colore si sceglie con il **tasto destro sul tavolo**, oppure da **Vista › Modo schermo › Colore del tavolo**:

| Colore | Note |
|---|---|
| **Predefinito** | Quello del tema (nero nel modo a schermo intero). |
| **Nero**, **Grigio scuro**, **Grigio medio**, **Grigio chiaro** | Colori fissi. |
| **Personale** | Il colore scelto con **Scegli colore personale…**. |

Ogni modo schermo ha il suo colore del tavolo, ricordato fra una sessione e l'altra.

<div style="page-break-after: always;"></div>

# Parte IV — Personalizzare ARPhoto

## 11. Lingua, tema e pannelli

### 11.1 La lingua

La lingua si sceglie da **Modifica › Preferenze › Lingua** (la spunta indica quella in uso) e cambia **subito**, senza riavviare: menu, finestre, pannelli e messaggi. Numeri e date seguono il formato della lingua scelta.

**Aggiungere una lingua.** Una lingua nuova è un semplice file di testo (JSON) nella cartella `Lingue` accanto a `ARPhoto.exe` (su Linux in `~/.local/share/ARPhoto/Lingue`):

1. **Aiuto › Esporta testi da tradurre** salva nella cartella `Lingue` un file con tutti i testi che mancano alla lingua (per esempio `en.da-tradurre.json`).
2. Si traducono i testi e si salva il file come `de.json` (il codice della lingua), con la riga `"_nome": "Deutsch"` per il nome nel menu.
3. Al prossimo avvio la lingua compare nel menu.

Un testo che manca nella lingua scelta si vede in italiano. Un file nella cartella `Lingue` può anche correggere una traduzione inclusa: ha la precedenza.

### 11.2 Il tema

**Vista › Tema chiaro / scuro**, o il pulsante in alto a destra nella barra del titolo, passa dal tema scuro a quello chiaro e viceversa.

### 11.3 Barre e pannelli

| Comando | Effetto |
|---|---|
| **Finestra › Opzioni** | Mostra o nasconde la barra delle opzioni. |
| **Finestra › Strumenti** | Mostra o nasconde la barra degli strumenti. |
| **Finestra › *nome del pannello*** | Mostra il pannello (la spunta indica quelli aperti). |
| **Finestra › Area di lavoro › Essenziali** / **Ripristina Essenziali** | Ritorna alla disposizione iniziale dei pannelli. |

### 11.4 Gli aggiornamenti

A ogni avvio ARPhoto guarda se è uscita una versione nuova. Se c'è, la **scarica in sottofondo** mentre lavori e mostra il pulsante **Aggiorna a…** in alto a destra, nella barra del titolo. Non si installa mai senza che tu lo chieda. Il pulsante, o **Aiuto › Aggiornamenti…**, apre la finestra con le novità, in italiano o, con ARPhoto in un'altra lingua, in inglese.

<p align="center">
  <img src="immagini/aggiornamenti.png" width="70%" alt="La finestra Aggiornamenti con una versione pronta">
  <br><em>Figura 11.1 — La finestra Aggiornamenti: la versione nuova è già scaricata.</em>
</p>

| Pulsante | Effetto |
|---|---|
| **Scarica** | Scarica la versione. La finestra si può chiudere: lo scaricamento continua. **Interrompi** lo ferma. |
| **Installa e riavvia** | Chiede delle modifiche non salvate, chiude ARPhoto, lo aggiorna e lo riapre con i file che erano aperti. |
| **Installa alla chiusura** | Continui a lavorare; la versione nuova prende il posto della vecchia quando chiudi ARPhoto. |
| **Salta questa versione** | Non la segnala più. La successiva sì. |
| **Controlla di nuovo** | Ripete il controllo. |
| **Apri la pagina** | Apre nel browser la pagina della versione, per scaricarla a mano. |

**All'avvio** sceglie che cosa fare da solo:

| Scelta | Effetto |
|---|---|
| **Scarica la versione nuova e avvisa** | La scelta iniziale. Ogni versione pesa circa 60 MB. |
| **Avvisa soltanto** | Segnala la versione nuova, ma la scarica solo se lo chiedi. |
| **Non controllare** | Nessun collegamento all'avvio. Il controllo si fa solo da **Aiuto › Aggiornamenti…**. |

**Se qualcosa non va.** Senza Internet ARPhoto si apre come sempre, senza avvisi. Un file scaricato male viene scartato. Con *Installa e riavvia*, se la versione nuova non riesce ad aprirsi, torna da sola quella di prima e un avviso lo dice. Con *Installa alla chiusura* questo controllo non c'è: fino al primo avvio riuscito la versione di prima resta accanto a quella nuova, con il nome `ARPhoto.exe.precedente`.

> [!NOTE]
> ARPhoto non può aggiornarsi da solo se la sua cartella è protetta (per esempio *Programmi*) o se è stato compilato dai sorgenti: in questi casi avvisa e apre la pagina. Se è aperta un'altra finestra dello stesso ARPhoto, prima va chiusa. Su Linux il file AppImage conserva il suo nome, anche se contiene il numero della versione vecchia.

> [!NOTE]
> **La tua riservatezza.** Il controllo legge l'elenco pubblico delle versioni su GitHub e non invia immagini, nomi di file o altri dati tuoi. Come per ogni sito, GitHub vede l'indirizzo Internet da cui arriva la richiesta e la versione di ARPhoto.

<div style="page-break-after: always;"></div>

## 12. La Roadmap delle funzioni

ARPhoto mostra in ogni momento a che punto è il suo sviluppo. **Aiuto › Roadmap funzioni** (o **Finestra › Roadmap funzioni**, o il collegamento nella Home) apre il pannello della Roadmap.

<p align="center">
  <img src="immagini/menu-aiuto.png" width="40%" alt="Il menu Aiuto">
  <br><em>Figura 12.1 — Il menu Aiuto: Home, Roadmap funzioni, Aggiornamenti, Esporta testi da tradurre, Informazioni su ARPhoto.</em>
</p>

<p align="center">
  <img src="immagini/roadmap.png" width="40%" alt="Il pannello Roadmap funzioni">
  <br><em>Figura 12.2 — Il pannello Roadmap funzioni, con l'avanzamento di ogni fase.</em>
</p>

- In cima, il **campo di ricerca** trova una funzione per nome.
- Sotto, il **riepilogo**: quante funzioni ci sono in tutto, quante sono completate, in quante fasi.
- Per ogni **fase**: il titolo, il numero di funzioni completate sul totale e una barra di avanzamento. Aprendo la fase si vede l'elenco delle sue funzioni, con il percorso nel menu e lo stato.

| Stato | Significato |
|---|---|
| **Da analizzare** | La funzione è in elenco, ma non ancora studiata. |
| **In sviluppo** | La funzione è in lavorazione. |
| **Completata** | La funzione è pronta e descritta in questo manuale. |

### 12.1 Le fasi

| Fase | Contenuto |
|---|---|
| 0 · Telaio e View principale | Finestra, menu, barre, strumenti, pannelli, schede, Home, multilingua. **Completata.** |
| 1 · Motore dei comandi ed estensioni | Scorciatoie personalizzabili, ricerca comandi, azioni, funzioni personali. |
| 2 · Documento e area di lavoro | Nuovo, Apri, Salva, zoom, righelli, griglia, guide, annulla/ripeti, Navigatore, Info. |
| 3 · Selezioni e trasformazioni | Selezioni, appunti, taglierina, trasformazioni, dimensione immagine. |
| 4 · Pittura e colore | Pennelli, gomma, secchiello, sfumature, pannelli del colore. |
| 5 · Livelli avanzati | Gruppi, fusione, maschere, stili, livelli di regolazione, oggetti avanzati. |
| 6 · Regolazioni e filtri | Regolazioni, istogramma, filtri, sviluppo RAW. |
| 7 · Ritocco e funzioni intelligenti | Timbro, correttivo, rimozione sfondo e selezione soggetto con modelli locali. |
| 8 · Testo, tracciati e forme | Testo, penna, forme e maschere vettoriali. |
| 9 · Formati, colore e stampa | PSD, TIFF, profili ICC, CMYK, Lab, 16/32 bit, esportazioni, stampa. |
| 10 · Automazione | Azioni, batch, script, riga di comando. |

<div style="page-break-after: always;"></div>

# Parte V — Modificare l'immagine

## 13. Annullare, ripetere e la Cronologia

Ogni operazione che cambia il documento diventa una riga della **cronologia**: si può annullare, ripetere, o tornare con un clic a qualsiasi punto del lavoro. La cronologia è di ogni documento, si vede nel pannello **Cronologia** e vive finché il documento resta aperto (non si salva nel file).

### 13.1 Annulla e Ripeti

| Comando | Tasti | Cosa fa |
|---|---|---|
| **Modifica › Annulla** *operazione* | <kbd>Ctrl</kbd>+<kbd>Z</kbd> | Torna allo stato prima dell'ultima operazione. Premuto più volte, continua a tornare indietro. Il menu dice cosa annulla: *Annulla Rotazione 180°*. |
| **Modifica › Ripeti** *operazione* | <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>Z</kbd> | Rifà l'operazione annullata, una alla volta. |
| **Modifica › Attiva/disattiva ultimo stato** | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>Z</kbd> | Salta fra lo stato attuale e quello in cui si era prima, avanti e indietro: utile per confrontare prima e dopo. |
| **Modifica › Passo indietro** / **Passo avanti** | — | Come Annulla e Ripeti (si trovano anche nel menu ☰ del pannello). |

Le voci sono spente quando non c'è niente da annullare o da ripetere. La barra di stato conferma ogni passo (*Annulla Rifletti quadro orizzontale*).

<p align="center">
  <img src="immagini/menu-modifica-annulla.png" width="45%" alt="Menu Modifica con Annulla">
  <br><em>Figura 13.1 — Il menu Modifica dopo un riflesso: Annulla porta il nome dell'operazione, Ripeti è spento.</em>
</p>

> [!TIP]
> **Annullare fino al file salvato toglie l'asterisco.** Se si torna esattamente allo stato in cui il documento è stato aperto o salvato, l'asterisco del titolo sparisce e alla chiusura ARPhoto non chiede di salvare.

> [!NOTE]
> Mentre si scrive in un campo (per esempio lo zoom nella barra di stato o il nome di un'istantanea), <kbd>Ctrl</kbd>+<kbd>Z</kbd> annulla ciò che si scrive, non il documento.

### 13.2 Il pannello Cronologia

Si apre con **Finestra › Cronologia** o dalla linguetta *Cronologia* sul bordo destro. Mostra la cronologia del documento attivo e cambia quando si passa a un'altra scheda.

<p align="center">
  <img src="immagini/cronologia.png" width="40%" alt="Pannello Cronologia">
  <br><em>Figura 13.2 — Il pannello Cronologia: due istantanee in cima, gli stati sotto, in fondo la memoria e i pulsanti.</em>
</p>

| Parte | Cosa contiene |
|---|---|
| **Istantanee** (in cima) | Momenti del documento tenuti da parte, con la miniatura. La prima, con il nome del documento, nasce da sola all'apertura. |
| **Stati** | Le operazioni fatte, dalla più vecchia: *Apri* (o *Nuovo*), poi una riga per operazione con la sua icona. La riga evidenziata è il punto in cui si trova il documento. |
| Stati **in corsivo** | Sono stati annullati: si possono riprendere con Ripeti o con un clic, ma la prossima operazione li cancella. |
| Casella a sinistra | La sorgente del pennello storia: arriva con la Fase 4, per ora è spenta. |
| **Piede** | Quanti stati ci sono, il limite e la memoria occupata, poi i pulsanti. |

Passando sopra una riga, il suggerimento dice a che ora è stata fatta e quanta memoria in più occupa.

**Con il mouse**

| Gesto | Effetto |
|---|---|
| Clic su uno stato o su un'istantanea | Il documento torna com'era lì. |
| Doppio clic su un'istantanea | Il nome diventa un campo: si scrive il nome nuovo, <kbd>Invio</kbd> conferma, <kbd>Esc</kbd> lascia quello di prima. |
| Tasto destro su una riga | La seleziona e apre il menu della riga (figura 13.3). |

**I pulsanti del piede**, da sinistra:

| Pulsante | Cosa fa |
|---|---|
| **Nuovo documento dallo stato** | Apre una scheda nuova con il documento com'è nella riga selezionata; prende il nome della riga e la sua cronologia comincia con *Duplica stato*. |
| **Nuova istantanea** (fotocamera) | Crea subito un'istantanea dello stato selezionato (*Istantanea 1*, *Istantanea 2*…). Con <kbd>Alt</kbd>+clic apre la finestra Nuova istantanea (§ 13.3). |
| **Elimina** (cestino) | Elimina la riga selezionata. Per uno stato, in una cronologia normale si eliminano anche quelli dopo; il primo stato non si elimina. |
| **☰** | Il menu del pannello: Passo avanti, Passo indietro, Nuova istantanea…, Elimina stato, Cancella cronologia, Nuovo documento dallo stato, Opzioni cronologia… |

<p align="center">
  <img src="immagini/cronologia-menu-riga.png" width="35%" alt="Menu della riga">
  <br><em>Figura 13.3 — Il menu del tasto destro su un'istantanea.</em>
</p>

**Cancella cronologia** lascia solo lo stato selezionato (le istantanee restano). Si può annullare con <kbd>Ctrl</kbd>+<kbd>Z</kbd> finché non si fa altro.

### 13.3 Le istantanee

Un'istantanea conserva il documento com'era in un momento, e non si perde mai per il limite degli stati: è il modo sicuro per tenere da parte una versione prima di provare qualcosa.

<p align="center">
  <img src="immagini/nuova-istantanea.png" width="45%" alt="Nuova istantanea">
  <br><em>Figura 13.4 — La finestra Nuova istantanea.</em>
</p>

| Campo | Scelte |
|---|---|
| **Nome** | Proposto *Istantanea N*, già selezionato: basta scrivere sopra. |
| **Da** | **Documento intero** (tutti i livelli così come sono), **Livelli uniti** (un solo livello con i livelli visibili uniti), **Livello attivo** (solo il livello su cui si lavora). |

La finestra si apre da **☰ › Nuova istantanea…**, dal tasto destro, con <kbd>Alt</kbd>+clic sulla fotocamera, oppure sempre col semplice clic se lo si sceglie nelle opzioni.

### 13.4 Opzioni cronologia

Dal menu ☰ del pannello, **Opzioni cronologia…**. Valgono per tutti i documenti, anche quelli già aperti, e vengono ricordate.

<p align="center">
  <img src="immagini/opzioni-cronologia.png" width="60%" alt="Opzioni cronologia">
  <br><em>Figura 13.5 — Le opzioni della cronologia.</em>
</p>

| Opzione | Effetto |
|---|---|
| **Crea automaticamente la prima istantanea** | All'apertura o alla creazione nasce l'istantanea con il nome del documento (acceso all'inizio). |
| **Crea automaticamente una nuova istantanea al salvataggio** | A ogni salvataggio un'istantanea con l'ora come nome. |
| **Consenti cronologia non lineare** | Tornando a uno stato precedente e facendo un'operazione nuova, gli stati dopo **restano** (in normale si cancellano): la nuova operazione va in fondo all'elenco. |
| **Mostra per impostazione predefinita la finestra Nuova istantanea** | Il clic sulla fotocamera apre la finestra; <kbd>Alt</kbd>+clic allora crea subito. |
| **Rendi annullabili le modifiche alla visibilità dei livelli** | Acceso (all'inizio), mostrare o nascondere un livello è uno stato e si annulla con <kbd>Ctrl</kbd>+<kbd>Z</kbd>. Spento, la visibilità cambia senza una riga nuova nella cronologia; il documento risulta comunque modificato. |
| **Stati della cronologia** | Quanti stati tenere per documento, da 1 a 1000 (50 all'inizio). Oltre, si perdono i più vecchi. |
| **Memoria massima (MB)** | Quanta memoria può usare la cronologia di un documento; 0 = automatica, un quarto della memoria del computer. Oltre, si perdono gli stati più vecchi. |

> [!NOTE]
> **Quanta memoria usa la cronologia.** Uno stato tiene in memoria solo i livelli che l'operazione ha cambiato: quelli rimasti uguali sono condivisi con gli altri stati. Una rotazione di una foto da 21 megapixel costa circa 80 MB, perché cambia tutti i pixel.

### 13.5 Eliminare la cronologia dalla memoria

**Modifica › Elimina dalla memoria › Cronologia** (o **Tutto**) libera la memoria di tutti i documenti aperti: a ognuno resta solo lo stato attuale, le istantanee restano. Prima ARPhoto chiede conferma e dice quanta memoria si libera, perché l'operazione **non si può annullare**.

<p align="center">
  <img src="immagini/elimina-cronologia.png" width="50%" alt="Conferma di Elimina dalla memoria">
  <br><em>Figura 13.6 — La domanda prima di eliminare la cronologia dalla memoria.</em>
</p>

Se un'operazione non trova memoria, il documento resta com'era e un avviso suggerisce proprio questo comando.

## 14. Ruotare e riflettere l'immagine

**Immagine › Rotazione immagine** gira o rispecchia tutto il quadro, con tutti i livelli. Ogni comando è uno stato della cronologia e si annulla con <kbd>Ctrl</kbd>+<kbd>Z</kbd>.

<p align="center">
  <img src="immagini/menu-rotazione.png" width="30%" alt="Menu Rotazione immagine">
  <br><em>Figura 14.1 — Il sottomenu Rotazione immagine.</em>
</p>

| Comando | Effetto | Nome nella cronologia |
|---|---|---|
| **180°** | Capovolge l'immagine. | *Rotazione 180°* |
| **90° in senso orario** | Gira a destra; larghezza e altezza si scambiano. | *Rotazione 90° orario* |
| **90° in senso antiorario** | Gira a sinistra; larghezza e altezza si scambiano. | *Rotazione 90° antiorario* |
| **Rifletti quadro orizzontale** | Specchio destra-sinistra. | *Rifletti quadro orizzontale* |
| **Rifletti quadro verticale** | Specchio alto-basso. | *Rifletti quadro verticale* |
| **Arbitraria…** | Rotazione di un angolo qualsiasi: arriva con la Fase 3. | — |

I pixel si spostano senza ricalcoli: l'immagine ruotata è identica a quella di partenza, pixel per pixel, e quattro rotazioni di 90° la riportano esattamente com'era. Lo zoom resta lo stesso e il documento torna al centro del tavolo. Le ombre girano con il disegno (§ 15.27).

## 15. I livelli

Un documento è una pila di **livelli**: quello in cima copre quelli sotto, e dove un livello è trasparente si vede ciò che gli sta dietro. Il pannello **Livelli** (**Finestra › Livelli**, <kbd>F7</kbd>) mostra la pila del documento in primo piano, dall'alto verso il basso.

### 15.1 Il pannello Livelli

<p align="center">
  <img src="immagini/livelli.png" width="40%" alt="Il pannello Livelli">
  <br><em>Figura 15.1 — Il pannello Livelli con cinque livelli: Sole è nascosto, Casa è quello attivo.</em>
</p>

Ogni riga ha, da sinistra:

| Elemento | Significato |
|---|---|
| **Occhio** | Il livello è visibile; con l'occhio barrato è nascosto e la riga è attenuata. |
| **Miniatura** | Il contenuto del livello; la scacchiera indica le parti trasparenti. Un quadratino di un colore, o con una sfumatura o un pattern, è un **livello di riempimento** (§§ 15.37–15.39); un simbolo è un **livello di regolazione** (§ 15.40). |
| **Nome** | Fermando il puntatore sul nome si leggono metodo di fusione, opacità, riempimento e memoria occupata. Con un doppio clic si cambia (§ 15.7). |
| **Freccia e rientro** | Il livello è **ritagliato**: si vede solo dov'è il livello sotto, che ha il nome sottolineato (§ 15.23). |
| **Cartella** | Al posto della miniatura, per un **gruppo** (§ 15.19). La freccia davanti lo apre e lo chiude. |
| **Colore dietro l'occhio** | L'etichetta scelta per riconoscere il livello; non cambia l'immagine (§ 15.14). |
| **Seconda miniatura** | La **maschera** del livello, con una piccola catena davanti (§ 15.21). |
| **Due quadrati sovrapposti** | Il livello ha opzioni di fusione avanzate; fermando il puntatore si legge quali (§ 15.24). |
| ***fx*** e freccia | Il livello ha degli effetti; la freccia ne mostra le righe (§ 15.25). |
| **Catena** a destra | Il livello è **collegato** a uno di quelli selezionati; attenuata se lo è il suo gruppo, rossa e spezzata se il collegamento è disattivato (§ 15.20). |
| **Lucchetto** | Il livello è bloccato: vuoto se solo in parte, pieno se del tutto. Fermando il puntatore si legge che cosa è bloccato; un clic lo sblocca (§ 15.12). Sullo *Sfondo* c'è sempre, e un clic lo trasforma in un livello (§ 15.8). |

In basso a sinistra il pannello dice quanti livelli ci sono, quanti sono visibili, quanti gruppi ci sono e, se non è uno solo, quanti sono selezionati. Con il filtro acceso dice invece quanti se ne vedono (*Filtro: 2 su 5*).

La prima riga in alto è il **filtro**, che sceglie quali livelli si vedono nell'elenco (§ 15.15). Sotto si cambiano il **metodo di fusione** (§ 15.17), l'**opacità** (§ 15.11), i **blocchi** (§ 15.12) e il **riempimento** (§ 15.18) dei livelli selezionati. Alcuni pulsanti in basso si vedono già ma sono **grigi**: si accendono quando la loro funzione viene realizzata. Fermandoci sopra il puntatore si legge in quale fase arrivano.

### 15.2 Scegliere i livelli su cui lavorare

Il **livello attivo** è quello su cui si lavora: ha la riga evidenziata e il nome in grassetto, e compare nel titolo del documento (tranne lo Sfondo). Sceglierlo non modifica il documento e non aggiunge stati alla cronologia. Se ne possono selezionare **più di uno**: i comandi valgono su tutti, e l'attivo è il più alto.

Sulla tastiera italiana i tasti <kbd>[</kbd> e <kbd>]</kbd> di queste scorciatoie sono <kbd>'</kbd> e <kbd>ì</kbd>, a destra dello <kbd>0</kbd>.

| Per | Fare |
|---|---|
| Scegliere un livello | Clic sulla sua riga |
| **Aggiungere o togliere** un livello dalla selezione | <kbd>Ctrl</kbd>+clic sulla sua riga |
| Selezionare **tutti quelli in mezzo** | Clic sul primo, <kbd>Shift</kbd>+clic sull'ultimo. Con un altro <kbd>Shift</kbd>+clic si cambia dove finisce; con <kbd>Ctrl</kbd>+<kbd>Shift</kbd> si aggiungono a quelli già selezionati |
| Aggiungere il livello sopra / sotto | <kbd>Shift</kbd>+<kbd>↑</kbd> / <kbd>Shift</kbd>+<kbd>↓</kbd> dopo un clic nell'elenco, oppure <kbd>Alt</kbd>+<kbd>Shift</kbd>+<kbd>]</kbd> / <kbd>Alt</kbd>+<kbd>Shift</kbd>+<kbd>[</kbd> |
| Selezionarli tutti | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>A</kbd>, o **Selezione › Tutti i livelli**: tutti tranne lo *Sfondo* |
| Non averne nessuno selezionato | Clic nello spazio vuoto sotto le righe, o **Selezione › Deseleziona livelli** |
| Livello sopra / sotto | <kbd>↑</kbd> / <kbd>↓</kbd> dopo un clic nell'elenco, oppure <kbd>Alt</kbd>+<kbd>]</kbd> / <kbd>Alt</kbd>+<kbd>[</kbd>. Dalla cima si ricomincia dal fondo, e viceversa |
| Livello in cima / in fondo | <kbd>Inizio</kbd> / <kbd>Fine</kbd> dopo un clic nell'elenco, oppure <kbd>Alt</kbd>+<kbd>.</kbd> / <kbd>Alt</kbd>+<kbd>,</kbd> |

<p align="center">
  <img src="immagini/livelli-selezionati.png" width="60%" alt="Due livelli selezionati nel pannello">
  <br><em>Figura 15.2 — Casa e Monti selezionati insieme con Ctrl+clic.</em>
</p>

**Con più livelli selezionati:**

| Comando | Cosa succede |
|---|---|
| Nuovo livello | Va sopra il più alto (con *sotto*, sotto il più basso). Senza selezione va in cima |
| Duplica, Copia nel documento, Ctrl+J | Le copie stanno insieme, nello stesso ordine, sopra il più alto, e restano selezionate (§ 15.6) |
| Disponi, righe trascinate | Si spostano insieme, nello stesso ordine, e restano uno accanto all'altro (§ 15.10) |
| Opacità | Prendono tutti lo stesso valore (§ 15.11) |
| Blocca | Il blocco vale per tutti; ognuno tiene gli altri suoi (§ 15.12) |
| Elimina | Li elimina tutti in una volta; la domanda dice quali sono (§ 15.9) |
| Colore del livello | Lo prendono tutti, tranne lo *Sfondo* (§ 15.14) |
| Collega livelli | Restano insieme quando si spostano; se sono già tutti collegati, li scollega (§ 15.20) |
| Unisci, Timbra | Diventano un livello solo, o vanno uniti in uno nuovo (§ 15.13) |
| Nascondi, Mostra, Mostra solo questi livelli | Valgono per tutti (§ 15.3) |
| Pulizia livelli | Con *Applica a: Livelli selezionati* guarda solo quelli (§ 15.16) |
| Rinomina, Sfondo da livello | Riguardano solo il più alto |
| Clic su una riga già selezionata | Resta selezionata solo quella; **trascinandola**, si trascinano tutte |
| Tasto destro su una riga selezionata | Il menu vale per tutti; su un'altra riga, solo per quella |

- L'occhio di una riga riguarda sempre solo quella riga; i colori nel suo menu, invece, tutti i livelli selezionati.
- Se i livelli selezionati hanno metodo o opacità diversi, il pannello mostra un trattino.
- Annullando un'operazione torna anche la selezione che c'era.
- Con il filtro acceso si scelgono solo i livelli che si vedono nell'elenco (§ 15.15).

### 15.3 Mostrare e nascondere i livelli

| Per | Fare |
|---|---|
| Nascondere o mostrare un livello | Clic sul suo occhio |
| Nascondere o mostrare più livelli insieme | Premere su un occhio e **trascinare** sugli altri: diventano tutti come il primo, in una sola operazione da annullare |
| Vedere **solo** un livello | <kbd>Alt</kbd>+clic sul suo occhio, o **Livello › Mostra solo questo livello** (con più livelli selezionati, *questi livelli*) |
| Vedere solo un livello ritagliato | Come sopra: resta visibile anche il livello che lo ritaglia, senza il quale non si vedrebbe |
| Far tornare gli altri com'erano | Di nuovo <kbd>Alt</kbd>+clic sullo stesso occhio: chi era già nascosto resta nascosto |
| Nascondere o mostrare i livelli selezionati | <kbd>Ctrl</kbd>+<kbd>,</kbd>, oppure **Livello › Nascondi livelli** e **Mostra livelli**. Se solo alcuni sono visibili, <kbd>Ctrl</kbd>+<kbd>,</kbd> prima li nasconde tutti |

Il clic sull'occhio non cambia il livello attivo. Un livello nascosto non compare nemmeno nei file a immagine unica (PNG, JPEG…); PSD e PSB lo conservano nascosto.

Con il **tasto destro sull'occhio** si apre un piccolo menu: nascondi o mostra questo livello, nascondi tutti gli altri (o falli tornare), e i **colori** per riconoscere i livelli (§ 15.14). Se la riga non è fra quelle selezionate, diventa quella selezionata.

<p align="center">
  <img src="immagini/livelli-menu-occhio.png" width="60%" alt="Menu del tasto destro sull'occhio">
  <br><em>Figura 15.3 — Il tasto destro sull'occhio, con Prato e Cielo selezionati: uno è verde e l'altro è blu, quindi i due colori hanno un trattino.</em>
</p>

Con il **tasto destro sulla riga**, o dal menu ☰ in basso a destra, si trovano tutte le operazioni sul livello: le voci grigie sono quelle ancora da realizzare.

### 15.4 Opzioni pannello

Dal menu ☰, **Opzioni pannello…**. Valgono per tutti i documenti e vengono ricordate.

<p align="center">
  <img src="immagini/opzioni-livelli.png" width="50%" alt="Opzioni pannello Livelli">
  <br><em>Figura 15.4 — Le opzioni del pannello Livelli.</em>
</p>

| Opzione | Effetto |
|---|---|
| **Dimensione miniature** | Nessuna, piccola (all'inizio), media, grande. Senza miniature le righe sono più basse e ce ne stanno di più. |
| **Contenuto miniature** | **Documento intero** (all'inizio): si vede dove sta il contenuto nel quadro. **Limiti del livello**: la miniatura ingrandisce la sola parte non trasparente, utile con i contenuti piccoli. |
| **Chiedi conferma prima di eliminare un livello** | Accesa all'inizio. Spenta, il cestino e il menu eliminano subito. |
| **Chiedi conferma prima di eliminare i livelli nascosti** | Lo stesso per *Livelli nascosti*. |
| **Chiedi conferma prima di unire l'immagine, se ci sono livelli nascosti** | Accesa all'inizio. Spenta, *Unisci immagine* elimina i livelli nascosti senza chiederlo (§ 15.13). |
| **Avvisa prima di trasformare gli effetti in livelli** | Accesa all'inizio. Spenta, *Crea livello* lavora subito (§ 15.35). |
| **Chiedi se applicare o eliminare una maschera** | Accesa all'inizio. Spenta, il cestino ripete l'ultima scelta (§ 15.21). |
| **Chiedi conferma prima di sostituire una maschera** | Accesa all'inizio. Spenta, una maschera trascinata su un livello che ne ha già una la sostituisce subito. |
| **Aggiungi "copia" ai livelli e ai gruppi copiati** | Accesa all'inizio. Spenta, le copie tengono il nome dell'originale (§ 15.6). |
| **Anteprima sul quadro durante il riordino dei livelli** | Accesa all'inizio: mentre si trascina una riga, l'immagine si vede già con il nuovo ordine. Spenta, cambia solo al rilascio; conviene con immagini enormi (§ 15.10). |
| **Usa maschere predefinite sui livelli di riempimento** | Accesa all'inizio: un riempimento nasce con una maschera bianca. Spenta, senza (§ 15.37). |
| **Espandi i nuovi effetti** | Accesa all'inizio: le righe di un effetto nuovo si aprono da sole. Spenta, restano chiuse (§ 15.25). |
| **Mostra i segni delle maschere di livello** | Arriva più avanti. |

### 15.5 Nuovo livello

**Livello › Nuovo › Livello…** (<kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd>) aggiunge un livello accanto a quello attivo e lo rende attivo.

| Per | Fare |
|---|---|
| Scegliere tutte le opzioni | <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd>, il menu ☰ del pannello, o <kbd>Alt</kbd>+clic sul pulsante **+** |
| Un livello vuoto subito, sopra quelli selezionati | Clic sul pulsante **+**, o <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd> |
| Un livello vuoto **sotto** quelli selezionati | <kbd>Ctrl</kbd>+clic sul pulsante **+** (con <kbd>Alt</kbd> si apre anche la finestra) |

<p align="center">
  <img src="immagini/nuovo-livello.png" width="70%" alt="La finestra Nuovo livello">
  <br><em>Figura 15.5 — La finestra Nuovo livello.</em>
</p>

| Opzione | Effetto |
|---|---|
| **Nome** | Proposto *Livello N*, con il numero dopo il più alto già usato. |
| **Colore** | L'etichetta nel pannello: nessuna, rosso, arancione, giallo, verde, verde acqua, blu, indaco, magenta, fucsia, viola, grigio. |
| **Usa il livello sotto per creare una maschera di ritaglio** | Il livello si vede solo dov'è quello sotto. |
| **Metodo** | Come i suoi colori si mescolano con quelli sotto (27 metodi, qui sotto). |
| **Opacità** | Da 0 a 100%, con il cursore o scrivendo il numero. |
| **Riempi con il colore neutro** | Invece che vuoto, il livello nasce pieno del colore che con quel metodo non cambia niente: bianco, nero o grigio 50%. È spenta con i metodi che non ne hanno uno. |
| **Posizione** | Sopra o sotto i livelli selezionati. Sotto lo *Sfondo* non ci può essere niente. |

**La maschera di ritaglio.** Uno o più livelli ritagliati prendono la forma del primo livello non ritagliato sotto di loro: se quello si nasconde, spariscono anche loro. Un livello nuovo messo in mezzo a un gruppo così diventa ritagliato anche lui. Per ritagliare o liberare livelli che ci sono già: § 15.23.

<p align="center">
  <img src="immagini/livelli-ritaglio.png" width="60%" alt="Livelli ritagliati nel pannello">
  <br><em>Figura 15.6 — Neve e Sole sono ritagliati su Monti, che ha il nome sottolineato.</em>
</p>

### 15.6 Duplicare i livelli

| Per | Fare |
|---|---|
| Duplicare subito i livelli selezionati | <kbd>Ctrl</kbd>+<kbd>J</kbd> (**Livello › Nuovo › Livello tramite copia**) |
| Duplicare subito un livello qualsiasi | **Trascinare** la sua riga sul pulsante **+** del pannello, che diventa azzurro |
| Mettere una copia in un punto preciso della pila | Trascinare la riga fra le altre con <kbd>Alt</kbd> premuto (§ 15.10) |
| Scegliere nome e documento di destinazione | **Livello › Duplica livello…**, il menu ☰, il tasto destro sulla riga, o trascinare la riga sul **+** rilasciandola con <kbd>Alt</kbd> premuto |
| Copiare i livelli selezionati in un altro documento | **Livello › Copia livelli nel documento…**: la stessa finestra, già pronta sull'ultimo documento scelto |

<p align="center">
  <img src="immagini/duplica-livello.png" width="65%" alt="La finestra Duplica livello">
  <br><em>Figura 15.7 — La finestra Duplica livello, con un documento di destinazione più piccolo.</em>
</p>

| Opzione | Effetto |
|---|---|
| **Come** | Il nome della copia. Nello stesso documento è proposto con *copia* e il primo numero libero: *Livello 1 copia*, *Livello 1 copia 2*… In un altro documento il nome resta quello. |
| **Documento** | Uno dei documenti aperti, con le sue misure, o **Nuovo documento**: ne nasce uno grande come quello di partenza, con solo quel livello. |
| **Nome del documento** | Solo per un documento nuovo. Lasciato vuoto prende il prossimo *Senza titolo*. |
| **Tavola da disegno** | Arriva con le tavole da disegno; per ora c'è solo il quadro. |
| **Posizione** | Solo se le misure dei due documenti sono diverse. **Stesse coordinate**: stessa distanza dall'angolo in alto a sinistra. **Al centro**: l'immagine va in mezzo al quadro. |
| **Mostra poi il documento di destinazione** | Dopo la copia passa a quella scheda. Un documento nuovo si apre sempre in primo piano. |

- **Con più livelli selezionati** la finestra dice quanti e quali sono, e **Come** è grigio: ogni copia prende il nome del suo livello. Le copie stanno insieme sopra il più alto; quelle dei livelli nascosti restano nascoste. Trascinando sul **+** una riga selezionata si duplicano tutte. Un livello ritagliato resta tale se si copia anche il livello che lo ritaglia.
- La copia va subito sopra l'originale, o sopra i livelli selezionati dell'altro documento, e diventa il livello attivo. Tiene opacità, metodo, ritaglio, etichetta e blocchi (con <kbd>Ctrl</kbd>+<kbd>J</kbd> su un livello solo nasce invece sbloccata); se l'originale era nascosto, la copia di un livello solo è visibile.
- I pixel non si ridimensionano, anche con risoluzioni diverse. In un documento più piccolo **quello che esce dai bordi viene tagliato**: la finestra lo avvisa.
- Dello *Sfondo* si ottiene un livello normale; in un documento nuovo resta *Sfondo*.
- Duplicando un livello che ne ritaglia altri, questi restano ritagliati, sulla copia: l'immagine non perde il ritaglio.
- Per non aggiungere *copia* al nome si spegne l'opzione in **Opzioni pannello…** (§ 15.4).
- Si annulla con <kbd>Ctrl</kbd>+<kbd>Z</kbd> nel documento che ha ricevuto la copia.

### 15.7 Rinominare i livelli

| Per | Fare |
|---|---|
| Rinominare un livello qualsiasi | **Doppio clic sul suo nome** nel pannello |
| Rinominare il livello attivo | <kbd>F2</kbd>, **Livello › Rinomina livello…**, il menu ☰ o il tasto destro sulla riga. Se il pannello è chiuso si apre |

Il nome diventa un campo, già selezionato: si scrive quello nuovo.

<p align="center">
  <img src="immagini/rinomina-livello.png" width="60%" alt="Il nome di un livello mentre si cambia">
  <br><em>Figura 15.8 — Il nome si cambia nella riga del livello.</em>
</p>

| Tasto o gesto | Effetto |
|---|---|
| <kbd>Invio</kbd>, o un clic altrove | Conferma |
| <kbd>Esc</kbd> | Lascia il nome di prima |
| <kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd> | Conferma e passa al nome del livello sotto / sopra, per rinominarne molti di seguito; dal fondo si ricomincia dalla cima, e viceversa |
| <kbd>Ctrl</kbd>+<kbd>Z</kbd> | Mentre si scrive annulla le lettere; dopo, annulla la rinomina |

- Due livelli possono avere lo stesso nome. Un nome vuoto non vale: resta quello di prima. Gli spazi all'inizio e alla fine si tolgono.
- Se mentre si scrive si dà un altro comando (Salva, Duplica, Chiudi…), il nome si conferma prima: non si perde.
- Lo *Sfondo* non si rinomina: va prima trasformato in un livello, con un doppio clic sulla sua riga (§ 15.8).

### 15.8 Lo Sfondo: da livello e a livello

Lo *Sfondo* è un livello speciale: sta in fondo alla pila, non ha trasparenza, nome, metodo o opacità da cambiare. Un documento ne ha al massimo uno, e può anche non averlo.

**Trasformare lo Sfondo in un livello**

| Per | Fare |
|---|---|
| Scegliere nome, colore, metodo e opacità | **Doppio clic sulla riga** dello *Sfondo*, **Livello › Nuovo › Livello da sfondo…**, o la prima voce del tasto destro sulla riga |
| Farlo subito, senza finestra | **Clic sul lucchetto**, o <kbd>Alt</kbd>+doppio clic sulla riga |

<p align="center">
  <img src="immagini/livello-da-sfondo.png" width="70%" alt="La finestra Livello da sfondo">
  <br><em>Figura 15.9 — La finestra Livello da sfondo.</em>
</p>

- Il nome proposto è *Livello 0*, o il primo numero libero. Le opzioni sono quelle di Nuovo livello (§ 15.5); il ritaglio è grigio, perché sotto non c'è niente su cui ritagliarlo.
- L'immagine non cambia, se si lasciano metodo *Normale* e opacità 100%. Se lo *Sfondo* era nascosto, il livello è visibile.
- Dal menu funziona anche se il livello attivo è un altro: il livello nato dallo *Sfondo* diventa quello attivo.

**Trasformare un livello nello Sfondo**

**Livello › Nuovo › Sfondo da livello** trasforma il livello attivo (con più selezionati, il più alto) e lo porta in fondo alla pila. La voce è grigia se il documento ha già uno *Sfondo*.

- **Le parti trasparenti diventano bianche**; la barra di stato lo ricorda. Il colore di sfondo da usare al posto del bianco si potrà scegliere quando arriveranno i colori degli strumenti (fase 4).
- Opacità, riempimento e metodo di fusione si applicano su quel bianco, poi tornano al 100% e *Normale*. L'etichetta colorata si toglie e un livello nascosto diventa visibile.
- Perde i suoi blocchi e prende quelli fissi dello *Sfondo*. Nell'altro senso, il livello nato dallo *Sfondo* è sbloccato (§ 15.12).
- Se il livello era ritagliato si libera, e si vede per intero. Se ne ritagliava altri, questi scendono con lui e restano ritagliati.

Tutte e due si annullano con <kbd>Ctrl</kbd>+<kbd>Z</kbd>.

### 15.9 Eliminare i livelli

| Per | Fare |
|---|---|
| Eliminare i livelli selezionati, con una conferma | Clic sul **cestino** del pannello, **Livello › Elimina › Livello**, il menu ☰ o il tasto destro sulla riga |
| Eliminarli **senza conferma** | <kbd>Canc</kbd> o <kbd>Backspace</kbd>, oppure <kbd>Alt</kbd>+clic sul cestino |
| Eliminare un altro livello, senza cambiare la selezione | **Trascinare** la sua riga sul cestino, che diventa rosso (rilasciandola fra le altre righe cambia invece posto, § 15.10). Se la riga è fra quelle selezionate, si eliminano tutte |
| Eliminare tutti i livelli che non si vedono | **Livello › Elimina › Livelli nascosti**, o il menu ☰: la domanda dice quali sono |

<p align="center">
  <img src="immagini/livelli-cestino.png" width="60%" alt="Una riga trascinata sul cestino">
  <br><em>Figura 15.10 — Sole trascinato sul cestino.</em>
</p>

<p align="center">
  <img src="immagini/elimina-livelli.png" width="50%" alt="La conferma di Elimina livelli nascosti">
  <br><em>Figura 15.11 — La conferma, con i nomi dei livelli che spariranno.</em>
</p>

- **Non chiedere più** spegne la domanda (una per il livello, una per i nascosti); si riaccende da **Opzioni pannello…** (§ 15.4).
- Dopo, il livello attivo è quello subito sotto (con più livelli eliminati, sotto il più alto di loro); se era in fondo alla pila, quello sopra.
- Eliminando un livello che ne **ritaglia** altri, questi restano e non sono più ritagliati. Se invece è nascosto e si usa *Livelli nascosti*, vanno via anche loro: non si vedevano.
- Un livello con il blocco **Tutto** non si elimina, e ferma anche gli altri selezionati con lui: la barra di stato dice quale va sbloccato (§ 15.12).
- Per un **gruppo** la domanda chiede se eliminare anche il contenuto, e non si può spegnere (§ 15.19).
- Si può eliminare anche lo *Sfondo*. L'**unico** livello di un documento no, né tutti insieme, e nemmeno i nascosti se sono nascosti tutti: in questi casi i comandi sono grigi.
- Si annulla con <kbd>Ctrl</kbd>+<kbd>Z</kbd>, come ogni altra operazione.

### 15.10 Cambiare l'ordine dei livelli

Un livello copre quelli sotto di lui nell'elenco. Per cambiare l'ordine si trascinano le righe o si usa **Livello › Disponi**.

**Trascinando le righe**

<p align="center">
  <img src="immagini/livelli-riordino.png" width="95%" alt="Una riga trascinata nel pannello, con il quadro in anteprima">
  <br><em>Figura 15.12 — Sole trascinato subito sopra Monti: la linea azzurra rientrata dice che ne prenderà la forma, come Neve, e il quadro lo mostra già.</em>
</p>

| Per | Fare |
|---|---|
| Spostare un livello | Trascinare la sua riga: una **linea azzurra** mostra dove andrà, un riquadro accanto al puntatore dice che cosa si sta spostando |
| Spostare più livelli | Selezionarli e trascinare una delle loro righe. Trascinando una riga non selezionata si sposta solo quella, che diventa la selezionata |
| Metterci una **copia** e lasciare l'originale dov'è | Tenere premuto <kbd>Alt</kbd>: nel riquadro compare un **+**. Si può premere o lasciare anche a metà trascinamento |
| Arrivare a una riga che non si vede | Avvicinarsi al bordo dell'elenco, che scorre da solo |
| Rinunciare | <kbd>Esc</kbd>, o rilasciare fuori dall'elenco |

Se la linea è **rientrata**, il livello diventerà ritagliato. Se non compare, in quel punto non cambierebbe niente.

**Dal menu Disponi**

<p align="center">
  <img src="immagini/menu-disponi.png" width="60%" alt="Il menu Livello, Disponi">
  <br><em>Figura 15.13 — Livello › Disponi.</em>
</p>

| Comando | Tasti | Effetto |
|---|---|---|
| **Porta in primo piano** | <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>]</kbd> | In cima alla pila |
| **Porta avanti** | <kbd>Ctrl</kbd>+<kbd>]</kbd> | Sopra il livello che sta subito sopra |
| **Porta indietro** | <kbd>Ctrl</kbd>+<kbd>[</kbd> | Sotto il livello che sta subito sotto |
| **Porta in fondo** | <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>[</kbd> | In fondo, ma sopra lo *Sfondo* |
| **Inverti** | — | I livelli selezionati si scambiano i posti: il più alto va al posto del più basso, e così via. Ne servono almeno due |

Sulla tastiera italiana <kbd>[</kbd> e <kbd>]</kbd> sono <kbd>'</kbd> e <kbd>ì</kbd>.

- **Con più livelli selezionati** il gruppo si muove insieme e nel suo ordine. Se erano sparsi si riuniscono; *Porta avanti* parte dal più alto, *Porta indietro* dal più basso. *Inverti* invece non li riunisce.
- **Lo Sfondo** resta in fondo e niente può andare sotto di lui: rilasciando un livello lì sotto, si mette subito sopra. Per spostarlo va prima trasformato in un livello (§ 15.8). Con <kbd>Alt</kbd> se ne può trascinare una copia, che è un livello normale.
- **I livelli ritagliati.** Un livello messo in mezzo a un gruppo di ritaglio ne entra a far parte; uno portato fuori torna libero. Spostando il livello che ne ritaglia altri, questi restano dove sono e si liberano: per tenerli insieme si selezionano tutti.
- Le voci che non cambierebbero niente sono grigie; usando i tasti, la barra di stato dice perché (per esempio *I livelli selezionati sono già in cima*).
- L'anteprima sul quadro si spegne in **Opzioni pannello…** (§ 15.4).
- Si annulla con <kbd>Ctrl</kbd>+<kbd>Z</kbd>: tutto lo spostamento è una sola operazione.

### 15.11 L'opacità dei livelli

L'**opacità** dice quanto un livello copre quelli sotto: al 100% li nasconde, allo 0% non si vede. Si cambia in alto nel pannello Livelli, o con i tasti numerici, e vale per **tutti i livelli selezionati**.

<p align="center">
  <img src="immagini/livelli-opacita.png" width="95%" alt="Il cursore dell'opacità nel pannello Livelli, con il quadro in anteprima">
  <br><em>Figura 15.14 — Casa al 60%: mentre si muove il cursore il quadro mostra già il risultato.</em>
</p>

**Nel pannello**

| Con | Fare |
|---|---|
| Il **campo** | Scrivere un numero da 0 a 100 (il % non serve) e premere <kbd>Invio</kbd>, o fare clic altrove. Un clic sull'etichetta *Opacità* porta nel campo con il numero già selezionato |
| Le **frecce**, nel campo | <kbd>↑</kbd> / <kbd>↓</kbd> di 1 alla volta, con <kbd>Shift</kbd> di 10 |
| La **rotellina** | Di 1 alla volta (con <kbd>Shift</kbd> di 10), solo se si sta scrivendo nel campo o sul cursore aperto: passandoci sopra per caso non cambia niente |
| L'**etichetta** *Opacità* | Trascinarla a destra o a sinistra. Con <kbd>Shift</kbd> va dieci volte più veloce, con <kbd>Alt</kbd> dieci volte più piano |
| Il **cursore** | Clic sulla freccia accanto al campo, poi trascinarlo o usare le frecce e <kbd>Pag↑</kbd> / <kbd>Pag↓</kbd>. <kbd>Invio</kbd> o un clic fuori lo chiudono e confermano |

Mentre si prova, il quadro mostra già il risultato. <kbd>Esc</kbd> rinuncia e torna al valore di prima, anche a metà trascinamento.

**Con i tasti numerici**

Fuori dai campi di testo, con i numeri in alto o con il tastierino:

| Tasti | Opacità |
|---|---|
| Una cifra, da <kbd>1</kbd> a <kbd>9</kbd> | Le decine: <kbd>5</kbd> è 50% |
| <kbd>0</kbd> | 100% |
| Due cifre veloci | Il numero intero: <kbd>2</kbd> <kbd>5</kbd> è 25%, <kbd>0</kbd> <kbd>5</kbd> è 5% |
| <kbd>0</kbd> <kbd>0</kbd> | 0% |

Con gli strumenti di pittura (Pennello, Timbro, Pennello storia, Gomma, Sfumatura, Sfoca, Scherma e quelli dei loro gruppi) i numeri sono riservati allo strumento: la barra di stato lo ricorda, e l'opacità del livello si cambia dal pannello.

**Da sapere**

- **Più livelli con opacità diverse:** il campo mostra un trattino. Il valore nuovo vale per tutti; frecce, etichetta e cursore partono da quello del livello più alto.
- **I livelli nascosti** cambiano come gli altri, anche se non si vede.
- **Lo Sfondo** è sempre opaco: se è selezionato solo lui, il campo è grigio. Per renderlo trasparente va prima trasformato in un livello (§ 15.8). Selezionato con altri livelli, cambiano solo gli altri.
- **I livelli con il blocco *Tutto*** tengono la loro opacità (§ 15.12): se sono bloccati tutti il campo è grigio, altrimenti cambiano gli altri e la barra di stato dice quanti sono rimasti com'erano.
- **I numeri fuori misura** si fermano al limite più vicino, i decimali si arrotondano, un testo che non è un numero non cambia niente. La barra di stato lo dice.
- **Nella Cronologia** le modifiche fatte dal pannello una dopo l'altra sugli stessi livelli occupano una riga sola, *Opacità livello*: <kbd>Ctrl</kbd>+<kbd>Z</kbd> torna a com'era prima della serie. Ogni numero dato da tastiera ha invece la sua riga. Dopo un salvataggio si comincia sempre una riga nuova.
- <kbd>Ctrl</kbd>+<kbd>Z</kbd> mentre si è nel campo toglie il valore che si sta scrivendo; se non c'è niente in sospeso, annulla l'ultima operazione del documento.

### 15.12 Bloccare i livelli

Un **blocco** protegge un livello dalle modifiche fatte per sbaglio. Si mette con i pulsanti accanto a *Blocca*, in alto nel pannello Livelli, e vale per **tutti i livelli selezionati**.

<p align="center">
  <img src="immagini/livelli-blocchi.png" width="60%" alt="I pulsanti Blocca e i lucchetti sulle righe">
  <br><em>Figura 15.15 — Prato e Monti hanno la posizione bloccata; la trasparenza solo uno dei due, e il pulsante ha soltanto il bordo. Cielo è bloccato del tutto.</em>
</p>

**I cinque blocchi**, nell'ordine dei pulsanti:

| Blocco | Che cosa protegge |
|---|---|
| **Trasparenza** | Le parti trasparenti: si potrà dipingere solo dove c'è già qualcosa |
| **Immagine** | Tutti i pixel: non si potranno dipingere, cancellare o filtrare, e già ora nessun livello si unisce dentro di lui (§ 15.13). Comprende la trasparenza |
| **Posizione** | Il posto sul quadro: il livello non si potrà spostare o trasformare |
| **Annidamento automatico** | Il livello non passerà da solo dentro o fuori da una tavola da disegno o da una cornice |
| **Tutto** | I quattro qui sopra; in più il livello **non si elimina**, **non cambia opacità** e **non si unisce** a quello sotto |

> [!NOTE]
> Pennelli, spostamento e tavole da disegno arrivano con le prossime fasi. I primi quattro blocchi si possono già mettere, restano nel documento e si salvano in PSD e PSB; il loro effetto completo si vedrà quando ci saranno quegli strumenti. **Tutto** funziona già.

**Mettere e togliere i blocchi**

| Per | Fare |
|---|---|
| Accendere o spegnere un blocco | Clic sul suo pulsante |
| Bloccare tutto, o togliere *Tutto* | L'ultimo pulsante, **Livello › Blocca tutto** o <kbd>Ctrl</kbd>+<kbd>/</kbd> |
| Sceglierne più di uno insieme | **Livello › Blocca livelli…**, il menu ☰ o il tasto destro sulla riga |
| Togliere tutti i blocchi, e poi rimetterli | <kbd>/</kbd>, o **Livello › Blocca o sblocca**: la prima volta li toglie, la seconda rimette gli ultimi tolti (all'inizio la trasparenza) |
| Sbloccare un livello, anche non selezionato | Clic sul **lucchetto** della sua riga |

Sulla tastiera italiana <kbd>/</kbd> è la barra del tastierino numerico; per *Blocca tutto* va bene anche <kbd>Ctrl</kbd>+<kbd>ù</kbd>.

- Un pulsante **azzurro** è acceso. Con il solo **bordo** azzurro il blocco c'è soltanto in alcuni dei livelli selezionati: un clic lo dà a tutti. Ognuno tiene gli altri blocchi che aveva.
- Con *Tutto* acceso gli altri pulsanti sono grigi, perché sono già compresi. Quelli scelti prima non si perdono: tolto *Tutto*, tornano. Allo stesso modo *Immagine* rende grigia la *Trasparenza*.
- Il lucchetto della riga è **vuoto** con un blocco parziale, **pieno** con *Tutto*.

**La finestra Blocca livelli**

<p align="center">
  <img src="immagini/blocca-livelli.png" width="45%" alt="La finestra Blocca livelli">
  <br><em>Figura 15.16 — La finestra Blocca livelli con due livelli selezionati.</em>
</p>

Ha una casella per ogni blocco e cambia tutto in una sola operazione. Un **trattino** dice che quel blocco c'è solo in alcuni livelli: se non si tocca, ognuno resta com'è.

**Che cosa resta permesso**

Un blocco, *Tutto* compreso, non impedisce di rinominare un livello, nasconderlo, duplicarlo, cambiargli posto nella pila, trasformarlo nello *Sfondo*, unirlo con *Unisci livelli*, *Unisci visibili* o *Unisci immagine*, né di ruotare o riflettere tutta l'immagine.

**Da sapere**

- **Lo Sfondo** ha blocchi fissi (trasparenza, posizione e annidamento). Se è selezionato solo lui i pulsanti sono grigi; insieme ad altri livelli, i blocchi vanno agli altri.
- **Un livello di riempimento** non ha pixel da proteggere: *Trasparenza* e *Immagine* per lui sono grigi (§ 15.37).
- **Le copie** hanno i blocchi dell'originale. Fa eccezione <kbd>Ctrl</kbd>+<kbd>J</kbd> su un livello solo, che dà una copia sbloccata, pronta da modificare.
- Ogni cambio è una riga della Cronologia (*Blocca livello* o *Sblocca livello*) e si annulla con <kbd>Ctrl</kbd>+<kbd>Z</kbd>.

### 15.13 Unire e timbrare i livelli

**Unire** trasforma più livelli in uno solo. **Timbrare** fa lo stesso su una copia: il risultato va in un livello e gli originali restano. I comandi sono nel menu **Livello**, nel menu ☰ del pannello e nel tasto destro sulla riga.

<p align="center">
  <img src="immagini/livelli-menu-unisci.png" width="60%" alt="Le voci per unire e timbrare i livelli">
  <br><em>Figura 15.17 — Le voci del menu con più livelli selezionati: la prima dice Unisci livelli.</em>
</p>

| Comando | Tasti | Che cosa unisce |
|---|---|---|
| **Unisci sotto** | <kbd>Ctrl</kbd>+<kbd>E</kbd> | Il livello selezionato con quello subito sotto |
| **Unisci livelli** | <kbd>Ctrl</kbd>+<kbd>E</kbd> | I livelli selezionati, anche se non sono vicini |
| **Unisci maschera di ritaglio** | <kbd>Ctrl</kbd>+<kbd>E</kbd> | Il livello selezionato e quelli ritagliati su di lui |
| **Unisci visibili** | <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>E</kbd> | Tutti i livelli che si vedono; quelli nascosti restano |
| **Unisci immagine** | — | Tutto il documento, in un solo *Sfondo* |
| **Timbra sotto**, **Timbra livelli**, **Timbra maschera di ritaglio** | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>E</kbd> | Come i primi tre, ma gli originali restano |
| **Timbra visibili** | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>Shift</kbd>+<kbd>E</kbd> | Come Unisci visibili, ma gli originali restano |

I primi tre sono **una voce sola**, che cambia nome secondo i livelli selezionati; lo stesso vale per i loro timbri.

> [!TIP]
> Con <kbd>Alt</kbd> premuto mentre si fa clic su una voce *Unisci*, il comando diventa *Timbra*.

**Che cosa resta dopo l'unione**

<p align="center">
  <img src="immagini/livelli-uniti.png" width="60%" alt="Il pannello dopo Unisci livelli">
  <br><em>Figura 15.18 — Sole, Monti e Prato uniti: il livello prende il nome e il posto del più alto, Prato.</em>
</p>

| Comando | Il livello che resta |
|---|---|
| **Unisci sotto** | Quello sotto, con il suo nome, metodo di fusione, etichetta, blocchi ed effetti. Opacità e riempimento passano nei pixel e tornano al 100% (con degli effetti il riempimento resta); se il livello unito era ritagliato su di lui, resta com'è. Se ha una maschera, si chiede se applicarla (§ 15.21). Non può essere un livello di riempimento (§ 15.37) |
| **Unisci maschera di ritaglio** | Quello che ritagliava, con tutte le sue proprietà |
| **Unisci livelli** | Uno nuovo con il nome e il posto del più alto: metodo *Normale*, 100%, senza etichetta né blocchi. Se fra i selezionati c'è lo *Sfondo* visibile, si unisce tutto lì |
| **Unisci visibili** | Uno con il nome, l'etichetta e il posto del livello attivo, in *Normale* e senza blocchi. Se lo *Sfondo* è visibile, si unisce tutto lì |
| **Unisci immagine** | Lo *Sfondo*. Le parti trasparenti diventano bianche |

> [!IMPORTANT]
> Con **Unisci livelli** e **Unisci maschera di ritaglio** i livelli nascosti che ne fanno parte spariscono. Con **Unisci immagine** spariscono tutti quelli nascosti: ARPhoto prima lo chiede e ne dice i nomi. <kbd>Ctrl</kbd>+<kbd>Z</kbd> li fa tornare.

<p align="center">
  <img src="immagini/unisci-immagine.png" width="50%" alt="La domanda di Unisci immagine">
  <br><em>Figura 15.19 — La domanda di Unisci immagine quando ci sono livelli nascosti. Con Non chiedere più si spegne; si riaccende da Opzioni pannello (§ 15.4).</em>
</p>

**Dove va il timbro**

<p align="center">
  <img src="immagini/livelli-timbra.png" width="60%" alt="Il pannello dopo Timbra visibili">
  <br><em>Figura 15.20 — Timbra visibili: Livello 1 contiene tutta l'immagine, i cinque livelli sono ancora lì.</em>
</p>

| Comando | Dove finisce il risultato |
|---|---|
| **Timbra sotto** | Dentro il livello sotto. Quello selezionato resta |
| **Timbra maschera di ritaglio** | Dentro il livello che ritaglia. I ritagliati restano |
| **Timbra livelli** | In un livello nuovo sopra il più alto, con il suo nome e *(unito)*. Se lo *Sfondo* visibile è fra i selezionati, dentro lo *Sfondo* |
| **Timbra visibili** | In un livello nuovo sopra quello attivo, con la sua etichetta; senza selezione, in cima. Se il livello attivo è **vuoto** e senza i blocchi *Trasparenza*, *Immagine* o *Tutto*, dentro di lui |

Un livello nuovo non si mette mai in mezzo a una maschera di ritaglio: va sopra tutto il gruppo, così l'immagine non cambia.

**Quando non si può**

La voce è grigia; provando con i tasti, la barra di stato dice perché.

| Comando | Che cosa serve |
|---|---|
| **Unisci sotto** | Tutti e due i livelli visibili. Quello selezionato senza il blocco *Tutto*, quello sotto senza *Immagine* né *Tutto*. Se quello sotto è ritagliato, deve esserlo anche quello selezionato |
| **Unisci livelli** | Almeno uno visibile. Un livello e quelli ritagliati su di lui vanno selezionati tutti insieme; si possono anche unire solo alcuni ritagliati, se sono sullo stesso livello. I blocchi non contano |
| **Unisci visibili**, **Timbra visibili** | Almeno due livelli visibili, e quello attivo fra loro. I blocchi non contano |
| **Unisci immagine** | Che non ci sia già soltanto lo *Sfondo* |

**Da sapere**

- Ogni unione o timbro è una riga della Cronologia e si annulla con <kbd>Ctrl</kbd>+<kbd>Z</kbd>.
- Con **Unisci visibili** un livello nascosto, ritagliato su uno che è stato unito, torna libero.
- Un livello ritagliato su uno nascosto non si vede, quindi non conta fra i visibili.
- Con un gruppo selezionato la prima voce diventa **Unisci gruppo** (§ 15.19).

### 15.14 Il colore dei livelli

Un colore dietro l'occhio aiuta a riconoscere i livelli, o a segnare quelli che vanno insieme. È solo un'etichetta: l'immagine non cambia.

<p align="center">
  <img src="immagini/livelli-colori.png" width="60%" alt="Il pannello Livelli con le etichette colorate">
  <br><em>Figura 15.21 — Casa in rosso, Prato e Monti in verde, Sole e Cielo in blu.</em>
</p>

| Dove | Come |
|---|---|
| **Occhio** di una riga | Tasto destro, poi il colore |
| **Riga** di un livello | Tasto destro › **Colore del livello** |
| Menu **☰** del pannello | **Colore del livello** |
| Menu **Livello** | **Colore del livello** |
| Livello nuovo | Il campo *Colore* della finestra Nuovo livello (§ 15.5) |

I colori sono undici: rosso, arancione, giallo, verde, verde acqua, blu, indaco, magenta, fucsia, viola e grigio. **Nessun colore** toglie l'etichetta.

| Segno nel menu | Significato |
|---|---|
| **Spunta** | Tutti i livelli selezionati hanno quel colore |
| **Trattino** | Lo ha solo qualcuno di loro |

- Il colore va a **tutti i livelli selezionati**, in una sola operazione. Con il tasto destro su una riga non selezionata, si seleziona quella e il colore va solo a lei.
- Lo *Sfondo* non ha un colore: da solo le voci sono grigie, insieme ad altri livelli il colore va agli altri.
- Si può cambiare anche su un livello nascosto o bloccato, *Tutto* compreso.
- Nella Cronologia la riga dice quale colore è stato scelto (*Colore livello: Rosso*) e si annulla con <kbd>Ctrl</kbd>+<kbd>Z</kbd>. Scegliere il colore che c'è già non aggiunge niente.
- Fermando il puntatore sul nome del livello si legge anche il colore.
- PSD e PSB conservano i colori.

### 15.15 Filtrare i livelli

Quando la pila è lunga, il filtro lascia nell'elenco solo i livelli che servono. **L'immagine non cambia**: gli altri livelli ci sono ancora, sono solo tolti dall'elenco.

<p align="center">
  <img src="immagini/livelli-filtro.png" width="60%" alt="Il pannello Livelli con il filtro per colore">
  <br><em>Figura 15.22 — Solo i livelli con l'etichetta verde. L'imbuto acceso e il riepilogo in basso dicono che il filtro lavora.</em>
</p>

Nella prima riga del pannello ci sono, da sinistra: il **criterio**, i suoi controlli e l'**interruttore** (l'imbuto).

<p align="center">
  <img src="immagini/livelli-filtro-criteri.png" width="40%" alt="L'elenco dei criteri del filtro">
  <br><em>Figura 15.23 — I criteri. Quelli grigi arrivano con le loro funzioni.</em>
</p>

| Criterio | Si vedono |
|---|---|
| **Tipo** | I livelli del tipo scelto con i pulsanti; se ne può accendere più di uno. Oggi ci sono i livelli di pixel e, con un pulsante solo, quelli di riempimento (§ 15.37) e di regolazione (§ 15.40): testo, forma e oggetto avanzato sono grigi |
| **Nome** | I livelli che nel nome hanno **tutte le parole** scritte, in qualunque ordine, anche solo in parte e senza badare a maiuscole e accenti. L'elenco cambia mentre si scrive |
| **Metodo** | I livelli con un metodo di fusione (§ 15.17) |
| **Attributo** | I livelli che hanno una caratteristica, o che non l'hanno |
| **Colore** | I livelli con un'etichetta (§ 15.14); *Nessuno*: quelli senza |
| **Selezionati** | I livelli selezionati nel momento in cui si sceglie la voce, come *Isola livelli* |
| **Gruppo** | I gruppi, con i loro livelli (§ 15.19) |
| **Effetto** | I livelli con l'effetto scelto, anche se è nascosto (§ 15.25) |
| **Oggetto avanzato**, **Tavola** | Arrivano con gli oggetti avanzati e le tavole da disegno |

**Gli attributi:**

<p align="center">
  <img src="immagini/livelli-filtro-attributi.png" width="40%" alt="L'elenco degli attributi">
  <br><em>Figura 15.24 — Gli attributi e, sotto la riga, i loro contrari.</em>
</p>

| Attributo | Significato |
|---|---|
| **Visibile** / Non visibile | L'occhio acceso o spento |
| **Bloccato** / Non bloccato | Con almeno un blocco; lo *Sfondo* è sempre bloccato |
| **Vuoto** / Non vuoto | Senza nemmeno un pixel; per eliminarli tutti insieme c'è *Pulizia livelli* (§ 15.16) |
| **Ritagliato** / Non ritagliato | Ritagliato sul livello sotto (§ 15.23) |
| **Collegato** / Non collegato | Collegato ad altri livelli, anche se il collegamento è disattivato (§ 15.20) |
| **Maschera di livello** / Senza maschera di livello | Con una maschera, anche disattivata (§ 15.21) |
| **Fusione avanzata** / Senza fusione avanzata | Con almeno un'opzione di fusione avanzata cambiata (§ 15.24) |
| **Effetti** / Senza effetti | Con almeno un effetto, anche nascosto (§ 15.25) |
| Maschera vettoriale | Grigia, con il suo contrario: arriva con quella funzione |

**Accendere, spegnere, cercare:**

| Per | Fare |
|---|---|
| Rivedere tutti i livelli senza perdere le scelte | Clic sull'**imbuto**; un altro clic rimette il filtro com'era |
| Cercare un livello per nome | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>Shift</kbd>+<kbd>F</kbd>, o **Selezione › Trova livelli**: il campo è vuoto e pronto per scrivere |
| Dal nome alle righe | <kbd>Invio</kbd> o <kbd>↓</kbd> |
| Svuotare il campo del nome | <kbd>Esc</kbd>, o la crocetta; un altro <kbd>Esc</kbd> esce dal campo |
| Vedere solo i livelli selezionati | **Selezione › Isola livelli**, anche nel menu ☰ e con il tasto destro su una riga. La voce prende una spunta; sceglierla di nuovo fa tornare tutti |
| Togliere la riga del filtro dal pannello | Menu ☰ › **Opzioni filtro › Nascondi**; con *Mostra* torna. Vale per tutti i documenti e viene ricordata |

Se non corrisponde nessun livello, il pannello lo dice e propone **Mostra tutti i livelli**.

**Lavorare con il filtro acceso:**

- **Un livello che esce dall'elenco non è più selezionato**, e la barra di stato lo dice: così un comando non tocca livelli che non vedi. Succede cambiando filtro, ma anche se è il livello a cambiare: per esempio un livello nuovo, senza etichetta, mentre si filtra per colore.
- <kbd>Shift</kbd>+clic, le frecce, le scorciatoie che cambiano il livello e *Tutti i livelli* passano solo da quelli che si vedono.
- *Porta avanti*, *Porta indietro* e *Unisci sotto* guardano invece la **pila intera**: il livello sopra o sotto può essere uno che non si vede nell'elenco.
- Trascinando una riga **verso l'alto**, il livello va subito sotto la riga che ha sopra; **verso il basso**, subito sopra la riga che ha sotto. Conta quando in mezzo ci sono livelli fuori dall'elenco.
- Con *Isola livelli* l'insieme resta quello: scegliere un'altra riga non lo cambia. I livelli nuovi e le copie si aggiungono.

> [!NOTE]
> Ogni documento ha il suo filtro, che vale finché resta aperto e non si salva nel file. Nascondere la riga non spegne il filtro: lo ricorda il riepilogo in basso.

### 15.16 Pulire i livelli

Dopo un po' di lavoro la pila si riempie di livelli vuoti e di *Livello 12*, *Livello 12 copia*. **Pulizia livelli** elimina i vuoti e dà agli altri un nome che dice che cosa contengono. Prima di cambiare qualcosa mostra l'**elenco completo**, da correggere come si vuole.

Si apre in tre modi: con la **scopa** in fondo al pannello, dal menu **☰** e con il **tasto destro** su un livello. Se nel documento c'è solo lo *Sfondo* non c'è niente da pulire, e i comandi sono grigi.

<p align="center">
  <img src="immagini/pulizia-livelli.png" width="75%" alt="La finestra Pulizia livelli">
  <br><em>Figura 15.25 — Due livelli vuoti da eliminare e cinque nomi nuovi, proposti guardando il contenuto.</em>
</p>

| Opzione | Effetto |
|---|---|
| **Elimina i livelli vuoti** | Toglie i livelli senza nemmeno un pixel, anche se sono nascosti, ritagliati o hanno un nome scelto da te |
| **Rinomina i livelli** | Dà un nome secondo il contenuto |
| **Nomi** | *Colore e forma* è il modo disponibile. *Soggetto riconosciuto* (per esempio *Gatto*) è grigio: arriva con la selezione del soggetto |
| **Applica a: Intero documento** | Guarda tutti i livelli, ma rinomina **solo quelli con un nome automatico** (*Livello 3*, *Livello 3 copia*). I nomi scelti da te restano |
| **Applica a: Livelli selezionati** | Guarda solo quelli selezionati, e rinomina **anche quelli con un nome tuo**. Senza livelli selezionati la voce è grigia |

**L'elenco** *Che cosa cambia* si rifà a ogni scelta. In ogni riga:

- la **casella** decide se quel livello fa parte della pulizia: toglila per lasciarlo com'è;
- la miniatura mostra solo la parte che contiene qualcosa;
- il **nome nuovo** si può riscrivere. Se si lascia vuoto vale quello proposto.

**Applica** (o <kbd>Invio</kbd>) fa tutto in **una sola operazione**: un <kbd>Ctrl</kbd>+<kbd>Z</kbd> riporta livelli e nomi di prima. La barra di stato dice quanti livelli sono stati eliminati e quanti rinominati. Le scelte si ricordano per la volta dopo.

<p align="center">
  <img src="immagini/livelli-puliti.png" width="60%" alt="Il pannello Livelli dopo la pulizia">
  <br><em>Figura 15.26 — Lo stesso documento dopo la pulizia.</em>
</p>

**Come nascono i nomi:**

| Contenuto | Esempi |
|---|---|
| Forme semplici | *Cerchio giallo*, *Quadrato rosso*, *Rettangolo verde*, *Triangolo marrone*, *Contorno blu*, *Tratto nero* |
| Tinte e sfumature | *Riempimento bianco*, *Gradiente azzurro*, *Alone nero* |
| Disegni di altra forma | *Disegno viola*, *Disegno multicolore* |
| Fotografie e illustrazioni | *Immagine a colori*, *Immagine in bianco e nero*, *Immagine scontornata* |

Due livelli non prendono lo stesso nome: se si somigliano si aggiunge **dove si trovano** (*Cerchio giallo in alto a destra*) e, se non basta, un numero. I nomi sono nella lingua dell'interfaccia. Tutto avviene nel computer: ARPhoto non invia l'immagine a nessuno.

**Da sapere:**

- **Un blocco protegge il livello**, anche se è solo parziale (§ 15.12): non si elimina e non si rinomina. Sotto l'elenco si legge quanti sono.
- Se sono **tutti vuoti** ne resta uno, il più alto: un documento ha sempre almeno un livello.
- Un livello **ritagliato** su uno vuoto non si vede. Eliminato il vuoto, torna libero e **si vede**: quando succede la finestra lo dice prima.
- Con il filtro acceso (§ 15.15) la pulizia guarda anche i livelli fuori dall'elenco del pannello.
- Restano selezionati i livelli che lo erano. Se sono stati eliminati tutti, si seleziona quello che stava subito sotto.

### 15.17 I metodi di fusione

<p align="center">
  <img src="immagini/metodi-fusione.png" width="60%" alt="L'elenco dei metodi di fusione">
  <br><em>Figura 15.27 — I metodi di fusione, in sei gruppi.</em>
</p>

| Gruppo | Metodi | Colore neutro |
|---|---|---|
| Copre | **Normale**; **Dissolvi** (le parti semitrasparenti diventano puntini) | — |
| Scurisce | **Scurisci**, **Moltiplica**, **Colore brucia**, **Lineare brucia**, **Colore più scuro** | bianco |
| Schiarisce | **Schiarisci**, **Scolora**, **Colore scherma**, **Lineare scherma (Aggiungi)**, **Colore più chiaro** | nero |
| Contrasta | **Sovrapponi**, **Luce soffusa**, **Luce intensa**, **Luce vivida**, **Luce lineare**, **Luce puntiforme**; **Miscela dura** (senza neutro) | grigio 50% |
| Confronta | **Differenza**, **Esclusione**, **Sottrai**; **Dividi** (neutro bianco) | nero |
| Prende una componente | **Tonalità**, **Saturazione**, **Colore**, **Luminosità** | — |

**Cambiare il metodo dal pannello**

L'elenco in alto nel pannello Livelli dà il metodo a **tutti i livelli selezionati**.

<p align="center">
  <img src="immagini/livelli-metodi.png" width="95%" alt="L'elenco dei metodi aperto nel pannello Livelli, con il quadro in anteprima">
  <br><em>Figura 15.28 — Con l'elenco aperto su Moltiplica il quadro mostra già Monti moltiplicato; il documento non è ancora cambiato.</em>
</p>

| Per | Fare |
|---|---|
| Provare un metodo | Aprire l'elenco e passare sulle voci con il puntatore, o con <kbd>↑</kbd> / <kbd>↓</kbd>: il quadro lo mostra subito |
| Sceglierlo | Clic sulla voce, o <kbd>Invio</kbd> |
| Rinunciare | <kbd>Esc</kbd>, o un clic fuori: tutto torna com'era |
| Passare al metodo dopo o prima | <kbd>Shift</kbd>+<kbd>più</kbd> / <kbd>Shift</kbd>+<kbd>meno</kbd>: dall'ultimo si torna al primo |
| Sceglierne uno preciso | <kbd>Shift</kbd>+<kbd>Alt</kbd> e una lettera, dalla tabella qui sotto |

Fermando il puntatore su una voce si legge che cosa fa quel metodo e con che tasti si sceglie.

| Metodo | <kbd>Shift</kbd>+<kbd>Alt</kbd>+ | Metodo | <kbd>Shift</kbd>+<kbd>Alt</kbd>+ | Metodo | <kbd>Shift</kbd>+<kbd>Alt</kbd>+ | Metodo | <kbd>Shift</kbd>+<kbd>Alt</kbd>+ |
|---|---|---|---|---|---|---|---|
| Normale | <kbd>N</kbd> | Dissolvi | <kbd>I</kbd> | Scurisci | <kbd>K</kbd> | Moltiplica | <kbd>M</kbd> |
| Colore brucia | <kbd>B</kbd> | Lineare brucia | <kbd>A</kbd> | Schiarisci | <kbd>G</kbd> | Scolora | <kbd>S</kbd> |
| Colore scherma | <kbd>D</kbd> | Lineare scherma | <kbd>W</kbd> | Sovrapponi | <kbd>O</kbd> | Luce soffusa | <kbd>F</kbd> |
| Luce intensa | <kbd>H</kbd> | Luce vivida | <kbd>V</kbd> | Luce lineare | <kbd>J</kbd> | Luce puntiforme | <kbd>Z</kbd> |
| Miscela dura | <kbd>L</kbd> | Differenza | <kbd>E</kbd> | Esclusione | <kbd>X</kbd> | Tonalità | <kbd>U</kbd> |
| Saturazione | <kbd>T</kbd> | Colore | <kbd>C</kbd> | Luminosità | <kbd>Y</kbd> | Attraversa (solo gruppi) | <kbd>P</kbd> |

*Colore più scuro*, *Colore più chiaro*, *Sottrai* e *Dividi* non hanno una lettera.

**Da sapere**

- **Con metodi diversi** fra i livelli selezionati l'elenco mostra un trattino: quello scelto vale per tutti. <kbd>Shift</kbd>+<kbd>più</kbd> e <kbd>Shift</kbd>+<kbd>meno</kbd> partono dal livello più alto.
- **Lo Sfondo** è sempre *Normale*, e i livelli con il blocco *Tutto* tengono il loro metodo: gli altri cambiano, e la barra di stato dice quanti sono rimasti com'erano. Se non può cambiare nessuno l'elenco è grigio.
- **I livelli nascosti** cambiano come gli altri, anche se non si vede.
- **Con gli strumenti di pittura** i tasti sono riservati allo strumento; il metodo del livello si cambia dal pannello.
- <kbd>Shift</kbd>+<kbd>più</kbd> e <kbd>Shift</kbd>+<kbd>meno</kbd> premuti di seguito occupano una riga sola nella Cronologia.

In PSD e PSB si salvano anche metodo, riempimento, ritaglio, blocchi e colore dell'etichetta; nei formati a immagine unica il risultato è quello che si vede.

### 15.18 Il riempimento

Il **riempimento** (*Riemp.*), sotto l'opacità, dice quanto si vede il **contenuto** del livello, da 0 a 100. Si cambia come l'opacità (§ 15.11): campo, frecce, rotellina, etichetta da trascinare e cursore, con il quadro che mostra subito il risultato.

<p align="center">
  <img src="immagini/livelli-riempimento.png" width="95%" alt="Il cursore del riempimento nel pannello Livelli, con il quadro in anteprima">
  <br><em>Figura 15.29 — Monti in Luce lineare con il riempimento al 41%.</em>
</p>

**Che differenza c'è con l'opacità**

- Con otto metodi, **Colore brucia**, **Lineare brucia**, **Colore scherma**, **Lineare scherma**, **Luce vivida**, **Luce lineare**, **Miscela dura** e **Differenza**, il riempimento ammorbidisce l'effetto invece di sfumare il risultato, e l'immagine è diversa da quella che si ha con la stessa opacità.
- Con tutti gli altri metodi fa lo stesso dell'opacità, tranne che per gli effetti (§ 15.25): il riempimento non li tocca, l'opacità sì.
- I due valori si combinano: opacità 50% e riempimento 50%, in *Normale*, danno 25%.

**Con i tasti:** <kbd>Shift</kbd> e i numeri, con le stesse regole dell'opacità: <kbd>Shift</kbd>+<kbd>5</kbd> è 50%, <kbd>Shift</kbd>+<kbd>0</kbd> è 100%, due cifre veloci danno il numero intero. Valgono i numeri in alto sulla tastiera: con <kbd>Shift</kbd> il tastierino numerico fa altro.

**Da sapere**

- Livelli nascosti, *Sfondo*, blocco *Tutto*, valori diversi, numeri fuori misura e righe della Cronologia (*Riempimento livello*) seguono le regole dell'opacità.
- Con la **foratura** il riempimento decide quanto si vede attraverso il buco (§ 15.24).
- Un livello duplicato tiene il suo riempimento. **Unisci sotto** lo fa entrare nei pixel e lo riporta al 100%, così l'immagine non cambia.

### 15.19 I gruppi

Un **gruppo** è una cartella che contiene livelli e altri gruppi. Serve a tenere in ordine la pila e a lavorare su più livelli insieme: spostare, nascondere, bloccare o rendere trasparente il gruppo vale per tutto ciò che contiene.

<p align="center">
  <img src="immagini/livelli-gruppi.png" width="60%" alt="Il pannello Livelli con un gruppo che ne contiene un altro">
  <br><em>Figura 15.30 — Il gruppo Primo piano, con dentro Prato e il gruppo Edifici. Il contenuto è rientrato; il colore dato al gruppo va anche a ciò che contiene.</em>
</p>

**Creare un gruppo**

| Per | Fare |
|---|---|
| Un gruppo vuoto | Clic sulla **cartella** in fondo al pannello; con <kbd>Alt</kbd> si apre la finestra delle opzioni |
| Un gruppo vuoto, scegliendo le opzioni | **Livello › Nuovo › Gruppo…**, il menu ☰ o il tasto destro |
| Raggruppare i livelli selezionati | <kbd>Ctrl</kbd>+<kbd>G</kbd>, o **Livello › Raggruppa livelli** |
| Raggrupparli scegliendo le opzioni | **Livello › Nuovo › Gruppo da livelli…** |
| Raggrupparli con il mouse | **Trascinare** le righe sulla cartella in fondo al pannello; con <kbd>Alt</kbd> si scelgono le opzioni |

<p align="center">
  <img src="immagini/gruppo-da-livelli.png" width="75%" alt="La finestra Gruppo da livelli">
  <br><em>Figura 15.31 — Le opzioni di un gruppo: nome, colore, metodo e opacità.</em>
</p>

I livelli raggruppati vanno al posto del più alto, nel loro ordine, anche se erano sparsi. Lo *Sfondo* non può stare in un gruppo: prima va trasformato in un livello (§ 15.8).

**Aprire e chiudere**

| Per | Fare |
|---|---|
| Aprire o chiudere un gruppo | Clic sulla **freccia** davanti alla cartella, o <kbd>→</kbd> / <kbd>←</kbd> con il gruppo selezionato |
| Anche i gruppi che contiene | <kbd>Alt</kbd>+clic sulla freccia |
| Tutti i gruppi allo stesso livello | <kbd>Ctrl</kbd>+clic sulla freccia |
| Tutti i gruppi del documento | Menu ☰: **Espandi tutti i gruppi**, **Comprimi tutti i gruppi** |

Aprire e chiudere non cambia l'immagine e non occupa righe nella Cronologia. Un livello nuovo va **dentro** il gruppo selezionato se è aperto, **sopra** se è chiuso; dentro un gruppo prende il suo colore.

**Mettere e togliere livelli**

<p align="center">
  <img src="immagini/livelli-gruppo-trascina.png" width="60%" alt="Un livello trascinato su un gruppo">
  <br><em>Figura 15.32 — Monti trascinato sul gruppo Primo piano, che si evidenzia: rilasciandolo va dentro, in cima.</em>
</p>

- **Al centro della riga** di un gruppo il livello va dentro, in cima. **Fra due righe** va dove indica la linea, che parte più a destra quando il posto è dentro un gruppo.
- Per farlo **uscire**, si trascina fra due righe fuori dal gruppo.
- Con <kbd>Alt</kbd> si trascina una copia. Un gruppo si sposta e si copia con tutto il contenuto.

**Separare, unire, eliminare**

| Comando | Effetto |
|---|---|
| **Livello › Separa livelli**, <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>G</kbd> | Toglie il gruppo selezionato e lascia il contenuto al suo posto |
| **Unisci gruppo**, <kbd>Ctrl</kbd>+<kbd>E</kbd> | Fa del gruppo un livello solo, con il suo nome. Il gruppo deve essere visibile |
| **Timbra gruppo**, <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>E</kbd> | Mette il risultato in un livello nuovo, sopra il gruppo, che resta |
| **Elimina gruppo** | Chiede che cosa eliminare; con <kbd>Canc</kbd> o <kbd>Alt</kbd>+clic sul cestino va via tutto, senza domanda |

<p align="center">
  <img src="immagini/elimina-gruppo.png" width="55%" alt="La domanda di Elimina gruppo">
  <br><em>Figura 15.33 — Con Solo il gruppo i livelli restano al suo posto.</em>
</p>

**Il metodo Attraversa**

Un gruppo nuovo ha il metodo **Attraversa** (<kbd>Shift</kbd>+<kbd>Alt</kbd>+<kbd>P</kbd>), che è solo dei gruppi: i livelli si mescolano con quelli sotto come se il gruppo non ci fosse. Con qualunque altro metodo, *Normale* compreso, il gruppo si compone prima da solo e poi si mescola con il resto: un livello in *Moltiplica* dentro il gruppo, per esempio, non scurisce più ciò che sta sotto il gruppo.

**Da sapere**

- **L'occhio** del gruppo nasconde tutto il contenuto; ogni livello tiene il suo occhio per quando il gruppo torna visibile.
- **I blocchi** di un gruppo sono due: *annidamento* e *Tutto*. *Tutto* blocca anche il contenuto, che mostra un lucchetto attenuato: si sblocca dalla riga del gruppo.
- **L'opacità** e il **riempimento** del gruppo valgono per l'insieme.
- Si può **ritagliare** un livello su un gruppo: ne prende la forma (§ 15.23). Un gruppo invece non si può ritagliare.
- Il filtro (§ 15.15) con il criterio **Gruppo** mostra i gruppi con i loro livelli; con gli altri criteri si vedono solo i livelli trovati.
- **Pulizia livelli** (§ 15.16) elimina anche i gruppi vuoti, o che resterebbero vuoti.
- In **PSD** e **PSB** i gruppi si salvano con nome, metodo, opacità, blocchi, colore e stato aperto o chiuso.

### 15.20 I livelli collegati

Due o più livelli **collegati** restano insieme quando si spostano o si trasformano, anche se non sono vicini nella pila o stanno in gruppi diversi. A differenza di un gruppo, il collegamento non cambia l'ordine dei livelli e non aggiunge righe al pannello.

<p align="center">
  <img src="immagini/livelli-collegati.png" width="60%" alt="Il pannello Livelli con quattro righe che mostrano la catena">
  <br><em>Figura 15.34 — Sole è collegato al gruppo Primo piano, e il contenuto del gruppo ha la catena attenuata. Monti ha il collegamento disattivato.</em>
</p>

> [!NOTE]
> Lo strumento Sposta e le trasformazioni arrivano con la fase 3: fino ad allora i collegamenti si creano, si usano per selezionare e filtrare i livelli e si salvano in PSD e PSB, ma non c'è ancora niente che sposti i livelli.

| Per | Fare |
|---|---|
| Collegare i livelli selezionati | Clic sulla **catena** in fondo al pannello, o **Livello › Collega livelli**; servono almeno due livelli |
| Scollegarli | Lo stesso pulsante, che ora dice *Scollega*, o **Livello › Scollega livelli** |
| Aggiungere un livello a un collegamento | Selezionarlo insieme a uno già collegato, poi **Collega livelli** |
| Togliere un solo livello | Selezionare solo quello, poi **Scollega livelli**: gli altri restano collegati |
| Selezionare tutti i livelli collegati | **Livello › Seleziona livelli collegati**, o <kbd>Alt</kbd>+clic sulla catena di una riga |
| Escludere un livello per un po' | <kbd>Shift</kbd>+clic sulla sua catena, o **Disattiva collegamento** nel menu ☰; di nuovo, si riattiva |
| Vedere solo i livelli collegati | Il filtro **Attributo › Collegato** (§ 15.15) |

Collega, Seleziona e Disattiva sono anche nel menu del tasto destro sulla riga.

**La catena sulle righe.** Si vede quando è selezionato uno dei livelli collegati, su tutte le righe del collegamento. Fermandoci sopra il puntatore si leggono i nomi degli altri livelli.

| Catena | Significato |
|---|---|
| Normale | Il livello è collegato a quello selezionato |
| Attenuata | È collegato il **gruppo** che contiene il livello: si agisce dalla riga del gruppo |
| Rossa e spezzata | Il collegamento è **disattivato**: il livello non segue gli altri e gli altri non seguono lui, e *Seleziona livelli collegati* lo salta |

**Da sapere**

- Si possono collegare anche lo *Sfondo*, i gruppi, i livelli nascosti e quelli bloccati.
- Se fra i livelli selezionati ce ne sono di già collegati ad altri, i collegamenti diventano **uno solo**. Se lo sono già tutti, il comando li scollega.
- Un livello che resta senza compagni, perché gli altri sono stati eliminati, uniti o scollegati, perde il collegamento.
- Il collegamento **non** riguarda opacità, metodo, colore, blocchi, visibilità e posto nella pila.
- **Duplicando** un livello solo, la copia entra nello stesso collegamento. Duplicandone più di uno, o un gruppo, le copie sono collegate solo fra loro, come lo erano gli originali; così anche in un altro documento.
- **Unendo** i livelli resta il collegamento di quello che riceve gli altri. *Unisci immagine* e *Sfondo da livello* lo tolgono.
- Se il filtro nasconde qualcuno dei livelli collegati, *Seleziona livelli collegati* prende solo quelli che si vedono e la barra di stato dice quanti ne mancano.
- Collegare, scollegare e disattivare si annullano con <kbd>Ctrl</kbd>+<kbd>Z</kbd>. In **PSD** e **PSB** i collegamenti si salvano, anche disattivati.

### 15.21 Le maschere di livello

Una **maschera** nasconde una parte del livello senza cancellarla. È un'immagine in grigi grande come il quadro: dove è **bianca** il livello si vede, dove è **nera** è nascosto, con i grigi è semitrasparente. I pixel restano intatti: tolta la maschera, il livello è di nuovo come prima.

<p align="center">
  <img src="immagini/livelli-maschera.png" width="60%" alt="Il pannello Livelli con due maschere">
  <br><em>Figura 15.35 — Monti ha una maschera, quella su cui si lavora (bordo azzurro). Quella di Sole è disattivata.</em>
</p>

> [!NOTE]
> Dipingere sulla maschera arriva con i pennelli (fase 4), crearla da una selezione con le selezioni (fase 3). Oggi si creano maschere bianche, nere o dalla trasparenza del livello; il pannello Proprietà le sfuma, le attenua e le inverte (§ 15.22).

**Creare una maschera** — **Livello › Maschera di livello**, o il pulsante in fondo al pannello:

| Voce | Pulsante | Risultato |
|---|---|---|
| **Mostra tutto** | Clic | Tutta bianca: l'immagine non cambia |
| **Nascondi tutto** | <kbd>Alt</kbd>+clic | Tutta nera: il livello non si vede più |
| **Da trasparenza** | — | La trasparenza del livello diventa la maschera, e i pixel diventano opachi |
| Mostra selezione, Nascondi selezione | — | Arrivano con la fase 3 |

Vale per tutti i livelli selezionati che non ne hanno già una, gruppi compresi: la maschera di un gruppo nasconde quello che contiene. Lo *Sfondo* non può averne: aggiungendola diventa un livello, *Livello 0*. *Da trasparenza* non vale per i gruppi, per lo *Sfondo* e per i livelli senza parti trasparenti.

**Il livello o la sua maschera.** Con una maschera la riga ha due miniature. Un clic sceglie su quale delle due si lavora: il bordo azzurro la segna e il titolo del documento lo dice (*Maschera di livello/8*). Anche da tastiera: <kbd>Ctrl</kbd>+<kbd>\</kbd> la maschera, <kbd>Ctrl</kbd>+<kbd>2</kbd> i pixel.

| Sulla miniatura della maschera | Effetto |
|---|---|
| Clic | Si lavora sulla maschera |
| <kbd>Shift</kbd>+clic | La **disattiva** o la riattiva: con la croce rossa non nasconde niente |
| <kbd>Alt</kbd>+clic | Il quadro mostra **solo la maschera**, in grigi; di nuovo, torna l'immagine |
| <kbd>Alt</kbd>+<kbd>Shift</kbd>+clic, o <kbd>\</kbd> | **Sovrapposizione**: un colore copre dove la maschera nasconde |
| Clic sulla **catena** fra le due miniature | Scollega o collega: una maschera scollegata resterà ferma quando il livello si sposta (fase 3) |
| Trascinarla su un altro livello | La **sposta**; con <kbd>Alt</kbd> la **copia**, con <kbd>Shift</kbd> arriva **invertita**, anche insieme. Se quel livello ne ha già una, prima si chiede |
| Trascinarla sul cestino | La elimina o la applica |
| Tasto destro | Tutti i comandi della maschera |

<p align="center">
  <img src="immagini/livelli-maschera-vista.png" width="100%" alt="La maschera in sovrapposizione rossa sul quadro">
  <br><em>Figura 15.36 — La sovrapposizione: il rosso copre dove la maschera di Monti nasconde.</em>
</p>

Queste due viste non cambiano il documento e non si salvano. Finiscono scegliendo un altro livello, i pixel o un occhio; passando alla maschera di un altro livello, restano su quella. Finché il quadro mostra solo la maschera, metodo, opacità e riempimento sono grigi. Colore e opacità della sovrapposizione (rosso, 50%) si scelgono con **Opzioni maschera…**, dal tasto destro o dal menu Livello.

**Togliere una maschera**

<p align="center">
  <img src="immagini/elimina-maschera.png" width="50%" alt="La domanda quando si toglie una maschera">
  <br><em>Figura 15.37 — Il cestino, con la maschera scelta, chiede che cosa fare.</em>
</p>

| Comando | Effetto |
|---|---|
| **Applica** | Cancella dai pixel quello che la maschera nasconde, anche se era disattivata. Non per i gruppi e i livelli di riempimento, che non hanno pixel |
| **Elimina** | Toglie la maschera e il livello si vede per intero |

Con la maschera scelta il **cestino** lo chiede; <kbd>Canc</kbd> e <kbd>Alt</kbd>+clic sul cestino la eliminano subito. Accendendo *Non chiedere più* il cestino ripete la stessa scelta: la domanda si riaccende nelle Opzioni pannello (§ 15.4).

**Da sapere**

- Il blocco **Tutto** impedisce di aggiungere, togliere, applicare, spostare o sostituire una maschera; si può ancora disattivarla e scollegarla.
- Dopo **Da trasparenza** i punti che erano trasparenti hanno il colore che il file conserva lì, di solito bianco o nero: si vede eliminando o disattivando la maschera. Con *Applica* torna la trasparenza.
- **Duplicando** un livello si copia anche la maschera, pure in un altro documento.
- **Unendo**: la maschera di chi viene unito entra nei pixel. Se quella del livello sotto è attiva, *Unisci sotto* chiede se **applicarla** o **conservarla**: conservata, nasconde anche quello che ci si unisce. *Unisci gruppo* tiene la maschera del gruppo.
- **Separando** un gruppo, o eliminando solo il gruppo, la sua maschera si perde.
- *Sfondo da livello* applica la maschera; *Rotazione immagine* gira anche le maschere.
- Il filtro **Attributo › Maschera di livello** mostra i livelli che ne hanno una (§ 15.15).
- Tutto si annulla con <kbd>Ctrl</kbd>+<kbd>Z</kbd>. In **PSD** e **PSB** le maschere si salvano, anche disattivate o scollegate; negli altri formati l'immagine è già mascherata.

### 15.22 Le proprietà di una maschera

Il pannello **Proprietà** regola la maschera del livello selezionato: quanto nasconde, quanto sono morbidi i suoi bordi, che cosa si vede. **Densità** e **Sfumatura** non toccano i grigi della maschera: si possono cambiare o togliere in ogni momento.

<p align="center">
  <img src="immagini/proprieta-maschera.png" width="45%" alt="Il pannello Proprietà con una maschera di livello">
  <br><em>Figura 15.38 — Il pannello Proprietà con la maschera di Prato.</em>
</p>

| Comando | Effetto |
|---|---|
| **Densità** | Da 0 a 100%. Al 100% il nero nasconde del tutto; più scende, più si intravede quello che era nascosto. A 0% la maschera non nasconde niente |
| **Sfumatura** | Da 0 a 1000 pixel, con un decimale. Ammorbidisce i passaggi fra chiaro e scuro della maschera. Oltre i bordi del quadro continuano i grigi che ci sono lì: una parte nera che arriva al bordo resta nera |
| **Inverti maschera** | Il bianco diventa nero e viceversa: si vede quello che era nascosto. Anche <kbd>Ctrl</kbd>+<kbd>I</kbd>, quando si lavora sulla maschera |

<p align="center">
  <img src="immagini/proprieta-densita-sfumatura.png" width="100%" alt="La stessa maschera senza regolazioni, sfumata, sfumata con metà densità">
  <br><em>Figura 15.39 — La maschera di Prato com'è; con la sfumatura a 22 pixel; con la stessa sfumatura e la densità al 50%.</em>
</p>

**Cambiare un valore.** Il quadro mostra subito il risultato, e la modifica entra nella Cronologia quando la confermi.

| Gesto | Effetto |
|---|---|
| Trascinare il cursore | Si conferma lasciandolo. Quello della sfumatura è più preciso sui valori piccoli |
| Scrivere nel campo | <kbd>Invio</kbd> o un clic altrove conferma |
| <kbd>↑</kbd> <kbd>↓</kbd> o rotellina nel campo | Densità di 1, sfumatura di 0,1; con <kbd>Shift</kbd> dieci volte tanto |
| Trascinare l'etichetta | Più o meno; <kbd>Shift</kbd> veloce, <kbd>Alt</kbd> fine |
| <kbd>Esc</kbd> | Torna il valore di prima |

Un numero oltre i limiti diventa il limite più vicino, e la barra di stato lo dice. Più modifiche di seguito allo stesso valore sono una riga sola della Cronologia.

**La miniatura in alto** funziona come quella del pannello Livelli: un clic per lavorare sulla maschera, <kbd>Shift</kbd>+clic la disattiva, <kbd>Alt</kbd>+clic la mostra da sola, <kbd>Alt</kbd>+<kbd>Shift</kbd>+clic in sovrapposizione. Miniature e viste tengono conto di densità e sfumatura.

**In fondo al pannello**

| Pulsante | Effetto |
|---|---|
| Carica come selezione | Arriva con le selezioni (fase 3) |
| **Applica** | Cancella dai pixel quello che la maschera nasconde, con la sua densità e la sua sfumatura. Non per i gruppi |
| **Occhio** | Disattiva o riattiva la maschera; i suoi valori si possono cambiare anche da disattivata |
| **Cestino** | Elimina la maschera |
| **☰** | *Opzioni maschera…* (§ 15.21), *Ripristina densità e sfumatura* (100% e 0 pixel), *Scollega* o *Collega maschera*; le voci sulle selezioni arrivano con la fase 3 |

**Da sapere**

- Con **più livelli** selezionati i valori valgono per tutte le loro maschere; se sono diversi il campo mostra un trattino.
- Se il livello **non ha una maschera**, il pannello offre il pulsante per aggiungerla. Le altre proprietà (misure, allineamento, testo…) arriveranno con le loro funzioni.
- Il blocco **Tutto** ferma densità, sfumatura, inversione, *Applica* e il cestino.
- **Duplicando** il livello, copiando la maschera su un altro o ruotando l'immagine, densità e sfumatura restano.
- *Seleziona e maschera…*, *Migliora bordo…* e *Intervallo colori…* sono spenti: arrivano con le loro funzioni, come il pulsante della maschera vettoriale.
- In **PSD** e **PSB** densità e sfumatura si salvano come valori ancora modificabili; negli altri formati l'immagine è già mascherata.

### 15.23 La maschera di ritaglio

Un livello **ritagliato** si vede solo dov'è quello sotto, che fa da **fondo**: la neve solo sui monti, un colore solo dentro una figura. I suoi pixel non cambiano, e si può liberare in ogni momento.

<p align="center">
  <img src="immagini/livelli-ritaglio-crea.png" width="95%" alt="Alt sul bordo fra due livelli, prima e dopo il clic">
  <br><em>Figura 15.40 — Con Alt sul bordo fra Neve e Monti compaiono il puntatore e la linea azzurra; dopo il clic Neve si vede solo sui Monti.</em>
</p>

| Per | Fare |
|---|---|
| Ritagliare un livello | <kbd>Alt</kbd>+clic sul **bordo** fra la sua riga e quella sotto |
| Liberarlo | Di nuovo <kbd>Alt</kbd>+clic sullo stesso bordo: il puntatore è sbarrato |
| Ritagliare o liberare i livelli selezionati | **Crea maschera di ritaglio** o **Rilascia maschera di ritaglio**, <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>G</kbd>: nel menu **Livello**, nel menu **☰** del pannello e con il tasto destro sulla riga |

La voce di menu è una sola: dice *Rilascia* quando i livelli selezionati sono già ritagliati, *Crea* negli altri casi. Con <kbd>Alt</kbd>+clic si cambia solo la riga sopra il bordo, e i livelli selezionati restano quelli.

**Che cosa succede**

- Più livelli ritagliati uno sull'altro hanno lo **stesso fondo**: il primo non ritagliato sotto di loro, con il nome sottolineato.
- **Ritagliando un fondo**, lui e i livelli ritagliati su di lui passano al fondo che c'è sotto.
- **Liberando** un livello si liberano anche i ritagliati che ha **sopra**; quelli sotto restano ritagliati.
- Opacità, metodo, colore, maschera, blocchi e collegamenti restano come sono. Ogni comando è una riga della Cronologia.
- Il ritaglio si salva in **PSD** e **PSB**; negli altri formati l'immagine è già ritagliata.

**Che cosa si può ritagliare**

| Livello | Si può? |
|---|---|
| Nascosto, bloccato, collegato o con una maschera | Sì. I livelli collegati a lui non cambiano |
| Sopra lo *Sfondo* o sopra un gruppo | Sì: fanno da fondo anche loro |
| Un gruppo | No, può solo fare da fondo |
| Lo *Sfondo*, il livello più basso, o il più basso di un gruppo | No: sotto non hanno niente su cui ritagliarsi |

Con più livelli selezionati il comando lavora su quelli che si possono ritagliare, anche se non sono vicini, e lascia stare gli altri. Quando non può fare niente la voce è spenta; con <kbd>Alt</kbd>+clic il puntatore diventa un divieto e la barra di stato dice perché.

**Da sapere**

- Se il **filtro** nasconde il livello che sta fra due righe, <kbd>Alt</kbd>+clic lì non ritaglia, perché il fondo non sarebbe quello che si vede: la barra di stato dice quale livello è nascosto.
- **Trascinando** dal bordo con <kbd>Alt</kbd> si copia il livello, come dal resto della riga (§ 15.10).
- Nascondendo il fondo spariscono anche i ritagliati; eliminandolo o spostandolo tornano liberi (§§ 15.9 e 15.10).
- Per unire un fondo e i suoi ritagliati c'è *Unisci maschera di ritaglio* (§ 15.13).

> [!NOTE]
> Se <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>G</kbd> non fa niente, un altro programma aperto sul computer usa gli stessi tasti e li prende prima di ARPhoto: vanno cambiati lì. I menu e <kbd>Alt</kbd>+clic funzionano comunque.

### 15.24 Lo stile del livello: le opzioni di fusione

La finestra **Stile livello** raccoglie tutto ciò che riguarda come un livello si mescola con quelli sotto. Ha una pagina per le **Opzioni di fusione**, descritta qui, e una per ogni effetto: **Sovrapposizione colore** (§ 15.25), **Traccia** (§ 15.26), **Ombra esterna** e **Ombra interna** (§ 15.27), **Bagliore esterno** e **Bagliore interno** (§ 15.28), **Sovrapposizione sfumatura** (§ 15.29), **Sovrapposizione pattern** (§ 15.30), **Finitura lucida** (§ 15.31), **Smusso ed effetto rilievo** (§ 15.32). Alcuni effetti si possono mettere più volte (§ 15.33). In cima, la pagina **Stili** dà al livello uno stile già pronto (§ 15.36).

<p align="center">
  <img src="immagini/stile-livello.png" width="80%" alt="La finestra Stile livello con la pagina Opzioni di fusione">
  <br><em>Figura 15.41 — La finestra Stile livello. A sinistra le pagine e gli effetti.</em>
</p>

**Aprirla**

| Da dove | Come |
|---|---|
| Riga del livello | **Doppio clic** sulla miniatura o sullo spazio vuoto a destra del nome. Sul nome, invece, si rinomina |
| Pulsante **Stile** in fondo al pannello (la bacchetta) | *Opzioni di fusione…* |
| Tasto destro sulla riga, menu **☰** | *Opzioni di fusione…* |
| Menu **Livello** | *Stile livello › Opzioni di fusione…* |

Serve **un solo livello** selezionato: anche nascosto, ritagliato o con una maschera, e anche un gruppo. Per lo *Sfondo*, per un livello con il blocco *Tutto* e con più livelli selezionati le voci sono grigie.

Mentre si cambia, il quadro mostra subito il risultato. **OK** o <kbd>Invio</kbd> conferma tutto in **una sola riga** della Cronologia (*Stile livello*); **Annulla** o <kbd>Esc</kbd> lascia il livello com'era.

| Comando | Effetto |
|---|---|
| **Nome** | Il nome del livello |
| **Ripristina** | Tutto torna com'era aprendo la finestra; anche con <kbd>Alt</kbd>+clic su **Annulla** |
| **Predefinite** | Le opzioni di fusione di un livello nuovo; il nome e gli effetti restano |
| **Nuovo stile…** | Aggiunge all'elenco degli stili quello che si sta regolando (§ 15.36). Grigio finché non c'è un effetto acceso o un'opzione cambiata |
| **Anteprima** | Spenta, il quadro mostra il livello com'era prima |
| Riquadro sotto l'anteprima | Un esempio di come un grigio si mescola con questi valori |

**Fusione generale e riempimento**

**Metodo** (§ 15.17), **Opacità** (§ 15.11) e **Riempimento** (§ 15.18) sono gli stessi del pannello Livelli. Nei campi <kbd>↑</kbd> e <kbd>↓</kbd> cambiano di 1, con <kbd>Shift</kbd> di 10.

**Fusione avanzata**

| Opzione | Effetto |
|---|---|
| **Canali** *Rosso*, *Verde*, *Blu* | Un canale spento non riceve il livello: lì resta il colore che c'era sotto |
| **Foratura** | Il livello **buca** quelli sotto. *Superficiale*: fino a sotto il suo gruppo, o al fondo se è ritagliato. *Profonda*: fino allo *Sfondo*, o alla trasparenza se non c'è. Si vede abbassando il **riempimento**, o con un metodo diverso da *Normale* |
| **Fondi effetti interni come gruppo** | Accesa, gli effetti si uniscono ai pixel del livello prima di mescolarsi con quello che c'è sotto, e ne seguono metodo e riempimento (§ 15.25) |
| **Fondi livelli ritagliati come gruppo** | Accesa, i livelli ritagliati su questo si uniscono a lui e prendono il suo metodo. Spenta, ognuno si mescola con quello che c'è sotto, con il proprio metodo |
| **La trasparenza dà forma al livello** | Accesa, foratura e livelli ritagliati valgono solo dove il livello ha dei pixel. Spenta, valgono su tutta la maschera, o su tutto il quadro. Con gli otto metodi in cui il riempimento ha un effetto diverso dall'opacità (§ 15.18), spenta cambia anche i colori dove il livello è semitrasparente: la sua trasparenza agisce come il riempimento |
| **La maschera di livello nasconde gli effetti** | Accesa, la maschera nasconde anche gli effetti; spenta, dà loro la forma |
| **La maschera vettoriale nasconde gli effetti** | Si salva, ma si vedrà quando ci saranno le maschere vettoriali |

Un esempio di foratura: un livello con una scritta, sopra una foto e uno *Sfondo* bianco, con riempimento 0 e foratura *Profonda*, taglia la scritta nella foto e lascia vedere il bianco.

**Fondi se**

*Fondi se* mostra il livello solo dove i colori sono abbastanza chiari o scuri. Si sceglie se guardare il **Grigio** (la luminosità) o un solo canale, e ci sono due barre:

- **Questo livello**: guarda i colori del livello stesso. Per esempio toglie un fondo bianco abbassando il cursore bianco.
- **Livello sottostante**: guarda i colori che ci sono sotto. Dove sono fuori dai cursori, si vedono attraverso il livello.

Con un cursore diviso in due il passaggio è graduale. Vale anche per un livello in **Dissolvi**: i puntini restano gli stessi e diventano via via più trasparenti.

Con gli otto metodi in cui il riempimento ha un effetto diverso dall'opacità (§ 15.18), la sfumatura di **Questo livello** agisce come il riempimento, quella di **Livello sottostante** come l'opacità.

<p align="center">
  <img src="immagini/stile-livello-fondi-se.png" width="95%" alt="Fondi se sul canale blu del livello sottostante, con il quadro in anteprima">
  <br><em>Figura 15.42 — Monti con Fondi se sul blu del livello sottostante: il Sole, che di blu ne ha poco, passa davanti ai monti. Il cielo, pieno di blu, resta dietro.</em>
</p>

| Per | Fare |
|---|---|
| Nascondere i colori scuri / chiari | Trascinare il cursore **nero** verso destra / **bianco** verso sinistra |
| Un passaggio graduale | <kbd>Alt</kbd>+trascinare mezzo cursore: si divide, e fra le due metà il livello svanisce piano |
| Riunire il cursore e riportarlo in fondo | Doppio clic |
| Regolare con i tasti | Clic sul cursore, poi <kbd>←</kbd> <kbd>→</kbd> di 1, con <kbd>Shift</kbd> di 10 |
| Scrivere i valori | Nei quattro campi: il cursore nero ha i primi due, il bianco gli altri due. Uguali, il cursore è intero |
| Nascondere i colori **in mezzo** | Portare il cursore nero oltre il bianco |

Le soglie di canali diversi valgono insieme. Un puntino accanto al nome del canale (*Blu •*) ricorda che le sue soglie sono state cambiate.

**Il segno sulla riga**

<p align="center">
  <img src="immagini/livelli-fusione-avanzata.png" width="38%" alt="Il segno della fusione avanzata sulla riga di Monti">
  <img src="immagini/livelli-stile-menu.png" width="54%" alt="Il menu del pulsante Stile">
  <br><em>Figura 15.43 — I due quadrati sovrapposti sulla riga di Monti dicono che ha opzioni avanzate. A destra, il menu del pulsante Stile.</em>
</p>

Un livello con almeno un'opzione avanzata cambiata ha a destra **due quadrati sovrapposti**: fermando il puntatore si legge quali. Metodo, opacità e riempimento non contano, si leggono già nel pannello. Per trovarli tutti c'è l'attributo **Fusione avanzata** del filtro (§ 15.15).

**Da sapere**

- Duplicando, ruotando o copiando un livello le opzioni restano.
- **Unisci sotto**, e unire o timbrare un livello in quello sotto: quello che riceve tiene le proprie, quelle dell'altro entrano nei pixel. **Unisci gruppo** tiene quelle del gruppo. Unendo più livelli insieme, i visibili o tutta l'immagine si torna alle predefinite.
- **Separa** toglie il gruppo, e con lui le sue opzioni.
- In **PSD** e **PSB** si salvano tutte, ancora modificabili; negli altri formati l'immagine è già come si vede.

### 15.25 Gli effetti: Sovrapposizione colore

Un **effetto** cambia l'aspetto di un livello senza toccarne i pixel: si può modificare, nascondere o eliminare in ogni momento, e segue il livello se il contenuto cambia. Il primo è la **Sovrapposizione colore**, che copre il livello con una tinta unita. Serve a provare un logo in un altro colore, a fare una sagoma, a dare una dominante a una foto con un metodo come *Tonalità* o *Colore*.

<p align="center">
  <img src="immagini/sovrapposizione-colore.png" width="95%" alt="La casa coperta da una Sovrapposizione colore viola, con le righe degli effetti nel pannello Livelli">
  <br><em>Figura 15.44 — La casa con una Sovrapposizione colore. I pixel sono quelli di prima: la miniatura è ancora rossa.</em>
</p>

**Metterla**

| Da dove | Come |
|---|---|
| Pulsante **Stile** in fondo al pannello | *Sovrapposizione colore…* |
| Menu **Livello** | *Stile livello › Sovrapposizione colore…* |
| Finestra Stile livello (§ 15.24) | Clic su *Sovrapposizione colore* nell'elenco: l'effetto si accende e si apre la sua pagina |

Vale per un livello o un gruppo alla volta, come le opzioni di fusione. Se l'effetto c'è già, la voce ha una spunta e apre i suoi valori; altrimenti si parte dagli ultimi usati o, dopo aver riaperto ARPhoto, da quelli predefiniti.

<p align="center">
  <img src="immagini/stile-livello-colore.png" width="80%" alt="La pagina Sovrapposizione colore della finestra Stile livello">
  <br><em>Figura 15.45 — La pagina Sovrapposizione colore.</em>
</p>

| Comando | Effetto |
|---|---|
| **Metodo** | Come la tinta si mescola con i colori del livello, con i 27 metodi del § 15.17 |
| **Colore** | Clic sul riquadro: si apre la scelta del colore, e il quadro cambia mentre si sceglie |
| **Recenti** | Gli ultimi dieci colori confermati |
| **Opacità** | Quella dell'effetto, dallo 0 al 100% |
| **Imposta come predefinito** | Questi valori diventano quelli di partenza, anche dopo aver chiuso ARPhoto |
| **Ripristina predefinito** | Rimette i valori predefiniti. Con <kbd>Alt</kbd>+clic quelli originali: grigio, *Normale*, 100% |
| Casella nell'elenco a sinistra | Toglie e rimette l'effetto. I valori restano finché la finestra è aperta; con **OK** un effetto senza spunta viene eliminato |

<p align="center">
  <img src="immagini/colore-sovrapposizione.png" width="35%" alt="La finestra Colore della sovrapposizione">
  <br><em>Figura 15.46 — La scelta del colore. Un clic su Attuale rimette il colore di prima.</em>
</p>

Le tre schede in alto permettono di scegliere il colore dallo spettro, da una tavolozza o scrivendo i valori. Il contagocce e i campioni accanto al colore sono grigi: arrivano con le loro funzioni.

**Le righe nel pannello**

<p align="center">
  <img src="immagini/livelli-effetti.png" width="38%" alt="Le righe degli effetti sotto il livello Casa">
  <img src="immagini/livelli-effetti-menu.png" width="38%" alt="Il menu del tasto destro sugli effetti">
  <br><em>Figura 15.47 — Le righe degli effetti e il loro menu, con il tasto destro.</em>
</p>

Un livello con effetti ha a destra il segno ***fx***, grigio se sono tutti nascosti, e una freccia.

| Per | Fare |
|---|---|
| Aprire o chiudere le righe degli effetti | Clic sulla **freccia**; con <kbd>Alt</kbd> quelle di tutti i livelli |
| Nascondere un effetto | L'**occhio** della sua riga: i valori restano |
| Nasconderli tutti insieme | L'occhio della riga *Effetti*, o tasto destro › *Disattiva effetti di livello*, che vale per tutti i livelli selezionati |
| Cambiare un effetto | **Doppio clic** sulla sua riga |
| Metterne un altro uguale | Il **+** nella finestra Stile livello (§ 15.33): ogni copia ha la sua riga |
| Portarlo su un altro livello | Trascinare la sua riga su quel livello; con <kbd>Alt</kbd> se ne porta una copia (§ 15.34) |
| Eliminare un effetto | Trascinare la sua riga sul **cestino**; trascinando *fx* o la riga *Effetti* si eliminano tutti |
| Aprire le opzioni di fusione | Doppio clic su *fx* o sulla riga *Effetti* |

Ogni clic su un occhio e ogni eliminazione è una riga della Cronologia; aprire e chiudere le righe no. Con *Espandi i nuovi effetti* (§ 15.4) spenta, le righe di un effetto nuovo restano chiuse. Il filtro trova i livelli con un certo **Effetto**, o con l'attributo **Effetti** (§ 15.15).

**Con il resto**

- L'**opacità** del livello attenua anche l'effetto, il **riempimento** no: con il riempimento a 0 resta solo l'effetto.
- L'effetto prende la forma del livello e della sua maschera. Su un **gruppo** copre tutto il contenuto.
- **Fondi effetti interni come gruppo** (§ 15.24): spenta, la tinta copre il risultato del livello già mescolato; accesa, si unisce prima ai suoi pixel e ne segue metodo e riempimento.
- **La maschera di livello nasconde gli effetti**: per questo effetto l'immagine di solito non cambia, perché resta comunque dentro la maschera; conta con la Traccia (§ 15.26), con l'Ombra esterna (§ 15.27) e con il Bagliore esterno (§ 15.28), che escono dal bordo.
- Duplicando, raggruppando, ruotando o ritagliando un livello gli effetti restano. Il blocco *Tutto* li protegge.
- **Unisci sotto**: chi riceve tiene i suoi effetti e il suo riempimento, e gli effetti coprono anche ciò che arriva; quelli dell'altro entrano nei pixel. Con gli altri modi di unire, e con lo *Sfondo da livello*, entrano nei pixel. **Separa** toglie il gruppo e i suoi effetti.
- In **PSD** e **PSB** gli effetti si salvano ancora modificabili, anche spenti; negli altri formati l'immagine è già come si vede.

> [!NOTE]
> Copiare, nascondere, scalare e spostare gli effetti è spiegato nel § 15.34. Trasformarli in livelli è nel § 15.35, e gli stili già pronti sono nel § 15.36.

### 15.26 La Traccia

La **Traccia** mette un bordo attorno al contenuto di un livello: un filo sottile per staccare un disegno dal fondo, o un contorno largo da adesivo. È un effetto (§ 15.25): i pixel non cambiano, e il bordo segue la forma del livello se il contenuto cambia.

<p align="center">
  <img src="immagini/traccia-posizioni.png" width="95%" alt="La casa con una traccia bianca esterna, interna e centrata">
  <br><em>Figura 15.48 — La stessa traccia bianca di 20 pixel sulla casa: Esterna, Interna e Centrata.</em>
</p>

Si mette come la Sovrapposizione colore: *Traccia…* dal pulsante **Stile** in fondo al pannello, dal menu *Livello › Stile livello*, o un clic su *Traccia* nella finestra Stile livello.

<p align="center">
  <img src="immagini/stile-livello-traccia.png" width="80%" alt="La pagina Traccia della finestra Stile livello">
  <br><em>Figura 15.49 — La pagina Traccia.</em>
</p>

| Comando | Effetto |
|---|---|
| **Dimensione** | La larghezza del bordo, da 1 a 250 pixel. All'apertura il campo è già selezionato: basta scrivere. <kbd>↑</kbd> e <kbd>↓</kbd> cambiano di 1, con <kbd>Shift</kbd> di 10. Un numero fuori dai limiti vale come il limite più vicino |
| **Posizione** | *Esterna*: il bordo sta tutto fuori dal contenuto. *Interna*: tutto dentro, e lo copre. *Centrata*: metà fuori e metà dentro |
| **Metodo** | Come il bordo si mescola con ciò che ha sotto, con i 27 metodi del § 15.17 |
| **Opacità** | Quella del bordo, dallo 0 al 100% |
| **Sovrastampa** | Conta con un'opacità sotto il 100% o un metodo diverso da *Normale*, dove il bordo copre il livello. Accesa: attraverso il bordo si vede il livello. Spenta: si vede ciò che c'è sotto il livello, come se lì fosse bucato. Vale anche con l'opacità a 0: una traccia *Interna* trasparente assottiglia il livello senza toccarne i pixel |
| **Riempimento** | *Colore*, *Sfumatura* (§ 15.29) o *Pattern* (§ 15.30) |
| **Colore**, **Recenti** | Come nella Sovrapposizione colore; i colori recenti sono gli stessi |
| **Imposta come predefinito**, **Ripristina predefinito** | Come nella Sovrapposizione colore. I valori originali, con <kbd>Alt</kbd>+clic, sono 3 pixel, *Esterna*, *Normale*, 100%, nero |

**Da sapere**

- *Esterna* e *Centrata* arrotondano gli angoli sporgenti; *Interna* li lascia vivi.
- Il bordo si ferma al margine del quadro. Con *Interna* e *Centrata*, un contenuto che tocca il margine ha il bordo anche lì.
- L'**opacità** del livello attenua anche la traccia, il **riempimento** no: con il riempimento a 0 resta solo il contorno.
- Con la **Sovrapposizione colore** sullo stesso livello, la traccia sta sopra.
- Su un **gruppo** il bordo segue la sagoma di tutto il contenuto insieme.
- Con una **maschera** il bordo segue anche il taglio della maschera. Accendendo *La maschera di livello nasconde gli effetti* (§ 15.24) segue solo il contenuto, e la maschera lo nasconde come il resto.
- Con *La trasparenza dà forma al livello* spenta il bordo segue la maschera o, se non c'è, il margine del quadro.
- **Unisci sotto**: se chi riceve ha una traccia, il bordo segue la forma nuova; la traccia di chi arriva entra nei pixel. Per il resto vale ciò che si è detto per la Sovrapposizione colore: righe nel pannello, occhio, cestino, filtro, salvataggio in **PSD** e **PSB**.

### 15.27 Le ombre e la luce globale

L'**Ombra esterna** cade dal livello su ciò che ha sotto e lo stacca dal fondo; l'**Ombra interna** cade dentro il contenuto, come se fosse ritagliato nella carta. Sono effetti (§ 15.25): i pixel non cambiano, e l'ombra segue la forma del livello.

<p align="center">
  <img src="immagini/ombre.png" width="95%" alt="La casa con un'ombra esterna vicina, una lontana e sfumata, e un'ombra interna">
  <br><em>Figura 15.50 — La casa con un'ombra esterna vicina, una più lontana e sfumata, e un'ombra interna.</em>
</p>

Si mettono come la Traccia: *Ombra esterna…* e *Ombra interna…* dal pulsante **Stile** in fondo al pannello, dal menu *Livello › Stile livello*, o con un clic sul nome nella finestra Stile livello.

<p align="center">
  <img src="immagini/stile-livello-ombra.png" width="80%" alt="La pagina Ombra esterna della finestra Stile livello">
  <br><em>Figura 15.51 — La pagina Ombra esterna.</em>
</p>

**Trascinarla sul quadro.** Con la pagina di un'ombra aperta basta trascinare sul quadro: l'ombra segue il mouse, e *Angolo* e *Distanza* si aggiornano da soli. Se la finestra copre il disegno, si sposta dalla barra del titolo. Intanto la rotellina muove la vista come sempre; il resto del programma aspetta che la finestra sia chiusa.

| Comando | Effetto |
|---|---|
| **Metodo**, **Colore**, **Recenti** | Come nella Sovrapposizione colore. Per un'ombra di solito va bene *Moltiplica* |
| **Opacità** | Quella dell'ombra, dallo 0 al 100%. All'apertura il campo è già selezionato |
| **Angolo** | Da dove viene la luce: 0° da destra, 90° dall'alto. L'ombra cade dalla parte opposta. Si trascina la linea del cerchio (con <kbd>Shift</kbd> di 15° in 15°) o si scrive un numero da −360 a 360 |
| **Usa luce globale** | Accesa, l'angolo è quello di tutto il documento. Spenta, l'ombra ha il suo |
| **Distanza** | Di quanti pixel si sposta l'ombra, da 0 a 30000. Il cursore arriva a 300; per di più si scrive o si trascina |
| **Estensione** (esterna), **Riduzione** (interna) | Quanta parte della dimensione resta piena invece di sfumare: 0% bordo tutto morbido, 100% bordo netto |
| **Dimensione** | Quanto è larga la sfumatura, da 0 a 250 pixel |
| **Disturbo** | Una grana sull'ombra, dallo 0 al 100% |
| **Contorno**, **Anti-alias** | La curva con cui l'ombra svanisce, e se ammorbidirne i salti (§ 15.28) |
| **Il livello fora l'ombra esterna** | Accesa, l'ombra non si vede attraverso il livello. Spenta, si vede: conta se il livello è semitrasparente o ha il riempimento basso |
| **Imposta come predefinito**, **Ripristina predefinito** | Come negli altri effetti. I valori originali, con <kbd>Alt</kbd>+clic, sono nero in *Moltiplica* al 50%, con distanza 6 e dimensione 8 per l'esterna, 4 e 6 per l'interna |

Un numero fuori dai limiti vale come il limite più vicino. Nei campi <kbd>↑</kbd> e <kbd>↓</kbd> cambiano di 1, con <kbd>Shift</kbd> di 10.

**La luce globale**

Con una luce sola tutte le ombre del documento cadono dalla stessa parte. Cambiando l'angolo di un'ombra che la usa, anche sul quadro, si spostano insieme tutte le altre che la usano. Per cambiarla senza aprire un effetto c'è *Livello › Stile livello › Luce globale…*, anche con il tasto destro sulle righe degli effetti.

<p align="center">
  <img src="immagini/luce-globale.png" width="48%" alt="La finestra Luce globale">
  <br><em>Figura 15.52 — La luce globale del documento.</em>
</p>

Nel cerchio si trascina il segno: la direzione è l'**angolo**, la distanza dal centro l'**altezza** (90° al centro, 0° sul bordo). Le ombre guardano solo l'angolo; l'altezza serve allo Smusso ed effetto rilievo (§ 15.32). Un documento nuovo ha la luce a 90° e 30°.

**Da sapere**

- L'**opacità** del livello attenua anche le ombre, il **riempimento** no: con il riempimento a 0 resta la sola ombra.
- L'ombra esterna prende la forma del contenuto e della maschera, non della Traccia. Su un **gruppo** segue la sagoma di tutto il contenuto.
- L'ombra interna sta sotto la Traccia e sopra la Sovrapposizione colore.
- **Annulla** rimette anche la luce globale di prima.
- Copiando un livello in un altro documento, le sue ombre con la luce globale seguono quella del documento d'arrivo.
- Ruotando o riflettendo l'immagine (capitolo 14) girano anche gli angoli: le ombre restano dalla stessa parte del disegno.
- **Unisci sotto**, occhio, cestino, filtro e salvataggio in **PSD** e **PSB**, compresa la luce globale, funzionano come per gli altri effetti (§ 15.25).

### 15.28 I bagliori e i contorni

Il **Bagliore esterno** mette una luce attorno al contenuto del livello; il **Bagliore interno** la mette dentro, dal bordo verso il centro o dal centro verso il bordo. Sono effetti (§ 15.25): i pixel non cambiano, e la luce segue la forma del livello.

<p align="center">
  <img src="immagini/bagliori.png" width="95%" alt="La casa con un bagliore esterno, uno interno e uno esterno ad anelli">
  <br><em>Figura 15.53 — La casa con un bagliore esterno, uno interno, e uno esterno con il contorno Anello doppio.</em>
</p>

Si mettono come gli altri effetti: *Bagliore esterno…* e *Bagliore interno…* dal pulsante **Stile** in fondo al pannello, dal menu *Livello › Stile livello*, o con un clic sul nome nella finestra Stile livello.

<p align="center">
  <img src="immagini/stile-livello-bagliore.png" width="80%" alt="La pagina Bagliore esterno della finestra Stile livello">
  <br><em>Figura 15.54 — La pagina Bagliore esterno.</em>
</p>

| Comando | Effetto |
|---|---|
| **Metodo**, **Colore**, **Recenti** | Come nella Sovrapposizione colore. Per una luce di solito va bene *Scolora*; con un colore scuro e *Moltiplica* il bagliore diventa un alone |
| **Opacità** | Quella del bagliore, dallo 0 al 100% |
| **Disturbo** | Una grana nella luce, dallo 0 al 100% |
| **Riempimento** | Il cerchietto accanto al *colore* o alla *sfumatura* (§ 15.29). **Variazione** vale solo per la sfumatura |
| **Tecnica** | *Più morbida*: la luce si allarga sfumando, e arrotonda gli spigoli. *Precisa*: segue la distanza dal bordo, e tiene la forma anche quando è larga |
| **Origine** (solo interno) | *Bordo*: la luce parte dal bordo. *Centro*: riempie il contenuto e svanisce verso il bordo |
| **Estensione** (esterno), **Riduzione** (interno) | Quanta parte della dimensione resta piena invece di sfumare |
| **Dimensione** | Quanto è largo il bagliore, da 0 a 250 pixel |
| **Contorno**, **Anti-alias** | La curva con cui la luce svanisce, descritta qui sotto |
| **Intervallo** | Su quanta parte della sfumatura si stende il contorno, dall'1 al 100%. Più è basso, più la luce è forte vicino al bordo |
| **Imposta come predefinito**, **Ripristina predefinito** | Come negli altri effetti. I valori originali, con <kbd>Alt</kbd>+clic, sono un giallo chiaro in *Scolora* al 60%, con dimensione 12 e intervallo 50% |

**I contorni**

Un effetto sfumato di solito svanisce in modo regolare. Il **contorno** cambia questo andamento con una curva: da sinistra, dove l'effetto finisce, a destra, dove è pieno, dice quanto si vede. Con una curva che sale e scende più volte la luce diventa ad anelli. C'è anche nelle pagine delle ombre (§ 15.27), in quella della Finitura lucida (§ 15.31) e, con il nome *Lucentezza*, in quella dello Smusso (§ 15.32), dove una seconda curva cambia la forma del rilievo.

<p align="center">
  <img src="immagini/contorni.png" width="95%" alt="L'elenco dei contorni e la finestra Modifica contorno">
  <br><em>Figura 15.55 — L'elenco dei contorni e la finestra dove si disegnano.</em>
</p>

La **freccia** accanto al disegno apre l'elenco. Un clic sceglie, e il quadro cambia subito; anche con le frecce della tastiera. Doppio clic o <kbd>Esc</kbd> chiudono l'elenco. **Anti-alias** ammorbidisce i salti di una curva ripida.

Il menu ☰ dell'elenco:

| Voce | Effetto |
|---|---|
| **Nuovo contorno…** | Aggiunge all'elenco la curva che l'effetto sta usando, con un nome |
| **Rinomina contorno…** (<kbd>F2</kbd>), **Elimina contorno** (<kbd>Canc</kbd>) | Anche con il tasto destro su una miniatura. Prima di eliminarne uno fatto da te ARPhoto chiede conferma. Gli effetti che lo usano restano come sono |
| **Solo testo**, **Miniature**, **Elenco…** | Come si vede l'elenco |
| **Carica contorni…**, **Sostituisci contorni…** | Aggiunge quelli di un file `.shc`, o li mette al posto di tutti |
| **Salva contorni…** | Scrive l'elenco in un file `.shc` |
| **Aggiungi quelli inclusi che mancano**, **Ripristina contorni…** | Rimette quelli eliminati, o riporta l'elenco com'era all'inizio |

Un clic sul **disegno** apre *Modifica contorno*:

- Un clic nel grafico aggiunge un punto; si trascina per spostarlo, e fuori dal grafico per toglierlo. Ne restano sempre almeno due.
- **Ingresso** e **Uscita** sono il posto del punto scelto, in percento. **Angolo** ne fa uno spigolo invece di una curva.
- Le frecce spostano il punto, con <kbd>Shift</kbd> di dieci volte tanto; <kbd>Pag ↑</kbd> e <kbd>Pag ↓</kbd> passano a quello accanto, <kbd>Canc</kbd> lo toglie.
- **Modello** riparte da una curva dell'elenco. I due pulsanti accanto la specchiano o la capovolgono.
- **Carica…** e **Salva…** leggono e scrivono una curva sola; **Nuovo…** la aggiunge all'elenco.
- Il quadro segue la curva mentre la disegni. Con **Annulla** torna quella di prima.

L'elenco è uno per tutto il programma, e resta tra una volta e l'altra.

**Da sapere**

- L'**opacità** del livello attenua anche i bagliori, il **riempimento** no: con il riempimento a 0 resta la sola luce.
- Il Bagliore esterno non si vede mai attraverso il livello, neppure se è semitrasparente. Sta sopra l'Ombra esterna.
- Il Bagliore interno sta sopra la Finitura lucida (§ 15.31) e la Sovrapposizione colore, e sotto l'Ombra interna. Con **Fondi effetti interni come gruppo** (§ 15.24) si unisce ai pixel del livello.
- **Unisci sotto**, occhio, cestino, filtro e salvataggio in **PSD** e **PSB**, contorni compresi, funzionano come per gli altri effetti (§ 15.25).

### 15.29 La sovrapposizione sfumatura e le sfumature

La **Sovrapposizione sfumatura** copre il contenuto del livello con un passaggio di colori. È un effetto (§ 15.25): i pixel non cambiano, e i colori si possono cambiare in ogni momento. Le stesse sfumature riempiono anche la **Traccia** (§ 15.26) e i due **bagliori** (§ 15.28).

<p align="center">
  <img src="immagini/sfumature.png" width="95%" alt="La casa coperta da una sfumatura, con una traccia sfumata e con un bagliore sfumato">
  <br><em>Figura 15.56 — La casa coperta da una sfumatura, con una traccia a esplosione, e con un bagliore di più colori.</em>
</p>

Si mette come gli altri effetti: *Sovrapposizione sfumatura…* dal pulsante **Stile** in fondo al pannello, dal menu *Livello › Stile livello*, o con un clic sul nome nella finestra Stile livello.

<p align="center">
  <img src="immagini/stile-livello-sfumatura.png" width="80%" alt="La pagina Sovrapposizione sfumatura della finestra Stile livello">
  <br><em>Figura 15.57 — La pagina Sovrapposizione sfumatura.</em>
</p>

| Comando | Effetto |
|---|---|
| **Metodo**, **Opacità** | Come nella Sovrapposizione colore. Le parti trasparenti di una sfumatura lasciano vedere il livello |
| **Sfumatura** | Un clic sul disegno la modifica; la freccia apre l'elenco |
| **Inverti** | La fine diventa l'inizio |
| **Passaggi** | Come si passa da un colore all'altro. *Percettivo*: come li vede l'occhio. *Lineare*: come si mescola la luce. *Classico*: con i passaggi arrotondati vicino ai punti. *Uniforme*: morbidi e regolari. *Strisce*: senza passaggi, ogni colore arriva fino al successivo |
| **Dithering** | Un po' di grana, che nasconde le fasce nelle sfumature lente |
| **Stile** | *Lineare*, *Radiale*, *Ad angolo*, *Riflessa*, *A rombo* |
| **Allinea al livello** | Accesa: la sfumatura va da un bordo all'altro del livello. Spenta: da un bordo all'altro del documento |
| **Angolo** | La direzione: si trascina la linea o si scrivono i gradi |
| **Scala** | Quanto è lunga, dal 10 al 150% |
| **Rimetti al centro** | Rimette al suo posto una sfumatura spostata |
| **Imposta come predefinito**, **Ripristina predefinito** | Come negli altri effetti |

Con la pagina aperta la sfumatura si **trascina sul quadro**.

**Nella Traccia** scegli *Sfumatura* in **Riempimento**: compaiono gli stessi comandi, con uno stile in più, **Esplosione forma**, che segue il bordo e va da fuori a dentro.

**Nei bagliori** scegli il cerchietto accanto alla sfumatura: il primo colore è vicino al bordo, l'ultimo dove la luce svanisce. **Variazione** mescola a caso i colori; con un colore solo non cambia niente.

**L'elenco**

<p align="center">
  <img src="immagini/elenco-sfumature.png" width="95%" alt="L'elenco delle sfumature e la finestra Modifica sfumatura">
  <br><em>Figura 15.58 — L'elenco delle sfumature e la finestra dove si modificano.</em>
</p>

Le sfumature sono divise in gruppi: un clic sul nome del gruppo lo apre o lo chiude, <kbd>Alt</kbd>+clic li apre o li chiude tutti. In alto si **cerca** per nome. Un clic su una sfumatura la mette subito sul quadro; anche con le frecce. Doppio clic o <kbd>Esc</kbd> chiudono l'elenco.

| Voce del menu ☰ o del tasto destro | Effetto |
|---|---|
| **Nuova sfumatura…** | Aggiunge all'elenco quella che l'effetto sta usando, con un nome |
| **Rinomina sfumatura…** (<kbd>F2</kbd>), **Elimina sfumatura** (<kbd>Canc</kbd>) | Gli effetti che la usano restano come sono |
| **Sposta nel gruppo**, **Nuovo gruppo…**, **Rinomina gruppo…**, **Elimina gruppo**, **Salva gruppo…** | Per tenere in ordine l'elenco |
| **Solo testo**, **Miniature**, **Elenco…** | Come si vede l'elenco |
| **Carica sfumature…**, **Salva tutte le sfumature…** | Legge e scrive i file `.grd`. Quelle caricate entrano in un gruppo nuovo |
| **Aggiungi quelle incluse che mancano**, **Ripristina sfumature…** | Rimette quelle eliminate, o riporta l'elenco com'era all'inizio |

**Modificare una sfumatura**

Un clic sul disegno apre *Modifica sfumatura*. Il quadro cambia mentre lavori; con **Annulla** torna quella di prima. A sinistra c'è l'elenco, da cui ripartire.

- Sotto la barra ci sono i punti dei **colori**, sopra quelli dell'**opacità**. Un clic lungo la barra ne aggiunge uno.
- Un punto si trascina per spostarlo, e lontano dalla barra per toglierlo; con <kbd>Alt</kbd> se ne fa una copia. Doppio clic su un colore per cambiarlo.
- I **rombi** fra due punti dicono dove i due colori si dividono a metà.
- **Posizione** e **Opacità** si scrivono anche come numeri. <kbd>Canc</kbd> toglie il punto scelto.
- **Morbidezza** arrotonda i passaggi vicino ai punti. Con *Uniforme* e *Strisce* non conta.
- Due pulsanti mettono i colori alla stessa distanza o capovolgono la sfumatura.
- **Tipo › A disturbo** lascia scegliere i colori al caso: **Rugosità** dice quanto cambiano in fretta, i minimi e i massimi di ogni canale in che limiti, **Casuale** ne prova altri. Si può aggiungere anche la trasparenza.
- **Carica…**, **Salva…** e **Nuova** funzionano come nell'elenco.

**Da sapere**

- L'**opacità** del livello attenua anche la sfumatura, il **riempimento** no.
- Sta sotto la Sovrapposizione colore e sopra la Sovrapposizione pattern e i pixel. Con un colore pieno sopra non si vede.
- La sfumatura di un gruppo si stende sempre su tutto il documento.
- *Primo piano* e *Sfondo*, fra le origini di un colore, sono grigi: seguiranno i colori degli strumenti. Per ora valgono nero e bianco.
- In **PSD** e **PSB** la sfumatura resta modificabile. Una sfumatura a disturbo si salva come sfumatura a punti, con gli stessi colori.

<div style="page-break-after: always;"></div>

### 15.30 La sovrapposizione pattern e i pattern

Un **pattern** è un disegno che si ripete in tutte le direzioni: una stoffa, dei mattoni, dei puntini. La **Sovrapposizione pattern** ci copre il contenuto del livello. È un effetto (§ 15.25): i pixel non cambiano, e il disegno si può cambiare in ogni momento. Gli stessi pattern riempiono anche la **Traccia** (§ 15.26) e danno una grana allo **Smusso ed effetto rilievo** (§ 15.32).

<p align="center">
  <img src="immagini/pattern.png" width="95%" alt="La casa coperta di mattoni, con un pattern girato e ingrandito, e con una traccia a righe">
  <br><em>Figura 15.59 — La casa coperta di mattoni, con un pattern girato e ingrandito, e con una traccia a strisce.</em>
</p>

Si mette come gli altri effetti: *Sovrapposizione pattern…* dal pulsante **Stile** in fondo al pannello, dal menu *Livello › Stile livello*, o con un clic sul nome nella finestra Stile livello.

<p align="center">
  <img src="immagini/stile-livello-pattern.png" width="80%" alt="La pagina Sovrapposizione pattern della finestra Stile livello">
  <br><em>Figura 15.60 — La pagina Sovrapposizione pattern.</em>
</p>

| Comando | Effetto |
|---|---|
| **Metodo**, **Opacità** | Come nella Sovrapposizione colore. Con *Moltiplica* o *Luce soffusa* il disegno si unisce ai colori del livello invece di coprirli |
| **Pattern** | Un clic sul disegno apre l'elenco. Accanto ci sono il nome e le misure |
| **+** | Aggiunge all'elenco il pattern in uso, con un nome tuo |
| **Angolo** | Di quanto gira il disegno: si trascina la linea o si scrivono i gradi |
| **Scala** | Quanto è grande, da 1 a 1000%. Al 100% ogni pixel del pattern è un pixel del documento, ed è il più nitido |
| **Collega al livello** | Acceso: il disegno segue il livello quando si sposta. Spento: resta fermo rispetto al documento |
| **Allinea all'origine** | Il disegno comincia dall'angolo in alto a sinistra del livello o, se non è collegato, del documento |
| **Imposta come predefinito**, **Ripristina predefinito** | Come negli altri effetti |

Con la pagina aperta il pattern si **trascina sul quadro**.

**Nella Traccia** scegli *Pattern* in **Riempimento**: compaiono gli stessi comandi. Un bordo stretto fa vedere poco del disegno: conviene una *Dimensione* di almeno 10 pixel, o una scala più piccola.

**L'elenco**

<p align="center">
  <img src="immagini/elenco-pattern.png" width="95%" alt="L'elenco dei pattern con il suo menu">
  <br><em>Figura 15.61 — L'elenco dei pattern, con le miniature e con i nomi, e il suo menu.</em>
</p>

Ce ne sono 39 già pronti, in cinque gruppi: *Tessuti*, *Geometrici*, *Superfici*, *Natura* e *Trasparenti*. Quelli dell'ultimo gruppo hanno parti vuote, dove si vede il livello. Si cercano, si scelgono e si riordinano come le sfumature (§ 15.29): un clic mette il pattern subito sul quadro, le frecce passano al successivo, doppio clic o <kbd>Esc</kbd> chiudono l'elenco.

| Voce del menu ☰ o del tasto destro | Effetto |
|---|---|
| **Nuovo pattern…** | Come il pulsante **+** |
| **Nuovo pattern da un'immagine…** | Un file intero diventa un pattern. Per non vedere le giunte, il bordo destro deve continuare nel sinistro e quello in basso in quello in alto |
| **Rinomina pattern…** (<kbd>F2</kbd>), **Elimina pattern** (<kbd>Canc</kbd>) | Gli effetti che lo usano restano come sono |
| **Sposta nel gruppo**, **Nuovo gruppo…**, **Rinomina gruppo…**, **Elimina gruppo**, **Salva gruppo…** | Per tenere in ordine l'elenco |
| **Solo testo**, **Miniature**, **Elenco…** | Come si vede l'elenco |
| **Carica pattern…**, **Salva tutti i pattern…** | Legge e scrive i file `.pat`, con i loro gruppi |
| **Aggiungi quelli inclusi che mancano**, **Ripristina pattern…** | Rimette quelli eliminati, o riporta l'elenco com'era all'inizio |

**Da sapere**

- L'**opacità** del livello attenua anche il pattern, il **riempimento** no.
- Sta sopra i pixel e sotto le sovrapposizioni sfumatura e colore: con una di queste a piena opacità non si vede.
- **Ruotando o riflettendo l'immagine** il pattern gira con lei, e resta com'era.
- Sotto il 50% le righe sottili si schiariscono, ma non spariscono.
- In **PSD** e **PSB** il pattern si salva dentro il file e resta modificabile, anche su un altro computer.
- Un pattern può avere al massimo 67 milioni di pixel.

### 15.31 La finitura lucida

La **Finitura lucida** dà al livello l'aspetto di una stoffa lucida o di una superficie satinata, con pieghe di luce e d'ombra che seguono la sua forma. È un effetto (§ 15.25): i pixel non cambiano.

<p align="center">
  <img src="immagini/finitura.png" width="95%" alt="La casa con la finitura dei valori originali, con pieghe chiare e con pieghe ad anelli">
  <br><em>Figura 15.62 — La casa con i valori originali, con pieghe chiare in Scolora, e con pieghe ad anelli date dal contorno.</em>
</p>

Si mette come gli altri effetti: *Finitura lucida…* dal pulsante **Stile** in fondo al pannello, dal menu *Livello › Stile livello*, o con un clic sul nome nella finestra Stile livello.

<p align="center">
  <img src="immagini/stile-livello-finitura.png" width="80%" alt="La pagina Finitura lucida della finestra Stile livello">
  <br><em>Figura 15.63 — La pagina Finitura lucida.</em>
</p>

ARPhoto prende due copie sfumate della forma del livello e le allontana in versi opposti: le pieghe nascono dove le due copie sono diverse.

| Comando | Effetto |
|---|---|
| **Metodo**, **Colore**, **Recenti** | Come nella Sovrapposizione colore. Con un colore scuro e *Moltiplica* le pieghe sono ombre, con uno chiaro e *Scolora* sono riflessi |
| **Opacità** | Quella della finitura, dallo 0 al 100% |
| **Angolo** | In che direzione si allontanano le due copie: 0° in orizzontale, 90° in verticale. È suo, e non segue la luce globale |
| **Distanza** | Di quanto si allontanano dal livello, da 1 a 250 pixel |
| **Dimensione** | Quanto sono morbide le pieghe, da 0 a 250 pixel. A 0 sono nette |
| **Contorno**, **Anti-alias** | La curva delle pieghe (§ 15.28). Con una che sale e scende più volte le pieghe si moltiplicano |
| **Inverti** | Accesa: il colore copre il livello, e le pieghe restano libere. Spenta: il colore sta solo sulle pieghe |
| **Imposta come predefinito**, **Ripristina predefinito** | Come negli altri effetti. I valori originali, con <kbd>Alt</kbd>+clic, sono un nero in *Moltiplica* al 50%, con angolo 90°, distanza 12, dimensione 19 e *Inverti* accesa |

Con la pagina aperta la finitura si **trascina sul quadro**: cambiano insieme angolo e distanza.

> [!TIP]
> Le pieghe dipendono dalla forma e dalla grandezza del contenuto. Su un'immagine di molti pixel i valori originali si vedono poco: conviene aumentare *Distanza* e *Dimensione* finché le pieghe arrivano al centro.

**Da sapere**

- L'**opacità** del livello attenua anche la finitura, il **riempimento** no.
- Sta sopra la Sovrapposizione colore e sotto il Bagliore interno. Con **Fondi effetti interni come gruppo** (§ 15.24) si unisce ai pixel del livello.
- **Ruotando o riflettendo l'immagine** gira anche l'angolo.
- **Unisci sotto**, occhio, cestino, filtro e salvataggio in **PSD** e **PSB** funzionano come per gli altri effetti (§ 15.25).

### 15.32 Lo smusso e l'effetto rilievo

**Smusso ed effetto rilievo** dà spessore a un livello: una luce che viene di lato schiarisce le pendenze lungo il bordo da una parte e le scurisce dall'altra. Il livello sembra un bottone, una scritta scolpita o un timbro premuto nella carta. È un effetto (§ 15.25): i pixel non cambiano.

<p align="center">
  <img src="immagini/rilievo.png" width="95%" alt="La casa con uno smusso interno morbido, con lo scalpello netto e con il rilievo a cuscinetto">
  <br><em>Figura 15.64 — La casa con uno smusso interno morbido, con lo scalpello netto e con il rilievo a cuscinetto.</em>
</p>

Si mette come gli altri effetti: *Smusso ed effetto rilievo…* dal pulsante **Stile** in fondo al pannello, dal menu *Livello › Stile livello*, o con un clic sul nome nella finestra Stile livello.

<p align="center">
  <img src="immagini/stile-livello-smusso.png" width="80%" alt="La pagina Smusso ed effetto rilievo della finestra Stile livello">
  <br><em>Figura 15.65 — La pagina Smusso ed effetto rilievo.</em>
</p>

**Il rilievo**

| Comando | Effetto |
|---|---|
| **Stile** | *Smusso esterno*: il rilievo sta attorno al livello. *Smusso interno*: sui suoi pixel. *Rilievo*: metà per parte, e il livello sembra staccarsi dal fondo. *Rilievo a cuscinetto*: metà per parte, con il bordo che sembra premuto dentro il fondo. *Rilievo traccia*: solo sulla **Traccia** del livello (più sotto) |
| **Tecnica** | *Morbida*: spigoli arrotondati. *Scalpello netto*: spigoli vivi, per scritte e forme nette. *Scalpello morbido*: come il netto, ma segue meglio i bordi sfumati |
| **Profondità** | Quanto sono ripide le pendenze, dall'1 al 1000%: più sono ripide, più luci e ombre sono forti |
| **Direzione** | *Su*: il livello sporge. *Giù*: è scavato, e luci e ombre si scambiano |
| **Dimensione** | Quanto è largo il rilievo, da 0 a 250 pixel |
| **Attenua** | Quanto si sfumano luci e ombre, da 0 a 16 pixel. Toglie i segni troppo netti dello scalpello |

**La luce**

| Comando | Effetto |
|---|---|
| **Luce** | Nel cerchio si trascina il segno: la direzione è l'**Angolo**, la distanza dal centro l'**Altezza**. Una luce bassa è radente, una a 90° viene da sopra e lascia vedere solo le ombre |
| **Usa luce globale** | Angolo e altezza sono quelli di tutto il documento (§ 15.27): cambiandoli qui si muovono anche le ombre che li seguono. Spenta, lo smusso ha una luce sua |
| **Lucentezza**, **Anti-alias** | Il contorno (§ 15.28) che dice quanta luce si vede per ogni inclinazione. Con una curva a onde la superficie sembra di metallo |
| **Luci**, **Ombre** | Metodo di fusione, colore e opacità delle parti in luce e di quelle in ombra |
| **Imposta come predefinito**, **Ripristina predefinito** | Come negli altri effetti. I valori originali, con <kbd>Alt</kbd>+clic, sono uno smusso interno morbido, profondità 100%, dimensione 7, luci bianche in *Scolora* e ombre nere in *Moltiplica*, tutte e due al 50% |

> [!TIP]
> Per una scritta scolpita: *Smusso interno*, *Scalpello netto* e una **Dimensione** abbastanza grande da far incontrare le pendenze al centro delle lettere. Se resta solo l'effetto che ti serve, porta a 0 il **Riempimento** del livello (§ 15.18).

**Il contorno del rilievo**

Le pendenze di uno smusso salgono sempre allo stesso modo, dal bordo alla cima. La voce **Contorno**, nell'elenco sotto *Smusso ed effetto rilievo*, cambia la loro forma con una curva (§ 15.28): lo spigolo diventa una gola, un gradino, una cornice con più modanature.

<p align="center">
  <img src="immagini/rilievo-contorno.png" width="95%" alt="La casa con uno smusso interno senza contorno, con un contorno ad anello doppio e con il rilievo traccia">
  <br><em>Figura 15.66 — La casa con uno smusso interno senza contorno, con un contorno ad anello doppio e con il rilievo traccia.</em>
</p>

Un clic sul nome apre la pagina e accende il contorno, e anche lo smusso se era spento. La casella lo spegne senza perdere le scelte. Con lo smusso spento la pagina è grigia, ma il contorno resta: riaccendendolo torna.

<p align="center">
  <img src="immagini/stile-livello-contorno.png" width="80%" alt="La pagina Contorno del rilievo della finestra Stile livello">
  <br><em>Figura 15.67 — La pagina Contorno del rilievo.</em>
</p>

| Comando | Effetto |
|---|---|
| **Contorno** | La curva: da sinistra, il bordo del rilievo, a destra, la sua cima. Un clic sul disegno la modifica, la freccia apre l'elenco |
| **Anti-alias** | Ammorbidisce i salti di una curva ripida |
| **Intervallo** | La parte del rilievo su cui si stende la curva, da 0 a 100%: più è piccola, più la curva si raccoglie vicino al bordo. All'inizio è 50%. Con *Rilievo*, *Rilievo a cuscinetto* e la traccia centrata la curva copre sempre tutto, e il comando è grigio |

> [!TIP]
> Non è la **Lucentezza** della pagina dello smusso: quella cambia la luce su una superficie che resta uguale, questa cambia la superficie. Si possono usare insieme.

**La texture**

La voce **Texture**, sotto *Contorno*, mette un pattern (§ 15.30) in rilievo sulla superficie: la luce ne segue i solchi, e il livello sembra di cuoio, di muro o di metallo battuto. Del pattern conta solo quanto è chiaro ogni punto, non il colore: le parti scure sporgono e quelle chiare sono scavate. Il colore del livello resta il suo.

<p align="center">
  <img src="immagini/rilievo-texture.png" width="95%" alt="La casa con uno smusso interno senza texture, con una texture a mattoni e con la stessa texture invertita, più grande e più profonda">
  <br><em>Figura 15.68 — La casa con uno smusso interno senza texture, con una texture a mattoni, e con la stessa invertita, più grande e più profonda.</em>
</p>

Un clic sul nome apre la pagina e accende la texture, e anche lo smusso se era spento. La casella la spegne senza perdere le scelte.

<p align="center">
  <img src="immagini/stile-livello-texture.png" width="80%" alt="La pagina Texture del rilievo della finestra Stile livello">
  <br><em>Figura 15.69 — La pagina Texture del rilievo.</em>
</p>

| Comando | Effetto |
|---|---|
| **Profondità** | Quanto il disegno segna la superficie, da -1000 a +1000%. All'inizio è +100%. Sotto lo zero sporgono le parti chiare; a 0 il disegno non si vede. Metà del cursore, da ogni parte, arriva al 100%: lì si regola con precisione |
| **Inverti** | Scambia le parti che sporgono con quelle scavate |
| **Pattern**, **+** | L'elenco dei pattern, lo stesso della sovrapposizione. Un punto trasparente vale come bianco |
| **Scala** | Quanto è grande il disegno, da 1 a 1000% |
| **Collega al livello**, **Allinea all'origine** | Come nella sovrapposizione |

Con la pagina aperta la texture si **trascina sul quadro**. Funziona con ogni stile e tecnica, e insieme al contorno: con *Smusso esterno* si vede attorno al livello, con *Rilievo traccia* solo sulla traccia. I valori predefiniti la ricordano insieme allo smusso.

> [!TIP]
> La grana copre tutto il livello, anche dove lo smusso è finito. Per avere solo quella, senza spigoli, porta a 0 la **Dimensione** dello smusso; se è troppo marcata abbassa la profondità della texture, o alza **Attenua**.

**Il rilievo traccia**

Con lo stile *Rilievo traccia* luci e ombre stanno solo sulla **Traccia** (§ 15.26), che sembra una cornice o un tubo attorno al livello. Il rilievo sta dalla parte del bordo in cui è la traccia: fuori se è *Esterna*, dentro se è *Interna*, metà e metà se è *Centrata*. Funziona con ogni riempimento della traccia: colore, sfumatura e pattern. Con la traccia a opacità 0 resta il solo rilievo; se però è accesa *Sovrastampa* non si vede niente.

Senza una traccia accesa non si vede niente: la finestra lo dice in basso, e basta accendere *Traccia* nell'elenco.

> [!TIP]
> Perché il rilievo riempia tutta la traccia, dai alla **Dimensione** dello smusso lo stesso valore di quella della traccia.

**Da sapere**

- L'**opacità** del livello attenua anche il rilievo, il **riempimento** no.
- Il rilievo sta sopra tutti gli altri effetti, anche sopra la **Traccia**.
- Quello che esce dal bordo segue la sagoma del livello e della sua maschera. Con **La maschera di livello nasconde gli effetti** (§ 15.24) si ferma alla maschera.
- **Ruotando o riflettendo l'immagine** girano anche la luce e la texture.
- **Unisci sotto**, occhio, cestino, filtro e salvataggio in **PSD** e **PSB** funzionano come per gli altri effetti (§ 15.25).

### 15.33 Più copie dello stesso effetto

Un livello può avere più volte lo stesso effetto, con valori diversi: tre tracce una dentro l'altra, un'ombra vicina e scura con una larga e leggera, due sfumature sovrapposte.

<p align="center">
  <img src="immagini/effetti-copie.png" width="95%" alt="La casa con una traccia, con tre tracce di colori diversi e con due ombre esterne">
  <br><em>Figura 15.70 — La casa con una traccia sola, con tre tracce una dentro l'altra e con due ombre dello stesso colore ma di direzione diversa.</em>
</p>

Le copie si fanno nella finestra **Stile livello** (§ 15.24), con il pulsante **+** a destra del nome. Ce l'hanno cinque effetti: **Traccia**, **Ombra interna**, **Sovrapposizione colore**, **Sovrapposizione sfumatura** e **Ombra esterna**. Ognuno può averne fino a dieci.

<p align="center">
  <img src="immagini/stile-livello-copie.png" width="80%" alt="La finestra Stile livello con tre tracce nell'elenco">
  <br><em>Figura 15.71 — Tre tracce nell'elenco. In basso, i pulsanti per aggiungere, spostare e togliere.</em>
</p>

| Comando | Effetto |
|---|---|
| **+** accanto al nome | Mette una copia **sopra** questa, accesa e con gli stessi valori, e ne apre la pagina. Con dieci copie è grigio |
| Bacchetta in fondo all'elenco | Apre il menu dell'elenco (qui sotto) |
| **Freccia su**, **Freccia giù** | Scambia la copia scelta con quella accanto. Si spostano solo le copie dello stesso effetto: l'ordine fra effetti diversi è fisso |
| **Cestino** | Toglie dall'elenco l'effetto scelto, e dal livello. Vale per tutti gli effetti, anche per l'ultima copia: si riprende dal menu |

Il menu della bacchetta:

| Voce | Effetto |
|---|---|
| Nome di un effetto | Lo aggiunge con i suoi valori predefiniti, sopra le copie che ci sono già. È grigio se l'effetto c'è e non ammette copie, o se ne ha già dieci |
| **Mostra tutti gli effetti** | Rimette nell'elenco, spenti, gli effetti tolti |
| **Elimina effetti spenti** | Toglie dall'elenco tutte le righe senza spunta |
| **Ripristina elenco predefinito** | Una riga per effetto, tutte spente. Gli effetti del livello si tolgono |

**L'ordine conta**: la copia più in alto copre le altre. Una copia appena fatta è uguale a quella di sotto e la nasconde: per vederle tutte e due va cambiata, per esempio dando a quella di sotto una dimensione più grande.

> [!TIP]
> Per una cornice a più colori: accendi *Traccia* larga 30, premi **+** e porta la nuova a 20 con un altro colore, poi ancora **+** e 10.

**Nel pannello Livelli** ogni copia ha la sua riga, con il suo **occhio**; il **doppio clic** apre proprio quella, e trascinandola sul **cestino** si elimina solo lei.

**Da sapere**

- ARPhoto ricorda quali righe ci sono nell'elenco, copie comprese, e le ripropone spente la volta dopo, anche su un altro livello e dopo aver chiuso il programma. *Ripristina elenco predefinito* lo riporta all'inizio.
- Con più tracce, *Sovrastampa* vale per tutte se è accesa in una: ognuna si mescola con quelle che ha sotto. Se è spenta in tutte, dove due tracce si incrociano resta quella più in alto.
- *Rilievo traccia* (§ 15.32) dà rilievo a tutte le tracce insieme. Se una è *Esterna* e una *Centrata*, segue quella che esce di più dal livello (una centrata esce per metà della sua dimensione) o, a parità, quella più in alto nell'elenco.
- Trascinando un'ombra o una sfumatura sul quadro si sposta la copia della pagina aperta. Le ombre che usano la luce globale girano comunque insieme (§ 15.27): per averne due in direzioni diverse, togli *Usa luce globale* a una.
- Le copie si salvano ancora modificabili in **PSD** e **PSB**.

### 15.34 Copiare, spostare, nascondere e scalare gli stili

Lo **stile** di un livello è l'insieme delle sue opzioni di fusione (§ 15.24) e dei suoi effetti. Una volta trovato quello giusto si può riusare su altri livelli, spostare, togliere o adattare a un'immagine di un'altra misura, senza riaprire la finestra.

I comandi sono in **Livello › Stile livello** e nel menu del tasto destro sulle righe degli effetti. *Copia*, *Incolla*, *Cancella* e *Cancella stili disattivati di tutti i livelli* sono anche nel menu del tasto destro sulla riga di un livello.

**Copiare, incollare, cancellare**

| Comando | Effetto |
|---|---|
| **Copia stile livello** | Mette da parte lo stile del livello selezionato. Il livello non cambia, quindi va bene anche se è bloccato. È grigio se non c'è niente da copiare |
| **Incolla stile livello** | Dà quello stile a tutti i livelli selezionati, anche di un altro documento |
| **Cancella stile livello** | Toglie gli effetti dei livelli selezionati e rimette le opzioni di un livello nuovo: *Normale* (*Attraversa* per un gruppo), opacità e riempimento 100 |
| **Cancella stili di livello disattivati** | Toglie dai livelli selezionati gli effetti con l'occhio chiuso. Se è chiuso l'occhio della riga *Effetti*, li toglie tutti |
| **Cancella stili disattivati di tutti i livelli** | Lo stesso, su tutto il documento |

Incollando:

- le **opzioni di fusione** si sostituiscono tutte: metodo, opacità, riempimento, canali, foratura, *Fondi se*;
- gli **effetti** si uniscono a quelli del livello. Un effetto copiato prende il posto di quello dello stesso tipo; i tipi che lo stile copiato non ha restano. Con più copie la prima sostituisce la prima, la seconda la seconda;
- un effetto copiato **spento** non sostituisce niente. Un livello senza effetti, invece, li riceve tutti, anche quelli spenti;
- le ombre che usano la **luce globale** prendono l'angolo del documento in cui arrivano;
- nome, maschera, blocchi e ritaglio non fanno parte dello stile.

> [!TIP]
> Per avere sul livello solo lo stile copiato, senza mescolarlo con gli effetti di prima, usa *Cancella stile livello* e poi *Incolla*.

**Spostare un effetto su un altro livello**

<p align="center">
  <img src="immagini/effetti-trascina.png" width="80%" alt="La Traccia della Casa trascinata con Alt su Monti, e il risultato nel pannello">
  <br><em>Figura 15.72 — Con Alt una copia della Traccia va dalla Casa ai Monti. Il + accanto al nome dice che è una copia.</em>
</p>

| Trascinare | Effetto |
|---|---|
| La riga di un effetto | L'effetto passa all'altro livello, acceso. Se quello ne ha già uno dello stesso tipo si aggiunge sopra, come copia; se il tipo non ammette copie (§ 15.33) lo sostituisce |
| *fx* o la riga *Effetti* | Passano tutti insieme, e **prendono il posto** di quelli dell'altro livello |
| Con <kbd>Alt</kbd> | Va una copia, e il livello di partenza resta com'è |
| Fino al bordo dell'elenco | L'elenco scorre da solo |
| <kbd>Esc</kbd> | Rinuncia |

Il livello che riceverà l'effetto si colora. Le opzioni di fusione restano dove sono. *Sposta effetti di livello*, nel menu, ricorda questi gesti nella barra di stato.

**Nascondere tutti gli effetti**

<p align="center">
  <img src="immagini/livelli-effetti-nascosti.png" width="38%" alt="Le righe degli effetti attenuate nel pannello Livelli">
  <br><em>Figura 15.73 — Con gli effetti nascosti le righe sono attenuate, ma gli occhi restano come li hai lasciati.</em>
</p>

**Nascondi tutti gli effetti** li spegne in tutto il documento con un comando solo, per vedere i livelli nudi o lavorare più in fretta; **Mostra tutti gli effetti** li riporta. Gli occhi delle singole righe non cambiano: quelli che erano chiusi lo restano. Finché sono nascosti, anche le immagini salvate, unite o appiattite sono senza effetti. In **PSD** e **PSB** il documento ricorda che sono nascosti.

**Scalare gli effetti**

Ingrandendo un'immagine gli effetti restano della misura di prima, e una traccia di 3 pixel diventa troppo sottile. **Scala effetti…** li adatta tutti insieme.

<p align="center">
  <img src="immagini/scala-effetti.png" width="50%" alt="La finestra Scala effetti">
  <br><em>Figura 15.74 — La finestra Scala effetti.</em>
</p>

<p align="center">
  <img src="immagini/effetti-scala.png" width="95%" alt="La casa con gli effetti al 100, al 300 e all'800 per cento">
  <br><em>Figura 15.75 — Traccia e ombra della casa al 100, al 300 e all'800%.</em>
</p>

| Comando | Effetto |
|---|---|
| **Scala** | Da 1 a 1000%. Il cursore arriva a 400; per valori più alti si scrive il numero |
| **Anteprima** | Mostra il risultato sul quadro mentre si sceglie |

Vale per tutti i livelli selezionati che hanno un effetto acceso, e nei loro effetti cambia anche quelli spenti.

| Cambiano | Restano uguali |
|---|---|
| Dimensione di tracce, ombre, bagliori, finitura e smusso; distanza di ombre e finitura; *Attenua* dello smusso; scala dei pattern | Opacità, angoli, estensione, disturbo, intervallo, profondità, contorni, scala e posizione delle sfumature |

Le misure si arrotondano al pixel e non superano il massimo del loro campo: se succede, la finestra dice quante si fermano. Per questo scalando prima al 10% e poi al 1000% non si torna ai valori di partenza: meglio **Annulla**.

**Da sapere**

- Lo **Sfondo** e i livelli con il blocco *Tutto*, loro o del gruppo, non cambiano. Se fra i selezionati ce n'è qualcuno, la barra di stato dice quanti livelli sono cambiati.
- Ogni comando, su quanti livelli sia, è una riga sola della Cronologia. *Copia stile livello* non ne crea.
- Lo stile copiato resta fino alla copia successiva o alla chiusura di ARPhoto.

### 15.35 Trasformare gli effetti in livelli

**Crea livello** trasforma gli effetti di un livello in livelli normali: un'ombra può avere la sua maschera, stare sotto un altro livello, cambiare opacità e metodo o sparire da sola. In cambio non si regolano più dalla finestra Stile livello.

Il comando è in **Livello › Stile livello** e nel menu del tasto destro sulle righe degli effetti. Con più effetti accesi si chiama **Crea livelli**. È grigio se sono selezionati più livelli o nessuno, se il livello non ha effetti accesi, o se lui o il suo gruppo hanno il blocco *Tutto*.

<p align="center">
  <img src="immagini/crea-livelli.png" width="85%" alt="Il pannello Livelli prima e dopo Crea livelli">
  <br><em>Figura 15.76 — La Casa con quattro effetti, e i livelli che prendono il loro posto. L'immagine sul quadro è la stessa.</em>
</p>

**Dove vanno i livelli**

| Effetto | Livelli creati | Dove |
|---|---|---|
| Smusso *Rilievo* | Ombre e luci del rilievo | Sopra tutto, non ritagliati |
| Smusso *interno* | Ombre e luci dello smusso interno | Ritagliati sul livello |
| Smusso *esterno* | Ombre e luci dello smusso esterno | Sotto il livello |
| Smusso *Rilievo a cuscinetto* e *Rilievo traccia* | Ombre e luci del rilievo interno, e quelle del rilievo esterno | Ritagliati sul livello, e sotto |
| Traccia *Interna*, *Esterna*, *Centrata* | Traccia interna, traccia esterna, tutte e due | Ritagliata sul livello, sotto, una e una |
| Ombra interna, bagliore interno, finitura, colore, sfumatura, pattern | Uno per effetto | Ritagliati sul livello |
| Bagliore esterno, ombra esterna | Uno per effetto | Sotto il livello |

- Ogni livello prende il nome dal livello e dall'effetto: *Casa - ombra esterna*. Le copie dello stesso effetto (§ 15.33) hanno un numero.
- Se il livello ha già dei livelli ritagliati e un metodo diverso da *Normale*, o il riempimento sotto 100, ombra interna, bagliore interno, finitura e smusso non si ritagliano: hanno già la forma del livello, e così i colori dei ritagliati non cambiano. Se c'è anche una sovrapposizione o una traccia interna, si ritagliano tutti.
- Il metodo di fusione è quello dell'effetto, e la sua opacità diventa il **riempimento**. Se il livello è semitrasparente, i livelli che non sono ritagliati hanno anche la sua opacità.
- Tengono l'etichetta di colore, e restano nello stesso gruppo. Resta selezionato il livello di partenza.
- Gli effetti con l'occhio chiuso si perdono.
- I livelli sono grandi come il quadro: la parte di un'ombra o di un bagliore che ne esce non entra nel livello.
- Se gli effetti non si vedevano (livello nascosto, occhio della riga *Effetti* chiuso, *Nascondi tutti gli effetti*) i livelli nascono nascosti, e l'immagine non cambia.

**L'avviso**

<p align="center">
  <img src="immagini/crea-livelli-avviso.png" width="60%" alt="L'avviso di Crea livelli">
  <br><em>Figura 15.77 — L'avviso prima di creare i livelli.</em>
</p>

*Non chiedere più* lo spegne; si riaccende da **Opzioni pannello…** (§ 15.4).

**Quando l'immagine può cambiare un po'**

Con un livello normale l'immagine resta quella di prima. Alcuni effetti però si mescolano con il loro livello in un modo che livelli separati non possono ripetere del tutto:

| Caso | Che cosa cambia |
|---|---|
| Livello con un metodo diverso da *Normale* e bordi sfumati | I colori lungo il bordo, dove c'è un effetto esterno |
| Livello **ritagliato** su un altro, o con altri ritagliati e un metodo suo | I colori dove è semitrasparente |
| Traccia interna o centrata con una sfumatura o un pattern trasparenti | I colori della traccia lungo il bordo |
| *Dissolvi*, del livello o dell'effetto | I puntini sono in altri posti; nelle parti quasi trasparenti di un'ombra qualcuno ha una tinta un po' diversa |
| *Fondi effetti interni come gruppo* con un metodo o un riempimento | I colori degli effetti interni |
| Ombra con *Il livello fora l'ombra esterna* spento, sotto un livello con la foratura | L'ombra non si vede più attraverso il livello |

> [!TIP]
> Se il risultato non convince, **Annulla** riporta gli effetti com'erano: tutto il comando è una riga sola della Cronologia. Per continuare a regolarli tenendo anche i livelli, prima duplica il livello (§ 15.6) e nascondi la copia.

### 15.36 Gli stili già pronti

Uno **stile** raccoglie effetti e opzioni di fusione sotto un nome: con un clic un livello diventa d'oro, di legno o un'insegna luminosa. ARPhoto ne ha 34, in sei gruppi, e se ne aggiungono di propri.

<p align="center">
  <img src="immagini/stili-esempi.png" width="85%" alt="La casa del paesaggio con sei stili diversi">
  <br><em>Figura 15.78 — La stessa casa con *Oro lucido*, *Legno intagliato*, *Caramella*, *Insegna azzurra*, *Fumetto* e *Adesivo*.</em>
</p>

L'elenco è uno solo per tutto il programma, e si trova in due posti:

| Dove | Quando serve |
|---|---|
| Pannello **Stili** (**Finestra › Stili**) | Per dare uno stile ai livelli mentre si lavora |
| Pagina **Stili** della finestra Stile livello (§ 15.24) | Per partire da uno stile e regolarne gli effetti prima di confermare |

**Il pannello**

<p align="center">
  <img src="immagini/stili-pannello.png" width="95%" alt="Il pannello Stili accanto al quadro">
  <br><em>Figura 15.79 — Il pannello Stili, sopra i Livelli. La casa ha lo stile *Caramella*, che è anche fra quelli usati di recente. La riga Monti è accesa perché ci si sta trascinando sopra uno stile.</em>
</p>

Fermando il puntatore su uno stile, il quadro mostra come starebbe sui livelli selezionati; spostandosi torna com'era. Finché non si fa clic non cambia niente.

| Gesto | Effetto |
|---|---|
| **Clic** su uno stile | Lo dà a tutti i livelli selezionati. I suoi effetti **prendono il posto** di quelli che c'erano |
| **Trascinarlo** su una riga dei Livelli | Lo dà a quel livello, che diventa quello attivo |
| **Trascinarlo** sul quadro | Lo dà al livello che si vede in quel punto |
| Trascinarlo tenendo <kbd>Shift</kbd> | **Aggiunge** i suoi effetti a quelli del livello, invece di sostituirli |
| <kbd>Ctrl</kbd>+clic / <kbd>Shift</kbd>+clic | Evidenzia più stili, uno per volta o tutti quelli in mezzo, senza darli: serve per spostarli, eliminarli o esportarli insieme |
| Frecce e <kbd>Invio</kbd> | Si spostano fra gli stili / danno quello scelto |
| Tasto destro | Il menu dello stile o del gruppo |

Il primo del gruppo *Di base*, con la barra rossa, è **Nessuno stile**: toglie tutti gli effetti e rimette le opzioni di fusione di un livello nuovo.

**Cercarli.** Il campo in alto filtra mentre si scrive, per nome dello stile o del gruppo. *Usati di recente* tiene gli ultimi otto.

**Nella finestra Stile livello**

<p align="center">
  <img src="immagini/stile-livello-stili.png" width="80%" alt="La finestra Stile livello con la pagina Stili">
  <br><em>Figura 15.80 — La pagina Stili. A sinistra sono accesi gli effetti dello stile scelto.</em>
</p>

Il clic riempie la finestra con gli effetti dello stile: si passa alle loro pagine, si cambia quello che serve e si conferma con **OK**. **Annulla** lascia il livello com'era.

**Fare uno stile nuovo**

<p align="center">
  <img src="immagini/nuovo-stile.png" width="55%" alt="La finestra Nuovo stile">
  <br><em>Figura 15.81 — La finestra Nuovo stile, con la miniatura di quello che si sta salvando.</em>
</p>

Si parte da un livello che ha già l'aspetto giusto, con il **+** in fondo al pannello, con *Nuovo stile…* del menu **☰** o con il pulsante **Nuovo stile…** della finestra Stile livello.

| Opzione | Effetto |
|---|---|
| **Nome** | Quello che si legge passando sopra lo stile, e con cui si cerca |
| **Includi effetti di livello** | Spenta, lo stile non tocca gli effetti del livello a cui si dà |
| **Includi opzioni di fusione** | Metodo, opacità, riempimento e fusione avanzata. Spenta, restano quelle del livello |

**Metterli in ordine**

Le voci sono nel menu **☰** e in quello del tasto destro.

| Comando | Effetto |
|---|---|
| **Rinomina stile…**, **Elimina stile** | Cambia il nome; toglie dall'elenco gli stili evidenziati |
| **Nuovo gruppo…** | Un gruppo vuoto o, con più stili evidenziati, con loro dentro |
| **Sposta nel gruppo** | Li porta in un gruppo che c'è già |
| **Trascinare** stili e gruppi | Cambia l'ordine; un segno mostra dove vanno |
| **Rinomina gruppo…**, **Elimina gruppo**, **Esporta gruppo…** | Su tutto il gruppo |
| **Importa stili…** | Aggiunge quelli di un file `.asl`, con i loro gruppi e i pattern che usano |
| **Esporta tutti gli stili…**, **Esporta gli stili evidenziati…** | Li salva in un file `.asl` |
| **Aggiungi quelli inclusi che mancano** | Rimette quelli di ARPhoto che erano stati eliminati |
| **Ripristina stili…** | L'elenco torna quello incluso; i propri vanno persi, quindi prima conviene esportarli |
| **Solo testo**, **Miniature** o **Elenco con miniature**, piccole o grandi | Come si vede l'elenco |
| **Mostra il campo per cercare**, **Mostra quelli usati di recente**, **Anteprima sul quadro passandoci sopra** | Accendono o spengono queste parti |

**I valori con cui nascono gli effetti**

Due comandi di **Livello › Stile livello** lavorano su tutti gli effetti del livello insieme:

- **Imposta come stile predefinito**: i loro valori sono quelli con cui nasceranno i prossimi effetti dello stesso tipo. Con più copie di un effetto conta la prima;
- **Ripristina stile predefinito**: gli effetti del livello riprendono i valori predefiniti.

**Da sapere**

- Dare uno stile, anche a molti livelli, è **una riga sola** della Cronologia (*Applica stile*).
- Lo **Sfondo** e i livelli con il blocco *Tutto* non cambiano; se fra i selezionati ce n'è qualcuno, la barra di stato dice quanti livelli sono cambiati. Un **gruppo** prende lui lo stile, e i livelli dentro restano com'erano.
- Le misure seguono la risoluzione: uno stile nato a 72 ppi, in un documento a 300 ppi, ha ombre e tracce grandi in proporzione.
- Un livello non resta legato al suo stile: cambiare o eliminare lo stile dall'elenco non cambia i livelli che lo hanno.
- Gli stili che usano la luce globale seguono quella del documento (§ 15.27).

> [!TIP]
> Uno stile con le sole opzioni di fusione è comodo per dare lo stesso metodo e la stessa opacità a molti livelli, lasciando a ognuno i suoi effetti.

### 15.37 I livelli di riempimento: Tinta unita

Un **livello di riempimento** non contiene pixel dipinti, ma una regola: qui, *tutto il quadro di questo colore*. Il colore si cambia quando si vuole, il livello copre sempre l'immagine intera e la sua maschera decide dove si vede. Serve per un fondo, per dare un'atmosfera a una foto o per colorare un livello su cui è ritagliato.

<p align="center">
  <img src="immagini/riempimento-tinta.png" width="95%" alt="La scelta del colore di una tinta unita, con il quadro in anteprima">
  <br><em>Figura 15.82 — Un tramonto con un solo livello: una tinta arancione al 45%, sopra tutti gli altri. Il quadro cambia mentre si sceglie il colore.</em>
</p>

**Crearne uno**

<p align="center">
  <img src="immagini/riempimento-menu.png" width="50%" alt="Il menu dei livelli di riempimento e di regolazione">
  <br><em>Figura 15.83 — Il menu del cerchio a metà, in basso nel pannello Livelli. Le voci grigie arrivano con le loro funzioni.</em>
</p>

| Da dove | Che cosa succede |
|---|---|
| Il **cerchio a metà** in basso nei Livelli › **Tinta unita…** | Si sceglie subito il colore |
| <kbd>Alt</kbd>+clic sulla stessa voce | Prima la finestra *Nuovo livello di riempimento*, poi il colore |
| **Livello › Nuovo livello di riempimento › Tinta unita…** | Come sopra: prima la finestra. Con <kbd>Alt</kbd>, subito il colore |

La finestra ha le stesse scelte di *Nuovo livello* (§ 15.5): nome, etichetta, ritaglio sul livello sotto, metodo, opacità, posizione. Il livello nasce sopra quello attivo, con una **maschera bianca** pronta; per non averla si spegne *Usa maschere predefinite sui livelli di riempimento* in **Opzioni pannello…** (§ 15.4).

**Scegliere il colore**

Finché la finestra è aperta il livello si vede già sul quadro, nei Livelli e nelle Proprietà, ma nel documento non c'è ancora: **OK** lo crea, **Annulla** o <kbd>Esc</kbd> non lasciano niente, nemmeno una riga nella Cronologia.

| Per | Fare |
|---|---|
| Scegliere a occhio | La barra della luminosità e il campo dei colori, o le tinte più chiare e più scure sotto |
| Scrivere un colore | La terza scheda: valori e codice esadecimale; il codice vale appena è completo |
| Riprenderne uno usato | **Recenti**: gli ultimi dieci, in comune con gli effetti |
| **Prenderlo dall'immagine** | Clic sul quadro. Finché si tiene premuto il riempimento si nasconde, così si vede che cosa si prende; si può anche trascinare |
| Spostare la vista | Rotellina e tasto centrale sul quadro, come sempre |

Fuori dall'immagine, o dove è trasparente, il contagocce lascia il colore di prima. Si parte dall'ultimo colore usato, o dal nero.

**Cambiarlo dopo**

<p align="center">
  <img src="immagini/riempimento-proprieta.png" width="42%" alt="Le Proprietà di una tinta unita e la sua riga nei Livelli">
  <br><em>Figura 15.84 — Il colore in cima alle Proprietà, sopra i comandi della maschera, e la riga del livello con il suo quadratino.</em>
</p>

- **Doppio clic sulla miniatura**, **Livello › Opzioni contenuto livello…**, la stessa voce del tasto destro, o clic sul colore nelle **Proprietà**: si riapre la scelta.
- Un clic su un colore **recente** delle Proprietà lo dà subito.
- Con **più riempimenti selezionati** cambiano tutti insieme, in una riga sola della Cronologia. Si parte dal colore del più alto; gli altri livelli selezionati non cambiano, e nemmeno i riempimenti bloccati del tutto.

**Trasformarlo in pixel**

Per dipingerci sopra, o per unirci altri livelli, un riempimento va **rasterizzato**: l'immagine non cambia, ma il colore non si sceglie più.

| Livello › Rasterizza | Che cosa trasforma |
|---|---|
| **Riempimento**, **Livello** | I riempimenti selezionati, e quelli dentro i gruppi selezionati. *Rasterizza livello* è anche nel tasto destro |
| **Tutti i livelli** | Tutti quelli del documento, anche nascosti |

Maschera, effetti, metodo e opacità restano.

**Da sapere**

- Un riempimento copre il quadro **anche se cambia**: ruotando l'immagine, o copiandolo in un documento più grande, non restano parti scoperte.
- I blocchi **Trasparenza** e **Immagine** sono grigi: non ci sono pixel da proteggere. Gli altri funzionano come sempre (§ 15.12).
- **Unisci sotto**: un riempimento si può unire al livello sotto, ma non riceverne altri. La barra di stato lo dice.
- La sua maschera si può regolare, copiare e togliere, ma non **applicare**: prima va rasterizzato.
- Il filtro **Tipo** ha un pulsante per i livelli di riempimento (§ 15.15).
- In **PSD** e **PSB** resta un livello di riempimento, con il colore ancora da cambiare nei programmi che lo prevedono. Negli altri formati conta l'immagine.

> [!TIP]
> Per cambiare la tinta di un solo oggetto, metti il riempimento sopra il suo livello, ritaglialo (<kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>G</kbd>) e prova i metodi *Colore* o *Luce soffusa*.

> [!NOTE]
> Dipingere sulla maschera arriva con i pennelli, e così far nascere la maschera da una selezione. I colori delle raccolte (il pulsante grigio accanto ai recenti) arrivano con il pannello *Campioni*.

### 15.38 I livelli di riempimento: Sfumatura

Come la tinta unita (§ 15.37), ma con una **sfumatura** al posto del colore: un cielo, un fondo, una luce che si spegne verso un angolo. Copre sempre tutto il quadro, ha la sua maschera e si cambia quando si vuole. Con una sfumatura che finisce nella **trasparenza**, il livello sotto si vede solo da una parte.

<p align="center">
  <img src="immagini/riempimento-sfumatura.png" width="95%" alt="La finestra Riempimento sfumatura, con il cielo del paesaggio che è diventato un tramonto">
  <br><em>Figura 15.85 — Un tramonto fra il cielo e il sole: il quadro, i Livelli e le Proprietà mostrano già la sfumatura che si sta scegliendo.</em>
</p>

**Crearne uno**

Dal **cerchio a metà** in basso nei Livelli, o da **Livello › Nuovo livello di riempimento › Sfumatura…**. La finestra con nome, metodo e opacità, <kbd>Alt</kbd> e la maschera bianca funzionano come per la tinta unita. Si parte dall'ultima sfumatura confermata, rimessa al centro; la prima volta va dal nero al bianco.

**La finestra**

| Opzione | Che cosa fa |
|---|---|
| **Sfumatura** | Un clic sulla barra la **modifica**: colori, opacità, disturbo. La freccia apre l'elenco, uguale a quello degli effetti (§ 15.29) |
| **Inverti** | Scambia l'inizio e la fine |
| **Passaggi** | Come si va da un colore all'altro: *Uniforme*, *Percettivo*, *Lineare*, *Classico*, *Strisce* |
| **Dithering** | Mescola appena i punti vicini, contro le strisce nelle sfumature lunghe |
| **Stile** | *Lineare*, *Radiale*, *Ad angolo*, *Riflessa*, *A rombo* |
| **Allinea al livello** | Accesa, la sfumatura va da un bordo all'altro della parte che la **maschera** lascia vedere, e la segue se la maschera cambia. Spenta, si misura su tutto il documento |
| **Angolo** | La direzione: 0° verso destra, 90° verso l'alto |
| **Scala** | Quanto è lunga, da **1 a 1000%**. Il cursore copre i valori più usati, il campo tutti |
| **Rimetti al centro** | Annulla lo spostamento fatto trascinando |
| **Adatta al documento** | Mette la sfumatura al centro e trova la scala con cui il primo e l'ultimo colore cadono proprio sui bordi, con ogni stile e angolo |

Con la finestra aperta la sfumatura si **trascina sul quadro**; rotellina e tasto centrale spostano la vista, come sempre. **OK** conferma, **Annulla** o <kbd>Esc</kbd> non lasciano niente.

**Cambiarlo dopo**

<p align="center">
  <img src="immagini/riempimento-sfumatura-proprieta.png" width="42%" alt="Le Proprietà di un riempimento sfumatura e la sua riga nei Livelli">
  <br><em>Figura 15.86 — Tutte le opzioni nelle Proprietà, sopra quelle della maschera. Nella riga del livello la miniatura mostra la sfumatura.</em>
</p>

- **Doppio clic sulla miniatura** o **Livello › Opzioni contenuto livello…** riaprono la finestra. Lo fa anche un clic sulla barra delle Proprietà.
- Nelle **Proprietà** si cambia tutto senza aprire niente: la freccia accanto alla barra apre l'elenco; *Angolo* e *Scala* hanno campo, cursore ed etichetta da trascinare (§ 15.22).
- Con **più riempimenti sfumatura selezionati** le Proprietà cambiano solo quello che si tocca: con un angolo nuovo, ognuno tiene i suoi colori.

**Da sapere**

- Ruotando o riflettendo l'immagine la sfumatura gira con lei.
- Gli **effetti** (traccia, ombra…) seguono la maschera anche dove la sfumatura è trasparente. I bordi del quadro non contano: con una maschera tutta bianca una traccia o un'ombra non si vede. Per farli seguire i colori si rasterizza il livello e, in *Stile livello*, si accende *La trasparenza dà forma al livello* (§ 15.24).
- In **PSD** e **PSB** resta un riempimento sfumatura, da cambiare nei programmi che lo prevedono. Una sfumatura a disturbo ci arriva con al massimo 100 colori, quindi un po' semplificata.
- Rasterizzare, unire, bloccare e filtrare: come per la tinta unita.

> [!TIP]
> Per scurire solo il cielo di una foto, usa *Dal primo piano a trasparente* (con il nero come primo piano), angolo −90° e metodo *Moltiplica*: il nero sta in alto e si perde scendendo.

### 15.39 I livelli di riempimento: Pattern

Come la tinta unita (§ 15.37), ma con un **pattern**: un disegno piccolo che si ripete, come mattoni, stoffa, carta o stelle. Copre sempre tutto il quadro, ha la sua maschera e si cambia quando si vuole. Dove il disegno è **trasparente** si vede il livello sotto.

<p align="center">
  <img src="immagini/riempimento-pattern.png" width="95%" alt="La finestra Riempimento pattern, con un cielo di stelle dietro il paesaggio">
  <br><em>Figura 15.87 — Il pattern Stelle fra il cielo e il sole, girato di 15° e ingrandito al 150%. Il quadro, i Livelli e le Proprietà lo mostrano mentre si sceglie.</em>
</p>

**Crearne uno**

Dal **cerchio a metà** in basso nei Livelli, o da **Livello › Nuovo livello di riempimento › Pattern…**. La finestra con nome, metodo e opacità, <kbd>Alt</kbd> e la maschera bianca funzionano come per la tinta unita. Si parte dall'ultimo pattern confermato, rimesso al suo inizio; la prima volta è *Tela*.

**La finestra**

| Opzione | Che cosa fa |
|---|---|
| **Pattern** | Il disegno e la freccia aprono l'elenco, uguale a quello degli effetti: gruppi, ricerca, file `.pat`, pattern nuovi da un'immagine (§ 15.30). Con le frecce della tastiera si provano uno dopo l'altro |
| **+** | Aggiunge all'elenco il pattern che si sta usando: serve quando arriva da un altro documento o da uno stile |
| **Angolo** | Quanto è girato, in senso antiorario |
| **Scala** | La grandezza, da **1 a 1000%**. Al 100% un punto del disegno è un pixel del documento: è lì che è più nitido |
| **Collega al livello** | Acceso, il pattern segue il livello quando si sposta. Decide anche qual è l'origine |
| **Allinea all'origine** | Il disegno ricomincia dall'angolo in alto a sinistra: quello della parte che la **maschera** lascia vedere, se è collegato, altrimenti quello del documento. È spento se comincia già da lì |

Con la finestra aperta il pattern si **trascina sul quadro**; rotellina e tasto centrale spostano la vista, come sempre. **OK** conferma, **Annulla** o <kbd>Esc</kbd> non lasciano niente.

**Cambiarlo dopo**

<p align="center">
  <img src="immagini/riempimento-pattern-proprieta.png" width="42%" alt="Le Proprietà di un riempimento pattern e la sua riga nei Livelli">
  <br><em>Figura 15.88 — Tutte le opzioni nelle Proprietà, sopra quelle della maschera. Nella riga del livello la miniatura mostra il disegno.</em>
</p>

- **Doppio clic sulla miniatura** o **Livello › Opzioni contenuto livello…** riaprono la finestra. Lo fa anche un clic sul disegno nelle Proprietà.
- Nelle **Proprietà** si cambia tutto senza aprire niente: la freccia apre l'elenco; *Angolo* e *Scala* hanno campo, cursore ed etichetta da trascinare (§ 15.22).
- Con **più riempimenti pattern selezionati** le Proprietà cambiano solo quello che si tocca: con una scala nuova, ognuno tiene il suo disegno. *Allinea all'origine* usa per ognuno la sua maschera.

**Da sapere**

- Ruotando o riflettendo l'immagine il disegno gira con lei, e quello che si vede resta uguale.
- Gli **effetti** (traccia, ombra…) seguono la maschera anche dove il disegno è trasparente. I bordi del quadro non contano: con una maschera tutta bianca una traccia o un'ombra non si vede. Per farli seguire il disegno si rasterizza il livello e, in *Stile livello*, si accende *La trasparenza dà forma al livello* (§ 15.24).
- In **PSD** e **PSB** resta un riempimento pattern, con il suo disegno dentro il file. Con un angolo, altri programmi possono mostrare sottili giunte fra una ripetizione e l'altra: ARPhoto no.
- Rasterizzare, unire, bloccare e filtrare: come per la tinta unita.

> [!TIP]
> Per dare a una foto la grana della carta o della tela, metti sopra a tutto un riempimento pattern con metodo *Luce soffusa* o *Moltiplica* e abbassa l'opacità finché si nota appena.

<div style="page-break-after: always;"></div>

### 15.40 I livelli di regolazione: Luminosità/contrasto

Un **livello di regolazione** cambia i colori di tutto quello che ha sotto, ma non tocca i pixel: si corregge, si nasconde o si elimina quando si vuole, e l'immagine torna com'era. La sua maschera decide dove vale. Le regolazioni pronte sono **Luminosità/contrasto**, che è qui, **Livelli** (§ 15.41), **Curve** (§ 15.43), **Esposizione** (§ 15.44), **Vividezza** (§ 15.45) e **Tonalità/saturazione** (§ 15.46).

<p align="center">
  <img src="immagini/regolazione-luminosita.png" width="95%" alt="Il paesaggio di giorno diventato una sera, con una regolazione Luminosità/contrasto">
  <br><em>Figura 15.89 — Dal giorno alla sera con un livello solo: luminosità −90, contrasto 20. I cinque livelli sotto non sono cambiati.</em>
</p>

**Crearne uno**

<p align="center">
  <img src="immagini/regolazioni-pannello.png" width="80%" alt="Il pannello Regolazioni, a griglia e come elenco">
  <br><em>Figura 15.90 — Il pannello Regolazioni, a griglia e come elenco. Le regolazioni grigie arrivano con le loro funzioni.</em>
</p>

| Da dove | Che cosa succede |
|---|---|
| Pannello **Regolazioni** › **Luminosità/contrasto**, **Livelli**, **Curve**, **Esposizione**, **Vividezza**, **Tonalità/saturazione**, **Bilanciamento colore**, **Bianco e nero**, **Filtro fotografico**, **Miscelatore canale**, **Ricerca colore**, **Inverti**, **Posterizza**, **Soglia**, **Mappa sfumatura**, **Colore selettivo**, **Luce**, **Colore e vividezza**, **Chiarezza e rimozione foschia**, **Grana** o **Trasformazione OpenColorIO** | Il livello nasce subito, sopra quello attivo |
| Il **cerchio a metà** in basso nei Livelli | Lo stesso |
| <kbd>Alt</kbd>+clic, in tutti e due | Prima la finestra con nome, etichetta, ritaglio, metodo, opacità e posizione |
| **Livello › Nuovo livello di regolazione** | Prima la finestra; con <kbd>Alt</kbd>, subito il livello |

Appena creato non cambia niente, perché i valori sono a zero (*Bianco e nero*, *Filtro fotografico*, *Inverti*, *Posterizza*, *Soglia* e *Mappa sfumatura* invece si vedono subito). Si apre il pannello **Proprietà**, e si può già scrivere la luminosità.

**I valori**

| Opzione | Che cosa fa |
|---|---|
| **Luminosità** | Da **−150 a 150**. Schiarisce o scurisce soprattutto i mezzi toni; il nero e il bianco restano tali |
| **Contrasto** | Da **−50 a 100**. Allontana i toni chiari da quelli scuri, o li avvicina |
| **Auto** | Sceglie i due valori guardando quello che c'è sotto, dove la maschera lo lascia vedere. Poi si possono ritoccare |
| **Usa modo precedente** | Tutti i toni salgono o scendono dello stesso valore, e luci e ombre si possono perdere. I due valori vanno da **−100 a 100**. Utile per effetti forti e per preparare maschere |

Si usano il campo, le frecce, la rotellina, il cursore o l'etichetta da trascinare (§ 15.22). Il quadro cambia mentre si sceglie, e le prove di seguito fanno una riga sola nella Cronologia.

**I pulsanti sotto i valori**

| Pulsante | Che cosa fa |
|---|---|
| Occhio con la freccia | **Tenuto premuto**, mostra l'immagine con i valori che c'erano quando si è selezionato il livello |
| Freccia piegata | La regolazione cambia **solo il livello sotto** (è una maschera di ritaglio, § 15.23), o di nuovo tutti |
| Freccia in tondo | Torna ai valori di prima; un altro clic, a quelli di partenza |
| Occhio | Mostra o nasconde la regolazione |
| Cestino | Elimina il livello |
| **☰** | Gli stessi comandi, **Sostituisci regolazione** (§ 15.42) e **Seleziona automaticamente il parametro**: acceso, creando o aprendo una regolazione si può scrivere subito |

Con **più regolazioni selezionate** cambiano tutte insieme, solo nel valore che si tocca.

**Le scelte del pannello Regolazioni**, nel suo menu **☰**, restano per le volte dopo:

- **Aggiungi una maschera**: il livello nasce con una maschera bianca. È accesa.
- **Ritaglia sul livello sotto**: nasce già ritagliato. È spenta.
- **Mostra come elenco**: i nomi uno sotto l'altro invece della griglia.

**Da sapere**

- Una regolazione cambia **tutti** i livelli sotto di lei. Dentro un gruppo con metodo *Attraversa* passa anche ai livelli sotto il gruppo; con un altro metodo si ferma al contenuto del gruppo.
- Dove sotto è trasparente non c'è niente da cambiare, e resta trasparente.
- Metodo, opacità, riempimento, maschera, effetti, gruppi e duplicazione funzionano come per gli altri livelli. I blocchi **Trasparenza** e **Immagine** sono grigi.
- **Unisci sotto** applica la regolazione al livello sotto, per sempre. Non si può unire un livello su una regolazione, né rasterizzarla o applicarne la maschera: non ha pixel suoi.
- In **PSD** e **PSB** resta un livello di regolazione, con i suoi valori. Negli altri formati conta l'immagine.

> [!TIP]
> Per schiarire un solo oggetto che sta su un livello suo, seleziona quel livello, aggiungi la regolazione e premi la freccia piegata: il resto dell'immagine non cambia.

> [!NOTE]
> I tre pulsanti in fondo al pannello, per salvare i propri predefiniti e raccoglierli in gruppi, arrivano con la loro funzione.

### 15.41 La regolazione Livelli

**Livelli** decide quali toni dell'immagine diventano neri, quali bianchi e quanto sono chiari i mezzi toni. Serve per un'immagine spenta, troppo scura o con una dominante di colore. È un livello di regolazione: si crea, si corregge, si ritaglia e si elimina come *Luminosità/contrasto* (§ 15.40), e i suoi pulsanti sotto i valori sono gli stessi.

<p align="center">
  <img src="immagini/regolazione-livelli.png" width="95%" alt="Il paesaggio diviso in due: a sinistra com'era, a destra con una regolazione Livelli, accanto alle sue Proprietà">
  <br><em>Figura 15.91 — A sinistra il paesaggio com'era, a destra al tramonto: nel canale blu il bianco esce a 150, e in tutti i canali i mezzi toni sono a 0,80. Il punto sotto un canale dice che i suoi valori sono cambiati.</em>
</p>

**L'istogramma e le maniglie**

L'istogramma mostra quanti punti ha ogni tono, dal nero a sinistra al bianco a destra, prima della regolazione e dove la maschera la lascia vedere. Si misura da solo, e di nuovo quando cambia quello che c'è sotto.

| Maniglia e campo | Che cosa fa |
|---|---|
| **Nero** | Da **0 a 253**. I toni fino a questo diventano neri: spostandolo a destra le ombre si fanno più scure |
| **Mezzi toni** | Da **9,99 a 0,01**. Sopra 1 schiarisce, sotto scurisce; il nero e il bianco restano fermi |
| **Bianco** | Da **2 a 255**, sempre almeno 2 sopra il nero. I toni da questo in su diventano bianchi |
| **Uscita nero**, **Uscita bianco** | Da **0 a 255**. Il tono che prendono il nero e il bianco: avvicinandoli il contrasto cala, scambiandoli l'immagine si inverte |

- **Trascinare** una maniglia cambia subito il quadro; <kbd>Esc</kbd>, prima di lasciarla, la rimette dov'era.
- **<kbd>Alt</kbd> mentre si trascina** il nero o il bianco mostra al posto dell'immagine i **punti tagliati**, cioè quelli che perdono i dettagli. Con *Mostra i punti tagliati*, nel menu **☰**, si vedono sempre mentre si trascina.
- Un **doppio clic** su una maniglia la riporta al suo posto.
- Le frecce spostano l'ultima maniglia toccata di 1, con <kbd>Shift</kbd> di 10.

**I canali**

I quattro cerchi scelgono su che cosa si lavora: tutti i canali insieme (<kbd>Alt</kbd>+<kbd>2</kbd>), il rosso (<kbd>Alt</kbd>+<kbd>3</kbd>), il verde (<kbd>Alt</kbd>+<kbd>4</kbd>) o il blu (<kbd>Alt</kbd>+<kbd>5</kbd>). Istogramma e campi seguono la scelta. I valori di un canale solo cambiano la tinta dell'immagine, e agiscono prima di quelli di tutti insieme.

**I valori pronti**

L'elenco in alto ha otto valori pronti, da *Più scuro* ad *Aumenta contrasto 3*, e *Predefinito*, che rimette tutto a posto. In fondo ci sono:

| Voce | Che cosa fa |
|---|---|
| **Salva predefinito…** | Mette i valori di adesso nell'elenco, con un nome |
| **Elimina predefinito** | Toglie dall'elenco quello scelto, se è tuo |
| **Carica valori da un file…** | Legge un file `.alv` |
| **Salva valori in un file…** | Scrive un file `.alv`, che anche altri programmi sanno leggere |

**I contagocce**

I tre contagocce prendono il colore di un punto del quadro, com'è prima della regolazione. Si preme un contagocce e poi si clicca sull'immagine; trascinando si prova, e <kbd>Esc</kbd> lo spegne.

| Contagocce | Il punto cliccato diventa |
|---|---|
| **Nero** | Il più scuro dell'immagine |
| **Grigio** | Grigio: se nell'immagine c'era una dominante, se ne va |
| **Bianco** | Il più chiaro dell'immagine |

I contagocce scrivono nei canali rosso, verde e blu. Un doppio clic su uno sceglie il colore a cui portare il punto, invece del nero, del grigio o del bianco.

**Auto**

*Auto* sceglie i valori guardando quello che c'è sotto. <kbd>Alt</kbd>+clic su *Auto*, o *Opzioni dei valori automatici…* nel menu **☰**, apre la finestra che dice come.

<p align="center">
  <img src="immagini/regolazione-livelli-opzioni.png" width="70%" alt="La finestra Opzioni dei valori automatici">
  <br><em>Figura 15.92 — Le opzioni di Auto. Il quadro cambia mentre si sceglie.</em>
</p>

| Opzione | Che cosa fa |
|---|---|
| **Contrasto uguale per i tre canali** | Allarga la scala dei toni senza cambiare i colori |
| **Contrasto di ogni canale** | L'effetto più forte: ogni canale va da nero a bianco, e può togliere o aggiungere una dominante |
| **Trova i colori scuri e chiari** | I punti più scuri e più chiari dell'immagine diventano il colore delle ombre e quello delle luci |
| **Luminosità e contrasto** | Regola anche i mezzi toni secondo quanto l'immagine è chiara. È quella di partenza |
| **Mezzi toni neutri** | Porta il colore medio dell'immagine a quello dei mezzi toni. Non serve con *Luminosità e contrasto* |
| **Ombre**, **Mezzi toni**, **Luci** | I colori a cui si arriva, anche con i contagocce |
| **Taglio** | Quanti punti si possono perdere, da **0 a 9,99%**: qualche punto isolato non deve decidere per tutti |
| **Usa come predefinite** | Le scelte valgono anche la prossima volta che si apre ARPhoto; spenta, finché resta aperto |

**Da sapere**

- Con **più regolazioni Livelli selezionate** cambia in tutte solo il valore che si tocca. Se i valori sono diversi il campo mostra un trattino.
- In **PSD** e **PSB** resta un livello di regolazione, con i valori di ogni canale.

> [!TIP]
> Per un'immagine spenta porta il nero dove l'istogramma comincia e il bianco dove finisce. Tieni premuto <kbd>Alt</kbd> mentre trascini: fermati quando compaiono i primi punti.

### 15.42 Sostituire una regolazione con un'altra

**Sostituisci regolazione** cambia il tipo di un livello di regolazione che c'è già: una *Luminosità/contrasto* diventa *Livelli*, *Curve*, *Esposizione*, *Vividezza*, *Tonalità/saturazione*, *Bilanciamento colore*, *Bianco e nero*, *Filtro fotografico*, *Miscelatore canale*, *Ricerca colore*, *Inverti*, *Posterizza*, *Soglia*, *Mappa sfumatura*, *Colore selettivo*, *Luce*, *Colore e vividezza*, *Chiarezza e rimozione foschia*, *Grana* o *Trasformazione OpenColorIO*, o il contrario, senza rifare la maschera e senza spostare niente.

Si trova in due posti, e le voci sono le stesse:

- con il **tasto destro sul livello**, o nel menu **☰** del pannello Livelli;
- nel menu **☰** in fondo ai valori, nelle Proprietà.

<p align="center">
  <img src="immagini/regolazione-sostituisci.png" width="80%" alt="Il menu delle Proprietà con Sostituisci regolazione aperto">
  <br><em>Figura 15.93 — La spunta è sulla regolazione di adesso. Quelle grigie arriveranno con la loro funzione.</em>
</p>

La regolazione nuova parte dai suoi **valori di partenza**, cioè di solito non cambia ancora l'immagine (*Bianco e nero*, *Filtro fotografico*, *Inverti*, *Posterizza*, *Soglia* e *Mappa sfumatura* sì): quelli di prima non si possono tradurre da un tipo all'altro. Le Proprietà si aprono sul primo valore, e si può scrivere subito.

| Che cosa | Dopo la sostituzione |
|---|---|
| Maschera, con densità e sfumatura | Resta |
| Metodo, opacità, riempimento, opzioni di fusione ed effetti | Restano |
| Posto, gruppo, ritaglio, collegamento, colore, blocchi, occhio | Restano |
| Nome | Resta se l'hai scritto tu. Se era quello dato da ARPhoto prende quello nuovo, come *Livelli 1* |
| Valori | Quelli di partenza |

**Da sapere**

- Con **più regolazioni selezionate** cambiano tutte insieme, anche se sono di tipi diversi: in quel caso il menu mostra un trattino accanto a ogni tipo presente. Quelle che sono già del tipo scelto restano com'erano, valori compresi.
- Un livello con il blocco **Tutto** non si sostituisce, e la barra di stato dice quanti sono rimasti fuori.
- È un passaggio solo della Cronologia: *Annulla* rimette il tipo e i valori di prima.
- Un nome scritto a mano ma uguale a quelli di ARPhoto, come *Livelli 7*, viene preso per automatico e cambia.

> [!TIP]
> Per confrontare due regolazioni sulla stessa maschera, duplica il livello con <kbd>Ctrl</kbd>+<kbd>J</kbd>, sostituisci la copia e accendi un occhio per volta.

### 15.43 La regolazione Curve

**Curve** decide, tono per tono, che cosa diventa ogni chiaro e ogni scuro. Dove *Livelli* ha tre maniglie, qui si mettono fino a 16 punti: si possono aprire le ombre senza toccare le luci, o cambiare la tinta dei soli mezzi toni. Si crea, si ritaglia e si elimina come le altre regolazioni (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-curve.png" width="95%" alt="Il paesaggio diviso in due: a sinistra com'era, a destra con una regolazione Curve, accanto alle sue Proprietà">
  <br><em>Figura 15.94 — A sinistra il paesaggio com'era, a destra con una curva a S per il contrasto, il rosso alzato e il blu abbassato. Le linee colorate sono le curve dei canali.</em>
</p>

**Il grafico**

In orizzontale ci sono i toni di prima, in verticale quelli che diventano. La curva parte come una diagonale: ogni tono resta com'è. Sopra la diagonale l'immagine si schiarisce, sotto si scurisce; dove la curva è ripida il contrasto cresce, dove è piatta cala. Dietro c'è l'istogramma, come nei *Livelli*.

| Gesto | Che cosa fa |
|---|---|
| **Clic vicino alla curva** | Aggiunge un punto, che si può subito trascinare |
| **Trascinare un punto** | Cambia la curva e il quadro insieme. <kbd>Esc</kbd>, prima di lasciarlo, rimette tutto com'era |
| **Trascinarlo fuori dal grafico**, o <kbd>Ctrl</kbd>+clic | Lo elimina. Due punti restano sempre |
| <kbd>Shift</kbd>+clic | Sceglie più punti, che si muovono insieme |
| **Clic lontano dalla curva** | Nessun punto è più scelto |
| **Frecce** | Muovono i punti scelti di 1, con <kbd>Shift</kbd> di 10 |
| <kbd>+</kbd> e <kbd>−</kbd>, o <kbd>Pag giù</kbd> e <kbd>Pag su</kbd> | Scelgono il punto dopo o quello prima |
| <kbd>Canc</kbd> | Elimina i punti scelti |

**Ingresso** e **Uscita**, sotto il grafico, sono i due numeri del punto scelto e si possono scrivere. L'ingresso non può passare quello dei punti accanto.

Le due **maniglie** sotto il grafico sono il nero e il bianco: spostandole verso il centro i toni più scuri diventano neri, i più chiari bianchi. Con <kbd>Alt</kbd> si vedono i **punti tagliati**, e un doppio clic le riporta al loro posto, come nei *Livelli*.

**Gli strumenti**

| Pulsante | Che cosa fa |
|---|---|
| **Punti** | Si lavora con i punti. Una curva disegnata a mano diventa quella a punti più vicina |
| **Matita** | Si disegna la curva a mano. <kbd>Shift</kbd>+clic traccia una retta dall'ultimo punto disegnato |
| **Ammorbidisci** | Toglie gli spigoli a una curva disegnata a mano. Si può premere più volte |
| **Rifletti** | Scambia i due assi: quello che la curva schiariva adesso lo scurisce, e il contrario. Solo con una curva a punti |
| **Regola sull'immagine** (la mano, a destra) | Si trascina in su o in giù un punto del quadro, e il suo tono si schiarisce o si scurisce |

Con **Regola sull'immagine** non serve sapere dove sta un tono nel grafico: si prende il cielo e lo si tira giù. <kbd>Ctrl</kbd>+clic aggiunge un punto alla curva di ogni canale, da muovere poi uno per uno. <kbd>Esc</kbd> lo spegne.

**Canali, contagocce e Auto**

I quattro cerchi, i tre contagocce, *Auto* con le sue opzioni, *Salva predefinito…* ed *Elimina predefinito* funzionano come nei *Livelli* (§ 15.41). Le differenze:

- con tutti i canali insieme si vedono anche le curve dei canali cambiati;
- **Ripristina solo questo canale o colore**, nel menu **☰**, rimette la diagonale e lascia stare gli altri canali;
- i valori pronti sono nove: *Negativo a colori*, *Processo incrociato*, *Più scuro*, *Più chiaro*, quattro contrasti e *Negativo*;
- i file sono `.acv` per le curve a punti e `.amp` per quelle disegnate a mano. Anche altri programmi li sanno leggere.

**Come si vede il grafico**

Nel menu **☰**, in **Vista del grafico**. Le scelte restano per le volte dopo.

<p align="center">
  <img src="immagini/regolazione-curve-vista.png" width="85%" alt="Le voci di Vista del grafico e due grafici: con la luce e con l'inchiostro">
  <br><em>Figura 15.95 — Le voci, e la stessa curva in due viste: quantità di luce con la griglia in quarti, inchiostro con la griglia in decimi.</em>
</p>

| Voce | Che cosa fa |
|---|---|
| **Quantità di luce**, **Pigmento o inchiostro** | I numeri vanno da 0 a 255, dal nero al bianco, o sono la percentuale d'inchiostro, dal bianco al nero. L'immagine non cambia |
| **Griglia in quarti**, **Griglia in decimi** | Quante linee ha il grafico; anche con <kbd>Alt</kbd>+clic |
| **Curve degli altri canali** | Le linee colorate, con tutti i canali insieme |
| **Istogramma**, **Diagonale di partenza** | Che cosa si vede dietro la curva |
| **Linee di incrocio** | Due linee tratteggiate dal punto che si trascina ai bordi |
| **Sfondo del canale** | Il grafico prende il colore del canale scelto |

**Accendi subito la regolazione sull'immagine**, nello stesso menu **☰**, prepara la mano ogni volta che si seleziona un livello Curve.

**Da sapere**

- Con **più regolazioni Curve selezionate** si vede la curva di quella più in alto, e una modifica dà la stessa curva di quel canale a tutte.
- In **PSD** e **PSB** resta un livello di regolazione, con i punti di ogni canale. Se una curva è disegnata a mano, nel file lo diventano tutte: il risultato non cambia.

> [!TIP]
> Per dare contrasto fai una S: un punto a un quarto della curva tirato un po' giù, uno a tre quarti tirato un po' su.

### 15.44 La regolazione Esposizione

**Esposizione** corregge la luce come si farebbe al momento dello scatto. Le altre regolazioni lavorano sui colori così come si vedono; questa li trasforma in quantità di luce, la aumenta o la diminuisce, e torna ai colori. Serve per una foto troppo scura o troppo chiara, o per cambiare l'ora del giorno. Si crea, si ritaglia e si elimina come le altre (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-esposizione.png" width="95%" alt="Il paesaggio diviso in due: a sinistra com'era, a destra con una regolazione Esposizione, accanto alle sue Proprietà">
  <br><em>Figura 15.96 — A sinistra il paesaggio com'era, a destra due stop in meno e la gamma a 0,80: la stessa scena al crepuscolo.</em>
</p>

**I valori**

| Opzione | Che cosa fa |
|---|---|
| **Esposizione** | Da **−20 a 20** stop. Uno stop in più raddoppia la luce, uno in meno la dimezza. Agisce soprattutto sulle luci; il nero resta nero |
| **Spostamento** | Da **−0,5 a 0,5**. Aggiunge o toglie la stessa luce a tutti i punti: si vede soprattutto nelle ombre, e bastano pochi millesimi |
| **Gamma** | Da **0,01 a 9,99**. Sopra 1 schiarisce i mezzi toni, sotto 1 li scurisce; il nero e il bianco restano fermi |

Si scrivono, si cambiano con le frecce e la rotellina, o si trascinano il cursore e l'etichetta (§ 15.22). A metà del cursore c'è il valore che non cambia niente, e lì vicino il cursore si muove più piano: i valori piccoli si scelgono con precisione, e quelli grandi si raggiungono lo stesso.

**I valori pronti**

L'elenco in alto ha *Meno 1 stop*, *Meno 2 stop*, *Più 1 stop*, *Più 2 stop* e *Predefinito*, che rimette tutto a posto. *Salva predefinito…*, *Elimina predefinito* e le voci dei file funzionano come nei *Livelli* (§ 15.41); i file sono `.eap`, e anche altri programmi li sanno leggere.

**I contagocce**

Si preme un contagocce e poi si clicca sull'immagine; trascinando si prova, e <kbd>Esc</kbd> lo spegne.

| Contagocce | Che cosa cambia | Il punto cliccato diventa |
|---|---|---|
| **Nero** | Lo spostamento | Nero, almeno nel suo canale più scuro |
| **Grigio** | L'esposizione | Luminoso come un grigio medio, quello su cui si regolano gli esposimetri |
| **Bianco** | L'esposizione | Il più chiaro possibile senza perdere il suo colore |

Tengono conto dei valori che ci sono già. Cambiano la luce, non la tinta: per togliere una dominante servono quelli dei *Livelli* o delle *Curve*. Su un punto nero il grigio e il bianco non possono fare niente, e la barra di stato lo dice.

**Auto**

*Auto* porta la luce media dell'immagine a un grigio medio, e si ferma prima di bruciare più di un punto su cento. Spostamento e gamma tornano ai valori di partenza.

**Da sapere**

- I tre valori sono gli stessi per rosso, verde e blu: i canali non si scelgono.
- Con **più regolazioni Esposizione selezionate** cambia in tutte solo il valore che si tocca.
- In **PSD** e **PSB** resta un livello di regolazione, con i suoi tre valori.

> [!TIP]
> Comincia dall'esposizione, guardando le luci. Se le ombre restano grigie abbassa lo spostamento di qualche millesimo, e lascia la gamma per ultima.

### 15.45 La regolazione Vividezza

**Vividezza** rende i colori più intensi o più spenti, senza cambiarne la tinta. Alzare tutti i colori nello stesso modo rovina presto quelli già forti e arrossa i visi; questa regolazione accende soprattutto i colori spenti. Serve per una foto grigia di luce, o per un'immagine dai colori troppo carichi. Si crea, si ritaglia e si elimina come le altre (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-vividezza.png" width="95%" alt="Il paesaggio diviso in due: a sinistra com'era, a destra con una regolazione Vividezza, accanto alle sue Proprietà">
  <br><em>Figura 15.97 — A sinistra il paesaggio com'era, a destra la vividezza a 80 e la saturazione a 15: cielo, monti e prato si accendono, senza cambiare tinta.</em>
</p>

**I valori**

| Opzione | Che cosa fa |
|---|---|
| **Vividezza** | Da **−100 a 100**. Sopra zero accende soprattutto i colori spenti, e va piano su quelli già vivi, sulle tinte della pelle e nelle ombre. Sotto zero li smorza, senza arrivare al bianco e nero |
| **Saturazione** | Da **−100 a 100**. Accende o spegne tutti i colori nello stesso modo; a −100 l'immagine è in bianco e nero |

Si scrivono, si cambiano con le frecce e la rotellina, o si trascinano il cursore e l'etichetta (§ 15.22). Prima agisce la vividezza, poi la saturazione. I grigi restano grigi, con qualunque valore.

**Auto**

*Auto* guarda quanto sono intensi i colori sotto la regolazione e sceglie la vividezza: la alza se sono spenti, la abbassa se sono troppo carichi. La saturazione torna a zero. Un'immagine quasi in bianco e nero resta com'è.

**Da sapere**

- I due valori valgono per tutti i colori insieme: i canali non si scelgono, e non ci sono valori pronti.
- Con **più regolazioni Vividezza selezionate** cambia in tutte solo il valore che si tocca.
- In **PSD** e **PSB** resta un livello di regolazione, con i suoi due valori.
- Nel menu **☰** *Versione del colore* la fa diventare una *Colore e vividezza*, che ha anche temperatura e tinta (§ 15.58).

> [!TIP]
> Per una foto spenta alza la vividezza e abbassa un po' la saturazione: i colori deboli escono, quelli forti non gridano.

### 15.46 La regolazione Tonalità/saturazione

**Tonalità/saturazione** cambia i colori lavorando sulla ruota delle tinte: li gira, li accende o li spegne, li porta verso il bianco o il nero. Può farlo con tutti i colori insieme, con una sola **fascia** (i verdi del prato e non il cielo), o dare a tutta l'immagine una tinta sola. Si crea, si ritaglia e si elimina come le altre (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-tonalita.png" width="95%" alt="Il paesaggio diviso in due: a sinistra com'era, a destra con una regolazione Tonalità/saturazione, accanto alle sue Proprietà">
  <br><em>Figura 15.98 — A sinistra il paesaggio com'era, a destra i verdi girati verso il giallo: il prato diventa autunno, il resto non cambia.</em>
</p>

**I valori**

| Opzione | Che cosa fa |
|---|---|
| **Tonalità** | Da **−180 a 180** gradi. Gira le tinte sulla ruota dei colori; a 180 ognuna diventa quella opposta |
| **Saturazione** | Da **−100 a 100**. Accende o spegne i colori; a −100 restano i grigi |
| **Luminosità** | Da **−100 a 100**. Porta i colori verso il nero o verso il bianco |

Si scrivono, si cambiano con le frecce e la rotellina, o si trascinano il cursore e l'etichetta (§ 15.22). La striscia colorata sotto ogni cursore dice dove porta.

**Le fasce**

I cerchi in alto scelgono quali tinte regolare: tutte, i rossi, i gialli, i verdi, i cianici, i blu o i magenta. Ogni cerchio ha a sinistra il colore di partenza e a destra che cosa diventa; un puntino sotto dice che i suoi valori sono cambiati. Le modifiche delle fasce e quelle di tutte le tinte si sommano. Se una fascia non sta più al suo posto, accanto al nome compare il suo centro in gradi. I tasti da <kbd>Alt</kbd>+<kbd>2</kbd> a <kbd>Alt</kbd>+<kbd>8</kbd> passano da un cerchio all'altro.

| Gesto su una fascia | Effetto |
|---|---|
| Clic | La sceglie |
| Doppio clic | Sceglie il **colore di partenza**: la fascia si sposta sulla sua tinta |
| Tasto destro | Sceglie **che cosa deve diventare** quel colore: ARPhoto trova da solo i tre valori |

**I limiti di una fascia**

La doppia barra in basso è la ruota dei colori distesa: sopra com'è, sotto come diventa. In mezzo, la parte chiara è quella dove l'effetto è intero; ai lati, più scura, quella dove sfuma. I numeri sono i quattro limiti, in gradi.

| Che cosa si trascina | Effetto |
|---|---|
| Il centro | Sposta tutta la fascia. Con la barra scelta lo fanno anche <kbd>←</kbd> e <kbd>→</kbd>, di un grado, o di dieci con <kbd>Shift</kbd> |
| Una parte sfumata | Allarga o stringe la parte intera, e la sfumatura resta lunga uguale |
| Una barretta | Allarga o stringe solo la parte intera |
| Un triangolo | Allunga o accorcia solo la sfumatura |

I limiti si scelgono anche dall'immagine, con i pulsanti sopra la barra:

| Pulsante | Che cosa fa |
|---|---|
| **Contagocce** | La fascia si sposta sulla tinta cliccata. Con <kbd>Shift</kbd> la aggiunge, con <kbd>Alt</kbd> la toglie |
| **Contagocce +** e **Contagocce −** | La fascia si allarga fino alla tinta cliccata, o si stringe e la lascia fuori |
| **Inverti la fascia** | Prende le tinte che adesso non ha: tutto cambia, tranne quel colore |
| **Fasce sui colori principali** | Mette le sei fasce intorno alle tinte più presenti nell'immagine. I valori già dati restano |

Trascinando un contagocce si prova; <kbd>Esc</kbd> lo spegne. Un grigio non ha una tinta, e la barra di stato lo dice.

**Sull'immagine**

La **mano**, a destra sopra i cursori, regola i colori dove sono. Si preme su un colore e si trascina: a destra diventa più saturo, a sinistra meno; con <kbd>Ctrl</kbd> gira la tonalità. La fascia giusta si sceglie da sola. **Accendi subito lo strumento sull'immagine**, nel menu **☰**, la prepara ogni volta che si seleziona questa regolazione.

**Colora**

Con **Colora** tutta l'immagine prende una tinta sola e tiene i suoi chiari e i suoi scuri: è il modo per fare un seppia o una cianotipia. La tonalità va da 0 a 360 e la saturazione da 0 a 100; si parte da 30 e 25. Il campione colorato apre la scelta del colore. Togliendo la spunta tornano le fasce con i loro valori.

**I valori pronti**

L'elenco in alto ha *Cianotipia*, *Più saturazione*, *Molta più saturazione*, *Saturazione forte*, *Stile antico*, *Accendi i rossi*, *Accendi i gialli*, *Seppia* e *Predefinito*, che rimette tutto a posto. *Salva predefinito…*, *Elimina predefinito* e le voci dei file funzionano come nei *Livelli* (§ 15.41); i file sono `.ahu`, e anche altri programmi li sanno leggere.

**Auto**

*Auto* guarda quanto sono intensi i colori sotto la regolazione e sceglie la saturazione di tutte le tinte; il resto torna ai valori di partenza. Con *Colora* non cambia niente.

**Da sapere**

- **Ripristina solo questa fascia**, nel menu **☰**, rimette i valori e i limiti di una fascia e lascia le altre.
- Con **più regolazioni Tonalità/saturazione selezionate** cambia in tutte solo il valore che si tocca.
- In **PSD** e **PSB** resta un livello di regolazione, con le sue fasce e i loro limiti.

> [!TIP]
> Per cambiare il colore di un oggetto usa la mano con <kbd>Ctrl</kbd>. Se si muove anche qualcos'altro stringi la fascia col contagocce −, o dipingi di nero la maschera.

### 15.47 La regolazione Bilanciamento colore

**Bilanciamento colore** sposta i colori verso una tinta o verso quella opposta: dal ciano al rosso, dal magenta al verde, dal giallo al blu. Lo fa separatamente nelle ombre, nei mezzi toni e nelle luci. Serve a togliere una dominante, o a darne una: una scena più calda, ombre fredde con luci calde. Si crea, si ritaglia e si elimina come le altre (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-bilanciamento.png" width="95%" alt="Il paesaggio diviso in due: a sinistra com'era, a destra con una regolazione Bilanciamento colore, accanto alle sue Proprietà">
  <br><em>Figura 15.99 — A sinistra il paesaggio com'era, a destra i mezzi toni verso il rosso e il giallo: la stessa scena con la luce della sera.</em>
</p>

**Quali toni**

I tre cerchi scelgono la parte da regolare: **Ombre**, **Mezzi toni** e **Luci**. Si parte dai mezzi toni, che sono quelli che si vedono di più. Un puntino accanto al nome dice che i suoi valori sono cambiati. <kbd>Alt</kbd>+<kbd>3</kbd>, <kbd>4</kbd> e <kbd>5</kbd> passano da un cerchio all'altro. Le tre parti sfumano una nell'altra, senza salti.

**I valori**

| Opzione | Verso sinistra, fino a −100 | Verso destra, fino a 100 |
|---|---|---|
| **Ciano/rosso** | Ciano | Rosso |
| **Magenta/verde** | Magenta | Verde |
| **Giallo/blu** | Giallo | Blu |

Si scrivono, si cambiano con le frecce e la rotellina, o si trascinano il cursore e l'etichetta (§ 15.22). La striscia colorata sotto ogni cursore dice dove porta.

**Mantieni luminosità**

Con la spunta, che c'è dall'inizio, i colori cambiano e la luce dell'immagine resta quasi la stessa: conta la differenza fra i tre valori, e tre valori uguali non cambiano niente. Senza spunta, ogni valore verso destra schiarisce e ogni valore verso sinistra scurisce.

**I contagocce**

Tolgono una dominante partendo da un punto che dovrebbe essere grigio: un muro, l'asfalto, una nuvola. Si preme un contagocce e poi si clicca sull'immagine; trascinando si prova, e <kbd>Esc</kbd> lo spegne.

| Contagocce | Quali valori cambia | Dove si clicca |
|---|---|---|
| **Nero** | Le ombre | Su un grigio scuro |
| **Grigio** | I mezzi toni | Su un grigio medio |
| **Bianco** | Le luci | Su un grigio chiaro |

Il punto cliccato diventa grigio, tenendo conto degli altri valori. Se è troppo colorato, o i suoi toni non sono quelli del contagocce, la barra di stato lo dice e non cambia niente.

**I valori pronti**

L'elenco in alto ha *Più caldo*, *Più freddo*, *Ombre fredde, luci calde*, *Ombre calde, luci fredde*, *Meno verde*, *Meno magenta* e *Predefinito*, che rimette tutto a posto. *Salva predefinito…*, *Elimina predefinito* e le voci dei file funzionano come nei *Livelli* (§ 15.41); i file sono `.arbc`, di ARPhoto, e si aprono anche con un editor di testo.

**Auto**

*Auto* cerca i punti quasi grigi nelle ombre, nei mezzi toni e nelle luci, e sceglie i valori che li rendono grigi. Dove quei punti sono troppo pochi non cambia niente. La spunta di *Mantieni luminosità* resta com'è.

**Da sapere**

- **Ripristina solo questi toni**, nel menu **☰**, rimette a zero la parte che si vede e lascia le altre.
- Con **più regolazioni Bilanciamento colore selezionate** cambia in tutte solo il valore che si tocca.
- In **PSD** e **PSB** resta un livello di regolazione, con tutti i suoi valori.

> [!TIP]
> Per una luce da tramonto porta le luci verso il rosso e il giallo, e le ombre un po' verso il blu: il contrasto fra caldo e freddo dà profondità.

<div style="page-break-after: always;"></div>

### 15.48 La regolazione Bianco e nero

**Bianco e nero** toglie i colori e lascia decidere quanto diventa chiaro ognuno: un cielo azzurro può restare chiaro o farsi quasi nero, un volto può schiarirsi senza toccare lo sfondo. Se vuoi, dà ai grigi una tinta, come il seppia. I colori dei livelli sotto restano dove sono. Si crea, si ritaglia e si elimina come le altre (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-bianco-nero.png" width="95%" alt="Il paesaggio diviso in due: a sinistra com'era, a destra con una regolazione Bianco e nero, accanto alle sue Proprietà">
  <br><em>Figura 15.100 — A sinistra il paesaggio com'era, a destra in bianco e nero con il filtro rosso e una tinta seppia: il cielo si scurisce e la casa spicca.</em>
</p>

**I sei colori**

| Opzione | Si parte da | Che cosa schiarisce o scurisce |
|---|---|---|
| **Rossi** | 40% | Rossi e, in parte, arancioni e rosa |
| **Gialli** | 60% | Gialli, arancioni e buona parte del verde delle foglie |
| **Verdi** | 40% | Verdi pieni |
| **Cianici** | 60% | Cianici e azzurri |
| **Blu** | 20% | Blu e viola |
| **Magenta** | 80% | Magenta, rosa e fucsia |

Ogni valore va da **−200% a 300%**: più è alto, più quel colore diventa chiaro. Si scrivono, si cambiano con le frecce e la rotellina, o si trascinano il cursore e l'etichetta (§ 15.22). <kbd>Alt</kbd>+<kbd>3</kbd>…<kbd>8</kbd> portano dritto a un campo, nell'ordine della tabella. I grigi dell'immagine non hanno colore, quindi restano come sono.

**Regolare un colore sull'immagine**

La **mano** accanto al titolo dei colori accende lo strumento:

- **trascina** un punto a destra per schiarirlo, a sinistra per scurirlo: cambia il valore del colore che in quel punto pesa di più;
- **clicca** un punto per andare al suo campo;
- <kbd>Esc</kbd> annulla il trascinamento, o spegne lo strumento.

Su un punto già grigio la barra di stato avvisa che non c'è niente da cambiare. Con **Bianco e nero: accendi subito lo strumento sull'immagine**, nel menu **☰**, la mano è già accesa ogni volta che si sceglie una di queste regolazioni.

**La tinta**

La spunta **Tinta** dà un colore ai grigi, che restano chiari o scuri com'erano. Si sceglie in quattro modi:

| Dove | Che cosa si fa |
|---|---|
| Il **campione** accanto alla spunta | Apre la scelta del colore, con la prova sul quadro; se la tinta era spenta la accende |
| I **sei cerchi** | *Seppia*, *Seppia intensa*, *Oro*, *Selenio*, *Cianotipia* e *Platino* |
| **Tonalità**, da 0° a 359° | Il colore, sulla ruota |
| **Saturazione**, da 0% a 100% | Quanto è intenso; a zero restano i grigi |

**I valori pronti**

L'elenco in alto imita i filtri colorati che si montavano davanti all'obiettivo e alcune pellicole: *Filtro blu*, *Più scuro*, *Filtro verde*, *Filtro blu, contrasto alto*, *Filtro rosso, contrasto alto*, *Infrarosso*, *Più chiaro*, *Nero massimo*, *Bianco massimo*, *Densità neutra*, *Filtro rosso*, *Filtro giallo* e *Predefinito*. Cambiano solo i sei colori: la tinta che hai scelto resta.

*Salva predefinito…*, *Elimina predefinito* e le voci dei file funzionano come nei *Livelli* (§ 15.41), e conservano anche la tinta. I file sono `.blw`, e si scambiano con altri programmi.

**Auto**

*Auto* guarda i colori sotto la regolazione e sceglie i sei valori che separano meglio i grigi, così due colori diversi ma ugualmente chiari si distinguono più facilmente. La tinta resta com'è.

**Da sapere**

- **Ripristina regolazione** torna ai valori di partenza e toglie la tinta.
- Con **più regolazioni Bianco e nero selezionate** cambia in tutte solo il valore che si tocca.
- In **PSD** e **PSB** resta un livello di regolazione, con tutti i suoi valori.

> [!TIP]
> Per un cielo drammatico parti da *Filtro rosso*, poi abbassa ancora i cianici e i blu. Per un ritratto alza un po' rossi e gialli: la pelle diventa più luminosa.

<div style="page-break-after: always;"></div>

### 15.49 La regolazione Filtro fotografico

**Filtro fotografico** fa quello che fa un vetro colorato davanti all'obiettivo: scalda o raffredda tutta l'immagine, toglie una dominante o dà un'atmosfera. Si crea, si ritaglia e si elimina come le altre (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-filtro-fotografico.png" width="95%" alt="Il paesaggio diviso in due: a sinistra com'era, a destra con una regolazione Filtro fotografico, accanto alle sue Proprietà">
  <br><em>Figura 15.101 — A sinistra il paesaggio com'era, a destra con il filtro caldo (85) al 60%: la stessa scena verso sera.</em>
</p>

**Il filtro**

L'elenco in alto ha venti filtri, ognuno con il suo colore accanto al nome:

| Filtri | A che cosa servono |
|---|---|
| *Filtro caldo (85)*, *(LBA)* e *(81)* | Scaldano una luce troppo azzurra, come quella dell'ombra; l'81 è il più leggero |
| *Filtro freddo (80)*, *(LBB)* e *(82)* | Raffreddano una luce troppo gialla, come quella di una lampada |
| *Rosso*, *Arancione*, *Giallo*, *Verde*, *Ciano*, *Blu*, *Violetto*, *Magenta* | Danno un colore, o tolgono quello opposto |
| *Seppia* e *Subacqueo* | L'aria di una vecchia stampa, o di una foto fatta sott'acqua |
| *Rosso intenso*, *Blu intenso*, *Smeraldo intenso*, *Giallo intenso* | Colori molto carichi, per effetti forti |

Scegliere un filtro cambia solo il colore: la densità e la luminosità che hai scelto restano.

**Un colore tuo**

| Dove | Che cosa si fa |
|---|---|
| Il **campione** | Apre la scelta del colore, con la prova sul quadro |
| Le **due frecce** | Passano al colore opposto: un filtro caldo diventa freddo, e uno freddo caldo |
| Il **contagocce** | Trova da solo il colore che toglie una dominante |

**Densità e luminosità**

| Opzione | Si parte da | Che cosa fa |
|---|---|---|
| **Densità** | 25% | Quanto è forte il filtro, da 0% a 100%. A zero non cambia niente |
| **Mantieni luminosità** | accesa | Ogni punto resta chiaro o scuro com'era e prende solo il colore. Spenta, il filtro toglie luce come un vetro vero, e l'immagine si scurisce |

La densità si scrive, si cambia con le frecce e la rotellina, o si trascinano il cursore e l'etichetta (§ 15.22). Il cursore è più lento nella prima metà, dove stanno i valori che si usano di più; la striscia sotto va dal bianco al colore del filtro.

**Togliere una dominante**

Premi il **contagocce** e clicca un punto che dovrebbe essere grigio: un muro, l'asfalto, una nuvola. Il filtro prende il colore che lo rende grigio, e la densità sale solo se serve. Trascinando si prova; <kbd>Esc</kbd> annulla la prova, o spegne il contagocce. Se il punto è già grigio la densità va a zero; se è nero o troppo colorato la barra di stato lo dice e non cambia niente.

*Auto* fa lo stesso da solo: cerca i punti quasi grigi dell'immagine e toglie la dominante che hanno in comune. Se quei punti sono troppo pochi non cambia niente.

**Da sapere**

- *Salva predefinito…*, *Elimina predefinito* e le voci dei file funzionano come nei *Livelli* (§ 15.41), e conservano anche densità e luminosità. I file sono `.arph`, di ARPhoto, e si aprono anche con un editor di testo.
- **Ripristina regolazione** torna al filtro caldo (85) al 25%.
- Con **più regolazioni Filtro fotografico selezionate** cambia in tutte solo il valore che si tocca.
- In **PSD** e **PSB** resta un livello di regolazione, con tutti i suoi valori.

> [!TIP]
> Per una luce da tramonto usa *Filtro caldo (85)* fra il 40% e il 60%. Per scaldare solo il cielo, ritaglia la regolazione sul suo livello.

<div style="page-break-after: always;"></div>

### 15.50 La regolazione Miscelatore canale

Ogni immagine è fatta di tre canali: rosso, verde e blu. **Miscelatore canale** rifà ognuno di loro mescolando quelli di prima. Serve per un bianco e nero fatto con la miscela che vuoi, per scambiare i colori, per dare una tinta o togliere una dominante. Si crea, si ritaglia e si elimina come le altre (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-miscelatore-canale.png" width="95%" alt="Il paesaggio diviso in due: a sinistra com'era, a destra con una regolazione Miscelatore canale, accanto alle sue Proprietà">
  <br><em>Figura 15.102 — A sinistra il paesaggio com'era, a destra con la miscela *Seppia*: ogni canale prende un po' da tutti e tre, e il totale sopra 100% accende l'avviso.</em>
</p>

**Come si usa**

1. Scegli con i tre cerchi il canale da rifare: rosso, verde o blu (<kbd>Alt</kbd>+<kbd>3</kbd>, <kbd>4</kbd> e <kbd>5</kbd>). Un puntino sotto il cerchio dice che i suoi valori sono cambiati.
2. Regola di che cosa è fatto. All'inizio il canale rosso è 100% rosso, il verde 100% verde e il blu 100% blu, quindi non cambia niente.

| Valore | Che cosa fa |
|---|---|
| **Rosso**, **Verde**, **Blu** | Quanto si prende da ognuno dei canali di prima. Sotto zero si toglie |
| **Costante** | Schiarisce o scurisce tutto il canale, senza guardare gli altri: 100% porta il nero al bianco, −100% il bianco al nero |

Tutti vanno da **−200% a 200%**. Si scrivono, si cambiano con le frecce e la rotellina, o si trascinano il cursore e l'etichetta (§ 15.22).

**Il totale**

Sotto i tre valori c'è la loro somma. Con **100%** i grigi e i bianchi restano chiari com'erano; sotto, il canale si scurisce. Sopra 100% compare un avviso: le parti chiare possono diventare bianche e perdere i particolari. La costante non conta.

**Porta a 100%** corregge il totale con le stesse proporzioni: 50, 50 e 25 diventano 40, 40 e 20. È spento se il totale è già giusto, o se con quei valori non ci può arrivare.

**In bianco e nero**

Accendi **Monocromatico**: la miscela diventa una sola, il cerchio è uno, grigio, e l'immagine perde i colori. Si parte da 40% di rosso, 40% di verde e 20% di blu.

Se togli la spunta, i tre canali tengono la miscela del grigio e l'immagine resta grigia, ma ora puoi cambiarne uno solo: tutta l'immagine prende una tinta. Se poi riaccendi *Monocromatico* mentre i tre canali sono ancora uguali, la miscela resta la tua.

> [!NOTE]
> *Bianco e nero* (§ 15.48) lavora sui colori: schiarisce i gialli senza toccare i verdi. *Miscelatore canale* lavora sui canali: è più semplice, e il risultato è più morbido.

**Miscele pronte**

| Miscele | Che cosa danno |
|---|---|
| *Bianco e nero, infrarosso* | Le piante diventano quasi bianche, come con una pellicola a infrarossi |
| *Bianco e nero, filtro blu*, *verde*, *giallo*, *arancione* e *rosso* | Il grigio di una pellicola con quel vetro davanti all'obiettivo: il suo colore schiarisce, quello opposto scurisce |
| *Bianco e nero, come vede l'occhio* | Ogni colore chiaro quanto sembra a noi |
| *Scambia rosso e blu*, *rosso e verde*, *verde e blu* | Due canali al posto l'uno dell'altro |
| *Seppia* | L'aria di una vecchia stampa |

**Togliere una dominante**

A colori, premi il **contagocce** e clicca un punto che dovrebbe essere grigio: ogni canale si rinforza o si indebolisce quanto basta. Trascinando si prova; <kbd>Esc</kbd> annulla la prova, o spegne il contagocce. Se il punto è nero o troppo colorato la barra di stato lo dice e non cambia niente.

**Auto** dipende da *Monocromatico*:

- **spento**, cerca i punti quasi grigi dell'immagine e toglie la dominante che hanno in comune;
- **acceso**, cerca la miscela, con il totale a 100%, che dà il bianco e nero più ricco di toni.

**Da sapere**

- *Salva predefinito…*, *Elimina predefinito* e le voci dei file funzionano come nei *Livelli* (§ 15.41). I file sono `.cha`, e si scambiano con altri programmi.
- **Ripristina regolazione** riporta tutti i canali a com'erano; **Ripristina solo questo canale o colore**, nel menu **☰**, soltanto quello che si vede. Nello stesso menu ci sono *Monocromatico* e *Porta il totale a 100%*.
- Con **più regolazioni Miscelatore canale selezionate** cambia in tutte solo il valore che si tocca.
- In **PSD** e **PSB** resta un livello di regolazione, con tutti i suoi valori.

> [!TIP]
> Per dare ai verdi un tono autunnale scegli il canale rosso e metti rosso 30% e verde 70%. Per limitare l'effetto a un livello, ritaglia la regolazione su di lui.

<div style="page-break-after: always;"></div>

### 15.51 La regolazione Ricerca colore

**Ricerca colore** cambia i colori seguendo una **tabella**, che per ogni colore dice quale mettere al suo posto. In un clic dà all'immagine un'aria precisa: una vecchia pellicola, una notte di luna, un tramonto. Le tabelle si chiamano anche *LUT*, e si usano molto nel cinema. Si crea, si ritaglia e si elimina come le altre regolazioni (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-ricerca-colore.png" width="95%" alt="Il paesaggio diviso in due: a sinistra com'era, a destra con una regolazione Ricerca colore, accanto alle sue Proprietà">
  <br><em>Figura 15.103 — A sinistra il paesaggio com'era, a destra con la tabella *Foglie d'autunno*: i verdi diventano dorati, il resto cambia poco.</em>
</p>

**Come si usa**

1. Scegli una tabella dall'elenco. Il campione accanto a ogni nome mostra che cosa diventano cinque colori: un'ombra, un cielo, le foglie, la pelle e le nuvole.
2. Per provarle una dopo l'altra, premi le due frecce **‹** e **›** accanto a *Carica file…*.
3. Se l'effetto è troppo forte, abbassa l'opacità del livello.

Appena creata la regolazione non ha tabella, e i colori restano com'erano.

**Le tabelle pronte**

| Tabelle | Che cosa danno |
|---|---|
| *Caldo e freddo* | Luci calde e ombre fredde, come in molti film |
| *Ora d'oro*, *Lume di candela* | La luce prima del tramonto, e quella di una fiamma |
| *Luna piena* | Una scena di giorno diventa notte |
| *Inverno*, *Acqua profonda* | Colori freddi e un po' spenti; tutto verso l'azzurro, con poco rosso |
| *Foglie d'autunno* | I verdi diventano dorati |
| *Pellicola calda*, *Pellicola fredda*, *Pellicola sbiadita* | Tre aspetti da fotografia su pellicola; l'ultima ha i neri grigi delle vecchie stampe |
| *Processo incrociato* | Colori forti e strani, come una pellicola sviluppata nel bagno sbagliato |
| *Riflessi d'argento* | Pochi colori e molto contrasto |
| *Pastello*, *Luci al neon* | Colori chiari e morbidi; colori accesi |
| *Seppia antico*, *Blu notte e oro* | Due tinte: marrone e crema, blu scuro e oro |
| *Bianco e nero morbido*, *Bianco e nero deciso* | Senza colori, con poco e con molto contrasto |

**Usare una tabella tua**

Premi **Carica file…** e scegli il file. ARPhoto capisce da solo che cos'è:

| File | Che cosa sono |
|---|---|
| **CUBE**, **3DL**, **CSP**, **LOOK**, **3DLS** | Tabelle a tre dimensioni, il tipo più comune |
| **1DLS**, e alcuni CUBE e CSP | Una curva per canale: cambiano luce e contrasto, ma non mescolano i colori |
| **ICC**, **ICM** | Profili colore *astratti* o *device link* per immagini RGB |

Sotto il pulsante leggi il tipo di file e quanti colori ha. Un file rovinato, o che non è una tabella, viene rifiutato con un avviso e non cambia niente.

> [!IMPORTANT]
> Una tabella caricata sta nel documento, non nell'elenco. Per ritrovarla con altre immagini scegli **☰ › Salva predefinito…**: ARPhoto ne tiene una copia, e puoi anche cancellare il file.

**Dithering**

È acceso dall'inizio. Una tabella può allargare le differenze fra due colori vicini, e un cielo si spezzerebbe in strisce: il dithering arrotonda in modo un po' diverso da un punto all'altro, e le strisce spariscono. Spegnilo se ti servono tinte perfettamente uniformi, per esempio in un disegno.

**Ordine dei dati e ordine della tabella**

Si scelgono solo con i file **CUBE** a tre dimensioni: gli altri si leggono in un modo solo. Di solito non serve toccarli. Se con una tabella il rosso e il blu sono scambiati cambia **Ordine dei dati**; se i colori sono del tutto sbagliati cambia **Ordine della tabella**.

**Da sapere**

- **Salva valori in un file…**, nel menu **☰**, scrive la tabella in un file `.cube`, che leggono molti programmi di fotografia e di video. *Elimina predefinito* funziona come nei *Livelli* (§ 15.41).
- **Ripristina regolazione** toglie la tabella. *Auto* e contagocce qui non ci sono: i colori li decide la tabella.
- Con **più regolazioni Ricerca colore selezionate** la scelta vale per tutte.
- In **PSD** e **PSB** resta un livello di regolazione, con la tabella dentro il file.

> [!TIP]
> *Luna piena* con una maschera sfumata sul cielo, o *Foglie d'autunno* ritagliata su un prato: una tabella rende di più dove serve che su tutta l'immagine.

<div style="page-break-after: always;"></div>

### 15.52 La regolazione Inverti

**Inverti** trasforma ogni colore nel suo contrario, come in un negativo: il bianco diventa nero, il blu giallo, il verde magenta. Serve a vedere in positivo la scansione di un negativo in bianco e nero, a rendere scuro un disegno chiaro, o per un effetto. Si crea, si ritaglia e si elimina come le altre regolazioni (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-inverti.png" width="95%" alt="Il paesaggio in quattro strisce: com'era, invertito del tutto, solo nella luminosità e solo nei colori, accanto alle Proprietà di Inverti">
  <br><em>Figura 15.104 — Da sinistra: il paesaggio com'era, poi con *Colori e luminosità*, *Solo la luminosità* e *Solo i colori*.</em>
</p>

Appena creata la regolazione si vede subito, e non ha valori da regolare. C'è una scelta sola, che cosa invertire:

| Scelta | Che cosa succede |
|---|---|
| **Colori e luminosità** | Tutto diventa il suo contrario: è l'inversione di sempre, quella di partenza |
| **Solo la luminosità** | Il chiaro diventa scuro e lo scuro chiaro, ma ogni colore tiene la sua tinta: un blu scuro diventa un blu chiaro. Una pagina bianca con scritte colorate diventa una pagina nera con le scritte degli stessi colori |
| **Solo i colori** | Ogni colore prende la tinta opposta e resta chiaro o scuro com'era. I grigi, il bianco e il nero non cambiano |

Le stesse tre voci sono nel menu **☰** in fondo alle Proprietà.

**Da sapere**

- **Per invertire di meno** abbassa l'opacità del livello. Al 50% *Colori e luminosità* dà un grigio uniforme, perché ogni colore si incontra a metà strada con il suo contrario.
- **Due inversioni uguali**, una sopra l'altra, si annullano e i colori tornano quelli di prima.
- *Auto* qui è spento: non ci sono valori da trovare. **Ripristina regolazione** torna a *Colori e luminosità*.
- Con **più regolazioni Inverti selezionate** la scelta vale per tutte; se sono diverse, nessuna delle tre è accesa finché non ne scegli una.
- <kbd>Ctrl</kbd>+<kbd>I</kbd> non crea questo livello: inverte la maschera, quando si lavora su di lei (§ 15.22).
- In **PSD** e **PSB** *Colori e luminosità* resta un livello Inverti. Le altre due scelte in quei file non esistono, quindi diventano un livello *Ricerca colore* con una tabella che dà gli stessi colori.

> [!TIP]
> Un negativo **a colori** non basta invertirlo: la pellicola è arancione, e l'immagine viene azzurra. Metti sopra a Inverti un *Bilanciamento colore* o un *Filtro fotografico* e clicca con il contagocce un punto che dovrebbe essere grigio.

<div style="page-break-after: always;"></div>

### 15.53 La regolazione Posterizza

**Posterizza** lascia a ogni canale solo pochi toni, e l'immagine diventa a campiture piatte, come un manifesto stampato con pochi inchiostri. Serve per un effetto grafico, per preparare un disegno da ricalcare, o per vedere bene dove finiscono le luci e cominciano le ombre. Si crea, si ritaglia e si elimina come le altre regolazioni (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-posterizza.png" width="95%" alt="Il paesaggio in quattro strisce: com'era, con quattro livelli, con due livelli e con quattro livelli morbidi, accanto alle Proprietà di Posterizza">
  <br><em>Figura 15.105 — Da sinistra: il paesaggio com'era, con 4 livelli, con 2 livelli e con 4 livelli e morbidezza 100%.</em>
</p>

Appena creata lascia 4 livelli per canale, e si vede subito.

| Che cosa | Valori | Che cosa fa |
|---|---|---|
| **La striscia** in alto | — | Mostra che cosa diventa una scala di grigi, dal nero al bianco: ogni tratto è un livello. Cambia mentre muovi i cursori |
| **Livelli** | da 2 a 255, all'inizio 4 | Quanti toni restano nel rosso, nel verde e nel blu, compresi il nero e il bianco. Con 2 restano otto colori soli; oltre una ventina la differenza quasi non si vede |
| **Morbidezza** | da 0% a 100%, all'inizio 0% | Quanto è sfumato il passaggio da un livello al successivo. A 0% è netto; salendo i bordi seghettati si addolciscono, a 100% i gradini spariscono e resta un'immagine un po' più contrastata |
| **Al massimo … colori** | — | Quanti colori diversi possono restare: con 4 livelli sono 4 × 4 × 4, cioè 64. Con la morbidezza se ne aggiungono altri nei passaggi |

I numeri si cambiano come nelle altre regolazioni: si scrivono, si trascina il cursore o l'etichetta, o si usano le frecce e la rotellina nel campo (con <kbd>Shift</kbd> dieci alla volta). Il cursore dei livelli dà più spazio ai valori piccoli, che sono quelli che si usano.

**Da sapere**

- I livelli si contano **per canale**, non sull'immagine intera: per questo un colore può cambiare tinta. Se vuoi tenere le tinte, dai al livello il metodo di fusione **Luminosità**.
- **Per toni di grigio** metti sotto a Posterizza un *Bianco e nero*: con 3 livelli restano nero, grigio e bianco.
- In una foto con molta grana le campiture vengono sporche di puntini: una **morbidezza** del 20–40% le rende più pulite.
- *Auto* qui è spento: quanti livelli lasciare è una scelta tua. **Ripristina regolazione** torna a 4 livelli e morbidezza 0%.
- Con **più regolazioni Posterizza selezionate** ogni valore cambia solo quello in tutte; se sono diversi il campo mostra un trattino.
- In **PSD** e **PSB** con morbidezza 0% resta un livello Posterizza. La morbidezza in quei file non esiste, quindi il livello diventa *Curve*, con una curva disegnata a mano che dà gli stessi colori.

<div style="page-break-after: always;"></div>

### 15.54 La regolazione Soglia

**Soglia** lascia solo il bianco e il nero: ogni punto abbastanza chiaro diventa bianco, gli altri neri. Serve per ripulire un disegno a china o un documento scansionato, per preparare un timbro, una serigrafia o un taglio, o per trovare le parti più chiare e più scure di una foto. Si crea, si ritaglia e si elimina come le altre regolazioni (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-soglia.png" width="95%" alt="Il paesaggio in quattro strisce: com'era e con tre soglie diverse, accanto alle Proprietà di Soglia">
  <br><em>Figura 15.106 — Da sinistra: il paesaggio com'era, con la soglia a 90, a 128 e a 170.</em>
</p>

Appena creata la soglia è a 128, a metà fra il nero e il bianco, e si vede subito.

| Che cosa | Valori | Che cosa fa |
|---|---|---|
| **L'istogramma** | — | Mostra quanti punti ci sono per ogni luminosità, dal nero a sinistra al bianco a destra, in quello che c'è sotto il livello. La linea è la soglia: a sinistra tutto diventa nero, dalla linea in poi bianco |
| **La maniglia** sotto l'istogramma | da 1 a 255 | Trascinala per spostare la soglia, e il quadro cambia mentre la muovi. Si può anche premere dentro l'istogramma: la soglia va lì. Il doppio clic la riporta a 128 |
| **Soglia** | da 1 a 255, all'inizio 128 | Lo stesso valore, in cifre. I punti con questa luminosità o più diventano bianchi |
| **Nero … · Bianco …** | — | Quanta parte di quello che c'è sotto il livello diventa nera e quanta bianca. Cambia mentre muovi la soglia |
| **Auto** | — | Trova la soglia che separa meglio le parti scure da quelle chiare |

Il numero si cambia come nelle altre regolazioni: si scrive, si trascina l'etichetta, o si usano le frecce e la rotellina nel campo (con <kbd>Shift</kbd> dieci alla volta). Le frecce valgono anche sulla maniglia, dopo averla premuta.

**Da sapere**

- La luminosità conta i colori come li vede l'occhio: il verde pesa più del rosso, e il blu poco. Un blu acceso quindi diventa nero anche quando sembra vivace. Per decidere tu quali colori schiarire, metti sotto a Soglia un *Bianco e nero* (§ 15.48).
- **Auto** funziona bene quando ci sono due gruppi di toni, per esempio l'inchiostro e la carta. Se la luce non è uguale dappertutto una soglia sola non basta: usa più livelli Soglia, ognuno con la sua maschera.
- Dove l'immagine è **trasparente** resta trasparente, e quei punti non contano nell'istogramma. Non contano nemmeno quelli che la maschera nasconde del tutto.
- Una foto con molta grana si riempie di puntini: sfocala un poco prima di aggiungere Soglia.
- I bordi restano netti e seghettati: in un disegno conviene lavorare in grande, e ridurre alla fine.
- **Ripristina regolazione** torna a 128. Con **più regolazioni Soglia selezionate** il valore che scegli va a tutte; se sono diverse il campo mostra un trattino, e *Auto* cerca per ognuna la sua soglia.
- In **PSD** e **PSB** resta un livello Soglia.

<div style="page-break-after: always;"></div>

### 15.55 La regolazione Mappa sfumatura

**Mappa sfumatura** ricolora l'immagine con una sfumatura: le ombre prendono il primo colore, le luci l'ultimo, e i toni in mezzo quelli che stanno fra i due. Serve per un viraggio a due colori, per dare la stessa atmosfera a foto diverse, per un manifesto a colori forti, o per colorare un disegno in grigio. Si crea, si ritaglia e si elimina come le altre regolazioni (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-mappa.png" width="95%" alt="Il paesaggio in quattro strisce: com'era e con tre sfumature diverse, accanto alle Proprietà di Mappa sfumatura">
  <br><em>Figura 15.107 — Da sinistra: il paesaggio com'era, con le sfumature Tramonto, Oceano e Nero, rosso, bianco.</em>
</p>

Appena creata va dal nero al bianco, quindi l'immagine perde i colori.

| Che cosa | Che cosa fa |
|---|---|
| **L'istogramma** | Quanti punti ci sono per ogni luminosità in quello che c'è sotto il livello. Ognuno prende il colore che ha proprio sotto, nella barra: si vede subito quali colori useranno in tanti e quali nessuno |
| **La barra** | La sfumatura. Un clic apre la finestra che ne cambia i colori (§ 15.29), e il quadro cambia mentre lavori; *Annulla* rimette quella di prima |
| **‹** e **›** | Passano alla sfumatura prima o dopo nell'elenco: per provarle una dopo l'altra guardando il quadro. Dopo l'ultima si ricomincia |
| **⌄** | L'elenco delle sfumature, quello di tutto il programma: con la ricerca, i gruppi e le tue |
| **Passaggi** | Come si va da un colore all'altro: *Percettivo*, *Lineare*, *Classico*, *Uniforme* o *Strisce*. Con *Strisce* i colori restano netti, senza passaggi |
| **Inverti** | Il primo colore va alle luci e l'ultimo alle ombre |
| **Dithering** | Un po' di grana nei passaggi lenti, contro le fasce visibili |
| **Auto** | Stende la sfumatura sui toni che ci sono davvero: il primo colore va al punto più scuro e l'ultimo al più chiaro. Utile con le immagini spente, che altrimenti userebbero solo i colori in mezzo |

Le stesse voci sono nel menu **☰** del pannello.

**Da sapere**

- Contano solo i toni: un rosso e un verde ugualmente chiari diventano dello stesso colore. Per separarli metti sotto alla mappa un *Bianco e nero* (§ 15.48), che schiarisce o scurisce un colore alla volta.
- Le **parti trasparenti** della sfumatura non contano, e una riga del pannello lo ricorda. Per far vedere anche i colori di prima abbassa l'**opacità** del livello, o prova i metodi di fusione *Luce soffusa* e *Colore*.
- Dove l'immagine è trasparente resta trasparente.
- È il modo per avere una *Soglia* (§ 15.54) con i **bordi morbidi**: una sfumatura dal nero al bianco con i due colori molto vicini fra loro.
- *Auto* cambia i posti dei colori della sfumatura di questo livello, non quella dell'elenco. Una sfumatura a disturbo resta com'è.
- **Ripristina regolazione** torna dal nero al bianco. Con **più mappe selezionate** ogni voce che cambi vale per tutte: un trattino nelle caselle, o l'elenco dei passaggi vuoto, dice che sono diverse fra loro.
- In **PSD** e **PSB** resta un livello Mappa sfumatura. Una sfumatura a disturbo ci entra come una sfumatura a punti, con quasi gli stessi colori.

### 15.56 La regolazione Colore selettivo

**Colore selettivo** cambia un gruppo di colori alla volta e lascia stare gli altri: il cielo più profondo senza toccare la pelle, il prato meno acceso senza cambiare il cielo, i neri più pieni, i bianchi senza giallo. Lavora come in stampa, aggiungendo o togliendo **inchiostro**. Si crea, si ritaglia e si elimina come le altre regolazioni (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-selettivo.png" width="95%" alt="Il paesaggio diviso a metà, prima e dopo Colore selettivo, accanto alle sue Proprietà">
  <br><em>Figura 15.108 — A sinistra com'era; a destra cielo e monti più blu e prato più giallo. La casa e il sole non sono cambiati.</em>
</p>

Appena creata non cambia niente. Si sceglie un colore fra i nove cerchi e si muovono i suoi quattro inchiostri.

| Che cosa | Che cosa fa |
|---|---|
| **I nove cerchi** | *Rossi*, *Gialli*, *Verdi*, *Cianici*, *Blu*, *Magenta*, *Bianchi*, *Neutri* e *Neri*. Un puntino sotto segna quelli cambiati; il cerchio è diviso a metà, com'era e come diventa |
| **Ciano** | Più ciano a destra, più rosso a sinistra |
| **Magenta** | Più magenta a destra, più verde a sinistra |
| **Giallo** | Più giallo a destra, più blu a sinistra |
| **Nero** | Più scuro a destra, più chiaro a sinistra |
| **Relativo** | L'inchiostro cambia in proporzione a quello che c'è già: con 50% di magenta, +10% ne aggiunge un decimo, e diventa 55%. Un bianco puro non cambia. È il più delicato |
| **Assoluto** | L'inchiostro si somma così com'è: con 50% di magenta, +10% diventa 60%. Si vede di più, e tinge anche il bianco puro |
| **La mano** | *Regola sull'immagine*: clicca un colore e si apre il suo gruppo; trascina a destra per schiarirlo, a sinistra per scurirlo. Con <kbd>Shift</kbd> sceglie fra bianchi, neutri e neri. <kbd>Esc</kbd> la spegne |
| **Auto** | Toglie una dominante da bianchi, neutri e neri. Le sei tinte restano come le hai messe |

**I valori pronti** sono dieci: *Cielo più profondo*, *Mare turchese*, *Verdi naturali*, *Foglie d'autunno*, *Pelle meno rossa*, *Tramonto caldo*, *Luci calde, ombre fredde*, *Bianchi più puliti*, *Neri profondi* e *Neri sbiaditi*. Dallo stesso elenco si salvano i tuoi, si eliminano, e si caricano o si salvano in un file `.asv`.

**Con la tastiera:** <kbd>Alt</kbd> con i tasti da <kbd>3</kbd> a <kbd>8</kbd> passa dai rossi ai magenta; <kbd>Alt</kbd>+<kbd>9</kbd>, <kbd>0</kbd> e <kbd>1</kbd> sono bianchi, neutri e neri.

Nel menu **☰** ci sono anche il metodo, **Ripristina solo questo canale o colore**, che azzera il gruppo aperto, e la scelta di **accendere subito lo strumento sull'immagine** a ogni nuovo Colore selettivo.

**Da sapere**

- Un colore può stare **in due gruppi**: un arancione è un po' rosso e un po' giallo, e sente tutti e due. Per questo i passaggi restano morbidi.
- I colori molto spenti sono quasi solo *Neutri*: se un gruppo di tinte sembra non fare niente, prova quello.
- In *Relativo* togliere un inchiostro che non c'è non fa niente: un rosso pieno non ha ciano.
- *Auto* cerca la dominante nei colori quasi grigi. Se non ce ne sono, o se sono già neutri, lo dice e non cambia niente.
- Con **più livelli selezionati** ogni valore che cambi vale per tutti; un trattino, o nessun metodo acceso, dice che sono diversi fra loro.
- In **PSD** e **PSB** resta un livello Colore selettivo, con gli stessi valori.

### 15.57 La regolazione Luce

**Luce** raccoglie in un solo livello quello che serve per sistemare una fotografia: troppo buia, troppo chiara, con il cielo slavato o le ombre chiuse. Sono sei cursori, e alcuni guardano com'è l'immagine: lo stesso valore fa di più o di meno secondo la scena. Si crea, si ritaglia e si elimina come le altre regolazioni (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-luce.png" width="95%" alt="Il paesaggio diviso a metà, prima e dopo Luce, accanto alle sue Proprietà">
  <br><em>Figura 15.109 — A sinistra com'era; a destra con più luce, le ombre aperte e un po' più di contrasto. Le tinte non sono cambiate.</em>
</p>

Appena creata non cambia niente.

| Che cosa | A destra | A sinistra |
|---|---|---|
| **Esposizione** | Più luce dappertutto: ogni stop la raddoppia. Vicino al bianco i toni arrivano piano, senza tagliarsi di colpo | Meno luce: ogni stop la dimezza |
| **Contrasto** | I toni sopra quello medio dell'immagine si schiariscono, quelli sotto si scuriscono | Si avvicinano |
| **Luci** | Schiarisce le zone chiare | Le recupera: un cielo troppo luminoso torna ad avere i suoi colori |
| **Ombre** | Apre le zone scure | Le chiude |
| **Bianchi** | I toni più chiari arrivano prima al bianco | Si allontanano dal bianco |
| **Neri** | I toni più scuri si schiariscono | Arrivano prima al nero |
| **Auto** | Sceglie tutti e sei i valori guardando quello che c'è sotto, dove la maschera lo lascia vedere. Poi si ritoccano | |

L'esposizione si scrive con due decimali, gli altri sono numeri interi. Nei campi le frecce e la rotellina cambiano di un passo, con <kbd>Shift</kbd> di dieci.

**Da dove cominciare:** premi *Auto* e guarda. Oppure, in quest'ordine: l'esposizione, poi luci e ombre dove si è perso qualcosa, poi bianchi e neri per avere un vero bianco e un vero nero, e il contrasto alla fine.

**La versione della luce.** Nel menu **☰** di *Luce* e di *Luminosità/contrasto* c'è **Versione della luce**, che passa dall'una all'altra: *Luce*, *Luminosità/contrasto* o *Luminosità/contrasto, modo precedente*. Uno stop diventa 50 di luminosità, e il contrasto resta com'è. Luci, ombre, bianchi e neri esistono solo in *Luce*: passando alle altre versioni si perdono, ma con <kbd>Ctrl</kbd>+<kbd>Z</kbd> tornano.

**Da sapere**

- *Luci* e *Ombre* guardano anche i **punti intorno**: schiariscono o scuriscono una zona intera, e i particolari restano. Gli altri quattro lavorano punto per punto.
- *Contrasto*, *Bianchi* a destra e *Neri* a sinistra guardano **tutta l'immagine**. Se cambi quello che c'è sotto, il risultato si adatta. In un'immagine senza toni scuri, *Neri* a sinistra toglie molta più luce.
- Le **tinte non si spostano**: un rosso schiarito resta quel rosso.
- Un'immagine di un tono solo non ha niente da bilanciare: *Auto* la lascia com'è.
- Con **più livelli selezionati** ogni valore che cambi vale per tutti; un trattino dice che sono diversi fra loro.
- In **PSD** e **PSB** resta un livello di regolazione con gli stessi sei valori. Un altro programma che li riapre fa i suoi conti: i colori sono molto vicini ma non identici, soprattutto con valori alti di *Luci*, *Ombre* e *Bianchi*. L'immagine unita dentro il file è quella che vedi in ARPhoto.

### 15.58 La regolazione Colore e vividezza

**Colore e vividezza** sistema i colori di una fotografia in un solo livello: toglie il giallo di una lampada o il blu dell'ombra, scalda un tramonto, accende i colori spenti. Unisce il bilanciamento del bianco e la *Vividezza* (§ 15.45). Si crea, si ritaglia e si elimina come le altre regolazioni (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-colore-vividezza.png" width="95%" alt="Il paesaggio diviso a metà, prima e dopo Colore e vividezza, accanto alle sue Proprietà">
  <br><em>Figura 15.110 — A sinistra com'era; a destra il valore pronto Tramonto: la luce è più calda e i colori sono più vivi.</em>
</p>

Appena creata non cambia niente.

| Opzione | Che cosa fa |
|---|---|
| **Predefinito** | I valori pronti: *Tramonto*, *Mattino*, *Togli la luce delle lampadine*, *Togli la luce dei neon*, *Scalda le foto all'ombra*, *Chiaro di luna*, *Colori vivaci*, *Natura*, *Ritratto*, *Pastello* e *Sbiadito*, e quelli salvati da te |
| **Temperatura** | Da −100 a 100. A sinistra la luce è più **fredda**, verso il blu; a destra più **calda**, verso il giallo |
| **Tinta** | Da −100 a 100. A sinistra va verso il **verde**, a destra verso il **magenta** |
| **Bilanciamento del bianco** | Un contagocce che trova da solo temperatura e tinta |
| **Vividezza** | Da −100 a 100. Accende soprattutto i colori spenti, e va piano su quelli già vivi e sulla pelle; a sinistra li smorza |
| **Saturazione** | Da −100 a 100. Accende o spegne tutti i colori nello stesso modo; a −100 l'immagine è in bianco e nero |
| **Usa modo precedente** | Vividezza e saturazione fanno i conti della regolazione *Vividezza*. Temperatura e tinta non cambiano |
| **Auto** | Sceglie temperatura, tinta e vividezza guardando quello che c'è sotto, dove la maschera lo lascia vedere |

I valori sono numeri interi. Nei campi le frecce e la rotellina cambiano di uno, con <kbd>Shift</kbd> di dieci; si trascinano anche il cursore e l'etichetta (§ 15.22).

**Bilanciamento del bianco**

1. Premi **Bilanciamento del bianco**.
2. Clicca sull'immagine un punto che dovrebbe essere grigio o bianco: un muro, una camicia, una nuvola. Trascinando si prova.
3. Il punto diventa grigio, e temperatura e tinta si vedono nei campi. Il contagocce resta acceso: puoi provare un altro punto. <kbd>Esc</kbd>, o di nuovo il pulsante, lo spegne.

Vividezza e saturazione restano come sono. Un punto nero non dice di che colore è la luce, e la barra di stato lo avvisa. Un punto bianco bruciato è già bianco, e non cambia niente: scegline uno un po' più scuro. Se il punto è molto colorato, i valori arrivano fin dove possono.

**La versione del colore.** Nel menu **☰** di *Colore e vividezza* e di *Vividezza* c'è **Versione del colore**, che passa dall'una all'altra:

| Versione | Che cosa succede |
|---|---|
| *Colore e vividezza (consigliata)* | I conti nuovi: i colori forti restano più naturali |
| *Colore e vividezza, modo precedente* | Una *Vividezza* che passa qui resta **identica**, e in più ha temperatura e tinta |
| *Vividezza* | Restano vividezza e saturazione. Temperatura e tinta si perdono, e la barra di stato lo dice; <kbd>Ctrl</kbd>+<kbd>Z</kbd> le riporta |

**Da sapere**

- L'ordine è fisso: prima il colore della luce, poi la saturazione, poi la vividezza. Nel modo precedente la vividezza viene prima della saturazione.
- **I grigi restano grigi** con qualunque vividezza e saturazione. Temperatura e tinta invece li colorano: servono a quello.
- *Auto* toglie gran parte di una dominante, non tutta, e non va lontano da zero: un tramonto resta un tramonto. Per togliere tutto usa il contagocce.
- Un valore pronto cambia tutti e quattro i numeri, ma lascia il modo che hai scelto.
- *Salva predefinito…*, *Elimina predefinito* e le voci dei file funzionano come nei *Livelli* (§ 15.41). I file hanno estensione `.arcv`.
- Con **più livelli selezionati** ogni valore che cambi vale per tutti; un trattino dice che sono diversi fra loro.
- In **PSD** e **PSB** resta un livello di regolazione con gli stessi valori. Un altro programma che li riapre fa i suoi conti: i colori sono molto vicini ma non identici, soprattutto con temperature forti o con colori molto accesi. L'immagine unita dentro il file è quella che vedi in ARPhoto.

> [!TIP]
> Comincia dal contagocce, su qualcosa di grigio. Poi alza un po' la vividezza e, se serve, scalda la luce di qualche punto: una foto neutra è corretta, una appena calda è più piacevole.

### 15.59 La regolazione Chiarezza e rimozione foschia

**Chiarezza e rimozione foschia** dà forza a una fotografia spenta. La *Chiarezza* stacca ogni cosa da quello che ha intorno: si vedono meglio le nuvole, le pietre, le foglie. La *Rimozione foschia* toglie il velo chiaro che l'aria mette sulle montagne lontane, sulla nebbia e sulle foto in controluce. Si crea, si ritaglia e si elimina come le altre regolazioni (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-chiarezza-foschia.png" width="95%" alt="Il paesaggio diviso a metà, prima e dopo Chiarezza e rimozione foschia, accanto alle sue Proprietà">
  <br><em>Figura 15.111 — A sinistra com'era; a destra il valore pronto Effetto grafico: ogni cosa si stacca da quello che ha intorno e i colori sono più pieni.</em>
</p>

Appena creata non cambia niente.

| Opzione | Che cosa fa |
|---|---|
| **Predefinito** | I valori pronti: *Più nitido*, *Contrasto deciso*, *Effetto grafico*, *Togli una foschia leggera*, *Togli una foschia forte*, *Recupera il controluce*, *Panorama*, *Ritratto morbido*, *Sogno* e *Aggiungi nebbia*, e quelli salvati da te |
| **Chiarezza** | Da −100 a 100. A destra i particolari hanno più rilievo; a sinistra si ammorbidiscono, come con un filtro diffusore |
| **Rimozione foschia** | Da −100 a 100. A destra toglie il velo e i colori tornano pieni; a sinistra aggiunge nebbia |
| **Auto** | Sceglie i due valori guardando quello che c'è sotto, dove la maschera lo lascia vedere |

I valori sono numeri interi. Nei campi le frecce e la rotellina cambiano di uno, con <kbd>Shift</kbd> di dieci; si trascinano anche il cursore e l'etichetta (§ 15.22).

**Quale usare**

| La foto | Che cosa provare |
|---|---|
| Montagne o città lontane, pallide | *Rimozione foschia* da 20 a 50 |
| Luce del sole nell'obiettivo | *Recupera il controluce* |
| Pietre, legno, nuvole, metallo | *Chiarezza* da 20 a 50 |
| Un viso | *Chiarezza* sotto zero, da −15 a −30: la pelle è più morbida |
| Un bosco da favola | *Aggiungi nebbia* |

**Da sapere**

- La regolazione **guarda l'immagine intera**: gli stessi numeri fanno di più o di meno secondo la foto. Se cambi quello che c'è sotto, cambia anche il risultato.
- La *Chiarezza* non tocca una zona di un colore solo: senza differenze non c'è niente da staccare.
- La *Rimozione foschia* rende l'immagine più scura e i colori più vivi. Se è troppo, metti sopra una *Luce* (§ 15.57) o abbassa l'opacità del livello.
- Insieme si rafforzano: con molta chiarezza basta meno rimozione foschia.
- Per trattare solo lo sfondo usa la maschera del livello: la foschia sta quasi sempre lontano.
- *Auto* non va mai sotto zero, e su una foto che ha già un nero e tanti toni lascia i valori a zero.
- *Salva predefinito…*, *Elimina predefinito* e le voci dei file funzionano come nei *Livelli* (§ 15.41). I file hanno estensione `.arcf`.
- Con **più livelli selezionati** ogni valore che cambi vale per tutti; un trattino dice che sono diversi fra loro.
- In **PSD** e **PSB** resta un livello di regolazione con gli stessi valori. Un altro programma che li riapre fa i suoi conti: il risultato è simile ma non identico, e la differenza si vede con valori oltre 50 e nelle immagini con grandi zone di nero o bianco pieno. L'immagine unita dentro il file è quella che vedi in ARPhoto.

> [!TIP]
> Comincia dalla foschia, finché i punti più scuri sembrano neri davvero. Poi aggiungi poca chiarezza: oltre 50 intorno ai bordi si vedono aloni, e la foto sembra un disegno.

### 15.60 La regolazione Grana

**Grana** mette sull'immagine i puntini di una pellicola. Dà carattere a una foto troppo pulita, nasconde le fasce di un cielo sfumato e fa sembrare della stessa mano fotografie diverse messe insieme. Si crea, si ritaglia e si elimina come le altre regolazioni (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-grana.png" width="95%" alt="Il paesaggio diviso a metà, prima e dopo Grana, accanto alle sue Proprietà">
  <br><em>Figura 15.112 — A sinistra com'era; a destra il valore pronto Pellicola spinta. I colori sono gli stessi, con sopra i punti della grana.</em>
</p>

Appena creata non cambia niente: la *Quantità* parte da zero.

| Opzione | Che cosa fa |
|---|---|
| **Predefinito** | I valori pronti: *Contro le fasce nei cieli*, *Appena visibile*, *Pellicola fine*, *Pellicola media*, *Pellicola sensibile*, *Pellicola spinta*, *Bianco e nero classico*, *Grana morbida*, *Grana grossa* e *Stampa consumata*, e quelli salvati da te |
| **Quantità** | Da 0 a 100: quanto si vede la grana |
| **Dimensione** | Da 0 a 100: quanto sono grandi i punti. Più sono grandi, meno contrasto hanno |
| **Ruvidità** | Da 0 a 100. A zero i punti sono fitti e regolari; a destra formano macchie irregolari, come in una pellicola vera |
| **Disegno** | Da 1 a 65.535: dove cadono i punti. Lo stesso numero dà sempre la stessa grana |
| **Nuovo disegno** | Sceglie un altro numero a caso: i punti cambiano posto, la grana resta della stessa forza. C'è anche nel menu **☰** |

I valori sono numeri interi. Nei campi le frecce e la rotellina cambiano di uno, con <kbd>Shift</kbd> di dieci; si trascinano anche i cursori e le etichette (§ 15.22).

**Quale usare**

| Che cosa vuoi | Che cosa provare |
|---|---|
| Un cielo sfumato senza fasce | *Contro le fasce nei cieli* |
| Una foto digitale meno fredda | *Pellicola fine* o *Pellicola media* |
| Un ritratto in bianco e nero | *Bianco e nero classico*, sopra una regolazione *Bianco e nero* (§ 15.48) |
| L'aria di una vecchia stampa | *Stampa consumata* |
| Un oggetto incollato che sembra finto accanto alla foto | Una sola *Grana* sopra a tutti e due |

**Da sapere**

- I punti sono **grigi**: cambiano la luce, non le tinte. Il nero e il bianco pieni restano puliti, e vicino a loro la grana si vede di meno.
- La grana **sta ferma**: è la stessa sul quadro, nel file salvato e quando riapri il documento. Se sposti i livelli sotto, i punti non si muovono con loro.
- La grandezza dei punti dipende anche da **quanto è grande l'immagine**: così una foto e la sua copia ridotta si somigliano. Se cambi le misure del documento, i punti si rifanno.
- Giudicala con lo **zoom al 100%** (§ 9). Rimpicciolendo la vista i punti si mescolano fra loro e la grana sembra più debole di quella che sarà nella stampa.
- Due livelli *Grana* nuovi hanno disegni diversi, e insieme danno una grana più ricca. Una copia di un livello tiene lo stesso disegno.
- I valori pronti, quelli salvati e quelli di un file **non cambiano il disegno** del livello, e neppure *Ripristina*.
- *Auto* è spento: quanta grana mettere è una scelta, non si ricava dall'immagine.
- *Salva predefinito…*, *Elimina predefinito* e le voci dei file funzionano come nei *Livelli* (§ 15.41). I file hanno estensione `.argn`.
- Con **più livelli selezionati** ogni valore che cambi vale per tutti; un trattino dice che sono diversi fra loro. *Nuovo disegno* ne dà uno diverso a ognuno.
- In **PSD** e **PSB** resta un livello di regolazione con gli stessi valori. Un altro programma che li riapre mette una grana della stessa forza, grandezza e ruvidità, ma con i punti in altri posti. L'immagine unita dentro il file è quella che vedi in ARPhoto.

> [!TIP]
> Metti la grana per ultima, sopra a tutto. Le altre regolazioni, se le stanno sopra, cambiano anche i punti: un contrasto forte la rende molto più dura.

### 15.61 La regolazione Trasformazione OpenColorIO

**Trasformazione OpenColorIO** porta i colori da un modo di scriverli a un altro: dai colori di una macchina da presa a quelli dello schermo, da quelli di un programma 3D a quelli di un'immagine normale, e il contrario. Le regole le dice una **configurazione**, un file che chi fa film, effetti e grafica 3D si passa per avere tutti gli stessi colori. ARPhoto ne ha già tre dentro. Si crea, si ritaglia e si elimina come le altre regolazioni (§ 15.40).

<p align="center">
  <img src="immagini/regolazione-opencolorio.png" width="95%" alt="Il paesaggio diviso a metà, prima e dopo Trasformazione OpenColorIO, accanto alle sue Proprietà">
  <br><em>Figura 15.113 — A sinistra com'era; a destra il valore pronto Resa da cinema. Le luci si abbassano e i colori si calmano, come in un film.</em>
</p>

Appena creata non cambia niente: prima si sceglie che cosa fare.

| Opzione | Che cosa fa |
|---|---|
| **Predefinito** | I valori pronti: *Da ACEScct a sRGB*, *Da ACEScg a sRGB*, *Da lineare a sRGB*, *Resa da cinema*, *Togli la resa da cinema*, *Correzione calda*, *Correzione fredda*, *Più contrasto* e *Sbiadito*, e quelli salvati da te |
| **Configurazione** | Da dove vengono spazi, schermi e trasformazioni: una delle tre incluse, una delle ultime che hai caricato, o *Carica configurazione…* |
| **Tipo** | *Spazio di colore*, *Schermo*, *Correzione CDL* o *Trasformazione con nome*: le opzioni sotto cambiano |
| **Dithering** | Mescola un po' i punti vicini, così le sfumature lente non diventano a strisce |

**Le configurazioni incluse**

| Nome | Per che cosa |
|---|---|
| `cg-config-v4.0.0` | Grafica: gli spazi che servono più spesso, con ACES 2.0 |
| `studio-config-v4.0.0` | Anche gli spazi delle macchine da presa, con ACES 2.0 |
| `studio-config-v2.2.0` | Anche gli spazi delle macchine da presa, con ACES 1.3. È quella di partenza |

*Carica configurazione…* apre un file `.ocio`, oppure `.ocioz`, che è una configurazione con dentro tutti i suoi file. *Usa per i livelli nuovi* la fa diventare quella di partenza.

**I quattro tipi**

| Tipo | Opzioni | Quando serve |
|---|---|---|
| **Spazio di colore** | **Da** e **A**, e **Scambia** per tornare indietro | Un'immagine è scritta in un altro spazio e sullo schermo sembra grigia o slavata |
| **Schermo** | **Spazio**, **Schermo**, **Visione** e **Al contrario** | Vuoi vedere l'immagine come su un certo schermo, con la resa di un film |
| **Correzione CDL** | **Correzione**, **Spazio**, **RGB/R/G/B**, **Pendenza**, **Somma**, **Potenza** e **Saturazione** | Vuoi correggere i colori, o usare la correzione fatta sul set |
| **Trasformazione con nome** | **Nome** e **Al contrario** | La configurazione ha già una trasformazione pronta |

Negli elenchi degli spazi ci sono prima i **ruoli**, cioè gli spazi consigliati per un certo lavoro, per esempio `scene_linear (ACEScg)`; poi tutti gli altri, divisi in famiglie.

**La correzione CDL** è il modo in cui si passano le correzioni fra il set e chi monta il film: sono dieci numeri, sempre quelli.

| Valore | Limiti | Che cosa fa |
|---|---|---|
| **Pendenza** | da 0 a 4, parte da 1 | Moltiplica i colori: agisce di più sulle luci |
| **Somma** | da −0,2 a 0,2, parte da 0 | Aggiunge ai colori: agisce su tutti i toni |
| **Potenza** | da 0 a 4, parte da 1 | Sopra 1 scurisce, sotto schiarisce: agisce di più sui mezzi toni |
| **Saturazione** | da 0 a 4, parte da 1 | Quanto sono vivi i colori; a 0 l'immagine è in grigio |

I valori hanno tre decimali. Nei campi le frecce e la rotellina cambiano di 0,001, con <kbd>Shift</kbd> di 0,01; si trascinano anche i cursori e le etichette (§ 15.22). Con **RGB** si cambiano i tre canali insieme: se sono diversi si vede la loro media, e cambiandola restano lontani fra loro come prima.

*Carica correzione CDL…* legge i file `.cc`, `.ccc` e `.cdl`. Se nel file ce n'è più di una si usa la prima, e le altre restano nell'elenco **Correzione**. *Salva correzione CDL…* scrive un file `.cc`.

**Da sapere**

- I colori del documento sono intesi come **sRGB**. Per questo i valori pronti partono da lì, o ci arrivano.
- Se una configurazione chiede un file che manca, o una trasformazione che ARPhoto non conosce, lo dice una **scritta arancione** sotto le opzioni; i colori intanto restano com'erano.
- Scegliendo un'altra configurazione resta quello che c'è anche lì; il resto torna *Da scegliere…*.
- Le trasformazioni **al contrario** recuperano quello che si può: un colore che lo schermo aveva tagliato non torna.
- Il contrario di una tabella a tre dimensioni può volere qualche secondo. Nella barra di stato compare *Preparo la trasformazione…*, e intanto si può continuare a lavorare.
- *Auto* è spento: i colori li dice la configurazione, non si ricavano dall'immagine.
- *Salva predefinito…*, *Elimina predefinito* e le voci dei file funzionano come nei *Livelli* (§ 15.41). I file hanno estensione `.arox`. Dentro c'è il nome della configurazione, non la configurazione: se ne usi una tua, tienila nello stesso posto.
- Con **più livelli selezionati** ogni scelta vale per tutti; un trattino dice che sono diversi fra loro.
- In **PSD** e **PSB** diventa un livello *Ricerca colore* (§ 15.51) con una tabella che dà quasi gli stessi colori: di solito non si distinguono, ma in qualche colore molto scuro o molto vivo la differenza può vedersi. Ogni livello aggiunge circa 3 MB al file. L'immagine unita dentro il file è quella che vedi in ARPhoto.

> [!TIP]
> Un'immagine che arriva da una macchina da presa o da un programma 3D e sembra grigia di solito è solo scritta in un altro spazio. Prova *Da ACEScct a sRGB* o *Da lineare a sRGB* prima di correggerla a mano.

<div style="page-break-after: always;"></div>

# Appendici

## Appendice A — Scorciatoie da tastiera e mouse

### File

| Comando | Tasti |
|---|---|
| Nuovo… | <kbd>Ctrl</kbd>+<kbd>N</kbd> |
| Apri… | <kbd>Ctrl</kbd>+<kbd>O</kbd> |
| Apri recenti (con il menu aperto) | <kbd>0</kbd> … <kbd>9</kbd> |
| Chiudi | <kbd>Ctrl</kbd>+<kbd>W</kbd> |
| Chiudi tutto | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>W</kbd> |
| Chiudi altri | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>P</kbd> |
| Salva | <kbd>Ctrl</kbd>+<kbd>S</kbd> |
| Salva con nome… | <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>S</kbd> |
| Esci | <kbd>Ctrl</kbd>+<kbd>Q</kbd> |

### Modifica

| Comando | Tasti |
|---|---|
| Annulla | <kbd>Ctrl</kbd>+<kbd>Z</kbd> |
| Ripeti | <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>Z</kbd> |
| Attiva/disattiva ultimo stato | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>Z</kbd> |

### Livello

| Comando | Tasti |
|---|---|
| Mostra o nascondi il pannello Livelli | <kbd>F7</kbd> |
| Nuovo livello… | <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd> |
| Nuovo livello senza finestra | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd> |
| Duplica subito i livelli selezionati | <kbd>Ctrl</kbd>+<kbd>J</kbd> |
| Rinomina il livello attivo | <kbd>F2</kbd> |
| Raggruppa i livelli selezionati | <kbd>Ctrl</kbd>+<kbd>G</kbd> |
| Separa i livelli del gruppo | <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>G</kbd> |
| Apri / chiudi il gruppo selezionato | <kbd>→</kbd> / <kbd>←</kbd> nel pannello |
| Elimina i livelli selezionati, senza conferma | <kbd>Canc</kbd> o <kbd>Backspace</kbd> |
| Nascondi o mostra i livelli selezionati | <kbd>Ctrl</kbd>+<kbd>,</kbd> |
| Livello sopra / sotto | <kbd>Alt</kbd>+<kbd>]</kbd> / <kbd>Alt</kbd>+<kbd>[</kbd> |
| Livello in cima / in fondo | <kbd>Alt</kbd>+<kbd>.</kbd> / <kbd>Alt</kbd>+<kbd>,</kbd> |
| Aggiungi alla selezione il livello sopra / sotto | <kbd>Alt</kbd>+<kbd>Shift</kbd>+<kbd>]</kbd> / <kbd>Alt</kbd>+<kbd>Shift</kbd>+<kbd>[</kbd>; nel pannello <kbd>Shift</kbd>+<kbd>↑</kbd> / <kbd>Shift</kbd>+<kbd>↓</kbd> |
| Porta avanti / indietro i livelli selezionati | <kbd>Ctrl</kbd>+<kbd>]</kbd> / <kbd>Ctrl</kbd>+<kbd>[</kbd> |
| Porta in primo piano / in fondo | <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>]</kbd> / <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>[</kbd> |
| Opacità dei livelli selezionati | <kbd>1</kbd>…<kbd>9</kbd> (10–90%), <kbd>0</kbd> (100%), due cifre veloci (numero intero) |
| Riempimento dei livelli selezionati | <kbd>Shift</kbd> e i numeri in alto, come l'opacità |
| Regolazioni *Livelli* e *Curve*: tutti i canali / rosso / verde / blu | <kbd>Alt</kbd>+<kbd>2</kbd> / <kbd>3</kbd> / <kbd>4</kbd> / <kbd>5</kbd> |
| *Tonalità/saturazione*: tutte le tinte / rossi / gialli / verdi / cianici / blu / magenta | <kbd>Alt</kbd>+<kbd>2</kbd> / <kbd>3</kbd> / <kbd>4</kbd> / <kbd>5</kbd> / <kbd>6</kbd> / <kbd>7</kbd> / <kbd>8</kbd> |
| *Bilanciamento colore*: ombre / mezzi toni / luci | <kbd>Alt</kbd>+<kbd>3</kbd> / <kbd>4</kbd> / <kbd>5</kbd> |
| *Miscelatore canale*: canale rosso / verde / blu | <kbd>Alt</kbd>+<kbd>3</kbd> / <kbd>4</kbd> / <kbd>5</kbd> |
| *Bianco e nero*: scrive nel campo di rossi / gialli / verdi / cianici / blu / magenta | <kbd>Alt</kbd>+<kbd>3</kbd> / <kbd>4</kbd> / <kbd>5</kbd> / <kbd>6</kbd> / <kbd>7</kbd> / <kbd>8</kbd> |
| *Colore selettivo*: rossi / gialli / verdi / cianici / blu / magenta | <kbd>Alt</kbd>+<kbd>3</kbd> / <kbd>4</kbd> / <kbd>5</kbd> / <kbd>6</kbd> / <kbd>7</kbd> / <kbd>8</kbd> |
| *Colore selettivo*: bianchi / neutri / neri | <kbd>Alt</kbd>+<kbd>9</kbd> / <kbd>0</kbd> / <kbd>1</kbd> |
| Metodo di fusione dopo / prima | <kbd>Shift</kbd>+<kbd>più</kbd> / <kbd>Shift</kbd>+<kbd>meno</kbd> |
| Un metodo di fusione preciso | <kbd>Shift</kbd>+<kbd>Alt</kbd> e una lettera (§ 15.17) |
| Blocca tutto, o toglie *Tutto*, ai livelli selezionati | <kbd>Ctrl</kbd>+<kbd>/</kbd> (tastierino; anche <kbd>Ctrl</kbd>+<kbd>ù</kbd>) |
| Toglie tutti i blocchi, poi li rimette | <kbd>/</kbd> (tastierino) |
| Seleziona tutti i livelli | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>A</kbd> |
| Trova livelli, per nome | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>Shift</kbd>+<kbd>F</kbd> |
| Unisci sotto, i livelli selezionati, il gruppo o la maschera di ritaglio | <kbd>Ctrl</kbd>+<kbd>E</kbd> |
| Lavora sulla maschera / sui pixel del livello | <kbd>Ctrl</kbd>+<kbd>\</kbd> / <kbd>Ctrl</kbd>+<kbd>2</kbd> |
| Crea o rilascia una maschera di ritaglio | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>G</kbd> |
| Maschera in sovrapposizione | <kbd>\</kbd> |
| Inverti la maschera su cui si lavora | <kbd>Ctrl</kbd>+<kbd>I</kbd> |
| Unisci visibili | <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>E</kbd> |
| Timbra sotto, i livelli selezionati, il gruppo o la maschera di ritaglio | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>E</kbd> |
| Timbra visibili | <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>Shift</kbd>+<kbd>E</kbd> |

### Vista

| Comando | Tasti |
|---|---|
| Ingrandisci | <kbd>Ctrl</kbd>+<kbd>+</kbd> (anche tastierino) |
| Riduci | <kbd>Ctrl</kbd>+<kbd>-</kbd> (anche tastierino) |
| Adatta allo schermo | <kbd>Ctrl</kbd>+<kbd>0</kbd> |
| 100% | <kbd>Ctrl</kbd>+<kbd>1</kbd> |
| Modo schermo successivo / precedente | <kbd>F</kbd> / <kbd>Shift</kbd>+<kbd>F</kbd> |
| Esci dallo schermo intero | <kbd>Esc</kbd> |
| Mostra o nascondi pannelli | <kbd>Tab</kbd> |

### Strumenti

| Strumento | Tasto |
|---|---|
| Mano | <kbd>H</kbd> |
| Zoom | <kbd>Z</kbd> |
| Variante successiva del gruppo | <kbd>Shift</kbd> + tasto dello strumento |
| Mano temporanea | <kbd>Spazio</kbd> tenuto premuto |
| Ingrandisci / riduci temporaneo | <kbd>Spazio</kbd>+<kbd>Ctrl</kbd> / <kbd>Spazio</kbd>+<kbd>Alt</kbd> |

### Mouse

| Gesto | Effetto |
|---|---|
| Rotellina / <kbd>Shift</kbd>+rotellina | Scorre in verticale / in orizzontale |
| <kbd>Ctrl</kbd> o <kbd>Alt</kbd> + rotellina | Zoom sotto il puntatore |
| Tasto centrale + trascinamento | Sposta la vista |
| Doppio clic sull'icona della Mano | Adatta allo schermo |
| Doppio clic sull'icona dello Zoom | 100% |
| Clic su una riga della Cronologia | Torna a quello stato o a quell'istantanea |
| Doppio clic su un'istantanea | Rinomina |
| <kbd>Alt</kbd>+clic sulla fotocamera della Cronologia | Nuova istantanea con la finestra |
| <kbd>Ctrl</kbd>+clic / <kbd>Shift</kbd>+clic su un livello | Lo aggiunge o toglie dalla selezione / seleziona tutti quelli in mezzo |
| Clic sotto le righe dei Livelli | Nessun livello selezionato |
| Doppio clic sul nome di un livello | Rinomina |
| Doppio clic sulla miniatura o sullo spazio vuoto della riga | Stile livello, con le opzioni di fusione |
| Doppio clic sulla miniatura di un livello di riempimento | Cambia il suo colore, la sua sfumatura o il suo pattern |
| Doppio clic sul simbolo di un livello di regolazione | Apre le Proprietà e scrive nel primo valore |
| Clic / <kbd>Alt</kbd>+clic su una regolazione del pannello Regolazioni | La aggiunge subito / prima chiede nome, metodo e opacità |
| Tenere premuto l'occhio con la freccia, nelle Proprietà di una regolazione | Mostra l'immagine con i valori di prima |
| <kbd>Alt</kbd> trascinando il nero o il bianco dei *Livelli* | Mostra i punti tagliati |
| Doppio clic su una maniglia dei *Livelli* | La riporta al suo posto |
| Clic o trascinamento sul quadro, con un contagocce di una regolazione acceso | Usa quel punto come nero, grigio o bianco |
| Doppio clic su un contagocce dei *Livelli* o delle *Curve* | Sceglie il colore a cui portare il punto |
| Clic vicino alla curva, nel grafico delle *Curve* | Aggiunge un punto, che si trascina |
| <kbd>Shift</kbd>+clic su un punto della curva | Lo aggiunge a quelli scelti, o lo toglie |
| <kbd>Ctrl</kbd>+clic su un punto della curva, o trascinarlo fuori dal grafico | Lo elimina |
| <kbd>Alt</kbd>+clic nel grafico delle *Curve* | Griglia in decimi, o di nuovo in quarti |
| Trascinare in su o in giù sul quadro, con *Regola sull'immagine* acceso | Schiarisce o scurisce il tono di quel punto |
| <kbd>Ctrl</kbd>+clic sul quadro, con *Regola sull'immagine* acceso | Aggiunge un punto alla curva di ogni canale |
| <kbd>Alt</kbd>+clic su *Auto*, nei *Livelli* | Le opzioni dei valori automatici |
| Trascinare un colore sul quadro, con la mano di *Tonalità/saturazione* | Lo rende più o meno saturo; con <kbd>Ctrl</kbd> ne gira la tonalità |
| Trascinare un colore sul quadro / clic, con la mano di *Bianco e nero* | Lo schiarisce o lo scurisce / va al suo campo |
| Trascinare un colore sul quadro / clic, con la mano di *Colore selettivo* | Lo schiarisce (a destra) o lo scurisce (a sinistra) / apre i suoi inchiostri; con <kbd>Shift</kbd> bianchi, neutri o neri |
| Doppio clic / tasto destro su una fascia di *Tonalità/saturazione* | Sceglie il colore di partenza / che cosa deve diventare |
| Clic o trascinamento sul quadro, con un contagocce di *Tonalità/saturazione* | Sceglie la tinta della fascia; con <kbd>Shift</kbd> la aggiunge, con <kbd>Alt</kbd> la toglie |
| Trascinare sul quadro, con la finestra di un riempimento sfumatura o pattern aperta | Sposta la sfumatura o il pattern |
| <kbd>Alt</kbd>+clic su *Tinta unita…*, dal pannello / dal menu | Prima la finestra con le opzioni / subito il colore |
| Clic o trascinamento sul quadro, scegliendo il colore di un riempimento | Prende il colore dell'immagine |
| Doppio clic su un effetto / trascinarlo sul cestino | Apre la sua pagina / lo elimina |
| Trascinare un effetto, *fx* o la riga *Effetti* su un altro livello | Lo sposta; con <kbd>Alt</kbd> ne porta una copia |
| Clic su uno stile del pannello Stili | Lo dà ai livelli selezionati |
| Trascinare uno stile su una riga dei Livelli o sul quadro | Lo dà a quel livello; con <kbd>Shift</kbd> aggiunge gli effetti |
| <kbd>Ctrl</kbd>+clic / <kbd>Shift</kbd>+clic su uno stile | Lo evidenzia con gli altri / evidenzia tutti quelli in mezzo |
| Trascinare sul quadro, con la pagina di un'ombra aperta | Sposta l'ombra |
| Trascinare sul quadro, con la pagina *Finitura lucida* aperta | Cambia angolo e distanza della finitura |
| Trascinare sul quadro, con la pagina *Sovrapposizione sfumatura*, *Sovrapposizione pattern* o *Texture* aperta | Sposta la sfumatura, il pattern o la texture |
| Trascinare il segno nel cerchio della luce, nella pagina *Smusso ed effetto rilievo* | Cambia angolo e altezza della luce |
| <kbd>Alt</kbd>+clic sulla freccia degli effetti | Apre o chiude quelli di tutti i livelli |
| <kbd>Alt</kbd>+clic su *Ripristina predefinito* | I valori originali dell'effetto |
| <kbd>Alt</kbd>+trascinare un cursore di *Fondi se* / doppio clic | Lo divide in due / lo riunisce e lo riporta in fondo |
| <kbd>Alt</kbd>+clic su *Annulla* di Stile livello | Ripristina, senza chiudere |
| Doppio clic sulla riga dello *Sfondo* | Lo trasforma in un livello, con la finestra |
| Clic sul lucchetto dello *Sfondo*, o <kbd>Alt</kbd>+doppio clic sulla riga | Lo trasforma in un livello, subito |
| Clic sul lucchetto di un livello | Toglie tutti i suoi blocchi |
| <kbd>Shift</kbd>+clic / <kbd>Alt</kbd>+clic sulla catena di un livello | Disattiva o riattiva il suo collegamento / seleziona i livelli collegati |
| <kbd>Shift</kbd>+clic / <kbd>Alt</kbd>+clic sulla miniatura di una maschera | La disattiva o riattiva / il quadro mostra solo la maschera; con <kbd>Alt</kbd>+<kbd>Shift</kbd> in sovrapposizione |
| <kbd>Alt</kbd>+clic sul bordo fra due livelli | Ritaglia quello sopra sulla forma di quello sotto, o lo libera |
| Trascinare la miniatura di una maschera su un livello | La sposta; <kbd>Alt</kbd> la copia, <kbd>Shift</kbd> la inverte |
| <kbd>Alt</kbd>+clic sul pulsante Maschera dei Livelli | Maschera nera: il livello è nascosto |
| Clic sull'occhio di un livello, o trascinamento su più occhi | Nasconde o mostra i livelli |
| <kbd>Alt</kbd>+clic sull'occhio di un livello | Mostra solo quel livello; di nuovo, fa tornare gli altri |
| <kbd>Alt</kbd>+clic / <kbd>Ctrl</kbd>+clic sul + dei Livelli | Nuovo livello con la finestra / sotto quelli selezionati |
| <kbd>Alt</kbd>+clic sul cestino dei Livelli | Elimina i livelli selezionati senza conferma |
| <kbd>Alt</kbd>+clic su una voce *Unisci* dei menu | Timbra: gli originali restano |
| Trascinare la riga di un livello fra le altre | Cambia posto nella pila; con <kbd>Alt</kbd> ci va una copia; <kbd>Esc</kbd> annulla |
| Trascinare l'etichetta *Opacità* dei Livelli | Più o meno opacità; <kbd>Shift</kbd> veloce, <kbd>Alt</kbd> fine, <kbd>Esc</kbd> annulla |
| Trascinare l'etichetta *Densità*, *Sfumatura*, *Angolo* o *Scala* delle Proprietà | Più o meno; <kbd>Shift</kbd> veloce, <kbd>Alt</kbd> fine, <kbd>Esc</kbd> annulla |
| Trascinare la riga di un livello sul cestino | Elimina quel livello, o tutti quelli selezionati se è fra loro |
| Tasto destro su un livello o sul suo occhio | Menu del livello / della visibilità e dei colori |
| Tasto destro sul tavolo | Colore del tavolo, modi schermo (a schermo intero anche tutti i menu) |

### Nelle finestre di dialogo

| Tasto | Effetto |
|---|---|
| <kbd>Invio</kbd> | Conferma (Crea, OK, Salva), anche con il fuoco su una casella, su una scelta o su un elenco a discesa. Con l'elenco aperto sceglie la voce; per aprirlo c'è la <kbd>barra spaziatrice</kbd> |
| <kbd>Spazio</kbd> | Accende o spegne la casella, o prende la scelta, con il fuoco |
| <kbd>Esc</kbd> | Chiude o annulla |
| Frecce | Nella finestra Nuovo, si spostano fra le categorie saltando le intestazioni |

## Appendice B — Formati dei file

| Formato | Estensioni | Apre | Salva | Trasparenza |
|---|---|:-:|:-:|:-:|
| PNG | `.png` | ✔ | ✔ | ✔ |
| JPEG | `.jpg` `.jpeg` `.jpe` `.jfif` | ✔ | ✔ | — |
| BMP | `.bmp` `.rle` `.dib` | ✔ | ✔ | ✔ (32 bit) |
| GIF | `.gif` | ✔ | ✔ | ✔ |
| WebP | `.webp` | ✔ | ✔ | ✔ |
| PSD a livelli | `.psd` `.pdd` `.psdt` | — | ✔ | ✔ |
| PSB, documento grande | `.psb` | — | ✔ | ✔ |
| TIFF | `.tif` `.tiff` | — | ✔ | ✔ |
| PDF | `.pdf` `.pdp` | — | ✔ | ✔ (da PDF 1.4) |
| EPS | `.eps` | — | ✔ | — |
| AVIF | `.avif` | — | ✔ | ✔ |
| JPEG 2000 | `.jpf` `.jpx` `.jp2` `.j2c` `.j2k` `.jpc` | — | ✔ | ✔ |
| JPEG XL | `.jxl` | — | ✔ | ✔ |
| JPEG stereo | `.jps` | — | ✔ | — |
| Immagini multiple | `.mpo` | — | ✔ | — |
| IFF | `.iff` `.tdi` | — | ✔ | ✔ (animazione 3D) |
| PCX | `.pcx` | — | ✔ | — |
| Pixar | `.pxr` | — | ✔ | — |
| Portable Bit Map | `.pbm` `.pgm` `.ppm` `.pnm` `.pfm` `.pam` | — | ✔ | ✔ (`.pam`) |
| Scitex CT | `.sct` | — | ✔ | — |
| Targa | `.tga` `.vda` `.icb` `.vst` | — | ✔ | ✔ (32 bit) |

La risoluzione si legge da PNG, JPEG e BMP e si scrive in tutti i formati che la prevedono. L'apertura degli altri formati (PSD, TIFF, PDF, SVG, RAW…) arriva con le fasi successive.

## Appendice C — Limiti dell'applicazione

| Limite | Valore |
|---|---|
| Lato massimo di un documento nuovo | 30.000 pixel |
| Memoria massima di un documento nuovo | 2 GB (4 byte per pixel) |
| Lato massimo di un'immagine da aprire | 300.000 pixel (se la memoria basta) |
| Risoluzione | da 1 a 10.000 pixel per pollice |
| Zoom | dall'1% al 6400% |
| Sfumatura di una maschera | da 0 a 1000 pixel |
| Scala di un riempimento sfumatura o pattern | da 1 a 1000% |
| Luminosità / contrasto di una regolazione | da −150 a 150 / da −50 a 100; nel modo precedente da −100 a 100 tutti e due |
| Livelli: nero / bianco / mezzi toni / uscite | da 0 a 253 / da 2 a 255 / da 0,01 a 9,99 / da 0 a 255 |
| Esposizione / spostamento / gamma | da −20 a 20 stop / da −0,5 a 0,5 / da 0,01 a 9,99 |
| Vividezza / saturazione | da −100 a 100 tutte e due |
| Tonalità / saturazione / luminosità | da −180 a 180 gradi / da −100 a 100 tutte e due; con *Colora* da 0 a 360, da 0 a 100 e da −100 a 100 |
| I valori di Bilanciamento colore | da −100 a 100, per ombre, mezzi toni e luci |
| I sei colori di Bianco e nero | da −200% a 300%; tinta: tonalità da 0 a 359 gradi, saturazione da 0 a 100% |
| Densità del Filtro fotografico | da 0% a 100% |
| Rosso, verde, blu e costante del Miscelatore canale | da −200% a 200% |
| Ciano, magenta, giallo e nero di Colore selettivo | da −100% a 100%, per ognuno dei nove gruppi |
| Esposizione di Luce | da −5 a 5 stop, con due decimali |
| Contrasto, luci, ombre, bianchi e neri di Luce | da −100 a 100 |
| Temperatura, tinta, vividezza e saturazione di Colore e vividezza | da −100 a 100 |
| Chiarezza e rimozione foschia | da −100 a 100 tutte e due |
| Quantità, dimensione e ruvidità di Grana | da 0 a 100 |
| Disegno di Grana | da 1 a 65.535 |
| Pendenza, potenza e saturazione di una correzione CDL | da 0 a 4 |
| Somma di una correzione CDL | da −0,2 a 0,2 |
| Configurazioni OpenColorIO ricordate nell'elenco | le ultime 8 |
| Tabella di Ricerca colore | fino a 256 colori per lato |
| Grandezza di un pattern | 67 milioni di pixel |
| File recenti | 20 |
| Formati recenti nella finestra Nuovo | 14 |
| Stati della cronologia per documento | 50 all'inizio, da 1 a 1000 |
| Memoria della cronologia per documento | un quarto della memoria del computer, o quella scelta |

## Appendice D — Dove ARPhoto conserva i tuoi dati

| Cosa | Dove |
|---|---|
| Impostazioni (lingua, tema, modo schermo, colori del tavolo, ultima cartella, opzioni dei formati, formati di Nuovo, opzioni della cronologia, opzioni del pannello Livelli, scelte di Pulizia livelli, scelta degli aggiornamenti, file recenti) | `%APPDATA%\ARPhoto\impostazioni.json` |
| Stili aggiunti all'elenco, valori pronti salvati dei *Livelli*, delle *Curve*, dell'*Esposizione*, di *Tonalità/saturazione*, di *Bilanciamento colore*, di *Bianco e nero*, del *Filtro fotografico*, del *Miscelatore canale*, di *Ricerca colore*, di *Colore selettivo*, di *Colore e vividezza*, di *Chiarezza e rimozione foschia*, di *Grana* e di *Trasformazione OpenColorIO* | in `impostazioni.json`; le tabelle di *Ricerca colore* caricate da un file e salvate, nella cartella `Tabelle` lì accanto |
| Configurazioni OpenColorIO `.ocioz` aperte | nella cartella `Configurazioni`, in `%LOCALAPPDATA%\ARPhoto`; di quelle `.ocio` si ricorda solo dov'è il file |
| Pattern aggiunti all'elenco, o usati dai propri stili | `%APPDATA%\ARPhoto\Pattern` |
| Miniature dei file recenti | `%LOCALAPPDATA%\ARPhoto\Miniature` |
| Versioni nuove scaricate, fino all'installazione | `%LOCALAPPDATA%\ARPhoto\Aggiornamenti` |
| Lingue aggiunte | cartella `Lingue` accanto a `ARPhoto.exe` |
| Registro degli eventi (utile per segnalare un problema) | cartella `Logs` accanto a `ARPhoto.exe` |

Su Linux le impostazioni e i pattern sono in `~/.config/ARPhoto`; `Miniature`, `Aggiornamenti`, `Lingue` e `Logs` sono in `~/.local/share/ARPhoto`.

Per ripartire con le impostazioni iniziali basta chiudere ARPhoto e cancellare `impostazioni.json`.

Se all'avvio il file è rovinato, ARPhoto parte con le impostazioni iniziali e ne tiene una copia lì accanto, `impostazioni.illeggibili.json`.

## Appendice E — Glossario

| Termine | Definizione |
|---|---|
| **Documento** | L'immagine su cui si lavora, con le sue dimensioni, la risoluzione e i livelli. |
| **Livello** | Uno strato di pixel del documento; i livelli si sovrappongono dal basso verso l'alto. |
| **Livello di riempimento** | Un livello che copre il quadro con un contenuto da cambiare quando si vuole: una tinta unita (§ 15.37), una sfumatura (§ 15.38) o un pattern (§ 15.39). |
| **Livello di regolazione** | Un livello che cambia i colori di quelli sotto senza toccarne i pixel, e si può correggere, sostituire o togliere quando si vuole (§§ 15.40–15.61). |
| **Configurazione OpenColorIO** | Un file che elenca spazi di colore, schermi e trasformazioni, così programmi diversi danno gli stessi colori (§ 15.61). |
| **CDL** | Una correzione dei colori fatta di dieci numeri: pendenza, somma e potenza di ogni canale, e saturazione (§ 15.61). |
| **Inchiostri** | Ciano, magenta, giallo e nero, i colori della stampa. Aggiungerne uno toglie luce: il ciano toglie rosso, il magenta toglie verde, il giallo toglie blu, il nero scurisce tutto (§ 15.56). |
| **Curva** | Il grafico che dice che cosa diventa ogni tono: sopra la diagonale schiarisce, sotto scurisce (§ 15.43). |
| **Stop** | La misura della luce in fotografia: uno stop in più è il doppio della luce, uno in meno la metà (§ 15.44). |
| **Saturazione** | Quanto un colore è lontano dal grigio della stessa luce: a zero è grigio, al massimo è pieno (§§ 15.45 e 15.46). |
| **Tinta** | Il posto di un colore sulla ruota: 0 gradi è il rosso, 120 il verde, 240 il blu. I grigi non ne hanno (§ 15.46). |
| **Istogramma** | Il grafico di quanti punti ha ogni tono, dal nero al bianco (§ 15.41). |
| **Mezzi toni (gamma)** | I toni fra il nero e il bianco: la gamma li schiarisce o li scurisce senza muovere gli estremi (§§ 15.41 e 15.44). |
| **Rasterizzare** | Trasformare un livello di riempimento in pixel: l'immagine non cambia, ma il contenuto non si sceglie più (§ 15.37). |
| **Gruppo** | Una cartella che contiene livelli e altri gruppi (§ 15.19). |
| **Livelli collegati** | Livelli che restano insieme quando si spostano o si trasformano, anche in gruppi diversi (§ 15.20). |
| **Attraversa** | Il metodo dei gruppi che lascia i loro livelli mescolarsi con quelli sotto (§ 15.19). |
| **Livello attivo** | Il livello su cui si lavora, evidenziato nel pannello Livelli. |
| **Maschera di livello** | Un'immagine in grigi che nasconde parti di un livello senza cancellarle (§ 15.21). |
| **Densità** | Quanto nasconde una maschera, dal 100% a niente (§ 15.22), o quanto è forte un filtro fotografico (§ 15.49). |
| **Dithering** | Un modo di arrotondare i colori che cambia un poco da un punto all'altro, così una sfumatura non si spezza in strisce (§ 15.51). |
| **Chiarezza** | Il contrasto fra ogni punto e quelli che ha intorno: dà rilievo ai particolari senza cambiare le zone di un colore solo (§ 15.59). |
| **Dominante** | Un colore che si stende su tutta l'immagine e tinge anche i grigi: il giallo di una lampada, il blu dell'ombra (§§ 15.47, 15.49, 15.50 e 15.58). |
| **Foschia** | Il velo chiaro che l'aria mette sulle cose lontane: schiarisce i neri e spegne i colori (§ 15.59). |
| **Temperatura** | Quanto una luce è calda (gialla) o fredda (blu). Insieme alla tinta, dal verde al magenta, dice di che colore è il bianco (§ 15.58). |
| **Sfumatura** | Quanto sono morbidi i bordi di una maschera, in pixel (§ 15.22). |
| **Maschera di ritaglio** | Un livello che si vede solo dov'è quello sotto (§ 15.23). |
| **Metodo di fusione** | Il modo in cui i colori di un livello si mescolano con quelli sotto. |
| **Effetto di livello** | Un aspetto aggiunto a un livello senza cambiarne i pixel, come la Sovrapposizione colore (§ 15.25), la Traccia (§ 15.26), un'ombra (§ 15.27), un bagliore (§ 15.28), la Finitura lucida (§ 15.31) o uno smusso (§ 15.32). |
| **Contorno** | La curva con cui un'ombra o un bagliore svaniscono, o quella delle pieghe di una finitura (§ 15.28). |
| **Smusso ed effetto rilievo** | Luci e ombre lungo il bordo di un livello, che lo fanno sembrare in rilievo, scavato o premuto nel fondo (§ 15.32). |
| **Stile** | Le opzioni di fusione e gli effetti di un livello, che si possono copiare su un altro (§ 15.34) o tenere in un elenco con un nome (§ 15.36). |
| **Finitura lucida** | Pieghe di luce e d'ombra che seguono la forma di un livello, come su una stoffa lucida (§ 15.31). |
| **Sfumatura (di colori)** | Un passaggio graduale fra due o più colori, per coprire un livello o riempire una traccia o un bagliore (§ 15.29). |
| **Pattern** | Un disegno che si ripete in tutte le direzioni, per coprire un livello o riempire una traccia (§ 15.30). |
| **Luce globale** | L'angolo della luce che gli effetti di un documento hanno in comune (§ 15.27). |
| **Foratura** | Un livello che buca quelli sotto e lascia vedere più giù (§ 15.24). |
| **Fondi se** | Le soglie di colore che dicono dove si vede un livello (§ 15.24). |
| **Blocco** | Una protezione del livello: trasparenza, immagine, posizione, annidamento o tutto (§ 15.12). |
| **Unire** | Trasformare più livelli in uno solo (§ 15.13). |
| **Timbrare** | Mettere in un livello il risultato di più livelli, lasciando gli originali (§ 15.13). |
| **Livello vuoto** | Un livello senza nemmeno un pixel; *Pulizia livelli* li elimina tutti insieme (§ 15.16). |
| **Filtro dei livelli** | La scelta di quali livelli si vedono nel pannello Livelli; l'immagine non cambia (§ 15.15). |
| **Riempimento** | Quanto si vede il contenuto di un livello. Con otto metodi di fusione ha un effetto diverso dall'opacità (§ 15.18). |
| **Colore neutro** | Il colore che, con un certo metodo di fusione, non cambia i livelli sotto. |
| **Sfondo** | Il livello di fondo, senza trasparenza e bloccato in fondo alla pila. Si può trasformare in un livello, e viceversa (§ 15.8). |
| **Quadro** | L'immagine così come appare sul tavolo. |
| **Tavolo** | Lo spazio di lavoro attorno al quadro. |
| **Risoluzione (ppi)** | Pixel per pollice: dice quanto sarà grande l'immagine in stampa. 300 ppi è il valore tipico per la stampa fotografica, 72 per lo schermo. |
| **Scacchiera** | Il motivo grigio e bianco che indica le parti trasparenti. |
| **Orientamento EXIF** | L'indicazione, salvata dalla fotocamera, di come girare la foto per vederla dritta. |
| **Predefinito** | Un formato di documento pronto (misure, risoluzione, sfondo). |
| **Modo schermo** | Come la finestra occupa lo schermo e cosa mostra attorno all'immagine. |
| **Fase** | Una tappa dello sviluppo di ARPhoto, con il suo gruppo di funzioni. |
| **Cronologia** | L'elenco delle operazioni fatte su un documento, per annullarle o tornarci. |
| **Stato** | Una riga della cronologia: il documento com'era dopo un'operazione. |
| **Istantanea** | Uno stato tenuto da parte, che non si perde quando gli stati superano il limite. |

## Appendice F — Cronologia delle edizioni

| Edizione | Versione | Novità del manuale |
|---|---|---|
| Gennaio 2027 | 0.7.0 | Sessantottesima edizione: versione 0.7.0. |
| Gennaio 2027 | 0.6.0 | Sessantasettesima edizione: la regolazione Trasformazione OpenColorIO (§ 15.61, figura 15.113); §§ 15.40 e 15.42, limiti, dati conservati e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Sessantaseiesima edizione: la regolazione Grana (§ 15.60, figura 15.112); §§ 15.40 e 15.42, limiti e dati conservati aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Sessantacinquesima edizione: la regolazione Chiarezza e rimozione foschia (§ 15.59, figura 15.111); §§ 15.40 e 15.42, limiti, dati conservati e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Sessantaquattresima edizione: la regolazione Colore e vividezza (§ 15.58, figura 15.110) e la *Versione del colore* di Vividezza (§ 15.45); §§ 15.40 e 15.42, limiti, dati conservati e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Sessantatreesima edizione: la regolazione Luce (§ 15.57, figura 15.109) e la *Versione della luce* di Luminosità/contrasto; §§ 15.40 e 15.42, limiti e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Sessantaduesima edizione: la regolazione Colore selettivo (§ 15.56, figura 15.108); §§ 15.40 e 15.42, *Ripristina solo questo canale o colore* (§§ 15.43 e 15.50), scorciatoie, gesti del mouse, limiti, dati conservati e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Sessantunesima edizione: la regolazione Mappa sfumatura (§ 15.55, figura 15.107); §§ 15.40 e 15.42 aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Sessantesima edizione: la regolazione Soglia (§ 15.54, figura 15.106); §§ 15.40 e 15.42 aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Cinquantanovesima edizione: la regolazione Posterizza (§ 15.53, figura 15.105); §§ 15.40 e 15.42 e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Cinquantottesima edizione: la regolazione Inverti (§ 15.52, figura 15.104); §§ 15.40 e 15.42 e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Cinquantasettesima edizione: la regolazione Ricerca colore (§ 15.51, figura 15.103); §§ 15.40 e 15.42, limiti, dati conservati e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Cinquantaseiesima edizione: la regolazione Miscelatore canale (§ 15.50, figura 15.102); §§ 15.40 e 15.42, scorciatoie, limiti, dati conservati e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Cinquantacinquesima edizione: la regolazione Filtro fotografico (§ 15.49, figura 15.101); §§ 15.40 e 15.42, limiti, dati conservati e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Cinquantaquattresima edizione: la regolazione Bianco e nero (§ 15.48, figura 15.100); §§ 15.40 e 15.42, scorciatoie, gesti del mouse, limiti, dati conservati e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.6.0 | Cinquantatreesima edizione: versione 0.6.0. |
| Dicembre 2026 | 0.5.0 | Cinquantaduesima edizione: la regolazione Bilanciamento colore (§ 15.47, figura 15.99); §§ 15.40 e 15.42, scorciatoie, limiti, dati conservati e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.5.0 | Cinquantunesima edizione: la regolazione Tonalità/saturazione (§ 15.46, figura 15.98); §§ 15.40 e 15.42, scorciatoie, gesti del mouse, limiti, dati conservati e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.5.0 | Cinquantesima edizione: la regolazione Vividezza (§ 15.45, figura 15.97); §§ 15.40 e 15.42, limiti e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.5.0 | Quarantanovesima edizione: la regolazione Esposizione (§ 15.44, figura 15.96); §§ 15.40 e 15.42, gesti del mouse, limiti, dati conservati e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.5.0 | Quarantottesima edizione: la regolazione Curve (§ 15.43, figure 15.94 e 15.95); §§ 15.40 e 15.42, scorciatoie, gesti del mouse, dati conservati e glossario aggiornati; figure 15.90 e 15.93 rifatte. |
| Dicembre 2026 | 0.5.0 | Quarantasettesima edizione: sostituire una regolazione con un'altra (§ 15.42, figura 15.93); § 15.40 e glossario aggiornati. |
| Dicembre 2026 | 0.5.0 | Quarantaseiesima edizione: la regolazione Livelli (§ 15.41, figure 15.91 e 15.92); § 15.40, scorciatoie, gesti del mouse, limiti e glossario aggiornati; figura 15.90 rifatta. |
| Dicembre 2026 | 0.5.0 | Quarantacinquesima edizione: i livelli di regolazione, Luminosità/contrasto, e il pannello Regolazioni (§ 15.40, figure 15.89 e 15.90); §§ 15.1 e 15.15, gesti del mouse, limiti e glossario aggiornati; figura 15.83 rifatta. |
| Dicembre 2026 | 0.5.0 | Quarantaquattresima edizione: il riempimento pattern (§ 15.39, figure 15.87 e 15.88); § 15.1, gesti del mouse, limiti e glossario aggiornati; figura 15.83 rifatta. |
| Dicembre 2026 | 0.5.0 | Quarantatreesima edizione: il riempimento sfumatura (§ 15.38, figure 15.85 e 15.86); §§ 15.1 e 15.37, gesti del mouse, limiti e glossario aggiornati; figura 15.83 rifatta. |
| Dicembre 2026 | 0.5.0 | Quarantaduesima edizione: la sfumatura delle maschere ai bordi del quadro (§ 15.22). |
| Dicembre 2026 | 0.5.0 | Quarantunesima edizione: i livelli di riempimento, Tinta unita (§ 15.37, figure 15.82–15.84); §§ 15.1, 15.4, 15.12, 15.13, 15.15 e 15.21, gesti del mouse e glossario aggiornati; figura 15.4 rifatta. |
| Dicembre 2026 | 0.5.0 | Quarantesima edizione: gli stili già pronti (§ 15.36, figure 15.78–15.81); §§ 15.24 e 15.25, gesti del mouse, dati conservati e glossario aggiornati; figure 15.41 e della finestra Stile livello aggiornate. |
| Dicembre 2026 | 0.5.0 | Trentanovesima edizione: versione 0.5.0; § 15.35 aggiornato (livelli con altri già ritagliati, *Dissolvi*). |
| Dicembre 2026 | 0.4.0 | Trentottesima edizione: trasformare gli effetti in livelli (§ 15.35, figure 15.76 e 15.77); §§ 15.4 e 15.25 aggiornati; figura 15.4 rifatta. |
| Dicembre 2026 | 0.4.0 | Trentasettesima edizione: copiare, spostare, nascondere e scalare gli stili (§ 15.34, figure 15.72–15.75); § 15.25, gesti del mouse e glossario aggiornati; figura 15.47 rifatta. |
| Dicembre 2026 | 0.4.0 | Trentaseiesima edizione: più copie dello stesso effetto (§ 15.33, figure 15.70 e 15.71); §§ 15.24 e 15.25 aggiornati; figure 15.41, 15.42, 15.45, 15.49, 15.51, 15.54, 15.57, 15.60, 15.63, 15.65, 15.67 e 15.69 rifatte. |
| Dicembre 2026 | 0.4.0 | Trentacinquesima edizione: texture del rilievo (§ 15.32, figure 15.68 e 15.69); §§ 15.25 e 15.30 e gesti del mouse aggiornati; figure 15.41, 15.42, 15.45, 15.49, 15.51, 15.54, 15.57, 15.60, 15.63, 15.65 e 15.67 rifatte. |
| Dicembre 2026 | 0.4.0 | Trentaquattresima edizione: contorno del rilievo e rilievo traccia (§ 15.32, figure 15.66 e 15.67); §§ 15.25 e 15.28 aggiornati; figure 15.41, 15.42, 15.43, 15.45, 15.49, 15.51, 15.54, 15.57, 15.60, 15.63 e 15.65 rifatte. |
| Dicembre 2026 | 0.4.0 | Trentatreesima edizione: Smusso ed effetto rilievo (§ 15.32, figure 15.64 e 15.65); §§ 15.24, 15.25, 15.27 e 15.28, gesti del mouse e glossario aggiornati; figure 15.41, 15.42, 15.43, 15.45, 15.47, 15.49, 15.51, 15.54, 15.57, 15.60 e 15.63 rifatte. |
| Dicembre 2026 | 0.4.0 | Trentaduesima edizione: Finitura lucida (§ 15.31, figure 15.62 e 15.63); §§ 15.24, 15.25 e 15.28, gesti del mouse e glossario aggiornati; figure 15.41, 15.42, 15.43, 15.45, 15.47, 15.49, 15.51, 15.54, 15.57 e 15.60 rifatte. |
| Dicembre 2026 | 0.4.0 | Trentunesima edizione: Sovrapposizione pattern e pattern (§ 15.30, figure 15.59–15.61), riempimento Pattern della Traccia; §§ 15.24, 15.26 e 15.29, appendici C e D e glossario aggiornati; figure 15.41, 15.42, 15.43, 15.45, 15.47, 15.49, 15.51, 15.54 e 15.57 rifatte. |
| Dicembre 2026 | 0.4.0 | Trentesima edizione: Sovrapposizione sfumatura e sfumature (§ 15.29, figure 15.56–15.58), riempimento Sfumatura di Traccia e bagliori; §§ 15.24, 15.26 e 15.28 e glossario aggiornati; figure 15.41, 15.42, 15.43, 15.45, 15.47, 15.49, 15.51 e 15.54 rifatte. |
| Dicembre 2026 | 0.4.0 | Ventinovesima edizione: Bagliore esterno, Bagliore interno e contorni (§ 15.28, figure 15.53–15.55); §§ 15.24, 15.25 e 15.27 e glossario aggiornati; figure 15.41, 15.43, 15.49 e 15.51 rifatte. |
| Dicembre 2026 | 0.4.0 | Ventottesima edizione: Ombra esterna, Ombra interna e Luce globale (§ 15.27, figure 15.50–15.52); capitolo 14, §§ 15.24 e 15.25, gesti del mouse e glossario aggiornati; figure 15.41, 15.43, 15.45 e 15.49 rifatte. |
| Dicembre 2026 | 0.3.0 | Ventisettesima edizione: la Traccia (§ 15.26, figure 15.48 e 15.49); §§ 15.24 e 15.25 e glossario aggiornati; figure 15.41, 15.43 e 15.45 rifatte. |
| Dicembre 2026 | 0.3.0 | Ventiseiesima edizione: gli effetti e la Sovrapposizione colore (§ 15.25, figure 15.44–15.47); §§ 15.1, 15.4, 15.13, 15.15, 15.18 e 15.24, gesti del mouse e glossario aggiornati; figure 15.1, 15.4, 15.23, 15.24, 15.41 e 15.43 rifatte. |
| Dicembre 2026 | 0.3.0 | Venticinquesima edizione: la finestra Stile livello con le opzioni di fusione (§ 15.24, figure 15.41–15.43); §§ 15.1, 15.15 e 15.18, gesti del mouse e glossario aggiornati; figure 15.24, 15.28, 15.29 e quella dell'opacità (§ 15.11) rifatte. |
| Dicembre 2026 | 0.3.0 | Ventiquattresima edizione: la maschera di ritaglio (§ 15.23, figura 15.40); §§ 15.1, 15.5, 15.15 e 15.19, scorciatoie, gesti del mouse e glossario aggiornati; figure 15.6 e 15.12 rifatte. |
| Dicembre 2026 | 0.3.0 | Ventitreesima edizione: le proprietà di una maschera (§ 15.22, figure 15.38 e 15.39); §§ 3.4 e 15.21, scorciatoie, gesti del mouse, limiti e glossario aggiornati; figure 3.1 e 10.1 rifatte. |
| Dicembre 2026 | 0.3.0 | Ventiduesima edizione: le maschere di livello (§ 15.21, figure 15.35–15.37); §§ 15.1, 15.4, 15.13 e 15.15, scorciatoie, gesti del mouse e glossario aggiornati; figure 15.1, 15.4 e 15.24 rifatte. |
| Dicembre 2026 | 0.3.0 | Ventunesima edizione: i livelli collegati (§ 15.20, figura 15.34) e l'attributo Collegato del filtro (figura 15.24 rifatta); §§ 15.1, 15.2 e 15.15, gesti del mouse e glossario aggiornati. |
| Dicembre 2026 | 0.3.0 | Ventesima edizione: i gruppi (§ 15.19, figure 15.30–15.33); §§ 15.1, 15.9, 15.13, 15.15 e 15.17, scorciatoie e glossario aggiornati. |
| Dicembre 2026 | 0.3.0 | Diciannovesima edizione: il metodo di fusione dal pannello (§ 15.17, figura 15.28) e il riempimento (§ 15.18, figura 15.29); figure 3.1, 10.1 e quelle del pannello Livelli rifatte; scorciatoie e glossario aggiornati. |
| Dicembre 2026 | 0.3.0 | Diciottesima edizione: gli aggiornamenti (§ 11.4, figura 11.1), dove si conservano (appendice D); figura 12.1 rifatta. |
| Dicembre 2026 | 0.2.1 | Tasti e menu nei pannelli staccati (capitolo 3), <kbd>Invio</kbd> sugli elenchi a discesa (appendice A); figure 3.1, 10.1 e quelle del pannello Livelli rifatte. |
| Dicembre 2026 | 0.2.1 | Diciassettesima edizione: Pulizia livelli (§ 15.16, figure 15.25 e 15.26); i metodi di fusione passano al § 15.17. |
| Dicembre 2026 | 0.2.1 | Sedicesima edizione: il filtro dei livelli, Trova livelli e Isola livelli (§ 15.15, figure 15.22–15.24; figure 15.1, 15.2 e 15.21 rifatte); i metodi di fusione passano al § 15.16. |
| Dicembre 2026 | 0.2.1 | Quindicesima edizione: il colore dei livelli (§ 15.14, figura 15.21) e il menu dell'occhio (§ 15.3, figura 15.3 rifatta); i metodi di fusione passano al § 15.15. |
| Dicembre 2026 | 0.2.1 | Quattordicesima edizione: unire e timbrare i livelli (§ 15.13), l'opzione per la domanda di Unisci immagine (§ 15.4, figura 15.4 rifatta); i metodi di fusione passano al § 15.14; blocchi, scorciatoie e glossario aggiornati. |
| Dicembre 2026 | 0.2.1 | Su Linux ARPhoto è un AppImage; registro e lingue nelle cartelle dell'utente (§ 1.2, § 11.1, appendice D). |
| Dicembre 2026 | 0.2.0 | ARPhoto su Linux: requisiti, avvio e cartelle (§ 1.1, § 1.2, appendice D). |
| Dicembre 2026 | 0.1.0 | Scaricare e avviare la versione pronta (§ 1.2). |
| Dicembre 2026 | 0.1.0 | Figure 2.1, 3.1, 6.1, 9.1, 9.2, 10.1, 12.1, 13.2, 15.6, 15.8 e 15.21 rifatte con un disegno di prova. |
| Dicembre 2026 | 0.1.0 | <kbd>Invio</kbd> conferma in ogni finestra, anche con il fuoco su una casella (appendice A). |
| Dicembre 2026 | 0.1.0 | Tredicesima edizione: bloccare i livelli con i pulsanti del pannello, la finestra Blocca livelli e i tasti (§ 15.12); i metodi di fusione passano al § 15.13; figure 15.1, 15.2, 15.10 e 15.14 rifatte, scorciatoie e glossario aggiornati. |
| Dicembre 2026 | 0.1.0 | Dodicesima edizione: l'opacità dei livelli con campo, cursore, etichetta e tasti numerici (§ 15.11); i metodi di fusione passano al § 15.12; figure 15.1 e 15.2 rifatte, scorciatoie aggiornate. |
| Dicembre 2026 | 0.1.0 | Undicesima edizione: cambiare l'ordine dei livelli con Disponi e trascinando le righe (§ 15.10), l'opzione *Anteprima sul quadro* (§ 15.4); i metodi di fusione passano al § 15.11; scorciatoie aggiornate. |
| Dicembre 2026 | 0.1.0 | Decima edizione: selezionare più livelli (§ 15.2), con quello che cambia nei capitoli da 15.3 a 15.9; scorciatoie aggiornate. |
| Dicembre 2026 | 0.1.0 | Nona edizione: Sfondo da livello e Livello da sfondo (§ 15.8). |
| Dicembre 2026 | 0.1.0 | Ottava edizione: rinominare i livelli (§ 15.7); scorciatoie aggiornate. |
| Dicembre 2026 | 0.1.0 | Settima edizione: duplicare i livelli, anche in un altro documento (§ 15.6), l'opzione *Aggiungi "copia"* (§ 15.4). |
| Dicembre 2026 | 0.1.0 | Sesta edizione: eliminare i livelli e quelli nascosti (§ 15.9), due opzioni nuove del pannello (§ 15.4). |
| Dicembre 2026 | 0.1.0 | Quinta edizione: Nuovo livello con tutte le opzioni (§ 15.5) e i metodi di fusione (§ 15.14); scorciatoie e glossario aggiornati. |
| Dicembre 2026 | 0.1.0 | Quarta edizione: il pannello Livelli con livello attivo, visibilità e opzioni (capitolo 15); visibilità annullabile nelle opzioni della cronologia; scorciatoie e glossario aggiornati. |
| Dicembre 2026 | 0.1.0 | Terza edizione: Annulla, Ripeti e il pannello Cronologia con istantanee e opzioni, Elimina dalla memoria (capitolo 13); Rotazione immagine (capitolo 14); scorciatoie, limiti e glossario aggiornati. |
| Dicembre 2026 | 0.1.0 | Seconda edizione: Salva con nome in 21 formati, ognuno con la finestra delle sue opzioni e il peso del file (capitolo 7, appendice B). |
| Dicembre 2026 | 0.1.0 | Prima edizione: Home, area di lavoro, Nuovo, Apri, Apri recenti, Salva e Salva con nome, chiusura con le modifiche non salvate, zoom e spostamento della vista, modi schermo, lingua e tema, Roadmap funzioni. |

<br>

<div align="center">

— *Fine del Manuale dell'utente* —

</div>
