# scarica.sh NOME JOB N : scarica i fotogrammi 0..N in grezzi/NOME
mkdir -p grezzi/$1; for i in $(seq 0 $3); do curl -sS -f -o grezzi/$1/$(printf %02d $i).png "https://api.pixellab.ai/mcp/images/$2/download?index=$i" & done; wait
