#!/bin/bash
# Crea l'AppImage di ARPhoto. Va eseguito su Linux a 64 bit (anche in un contenitore).
# Uso: crea-appimage.sh PUBBLICAZIONE LICENZE VERSIONE USCITA
#   PUBBLICAZIONE  cartella di "dotnet publish -r linux-x64 --self-contained true"
#   LICENZE        cartella con LICENSE.txt e i testi delle librerie
# Variabili: APPIMAGETOOL (il programma) e RUNTIME (il file runtime-x86_64), scaricati da github.com/AppImage
set -euo pipefail
pubblicazione=$1; licenze=$2; versione=$3; uscita=$4
qui=$(cd "$(dirname "$0")" && pwd)
app=$(mktemp -d)/ARPhoto.AppDir

mkdir -p "$app/usr/lib/arphoto" "$app/usr/share/doc/arphoto" "$app/usr/share/applications" "$app/usr/share/icons/hicolor/256x256/apps"
cp -r "$pubblicazione/." "$app/usr/lib/arphoto/"
cp -r "$licenze/." "$app/usr/share/doc/arphoto/"
find "$app" -type d -exec chmod 755 {} +
find "$app" -type f -exec chmod 644 {} +
chmod 755 "$app/usr/lib/arphoto/ARPhoto"

install -m 644 "$qui/arphoto.desktop" "$app/arphoto.desktop"
install -m 644 "$qui/arphoto.desktop" "$app/usr/share/applications/arphoto.desktop"
install -m 644 "$qui/arphoto.png" "$app/arphoto.png"
install -m 644 "$qui/arphoto.png" "$app/usr/share/icons/hicolor/256x256/apps/arphoto.png"
ln -s arphoto.png "$app/.DirIcon"
#Uno script e non un collegamento: così il processo si chiama ARPhoto
printf '#!/bin/sh\nexec "$(dirname "$(readlink -f "$0")")/usr/lib/arphoto/ARPhoto" "$@"\n' > "$app/AppRun"
chmod 755 "$app/AppRun"

ARCH=x86_64 VERSION=$versione "$APPIMAGETOOL" --runtime-file "$RUNTIME" "$app" "$uscita/ARPhoto-$versione-x86_64.AppImage"
