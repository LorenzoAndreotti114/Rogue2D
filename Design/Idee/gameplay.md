# Idee: gameplay

Meccaniche, combattimento, progressione, controlli.

Formato: `## AAAA-MM-GG: titolo`, poi l'idea. Lo stato di ogni scelta è in `../INFO_GIOCO.md`.

## 2026-12-25: metroidvania semplice

Una specie di metroidvania molto semplice, in pixel art.

## 2026-12-25: piccola demo

Inizialmente creare una piccola demo: qualche nemico, una zona, delle abilità e un boss.
Degli elementi rogue se ne parla più avanti, magari dopo la demo.

## 2026-12-25: abilità del personaggio

Uno scatto, un doppio salto e un salto a muro.

## 2026-12-25: morte e teletrasporto

Quando si muore si ricomincia dall'inizio delle micro aree. Implementare anche un teletrasporto, per rendere più facile tornare a cercare i segreti.

## 2026-12-25: combattimento nei segreti

Magari per ogni segreto un piccolo combattimento, per potersi guadagnare il cuore in più.

## 2026-12-25: movimento con WASD

Impostare WASD per il movimento.

## 2026-12-25: attacco in tre colpi

Una serie di 3 colpi con la spada: i primi due sono degli swing di spada, il terzo è un affondo. Voglio anche degli schizzi di sangue.

## 2026-12-25: scena di prova

Nella scena un pavimento e un manichino di prova molto semplice.

## 2026-12-25: attacco più lento e con J

Gli attacchi devono essere più lenti, ma come animazioni sono perfette. Si attacca con J sulla tastiera. Il resto è perfetto così com'è per fare una prova.

## 2026-12-25: attacco in salto

Un attacco in salto: non deve essere una combo, basta un singolo slash della spada, creando tipo una mezzaluna come area colpita.

## 2026-12-25: attacco in salto più dinamico e veloce

L'area colpita va bene, ma l'animazione non mi piace: voglio un movimento più dinamico. In aria attacca troppo lentamente: velocizzare leggermente l'attacco in aria.

## 2026-12-25: niente dash in aria, ora il doppio salto

Non voglio si possa usare il dash in aria: ci inventeremo qualcos'altro per superare il ponte (vedi `nemici-e-oggetti.md`). Per ora concentriamoci sul doppio salto.

Dopo la prova: mi piace così, non fare altre animazioni.

## 2026-12-25: salto a muro

Aggiungere prima su Unity un paio di muri e piattaforme su cui saltare, per poterlo testare. Saltando sul muro il personaggio ci rimane attaccato, iniziando piano piano a scivolare verso il basso. Se si preme invece per saltare, salta dal muro per poi potersi appendere a un altro, e così via.

Dopo la prova: con i comandi va bene. L'animazione non mi piace, va rifatta: cambia troppo il personaggio.

Della seconda versione: il piede è staccato dal muro, non mi piace. La terza, col piede appoggiato, va inserita in Unity.

Della terza, dopo averla vista (2026-12-25): non mi piace la scivolata a muro, il piede è troppo grande e sembra deformato, rifacciamola.

Della quarta, col piede piccolo e il ginocchio piegato: va benone, sostituirla in Unity.

## 2026-12-25: barra della vita

Iniziamo dal creare una barra della vita.

Tra le forme proposte: barra a tacche, con 3 colpi all'inizio.

Tra le due versioni disegnate: quella con l'elmo, col riquadro dell'elmo al posto del cuore.

## 2026-12-25: danni dal manichino

Fare in modo che al contatto con il manichino il player prenda danni; da lì creiamo l'animazione dei danni subiti.

Tra le due versioni dell'animazione: la 1, specchiata a sinistra.

## 2026-12-25: animazione della morte

Creare l'animazione della morte.

Tra le tre versioni: quella in ginocchio (la 1), anche a sinistra, da inserire in Unity.

## 2026-12-25: area di prova più grande

Rendere l'area di prova molto più grande e piena di altri ostacoli: all'inizio un manichino e più avanti 2 o 3 nemici, dopo averli generati. Sarà comunque un'area di test, quindi ci si può sbizzarrire.

## 2026-12-25: area di prova più corta

La mappa è troppo grande: accorciarla molto. Togliere che il manichino fa danni a contatto, lasciare delle spike da saltare e lasciare anche 2 guardie.

I danni da contatto vanno tolti solo al manichino, non a tutti i nemici: le guardie li fanno.

## 2026-12-27: tutorial dei tasti, menu iniziale e pausa

Bisogna mettere delle scritte o dei mini tutorial che facciano capire i tasti a cosa servono.

Un menu iniziale, e un menu per la pausa premendo Esc.

## 2026-12-27: giardini promossi, ora segreto e teletrasporto

Ho giocato: per com'è adesso va benissimo fino alla fine dei giardini.

Adesso pensare al segreto con la vita in più e al teletrasporto da una zona all'altra.

## 2026-12-27: segreto più complicato e teletrasporto che cura

Segreto: va benissimo, ma vorrei qualcosa di più complicato. Una volta entrato devono comparire nemici circondando l'eroe, un mix tra tutti quelli della prima area. Si deve poter raggiungere col salto a muro comunque.

Teletrasporto: va benone come design, ma quando ci si teletrasporta si resettano i nemici e ci si cura anche.

## 2026-12-28: seconda guardia e rovi

C'è un problema col secondo nemico: quando ci si avvicina blocca il salto dei rovi e non si riesce a passare senza prendere danno.

## 2026-12-28: ingresso del segreto

Invece di salire lassù, mettere come un gradino; per entrare nella grotta deve servire la capriola, non il doppio salto o il salto a muro.
