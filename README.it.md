<div align="center">

<img src="Manuali/immagini/logo.png" width="96" alt="Logo di ARPhoto">

# ARPhoto

**Un editor di immagini a livelli per Windows e Linux, scritto in C# con Avalonia.**<br>
Tutto resta sul tuo computer: nessun account, nessuna immagine inviata in rete.

![Versione](https://img.shields.io/badge/versione-0.7.0-4FB3FF)
![Stato](https://img.shields.io/badge/stato-in%20sviluppo-F2A33A)
![.NET](https://img.shields.io/badge/.NET-10-7B4DFF)
![Avalonia](https://img.shields.io/badge/Avalonia-12-7B4DFF)
![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-4FB3FF)
![Linux](https://img.shields.io/badge/Linux-sperimentale-F2A33A)

[English](README.md) · **Italiano**

**[Scarica ARPhoto](https://github.com/Aurelio67/ARPhoto/releases/latest)**

[Cosa sa fare](#cosa-sa-fare) · [Avviarlo](#avviarlo) · [Formati](#formati) · [A che punto è](#a-che-punto-è) · [Manuali](#manuali) · [Licenza](#licenza)

<img src="Manuali/immagini/area-di-lavoro.png" width="100%" alt="L'area di lavoro di ARPhoto con un documento a cinque livelli">

</div>

ARPhoto cresce **una funzione alla volta**, e ognuna viene completata in tutte le sue opzioni prima di passare alla successiva. L'obiettivo è un editor completo che possa ospitare anche funzioni personali, create su misura.

> [!NOTE]
> ARPhoto è alla versione 0.7.0. Oggi gestisce documenti, livelli, ventuno regolazioni, cronologia e salvataggio; **selezioni, pennelli, testo e filtri non ci sono ancora**. Le loro voci si vedono già nei menu, e se le scegli ti dicono in quale fase arriveranno.

## Cosa sa fare

### Livelli

<img src="Manuali/immagini/livelli-opacita.png" width="100%" alt="L'opacità di un livello cambiata con il cursore, con il risultato sul quadro">

- Creare, duplicare, rinominare, eliminare e copiare livelli da un documento all'altro.
- Selezionarne più di uno e lavorarci insieme.
- Riordinarli trascinando le righe, con l'anteprima sul quadro mentre li sposti.
- Regolare l'opacità con il cursore, trascinando l'etichetta o dai tasti numerici.
- Scegliere fra 27 metodi di fusione, provandoli sul quadro mentre scorri l'elenco, e regolare il riempimento.
- Decidere nei dettagli come un livello si mescola: solo in certi canali, solo dove i colori sono chiari o scuri abbastanza (*Fondi se*, anche con passaggi graduali), o bucando i livelli sotto.
- Coprire un livello o un gruppo con un colore senza toccarne i pixel (**Sovrapposizione colore**): metodo, tinta e opacità si cambiano quando vuoi, l'occhio nasconde l'effetto.
- Mettere un bordo attorno a un livello o a un gruppo (**Traccia**): esterno, interno o centrato, fino a 250 pixel, con metodo, opacità e colore. Segue la forma del livello e non ne tocca i pixel.
- Aggiungere un'**Ombra esterna** o un'**Ombra interna**: si trascina direttamente sul quadro, o si regolano angolo, distanza, estensione, dimensione e disturbo. Con la **Luce globale** tutte le ombre di un documento cadono dalla stessa parte.
- Accendere un **Bagliore esterno** o un **Bagliore interno**, morbido o preciso, dal bordo o dal centro. Il **contorno** di ombre e bagliori è una curva che si sceglie da un elenco o si disegna, e si scambia con i file `.shc`.
- Dare a un livello la lucentezza di una stoffa con la **Finitura lucida**: pieghe di luce e d'ombra che seguono la sua forma, da trascinare direttamente sul quadro.
- Dare spessore a un livello con **Smusso ed effetto rilievo**: sporgente, scavato o premuto nel fondo, morbido o scolpito, con la luce da trascinare in un cerchio. Il **contorno del rilievo** è una curva che dà allo spigolo gole e modanature, il **rilievo traccia** fa di una traccia una cornice in rilievo, e la **texture** segna la superficie con un pattern, come cuoio o muro.
- Coprire un livello con una **sfumatura** (**Sovrapposizione sfumatura**), o usarla per riempire una traccia o un bagliore: lineare, radiale, ad angolo, riflessa o a rombo, da trascinare direttamente sul quadro. Ce ne sono 46 fra cui scegliere, se ne fanno di nuove con colori, opacità o disturbo, e si scambiano con i file `.grd`.
- Coprire un livello con un **pattern** (**Sovrapposizione pattern**), o usarlo per riempire una traccia: girato, ingrandito e trascinato direttamente sul quadro. Ce ne sono 39 fra cui scegliere (stoffe, mattoni, legno, puntini), se ne fanno di nuovi dalle proprie immagini, e si scambiano con i file `.pat`.
- Mettere **più volte lo stesso effetto** su un livello: fino a dieci tracce, ombre, colori o sfumature, ognuna con i suoi valori, da spostare su e giù finché stanno nell'ordine giusto.
- **Copiare lo stile di un livello** su altri, anche in un altro documento, o trascinare un singolo effetto da un livello all'altro. Nascondere insieme tutti gli effetti di un documento, e **scalarli** dopo aver ridimensionato un'immagine.
- **Trasformare gli effetti in livelli**, uno per ombra, traccia o bagliore, da ordinare, mascherare e regolare come gli altri, mentre l'immagine sul quadro resta la stessa o quasi.
- Dare a un livello uno **stile già pronto** con un clic, o trascinandolo sul quadro: oro, vetro, legno, insegne luminose, pulsanti. Ce ne sono 34, si vedono sul quadro passandoci sopra, si cercano per nome, se ne fanno di nuovi dai propri livelli, e si scambiano con i file `.asl`.
- Aggiungere un livello di riempimento a **tinta unita**, per un fondo o per dare un'atmosfera: copre sempre tutto il quadro e ha già la sua maschera. Il colore si vede sul quadro mentre lo si sceglie, si può prendere direttamente dall'immagine e si cambia quando si vuole, anche su più riempimenti insieme. Nei PSD resta un livello di riempimento.
- Oppure riempire con una **sfumatura**, per un cielo, un fondo o una luce che si spegne da un lato: si trascina sul quadro, può seguire la parte che la maschera lascia vedere e si adatta al documento con un clic. Ogni opzione è anche nelle Proprietà, da cambiare quando si vuole.
- O con un **pattern**, per una stoffa, un muro o un cielo di stelle: si gira, si ingrandisce, si trascina sul quadro e si cambia quando si vuole. Dove il disegno è trasparente si vede il livello sotto.
- Correggere **luminosità e contrasto** con un livello di regolazione, che cambia tutto quello che ha sotto, o un livello solo, senza toccarne i pixel. I valori si trovano a mano o con *Auto*, si rivede com'era tenendo premuto un pulsante, e si cambiano quando si vuole. Nei PSD resta un livello di regolazione.
- Regolare i **livelli** di nero, bianco e mezzi toni, di tutta l'immagine o di un canale, su un istogramma: *Auto* con quattro modi di scegliere, contagocce per nero, grigio e bianco, punti tagliati in vista, valori pronti da salvare e file `.alv`.
- Modellare i toni con le **curve**, di tutta l'immagine o di un canale: fino a 16 punti da trascinare o una linea disegnata a mano, oppure prendendo un colore direttamente sull'immagine e tirandolo in su o in giù. Ci sono valori pronti da salvare e i file `.acv` e `.amp`.
- Correggere la luce con l'**Esposizione**, in stop, come sulla fotocamera: si clicca un punto dell'immagine per farlo diventare nero, grigio medio o il più chiaro possibile, o si lascia ad *Auto* l'esposizione giusta. Ci sono valori pronti da salvare e i file `.eap`.
- Accendere i colori spenti con la **Vividezza**, che va piano su quelli già forti e sulle tinte della pelle, o alzarli e abbassarli tutti insieme con la saturazione. *Auto* trova la misura giusta.
- Cambiare i colori secondo la tinta con **Tonalità/saturazione**: tutti, o solo i verdi o i blu. Si trascina un colore direttamente sull'immagine per accenderlo, spegnerlo o farlo diventare un altro, si sceglie che cosa deve diventare, o si dà a tutta l'immagine una tinta sola, come il seppia. Ci sono valori pronti da salvare e i file `.ahu`.
- Togliere una dominante, o dare un'atmosfera, con il **Bilanciamento colore**: si spostano ombre, mezzi toni e luci, ognuno per conto suo, verso il rosso o il ciano, il verde o il magenta, il blu o il giallo, senza cambiare la luce. Basta cliccare un punto che dovrebbe essere grigio, o lasciar fare ad *Auto*. Ci sono valori pronti da salvare e i file `.arbc`.
- Passare al **Bianco e nero** decidendo quanto diventa chiaro ogni colore: si trascina il cielo direttamente sull'immagine per scurirlo, si parte da un filtro rosso o da una pellicola all'infrarosso, o si lascia fare ad *Auto*. I grigi possono prendere una tinta, come il seppia o la cianotipia. Ci sono valori pronti da salvare e i file `.blw`.
- Scaldare o raffreddare l'immagine con un **Filtro fotografico**, come un vetro colorato davanti all'obiettivo: venti filtri, o un colore a scelta e il suo opposto. Si clicca un punto che dovrebbe essere grigio, o si lascia fare ad *Auto*, e la dominante sparisce. Ci sono valori pronti da salvare e i file `.arph`.
- Rifare ogni canale mescolando gli altri con un **Miscelatore canale**, a colori o in monocromatico. Il totale si vede sempre, e un clic lo porta a 100%. Il contagocce e *Auto* tolgono una dominante, o trovano la miscela migliore per un bianco e nero. Ci sono valori pronti da salvare e i file `.cha`.
- Dare all'immagine un'aria precisa con **Ricerca colore**, che mette al posto di ogni colore quello scritto in una tabella. Ci sono 18 tabelle pronte, e si possono caricare file CUBE, 3DL, CSP, LOOK, 1DLS e 3DLS o profili ICC, salvarli nell'elenco ed esportare un file `.cube`. Il dithering evita le strisce nei cieli.
- **Invertire** i colori come in un negativo, o solo la luminosità, tenendo le tinte, o solo le tinte, tenendo chiari e scuri: un clic, senza valori da cercare.
- **Posterizzare** l'immagine, che diventa a campiture piatte come un manifesto: si sceglie quanti livelli lasciare e quanto è morbido il passaggio dall'uno all'altro, e una striscia mostra il risultato.
- **Ridurre l'immagine a bianco e nero netti** con una soglia, per ripulire disegni e scansioni: un istogramma mostra dove si dividono, si vede quanta parte diventa nera, e *Auto* trova il punto giusto.
- **Ricolorare un'immagine con una sfumatura**, dalle ombre alle luci: si provano una dopo l'altra tutte quelle dell'elenco, l'istogramma mostra quale colore prende ogni tono, e *Auto* stende la sfumatura sui toni che ci sono davvero.
- Cambiare **un gruppo di colori alla volta** con **Colore selettivo**: il cielo più profondo senza toccare la pelle, i bianchi senza giallo, i neri più pieni. Si clicca o si trascina un colore direttamente sull'immagine, e *Auto* toglie una dominante da bianchi, neutri e neri. Ci sono valori pronti da salvare e i file `.asv`.
- Sistemare una fotografia troppo buia, troppo chiara o con il cielo slavato con **Luce**: esposizione, contrasto, luci, ombre, bianchi e neri in un solo livello, che guarda com'è l'immagine e ne conserva i particolari. *Auto* sceglie tutti e sei i valori.
- Togliere il giallo di una lampada o scaldare un tramonto con **Colore e vividezza**: temperatura, tinta, vividezza e saturazione insieme. Basta cliccare un punto che dovrebbe essere grigio, o lasciar fare ad *Auto*.
- Dare rilievo ai particolari e togliere il velo dai paesaggi lontani con **Chiarezza e rimozione foschia**, o ammorbidire un ritratto e aggiungere nebbia.
- Aggiungere la **Grana** di una pellicola, per dare carattere a una foto o nascondere le fasce di un cielo. Resta uguale sul quadro, nel file salvato e quando si riapre il documento.
- Portare i colori da uno spazio a un altro con una **Trasformazione OpenColorIO**, usata nel cinema e nella grafica 3D: tre configurazioni incluse, altre da caricare dai file `.ocio` e `.ocioz`, e le correzioni CDL. Nei PSD diventa un livello *Ricerca colore*.
- **Sostituire una regolazione** con un'altra senza perdere maschera, metodo, effetti e posto, anche su più livelli insieme.
- Riunirli in gruppi, anche uno dentro l'altro, con metodo, opacità, colore e blocchi del gruppo.
- Collegarli fra loro, anche in gruppi diversi, per selezionarli insieme con un clic.
- Nasconderne una parte senza cancellarla con le maschere, bianche, nere o dalla trasparenza: si disattivano, si spostano o si copiano da un livello all'altro e si vedono da sole o in sovrapposizione.
- Regolare le maschere dal pannello Proprietà: densità, sfumatura e inversione, con il risultato subito sul quadro. Densità e sfumatura non cambiano la maschera originale.
- Ritagliare un livello, o più livelli insieme, sulla forma di quello sotto: basta Alt+clic sul bordo fra le due righe, e un altro per liberarlo.
- Dare un colore a quelli da riconoscere nel pannello, anche a più livelli insieme.
- Pulire la pila: eliminare i livelli vuoti e dare agli altri un nome secondo il contenuto, con l'elenco da correggere prima di applicare. Tutto in locale.
- Filtrare l'elenco per nome, colore, metodo o caratteristica (nascosti, bloccati, vuoti, collegati, ritagliati, con maschera, con effetti, con fusione avanzata), oppure isolare quelli selezionati.
- Unirli (sotto, selezionati, visibili o tutta l'immagine) o timbrarli in un livello, lasciando gli originali.
- Bloccare trasparenza, immagine, posizione, annidamento o tutto. *Tutto* protegge già da eliminazione, unione e cambi di opacità, riempimento e metodo; *Immagine* dall'unione; gli altri blocchi si salvano nel livello e avranno effetto con i loro strumenti.

### Documenti

<img src="Manuali/immagini/nuovo-stampa.png" width="100%" alt="La finestra Nuovo documento con i formati per la stampa">

- Formati pronti per stampa, social, web, arte digitale e video, più quelli che salvi tu.
- Misure in pixel, pollici, centimetri, millimetri, punti o pica.
- Più documenti aperti in schede e file recenti con la miniatura.
- Foto raddrizzate da sole, secondo l'orientamento scritto dalla fotocamera.
- Salvataggio sicuro: il file originale viene sostituito solo quando quello nuovo è completo.

### Cronologia, vista e interfaccia

- **Cronologia** con annulla e ripeti, istantanee e limiti di memoria a scelta.
- **Rotazione** di 90° e 180° e riflessione del quadro.
- **Zoom** dall'1% al 6400%, mano temporanea con la barra spaziatrice e tre modi schermo.
- **Pannelli agganciabili**, tema chiaro e scuro, colore del tavolo a scelta.
- **Aggiornamenti**: scarica da solo le versioni nuove e chiede quando installarle. Il controllo si può spegnere, e non invia dati tuoi.
- **Italiano e inglese**; una lingua nuova si aggiunge con un file JSON, senza ricompilare.

## Avviarlo

Serve **Windows 10 o 11 a 64 bit**, oppure un **Linux a 64 bit** (x64) con interfaccia grafica. Per le immagini grandi sono consigliati almeno 8 GB di memoria.

### Versione pronta per Windows

1. Scarica lo ZIP dall'[ultima versione](https://github.com/Aurelio67/ARPhoto/releases/latest).
2. Estrailo tutto in una cartella tua, per esempio in Documenti.
3. Apri `ARPhoto.exe`: non serve installare altro.

Il programma non ha ancora una firma digitale, quindi Windows può mostrare un avviso al primo avvio: scegli **Ulteriori informazioni** e poi **Esegui comunque**.

Dalla 0.3.0 ARPhoto si aggiorna da solo, anche su Linux (**Aiuto › Aggiornamenti…**). Le versioni precedenti vanno sostituite a mano una volta.

### Versione pronta per Linux

La versione per Linux è **sperimentale**: è stata provata su Ubuntu 24.04.

1. Scarica il file `.AppImage` dall'[ultima versione](https://github.com/Aurelio67/ARPhoto/releases/latest).
2. Rendilo eseguibile: tasto destro, Proprietà, oppure `chmod +x ARPhoto-*.AppImage`.
3. Aprilo con un doppio clic: è un file solo, non c'è niente da estrarre o installare.

Se non parte, di solito manca una libreria di sistema. Su Ubuntu 24.04: `sudo apt install fuse3 libicu74 libx11-6 libice6 libsm6 libfontconfig1`. Senza FUSE si può avviare dal terminale aggiungendo `--appimage-extract-and-run`.

### Dai sorgenti

Serve l'[SDK di .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/Aurelio67/ARPhoto.git
cd ARPhoto
dotnet run --project ARPhoto
```

La prima compilazione scarica i pacchetti necessari.

## Formati

| | Formati |
|---|---|
| **Apre** | PNG, JPEG, BMP, GIF, WebP |
| **Salva con i livelli** | PSD, PSB |
| **Salva come immagine unica** | PNG, JPEG, WebP, AVIF, JPEG XL, JPEG 2000, TIFF, GIF, BMP, PDF, EPS, Targa, PCX, IFF, Portable Bit Map, Pixar, Scitex CT, JPEG stereo, MPO |

Ogni formato con opzioni ha la sua finestra, che mostra anche il peso del file prima di salvare.

> [!IMPORTANT]
> PSD e PSB per ora **si salvano ma non si riaprono** in ARPhoto, e non c'è ancora un formato nativo: chiuso il documento, i livelli non si possono riprendere da qui.

## A che punto è

Il catalogo contiene 1435 funzioni, e a gennaio 2027 ne sono pronte 336. Lo stato di ognuna si vede nell'app, in **Aiuto › Roadmap funzioni**.

| Fase | Contenuto | Pronte |
|---|---|--:|
| 0 | Finestra, menu, pannelli, Home, lingue | 28 / 28 |
| 1 | Motore dei comandi ed estensioni | 1 / 52 |
| 2 | Documento e area di lavoro — **in corso** | 90 / 171 |
| 3 | Selezioni e trasformazioni | 5 / 104 |
| 4 | Pittura e colore | 0 / 107 |
| 5 | Livelli avanzati | 209 / 281 |
| 6 | Regolazioni e filtri | 3 / 191 |
| 7 | Ritocco e funzioni intelligenti, con modelli locali | 0 / 59 |
| 8 | Testo, tracciati e forme | 0 / 212 |
| 9 | Formati, colore e stampa | 0 / 129 |
| 10 | Automazione | 0 / 101 |

Gli effetti di livello ci sono tutti, e alcuni si possono mettere più volte sullo stesso livello: si copiano, si spostano, si scalano, si trasformano in livelli e si raccolgono in stili. Fra i livelli di riempimento ci sono la tinta unita, la sfumatura e il pattern. I livelli di regolazione ci sono tutti e ventuno: Luminosità/contrasto, Livelli, Curve, Esposizione, Vividezza, Tonalità/saturazione, Bilanciamento colore, Bianco e nero, Filtro fotografico, Miscelatore canale, Ricerca colore, Inverti, Posterizza, Soglia, Mappa sfumatura, Colore selettivo, Luce, Colore e vividezza, Chiarezza e rimozione foschia, Grana e Trasformazione OpenColorIO; si può passare dall'uno all'altro.

## Manuali

- **[Manuale dell'utente](Manuali/Manuale-utente.md)**: ogni funzione realizzata, con le immagini, le scorciatoie e i limiti.
- **[Manuale del programmatore](Manuali/Manuale-programmatore.md)**: architettura, codice delle funzioni e un esempio completo per aggiungerne una.

## Com'è fatto

| Cartella | Contenuto |
|---|---|
| `ARPhoto/Catalogo` | L'elenco delle funzioni, da cui nascono menu, strumenti, scorciatoie e roadmap |
| `ARPhoto/Modello` | Documento, livelli, fusione e cronologia, indipendenti dall'interfaccia |
| `ARPhoto/Servizi` | Lettura e scrittura dei file, impostazioni, miniature |
| `ARPhoto/ViewModels`, `ARPhoto/Views` | L'interfaccia |
| `ARPhoto/Lingue` | I testi in italiano e in inglese |

Si appoggia a queste librerie: [Avalonia](https://avaloniaui.net), [SkiaSharp](https://github.com/mono/SkiaSharp), [Semi.Avalonia](https://github.com/irihitech/Semi.Avalonia), [Semi.Avalonia.Dock](https://www.nuget.org/packages/Semi.Avalonia.Dock), [Dock](https://github.com/wieslawsoltes/Dock), [Material.Icons.Avalonia](https://github.com/SKProCH/Material.Icons), [Magick.NET](https://github.com/dlemstra/Magick.NET), [MetadataExtractor](https://github.com/drewnoakes/metadata-extractor-dotnet), [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) e [Serilog](https://serilog.net). Le configurazioni dei colori incluse vengono da [OpenColorIO](https://opencolorio.org).

## Segnalazioni

Per un errore o un'idea apri una [segnalazione](https://github.com/Aurelio67/ARPhoto/issues). Per gli errori aiuta il registro del giorno, nella cartella `Logs` accanto a `ARPhoto.exe` (su Linux in `~/.local/share/ARPhoto/Logs`): prima di allegarlo controlla che non contenga percorsi o nomi di file che non vuoi mostrare.

## Licenza

Copyright © 2026 Aurelio Righetti. Il codice è disponibile con la licenza **MIT con Commons Clause**: il testo completo, che è quello che vale, è in [LICENSE](LICENSE).

- **Puoi** usare ARPhoto, anche per lavoro, studiarlo, modificarlo e condividerlo gratis.
- **Non puoi** venderlo, né vendere un prodotto o un servizio il cui valore dipenda in tutto o in gran parte da ARPhoto.
- **Devi** lasciare il nome dell'autore e il testo della licenza in ogni copia, anche modificata.

Le librerie usate mantengono le loro licenze. Sono quasi tutte aperte; fa eccezione `Semi.Avalonia.Dock`, il tema dei pannelli, gratuita ma a codice chiuso e con un [contratto proprio](https://www.nuget.org/packages/Semi.Avalonia.Dock/12.0.0.2/License).
