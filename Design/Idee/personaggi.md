# Idee: personaggi

Protagonista, antagonisti, alleati, dialoghi.

Formato: `## AAAA-MM-GG: titolo`, poi l'idea. Lo stato di ogni scelta è in `../INFO_GIOCO.md`.

## 2026-12-25: protagonista

Un personaggio semplice: un cavaliere in armatura con spada.

## 2026-12-25: principessa e re cavaliere malvagio

La principessa è da salvare. Il re cavaliere malvagio è il nemico da sconfiggere.

## 2026-12-25: mantello rosso

Dopo la prova in Pixellab: la variante A del cavaliere va benone, ma vorrei avesse un mantello rosso come segno distintivo.

## 2026-12-25: la A2 è la migliore

Provate anche versioni più dritte, più basse e più massicce: non mi piacciono, la A2 resta la migliore. Lasciarla di quella altezza (38 pixel) e basarsi su quella per tutto il resto.

## 2026-12-25: animazioni del cavaliere

Generare con Pixellab le animazioni di idle, camminata, attacco e salto, una alla volta, anche per quando il cavaliere è girato a sinistra e non solo a destra.
Idle: mi piace il mantello mosso, ma calmo e con un movimento fluido, e con il respiro. La versione finale è perfetta.

## 2026-12-25: camminata come una corsetta

La camminata deve essere tipo una corsetta: non voglio il personaggio troppo lento.
Tra le tre versioni provate ho scelto la 2, quella con il mantello al vento.

## 2026-12-25: salto

Tra le tre versioni provate la 1 (ginocchio alzato) mi piace molto. Inserirla su Unity per un test.

## 2026-12-25: animazione dell'attacco in salto

Tra le tre versioni provate (dal basso, giravolta, capriola) fare la 1, ma con la spada che va dall'alto verso il basso.

## 2026-12-25: spada dell'attacco in salto

L'ultima versione dell'attacco in salto andava bene, ma la spada non va bene per come si muove: sembra che cada verso il basso.

Dopo la correzione della sola spada: la spada non mi piace ancora, rigenerarla da capo.

Tra le due versioni rigenerate ho scelto la 1. Inserirla in Unity senza cambiare l'area colpita.

## 2026-12-25: capriola al posto dello scatto

Per l'animazione del dash: più che un dash, forse è meglio fare tipo una capriola in avanti.

Intanto generare la capriola a terra; a quella in aria ci pensiamo dopo.

Tra le due versioni a terra: la 1 (si tuffa dalla corsa) credo vada bene, ma vorrei coprisse più distanza.

Vorrei che fosse una capriola con tuffo, un po' alla Dark Souls.

Scelto il tuffo corto: 6 unità in 0,60 s, anche verso sinistra, tasto K, solo a terra.

## 2026-12-28: companion

Creare il modello del companion su Pixellab: la classica ultima ruota del carro, qualcuno che ti porti dietro tanto per, con un obiettivo specifico. Deve fare un attacco rotante e come tecnica di combattimento usare un bastone di legno tra le gambe, ben visibile. Nessuna allusione sessuale. Per il resto libera scelta. Per ora solo l'immagine iniziale, le animazioni si vedono dopo.

Proposta di Claude: scudiero sgangherato a cavalcioni di un cavalluccio di legno, coi baffi, una pentola come elmo e una giubba senape; gira su se stesso e colpisce col bastone. Varianti in `Riferimenti/companion/varianti.png`, da scegliere. Il suo obiettivo è ancora da decidere.

Tra le quattro varianti ho scelto la C, così com'è: cavalluccio intero e pugno alzato, senza altre modifiche.

## 2026-12-28: animazioni del companion

Creare tutte le animazioni che servono per portarlo in game.

Le altre animazioni sono perfette, rifare solo l'attacco: dopo i due giri carica al galoppo in avanti di circa 3 unità, col bastone lungo uguale (proposta di Claude, scelta da me).

Togliere i giri: deve solo caricare in avanti, trapassando i nemici e facendogli danni.

La carica va bene. Manca il salto a muro: serve, se il companion ci deve seguire.

La prima posa a muro non va bene: il cavallo in spalla sembrava spezzato.

Nemmeno la versione ritoccata a mano va bene: rigenerarla proprio.

L'asta in spalla era troppo spessa rispetto a quando è tra le gambe: deve essere uguale.

## 2026-12-28: come si comporta il companion

L'obiettivo è aiutare il player.

Arriva alla terza zona, rinchiuso in una gabbia che rompi e liberi.

La carica parte automatica: decide lui come e quando combattere.

Appena preso, la sua vita compare sotto la nostra in piccolo, sempre 3 HP. Può morire; se muore torna in vita solo se moriamo anche noi.

Ci segue sempre, anche durante il boss finale.

Animare anche lui che fa la capriola per i passaggi bassi.

## 2026-12-28: capriola del companion

Non mi piace che rotola nell'istante in cui rotolo io. Deve farlo automaticamente, solo quando deve superare degli ostacoli o schivare autonomamente gli attacchi nemici.
