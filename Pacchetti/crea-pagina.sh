#!/bin/bash
# Scrive la pagina di una versione, prima in inglese e poi in italiano: crea-pagina.sh 0.5.0 > pagina.md
# Il titolo "## Novità" e "## What's new" li legge ARPhoto (AggiornamentiService): non vanno cambiati.
set -euo pipefail
cd "$(dirname "$0")"
versione=$1
[[ -s novita/$versione.md && -s novita/$versione.en.md ]] || { echo "Mancano le novità $versione in italiano o in inglese" >&2; exit 1; }
sed -e "/{NOVITA}/{r novita/$versione.md
d}" -e "/{NOVITA_EN}/{r novita/$versione.en.md
d}" -e "s/{VERSIONE}/$versione/g" pagina-versione.md | tr -d '\r'
