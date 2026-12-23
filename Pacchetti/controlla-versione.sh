#!/bin/bash
# Controlla che l'etichetta (v0.3.0) corrisponda alla versione del progetto e che ci siano le sue novità.
# Con il nome di un ramo invece dell'etichetta (prova senza pubblicare) vale la versione del progetto.
# Scrive VERSIONE=0.3.0. Se sono diverse ci si ferma: ARPhoto si crederebbe sempre da aggiornare.
set -euo pipefail
progetto=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' ARPhoto/ARPhoto.csproj)
if [[ ${GITHUB_REF_TYPE:-tag} == branch ]]; then
   echo "VERSIONE=$progetto"
   exit 0
fi
versione=${1#v}
if [[ ! $versione =~ ^[0-9]+\.[0-9]+\.[0-9]+$ || $versione != "$progetto" ]]; then
   echo "L'etichetta $1 non corrisponde alla versione $progetto di ARPhoto.csproj" >&2
   exit 1
fi
if [[ ! -s Pacchetti/novita/$versione.md ]]; then
   echo "Mancano le novità: Pacchetti/novita/$versione.md" >&2
   exit 1
fi
echo "VERSIONE=$versione"
