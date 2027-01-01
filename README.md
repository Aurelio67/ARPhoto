<div align="center">

<img src="Manuali/immagini/logo.png" width="96" alt="ARPhoto logo">

# ARPhoto

**A layer-based image editor for Windows and Linux, written in C# with Avalonia.**<br>
Everything stays on your computer: no account, no images sent over the network.

![Version](https://img.shields.io/badge/version-0.7.0-4FB3FF)
![Status](https://img.shields.io/badge/status-in%20development-F2A33A)
![.NET](https://img.shields.io/badge/.NET-10-7B4DFF)
![Avalonia](https://img.shields.io/badge/Avalonia-12-7B4DFF)
![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-4FB3FF)
![Linux](https://img.shields.io/badge/Linux-experimental-F2A33A)

**English** · [Italiano](README.it.md)

**[Download ARPhoto](https://github.com/Aurelio67/ARPhoto/releases/latest)**

[What it does](#what-it-does) · [Getting started](#getting-started) · [Formats](#formats) · [Project status](#project-status) · [Manuals](#manuals) · [License](#license)

<img src="Manuali/immagini/area-di-lavoro.png" width="100%" alt="The ARPhoto workspace with a five-layer document">

</div>

ARPhoto grows **one feature at a time**, and each one is finished with all its options before the next one starts. The goal is a complete editor that can also host personal, made-to-measure features.

> [!NOTE]
> ARPhoto is at version 0.7.0. Today it handles documents, layers, twenty-one adjustments, history and saving; **selections, brushes, text and filters are not there yet**. They already appear in the menus, and choosing one tells you which phase it will arrive in.

The interface is available in English and Italian. The screenshots on this page show the Italian one.

## What it does

### Layers

<img src="Manuali/immagini/livelli-opacita.png" width="100%" alt="Changing the opacity of a layer with the slider, with the result on the canvas">

- Create, duplicate, rename and delete layers, and copy them from one document to another.
- Select several layers and work on them together.
- Reorder them by dragging the rows, with a live preview on the canvas.
- Adjust opacity with the slider, by dragging the label or with the number keys.
- Choose among 27 blend modes, previewing each one on the canvas as you move through the list, and adjust the fill.
- Control in detail how a layer blends: only in certain channels, only where colors are light or dark enough (*Blend If*, with gradual transitions too), or by knocking out the layers below.
- Cover a layer or a group with a color without touching its pixels (**Color Overlay**): change blend mode, color and opacity whenever you like, and hide the effect with the eye icon.
- Put a border around a layer or a group (**Stroke**): outside, inside or centered, up to 250 pixels, with blend mode, opacity and color. It follows the shape of the layer and leaves its pixels alone.
- Add a **Drop Shadow** or an **Inner Shadow**: drag it right on the canvas, or set angle, distance, spread, size and noise. With the **Global Light**, all the shadows of a document fall the same way.
- Light up an **Outer Glow** or an **Inner Glow**, softer or precise, from the edge or from the center. The **contour** of shadows and glows is a curve you pick from a list or draw yourself, and exchange through `.shc` files.
- Give a layer the sheen of glossy fabric with **Satin**: folds of light and shade that follow its shape, dragged right on the canvas.
- Give a layer real depth with **Bevel & Emboss**: raised, carved or pressed into the background, soft or chiseled, with the light set by dragging it around a dial. A **contour** curve shapes the bevel into grooves and moldings, **Stroke Emboss** turns a stroke into a raised frame, and a **texture** presses any pattern into the surface, like leather or plaster.
- Cover a layer with a **gradient** (**Gradient Overlay**), or use one to fill a stroke or a glow: linear, radial, angle, reflected or diamond, dragged right on the canvas. Pick from 46 gradients, make your own with color, opacity or noise, and exchange them through `.grd` files.
- Cover a layer with a **pattern** (**Pattern Overlay**), or use one to fill a stroke: rotated, scaled and dragged right on the canvas. Pick from 39 patterns – fabrics, bricks, wood, dots – make new ones from your own images, and exchange them through `.pat` files.
- Use the same effect **more than once** on a layer: up to ten strokes, shadows, colors or gradients, each with its own settings, moved up and down until they stack the way you want.
- **Copy a layer's style** onto other layers, even in another document, or drag a single effect from one layer to another. Hide all the effects of a document at once, and **scale** them after resizing an image.
- **Turn effects into layers**, one for each shadow, stroke or glow, to reorder, mask and adjust like any other, while the picture on the canvas stays the same, or very nearly.
- Give a layer a **ready-made style** with one click, or by dropping it on the canvas: gold, glass, wood, neon signs, buttons. There are 34 of them: hover over one to preview it on the canvas, search them by name, make new ones from your own layers, and exchange them through `.asl` files.
- Add a **Solid Color** fill layer to set a background or a mood: it always covers the whole canvas and comes with its own mask. Watch the color change on the canvas while you choose it, pick one straight from the image, and change it whenever you like, on several fills at once too. It stays a fill layer in PSD files.
- Or fill with a **gradient**, for a sky, a background or a light that fades to one side: drag it on the canvas, let it follow the part the mask reveals, or fit it to the document with one click. Every option is also in the Properties panel, to change whenever you like.
- Or with a **pattern**, for fabric, a wall or a starry sky: turn it, scale it, drag it on the canvas and change it whenever you like. Where the pattern is transparent, the layer below shows through.
- Correct **brightness and contrast** with an adjustment layer, which changes everything below it, or a single layer, without touching the pixels. Set the values by hand or with *Auto*, hold a button to see how the image looked before, and change them whenever you like. It stays an adjustment layer in PSD files.
- Adjust the black, white and midtone **levels** of the whole image or of one channel, right on a histogram: *Auto* with four ways of choosing, eyedroppers for black, gray and white, clipped points in view, presets you can save, and `.alv` files.
- Shape the tones with **curves**, for the whole image or one channel: drag up to 16 points, draw the line by hand, or grab a color right on the image and pull it up or down. There are presets you can save, and `.acv` and `.amp` files.
- Correct the light with **Exposure**, in stops, as you would on a camera: click a spot of the image to make it black, middle gray or as bright as it can get, or let *Auto* find the right exposure. There are presets you can save, and `.eap` files.
- Make dull colors stand out with **Vibrance**, which goes easy on the ones that are already strong and on skin tones, or raise and lower all of them together with saturation. *Auto* finds the right amount.
- Change colors by hue with **Hue/Saturation**: all of them, or just the greens or the blues. Drag a color right on the image to boost it, mute it or turn it into another, choose what a color should become, or give the whole picture a single tint, like sepia. There are presets you can save, and `.ahu` files.
- Remove a color cast, or set a mood, with **Color Balance**: shift shadows, midtones and highlights, each on their own, toward red or cyan, green or magenta, blue or yellow, without changing the brightness. Just click a point that should be gray, or let *Auto* do it. There are presets you can save, and `.arbc` files.
- Go **Black & White** and decide how light each color becomes: drag the sky directly on the image to darken it, start from a red filter or an infrared film, or let *Auto* do it. Grays can take on a tint, like sepia or cyanotype. There are presets you can save, and `.blw` files.
- Warm up or cool down the picture with a **Photo Filter**, like a colored glass in front of the lens: twenty filters, or a color of your own and its opposite. Click a point that should be gray, or let *Auto* do it, and the color cast is gone. There are presets you can save, and `.arph` files.
- Rebuild each channel from the other ones with a **Channel Mixer**, in color or in monochrome. The total is always in view, and one click brings it to 100%. The eyedropper and *Auto* remove a color cast, or find the best mix for a black and white picture. There are presets you can save, and `.cha` files.
- Give a picture a precise mood with **Color Lookup**, which replaces every color with the one a table says. There are 18 ready-made tables, and you can load CUBE, 3DL, CSP, LOOK, 1DLS and 3DLS files or ICC profiles, save them in the list, and export a `.cube` file. Dithering keeps skies free of banding.
- **Invert** the colors as in a negative, or only the lightness, keeping the hues, or only the hues, keeping light and dark: one click, with no values to look for.
- **Posterize** the picture into flat areas of color, like a poster: choose how many levels to keep and how smooth the steps between them are, while a strip shows the result.
- **Reduce the picture to pure black and white** with a threshold, to clean up drawings and scans: a histogram shows where they split, you see how much turns black, and *Auto* finds the right spot.
- **Recolor a picture with a gradient**, from shadows to highlights: try every gradient in the list one after another, a histogram shows which color each tone takes, and *Auto* stretches the gradient over the tones that are really there.
- Change **one group of colors at a time** with **Selective Color**: a deeper sky without touching the skin, whites with no yellow in them, fuller blacks. Click or drag a color directly on the image, and *Auto* removes a color cast from whites, neutrals and blacks. There are presets you can save, and `.asv` files.
- Fix a photo that is too dark, too bright or has a washed-out sky with **Light**: exposure, contrast, highlights, shadows, whites and blacks in a single layer, which looks at the picture and keeps its details. *Auto* picks all six values.
- Remove the yellow of a lamp or warm up a sunset with **Color and Vibrance**: temperature, tint, vibrance and saturation together. Click a point that should be gray, or let *Auto* do it.
- Bring out details and lift the veil from distant landscapes with **Clarity and Dehaze**, or soften a portrait and add fog.
- Add the **Grain** of photographic film, to give a photo character or hide banding in a sky. It stays the same on the canvas, in the saved file and when you reopen the document.
- Take colors from one space to another with an **OpenColorIO Transform**, used in film and 3D graphics: three configurations included, more to load from `.ocio` and `.ocioz` files, and CDL corrections. In PSD files it becomes a *Color Lookup* layer.
- **Replace an adjustment** with another one and keep its mask, blend mode, effects and position, even on several layers at once.
- Collect layers in groups, even nested ones, with the group's own blend mode, opacity, color label and locks.
- Link layers, even across groups, to select them together with one click.
- Hide part of a layer without deleting it, using masks: white, black or from transparency. You can disable them, move or copy them between layers, and view them on their own or as an overlay.
- Adjust masks in the Properties panel: density, feather and invert, with the result shown at once and, for density and feather, without changing the original mask.
- Clip one or more layers to the shape of the layer below: Alt+click the edge between the two rows, and again to release.
- Give layers a color label so you can spot them in the panel, several at a time if you like.
- Clean up the stack: delete empty layers and name the others after their content, with a list you can correct before applying. All done locally.
- Filter the list by name, color, blend mode or attribute (hidden, locked, empty, linked, clipped, with a mask, with effects, with advanced blending), or isolate the selected layers.
- Merge layers (down, selected, visible or the whole image) or stamp them into a new layer, keeping the originals.
- Lock transparency, image, position, nesting or everything. *All* already protects against deleting, merging and changes to opacity, fill and blend mode; *Image* protects against merging; the other locks are saved with the layer and will take effect when their tools arrive.

### Documents

<img src="Manuali/immagini/nuovo-stampa.png" width="100%" alt="The New Document window with the print presets">

- Presets for print, social media, web, digital art and video, plus the ones you save yourself.
- Sizes in pixels, inches, centimeters, millimeters, points or picas.
- Several documents open in tabs, and recent files with thumbnails.
- Photos turned the right way up automatically, using the orientation written by the camera.
- Safe saving: the original file is replaced only when the new one is complete.

### History, view and interface

- **History** with undo and redo, snapshots and memory limits you can set.
- **Rotation** by 90° and 180°, and canvas flipping.
- **Zoom** from 1% to 6400%, a temporary hand tool on the space bar and three screen modes.
- **Dockable panels**, light and dark themes, and a choice of colors for the area around the canvas.
- **Updates**: ARPhoto downloads new versions by itself and asks when to install them. You can turn the check off, and it sends none of your data.
- **English and Italian**; a new language can be added with a JSON file, without recompiling.

## Getting started

You need **64-bit Windows 10 or 11**, or a **64-bit Linux** (x64) with a graphical desktop. At least 8 GB of memory is recommended for large images.

### Ready-made version for Windows

1. Download the ZIP from the [latest release](https://github.com/Aurelio67/ARPhoto/releases/latest).
2. Extract all of it into a folder of your own, for example in Documents.
3. Open `ARPhoto.exe`: there is nothing else to install.

The program is not digitally signed yet, so Windows may show a warning the first time: choose **More info**, then **Run anyway**.

Since 0.3.0 ARPhoto updates itself, on Linux too (**Help › Updates…**). Earlier versions have to be replaced by hand once.

### Ready-made version for Linux

The Linux version is **experimental**: it has been tested on Ubuntu 24.04.

1. Download the `.AppImage` file from the [latest release](https://github.com/Aurelio67/ARPhoto/releases/latest).
2. Make it executable: right-click, Properties, or `chmod +x ARPhoto-*.AppImage`.
3. Double-click to open it: it is a single file, with nothing to extract or install.

If it does not start, a system library is usually missing. On Ubuntu 24.04: `sudo apt install fuse3 libicu74 libx11-6 libice6 libsm6 libfontconfig1`. Without FUSE you can start it from the terminal by adding `--appimage-extract-and-run`.

### From source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/Aurelio67/ARPhoto.git
cd ARPhoto
dotnet run --project ARPhoto
```

The first build downloads the packages it needs.

## Formats

| | Formats |
|---|---|
| **Opens** | PNG, JPEG, BMP, GIF, WebP |
| **Saves with layers** | PSD, PSB |
| **Saves as a single image** | PNG, JPEG, WebP, AVIF, JPEG XL, JPEG 2000, TIFF, GIF, BMP, PDF, EPS, Targa, PCX, IFF, Portable Bit Map, Pixar, Scitex CT, JPEG stereo, MPO |

Every format with options has its own window, which also shows the file size before you save.

> [!IMPORTANT]
> For now PSD and PSB files **can be saved but not reopened** in ARPhoto, and there is no native format yet: once you close a document, you cannot get its layers back here.

## Project status

The catalog lists 1435 features, and as of January 2027, 336 are ready. The app shows the status of each one in **Help › Feature Roadmap**.

| Phase | Content | Ready |
|---|---|--:|
| 0 | Window, menus, panels, Home, languages | 28 / 28 |
| 1 | Command engine and extensions | 1 / 52 |
| 2 | Document and workspace — **in progress** | 90 / 171 |
| 3 | Selections and transformations | 5 / 104 |
| 4 | Painting and color | 0 / 107 |
| 5 | Advanced layers | 209 / 281 |
| 6 | Adjustments and filters | 3 / 191 |
| 7 | Retouching and smart features, with local models | 0 / 59 |
| 8 | Text, paths and shapes | 0 / 212 |
| 9 | Formats, color and printing | 0 / 129 |
| 10 | Automation | 0 / 101 |

Every layer effect is in place. Some can be used several times on the same layer, and all of them can be copied, moved, scaled, turned into layers and collected into styles. Solid color, gradient and pattern fill layers have arrived. All twenty-one adjustment layers, Brightness/Contrast, Levels, Curves, Exposure, Vibrance, Hue/Saturation, Color Balance, Black & White, Photo Filter, Channel Mixer, Color Lookup, Invert, Posterize, Threshold, Gradient Map, Selective Color, Light, Color and Vibrance, Clarity and Dehaze, Grain and OpenColorIO Transform, are here, and you can switch a layer from one to another.

## Manuals

The manuals are in Italian for now.

- **[User manual](Manuali/Manuale-utente.md)**: every finished feature, with pictures, shortcuts and limits.
- **[Developer manual](Manuali/Manuale-programmatore.md)**: architecture, the code behind the features and a complete example of how to add one.

## How it is built

Names and comments in the code are in Italian.

| Folder | Content |
|---|---|
| `ARPhoto/Catalogo` | The list of features, which generates menus, tools, shortcuts and roadmap |
| `ARPhoto/Modello` | Document, layers, blending and history, independent of the interface |
| `ARPhoto/Servizi` | Reading and writing files, settings, thumbnails |
| `ARPhoto/ViewModels`, `ARPhoto/Views` | The interface |
| `ARPhoto/Lingue` | The texts in Italian and English |

It relies on these libraries: [Avalonia](https://avaloniaui.net), [SkiaSharp](https://github.com/mono/SkiaSharp), [Semi.Avalonia](https://github.com/irihitech/Semi.Avalonia), [Semi.Avalonia.Dock](https://www.nuget.org/packages/Semi.Avalonia.Dock), [Dock](https://github.com/wieslawsoltes/Dock), [Material.Icons.Avalonia](https://github.com/SKProCH/Material.Icons), [Magick.NET](https://github.com/dlemstra/Magick.NET), [MetadataExtractor](https://github.com/drewnoakes/metadata-extractor-dotnet), [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) and [Serilog](https://serilog.net). The included color configurations come from [OpenColorIO](https://opencolorio.org).

## Feedback

For a bug or an idea, open an [issue](https://github.com/Aurelio67/ARPhoto/issues), in English or Italian. For bugs, the log of the day helps: it is in the `Logs` folder next to `ARPhoto.exe` (on Linux in `~/.local/share/ARPhoto/Logs`). Before attaching it, check that it contains no paths or file names you would rather not show.

## License

Copyright © 2026 Aurelio Righetti. The source is available under the **MIT license with the Commons Clause**, so it is *source available* rather than open source in the strict sense. The full text, which is the one that counts, is in [LICENSE](LICENSE).

- **You may** use ARPhoto, for work too, study it, modify it and share it for free.
- **You may not** sell it, or sell a product or service whose value derives entirely or substantially from ARPhoto.
- **You must** keep the author's name and the license text in every copy, modified ones included.

The libraries keep their own licenses. Almost all of them are open source; the exception is `Semi.Avalonia.Dock`, the theme for the panels, which is free but closed source, with its [own agreement](https://www.nuget.org/packages/Semi.Avalonia.Dock/12.0.0.2/License).
