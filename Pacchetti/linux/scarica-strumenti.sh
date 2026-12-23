#!/bin/bash
# Scarica appimagetool e il runtime degli AppImage, in versioni fisse e con l'impronta controllata.
# Uso: scarica-strumenti.sh CARTELLA
set -euo pipefail
mkdir -p "$1"
cd "$1"
curl -fsSL -o appimagetool https://github.com/AppImage/appimagetool/releases/download/1.9.1/appimagetool-x86_64.AppImage
curl -fsSL -o runtime-x86_64 https://github.com/AppImage/type2-runtime/releases/download/20251108/runtime-x86_64
sha256sum -c - <<'IMPRONTE'
ed4ce84f0d9caff66f50bcca6ff6f35aae54ce8135408b3fa33abfc3cb384eb0  appimagetool
2fca8b443c92510f1483a883f60061ad09b46b978b2631c807cd873a47ec260d  runtime-x86_64
IMPRONTE
chmod +x appimagetool
