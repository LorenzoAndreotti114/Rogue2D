# Rogue2D

Gioco 2D in Unity 6.7 LTS (6000.7.1f1), URP 2D, solo nuovo Input System.
Rispondi in italiano.

## Documenti di design

Lo stato delle scelte sul gioco è qui, leggilo prima di lavorare:

@Design/INFO_GIOCO.md

- `Design/INFO_GIOCO.md`: tutte le info del gioco, divise in Da scegliere, Da approvare, Decise.
- `Design/Idee/`: idee dell'utente, un file per argomento. Leggi quello che serve al compito.

## Regole

- Si lavora da più PC: tutto, compresi `Design/` e questo file, sta su GitHub. Fai `git pull` prima di iniziare; commit e push a fine lavoro, quando l'utente è d'accordo.
- La repo è pubblica: niente password, chiavi o dati personali. I commit usano l'email anonima di GitHub (`git config user.email`): controllala su ogni nuovo PC prima del primo commit.
- Quando l'utente dà un'idea, scrivila nel file giusto di `Design/Idee/` con la data, fedele alle sue parole.
- Le tue proposte vanno segnate come "Proposta di Claude" e non passano mai per idee dell'utente.
- Una scelta passa in "Decise" solo quando l'utente la conferma in modo esplicito.
- Implementa ciò che è in "Decise". Se serve qualcosa di non deciso, chiedi prima.
- Se una nuova idea contraddice una scelta decisa, segnalalo invece di sovrascriverla.
- Dopo ogni generazione (Pixellab o simili) fai vedere il risultato all'utente, le animazioni in movimento, e chiedi l'ok. Si inserisce in Unity solo dopo il suo sì, anche quando è la correzione di una versione già vista.
- Dopo ogni generazione scrivi sempre quanti token (generazioni Pixellab) sono stati usati e quanti ne restano, letti dal saldo.
