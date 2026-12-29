# Uso: uv run --with pillow python -B varianti.py
from confronto import foglio
foglio([('Cavaliere','../cavaliere_A2.png'),('Armatura','../armatura_vuota.png')]+[(c,f'gargoyle_{c}.png') for c in 'ABCD'],'varianti.png',6)
