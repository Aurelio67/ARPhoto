#!/bin/bash
# Controlla che l'etichetta (v0.3.0) corrisponda alla versione del progetto e che ci siano le sue novità, in italiano e in inglese.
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
for novita in "Pacchetti/novita/$versione.md" "Pacchetti/novita/$versione.en.md"; do
   if [[ ! -s $novita ]]; then
      echo "Mancano le novità: $novita" >&2
      exit 1
   fi
done
# Una novità aggiunta in una lingua sola si nota dal numero delle voci
italiano=$(grep -c '^- ' "Pacchetti/novita/$versione.md" || true)
inglese=$(grep -c '^- ' "Pacchetti/novita/$versione.en.md" || true)
if [[ $italiano != "$inglese" ]]; then
   echo "Le novità non sono le stesse nelle due lingue: $italiano voci in italiano, $inglese in inglese" >&2
   exit 1
fi
echo "VERSIONE=$versione"
