# scarica.sh <job> <nome> <quanti>: un file per fotogramma in grezzi/<nome>/, in parallelo
mkdir -p grezzi/$2; for i in $(seq 0 $(($3-1))); do curl -sSL -o grezzi/$2/$(printf %02d $i).png "https://api.pixellab.ai/mcp/images/$1/download?index=$i" & done; wait
