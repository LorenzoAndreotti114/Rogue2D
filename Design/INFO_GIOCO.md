# Rogue2D: tutte le info del gioco

Documento di lavoro. Attenzione: la repo su GitHub è pubblica.

Come funziona: una scelta parte da **Da scegliere**, passa in **Da approvare** quando c'è
una proposta concreta e arriva in **Decise** solo con l'ok esplicito dell'utente.

## 1. Da scegliere

Domande ancora aperte.

### Storia
- [ ] Qual è la premessa della storia?
- [ ] Dove e quando è ambientata?
- [ ] Come finisce? Ci sono più finali?

### Personaggi
- [ ] Chi è il protagonista e cosa vuole?
- [ ] Chi è l'antagonista?
- [ ] Ci sono alleati, mercanti o altri personaggi?

### Gameplay
- [ ] Qual è il genere preciso (roguelike, roguelite, altro)?
- [ ] Quando si muore, cosa si conserva?
- [ ] Demo, castello: la guardia con scudo ora sta al ponte dei giardini. Nel castello resta anche lì o ci va un nemico diverso?

### Arte e audio
- [ ] Quale stile grafico?
- [ ] Quale atmosfera per musica e suoni?

### Progetto
- [ ] Nome definitivo del gioco ("Rogue2D" è il nome del progetto)
- [ ] Piattaforme di uscita

## 2. Da approvare

Proposte concrete in attesa di un sì o di un no.

| Data | Area | Proposta | Di chi | Note |
|---|---|---|---|---|
| 2026-12-25 | Arte | Tile da 16x16 pixel, risoluzione di base 320x180 | Proposta di Claude | La parte 320x180 è superata dall'inquadratura decisa il 2026-12-26 (circa 427x240): restano da confermare le tile |
| 2026-12-28 | Gameplay | Castello allungato, scena `Assets/Scenes/Castello.unity`, tre piani collegati ad anello. Piano terra, verso destra: atrio (com'era), sala d'armi, corridoio con tre palle chiodate che salgono e scendono, caduta nelle prigioni. Prigioni, verso sinistra: tre passaggi bassi, pilastri sugli spuntoni, guardia e guardia con lo scudo, muro da scavalcare a gradoni; in fondo il salto a muro e il pozzo che riporta nell'atrio, vicino al braciere. Galleria, verso destra: ci si sale dal pilastro dell'atrio col salto a muro; muro da scalare, biblioteca con la colonna tra gli spuntoni, loggia con tre palle chiodate, ultima sala con guardia e guardia con lo scudo, pozzo di 26 unità e uscita verso la torre | Richiesta dell'utente (molto più lungo e complicato); disposizione, palle chiodate e giro ad anello proposti da Claude | Sostituisce il castello a 3 stanze del 2026-12-26. Provato con comandi automatici: percorso intero, trappole, uscita da ogni fossa; manca la prova dell'utente. Immagini in `Riferimenti/castello/stanze.png`. La nicchia del segreto ora è nella sala d'armi, in alto a sinistra, e si raggiunge tornando col salto a muro |
| 2026-12-26 | Arte | Castello, grafica provvisoria: parete di fondo e torce disegnate da Claude (`Prova_PareteCastello.png`, `Prova_Torcia.png`), penombra con luce calda delle torce, medaglione verde per il salto a muro | Proposta di Claude | Nessun token usato. Da sostituire con la grafica definitiva |
| 2026-12-27 | Gameplay | Mini tutorial del salto a muro nel castello, come quelli dei giardini | Idea dell'utente; testo e posto proposti da Claude | Provato con comandi automatici, manca la prova dell'utente. Dal 2026-12-28 sta nelle prigioni; un secondo suggerimento, "Sali lungo il pilastro", compare nell'atrio dopo aver preso il salto a muro |
| 2026-12-28 | Gameplay | Il castello non segue più "circa 3 stanze per area" (deciso il 2026-12-25) e può far superare i 10-15 minuti previsti per la demo | Conseguenza della richiesta dell'utente, segnalata da Claude | Da confermare: la riga in Decise non è stata toccata |

## 3. Decise

Scelte confermate dall'utente.

| Data | Area | Decisione | Motivo |
|---|---|---|---|
| 2026-12-25 | Progetto | Prima si fa una piccola demo: una zona, qualche nemico, delle abilità e un boss | Iniziare in piccolo |
| 2026-12-25 | Gameplay | Gli elementi rogue si discutono più avanti, magari dopo la demo |  |
| 2026-12-25 | Gameplay | Il cavaliere si muove con WASD | Richiesta dell'utente |
| 2026-12-25 | Gameplay | Attacco: serie di 3 colpi di spada, due swing e un affondo, con schizzi di sangue | Richiesta dell'utente |
| 2026-12-25 | Gameplay | Si attacca con J sulla tastiera | Richiesta dell'utente |
| 2026-12-25 | Gameplay | Durante il colpo il cavaliere è fermo e fa un piccolo passo avanti | Proposta di Claude, approvata dall'utente per la prova |
| 2026-12-25 | Gameplay | Si salta con la barra spaziatrice | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Salto alto 3 unità (48 pixel), circa 0,7 secondi in aria, altezza fissa; in aria ci si può spostare e girare | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Attacco in salto: un solo fendente di spada, non una combo, con area colpita a mezzaluna | Richiesta dell'utente; sostituisce la scelta precedente "si attacca solo da terra". Area colpita approvata dall'utente dopo la prova |
| 2026-12-25 | Gameplay | Attacco in salto: sempre con J, uno per salto; ci si sposta ma non ci si gira durante il colpo; se si atterra prima che la lama sia uscita parte il primo colpo da terra | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Personaggi | Animazione dell'attacco in salto: `Assets/Sprites/Cavaliere_AttaccoSalto_Destra.png` e `_Sinistra.png`, 8 fotogrammi da 96x96, circa 0,36 secondi; spada caricata dietro la testa, giro completo davanti, lama che finisce bassa dietro | Versione 1 della quinta prova, scelta dall'utente. L'area colpita resta quella già approvata: non segue più di preciso la scia disegnata |
| 2026-12-25 | Personaggi | Animazioni dei tre colpi: `Assets/Sprites/Cavaliere_Attacco1/2/3_Destra.png` e `_Sinistra.png`, fotogrammi da 96x96. Fendente dall'alto, fendente dal basso, affondo; circa 0,7 secondi l'uno | Approvate dall'utente, che le ha volute più lente della prima versione (0,5 secondi) |
| 2026-12-25 | Arte | Sangue a particelle in Unity, quadratini da 1 a 3 pixel che seguono la direzione del colpo e restano a terra 4-7 secondi | Proposta di Claude, approvata dall'utente per la prova |
| 2026-12-25 | Gameplay | Abilità: capriola con tuffo, doppio salto, salto a muro | La capriola sostituisce lo scatto, scelta dell'utente. Dove più sotto si parla di scatto si intende la capriola |
| 2026-12-25 | Gameplay | Capriola: tasto K, 6 unità in 0,60 secondi, solo a terra, nei due versi | Scelta dell'utente, che ha confermato: niente capriola in aria |
| 2026-12-25 | Gameplay | Doppio salto: di nuovo barra spaziatrice in aria, uno per volta in aria, si ricarica toccando terra; vale anche cadendo da un bordo | Proposta di Claude, approvata dall'utente dopo la prova |
| 2026-12-25 | Gameplay | Il secondo salto è alto 2,5 unità (il primo 3): premuto nel punto più alto si arriva a 5,5 unità | Proposta di Claude, approvata dall'utente dopo la prova |
| 2026-12-25 | Gameplay | Il fendente in salto resta uno solo anche col doppio salto; il doppio salto si può fare durante il fendente senza interromperlo | Proposta di Claude, approvata dall'utente dopo la prova |
| 2026-12-25 | Gameplay | Salto a muro: ci si attacca spingendo contro il muro in aria; si resta fermi 0,25 secondi, poi si scivola accelerando fino a 2,5 unità al secondo | Idea dell'utente; valori proposti da Claude e approvati dopo la prova |
| 2026-12-25 | Gameplay | Salto a muro: barra spaziatrice per staccarsi, salto alto 3 unità verso il lato opposto; lo slancio continua finché non si preme una direzione | Proposta di Claude, approvata dall'utente dopo la prova |
| 2026-12-25 | Gameplay | Salto a muro: tenendo la direzione opposta per 0,15 secondi ci si lascia cadere | Proposta di Claude, approvata dall'utente dopo la prova |
| 2026-12-25 | Gameplay | Salto a muro: si può risalire anche un muro solo, tornandoci sopra dopo il salto | Proposta di Claude, approvata dall'utente dopo la prova |
| 2026-12-25 | Gameplay | Salto a muro: attaccandosi si ricaricano il doppio salto e il fendente in salto; da appesi non si attacca | Proposta di Claude, approvata dall'utente dopo la prova |
| 2026-12-25 | Personaggi | Il doppio salto usa la stessa animazione del salto, senza animazioni nuove | Scelta dell'utente dopo la prova |
| 2026-12-25 | Personaggi | Animazione della capriola: tuffo corto un po' alla Dark Souls, `Assets/Sprites/Cavaliere_Capriola_Destra.png` e `_Sinistra.png`, 15 fotogrammi da 96x96; la sinistra è la destra specchiata | Scelta dell'utente |
| 2026-12-25 | Personaggi | Animazione sul muro: `Assets/Sprites/Cavaliere_Muro_Destra.png` e `_Sinistra.png`, 9 fotogrammi da 64x64; corpo del salto con la mano al muro, ginocchio davanti piegato e stivale piccolo con la suola contro il muro, gamba dietro come nel salto, mantello che si solleva mentre scivola. Lo stacco dal muro usa l'animazione del salto | Scelta dell'utente alla quarta versione |
| 2026-12-25 | Personaggi | Animazione del danno subito: `Assets/Sprites/Cavaliere_Danno_Destra.png` e `_Sinistra.png`, 6 fotogrammi da 64x64, 0,3 secondi; busto all'indietro, una gamba che si alza per il contraccolpo, spada bassa; la sinistra è la destra specchiata | Versione 1, scelta dall'utente tra due |
| 2026-12-25 | Personaggi | Animazione della morte: `Assets/Sprites/Cavaliere_Morte_Destra.png` e `_Sinistra.png`, 12 fotogrammi da 96x96, circa 1,3 secondi; barcolla, crolla in ginocchio, resta lì un attimo e cade in avanti a faccia in giù, col mantello che si posa sulla schiena; la sinistra è la destra specchiata | Versione 1, scelta dall'utente tra tre |
| 2026-12-25 | Personaggi | Protagonista: un cavaliere in armatura con spada | Personaggio semplice |
| 2026-12-25 | Personaggi | Aspetto del protagonista: versione A2 della prova in Pixellab, `Riferimenti/cavaliere_A2.png` (armatura d'acciaio, elmo chiuso, mantello rosso), così com'è, alta 38 pixel | Scelta dell'utente; il mantello è il segno distintivo |
| 2026-12-25 | Personaggi | Animazioni del cavaliere: idle, camminata, attacco e salto, fatte con Pixellab una alla volta, verso destra e verso sinistra | Idea dell'utente |
| 2026-12-25 | Personaggi | Idle del cavaliere: `Assets/Sprites/Cavaliere_Idle_Destra.png` e `Cavaliere_Idle_Sinistra.png`, 11 fotogrammi da 64x64, ciclo di circa 1,65 secondi, mantello calmo e respiro | Approvata dall'utente |
| 2026-12-25 | Personaggi | Camminata del cavaliere: è una corsetta, `Assets/Sprites/Cavaliere_Corsetta_Destra.png` e `Cavaliere_Corsetta_Sinistra.png`, 11 fotogrammi da 64x64, ciclo di 0,66 secondi, mantello al vento | Scelta dell'utente: non vuole il personaggio troppo lento |
| 2026-12-25 | Personaggi | Salto del cavaliere: versione 1, col ginocchio alzato, `Assets/Sprites/Cavaliere_Salto_Destra.png` e `Cavaliere_Salto_Sinistra.png`, 18 fotogrammi da 64x64 (2 di stacco, 11 in aria, 5 di atterraggio); in aria il fotogramma segue la velocità verticale | Scelta dell'utente tra tre versioni |
| 2026-12-25 | Personaggi | Aspetto della guardia dei giardini: guardia 2, `Riferimenti/guardia_2.png` (elmo di ferro con cresta, viso coperto con occhi che brillano, imbottitura verde con cinghie incrociate, alabarda con ascia grande) | Scelta dell'utente tra quattro varianti di Claude |
| 2026-12-25 | Personaggi | Animazioni della guardia: `Assets/Sprites/Guardia_Idle/Camminata/Attacco/Danno/Morte.png`, fotogrammi da 96x96, verso destra; la sinistra si ottiene specchiando in Unity. Attacco: fendente dall'alto con affondo, circa 1,2 secondi; danno: sbalzata all'indietro con l'alabarda in mano davanti al petto | Approvate dall'utente, che ha fatto rifare attacco e danno |
| 2026-12-25 | Personaggi | Aspetto del nemico con lo scudo: variante 2, `Riferimenti/guardia_scudo_2.png` (elmo chiuso di ferro con occhi che brillano, imbottitura verde, grande scudo d'acciaio graffiato, mazza corta) | Scelta dell'utente tra quattro varianti di Claude |
| 2026-12-25 | Personaggi | Prime animazioni del nemico con lo scudo: `Assets/Sprites/GuardiaScudo_Idle.png` (8 fotogrammi, 1,2 secondi), `_Camminata.png` (10 fotogrammi, 1 secondo), `_ScudoAlzato.png` (9 fotogrammi, circa 0,6 secondi), fotogrammi da 96x96 verso destra; la sinistra si ottiene specchiando | Approvate dall'utente |
| 2026-12-25 | Personaggi | Altre animazioni del nemico con lo scudo: `Assets/Sprites/GuardiaScudo_Attacco.png` (13 fotogrammi, circa 1 secondo), `_Parata.png` (5, 0,3 secondi), `_Giro.png` (9, circa 1 secondo), `_Danno.png` (6, 0,4 secondi), `_Morte.png` (16, 1,4 secondi) | Approvate dall'utente |
| 2026-12-25 | Gameplay | Guardia: cammina avanti e indietro; se vede il cavaliere si avvicina, alza l'alabarda per circa mezzo secondo e colpisce, togliendo una tacca; muore dopo 3 colpi di spada | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Arte | La A2 è il riferimento di stile per tutto il resto della grafica | Scelta dell'utente |
| 2026-12-25 | Storia | Demo: un cavaliere entra in un castello per salvare una principessa | Classico e semplice, per testare |
| 2026-12-25 | Personaggi | Demo: il nemico da sconfiggere è il re cavaliere malvagio | Classico e semplice, per testare |
| 2026-12-25 | Mondo | Demo: una zona divisa in 3 micro aree, nell'ordine giardini, castello, torre |  |
| 2026-12-25 | Gameplay | Demo, giardini: guardia che cammina avanti e indietro; si ottiene lo scatto, che fa superare il fossato ed entrare nel castello | Proposta di Claude, approvata dall'utente. Il modo di superare il fossato non vale più: vale la riga sul ponte qui sotto |
| 2026-12-25 | Gameplay | Demo, giardini: davanti al ponte c'è un nemico con lo scudo; per sconfiggerlo serve la capriola, che lo sorpassa, e non si può superare saltandolo. Una volta sconfitto si aziona una leva che abbassa il ponte e si entra nel castello | Idea dell'utente |
| 2026-12-25 | Gameplay | Nemico con lo scudo: para tutti i colpi frontali e si gira lentamente; dopo la capriola si ha circa un secondo per colpirlo alle spalle | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Nemico con lo scudo: se si prova a saltarlo col salto normale alza lo scudo e respinge indietro il cavaliere; col doppio salto invece si può superare | Scelta dell'utente: il nemico compare prima che si abbia il doppio salto, più avanti sarà più facile affrontarlo. Sostituisce "respinge anche col doppio salto" |
| 2026-12-25 | Gameplay | Nemico con lo scudo, attacco: alza la mazza per circa mezzo secondo e colpisce dall'alto, togliendo una tacca; lo scudo resta davanti mentre colpisce | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Nemico con lo scudo: muore dopo 3 colpi alle spalle; dopo ogni colpo si rigira, quindi serve più di una capriola | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | La leva sta dietro il nemico e resta bloccata finché non è sconfitto | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Demo, castello: guardia con scudo, da aggirare con lo scatto; si ottiene il salto a muro, che fa risalire il pozzo verso la torre | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Demo, torre: gargoyle volante; si ottiene il doppio salto, che fa raggiungere la cima e il re | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Una specie di metroidvania molto semplice | Idea dell'utente |
| 2026-12-25 | Gameplay | Visuale laterale, combattimento in tempo reale | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Arte | Pixel art | Idea dell'utente |
| 2026-12-25 | Gameplay | Mappa fissa fatta a mano, non casuale | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Alla morte si ricomincia dall'inizio della micro area | Idea dell'utente |
| 2026-12-25 | Gameplay | Morte: resta a terra 1 secondo, poi ricomincia dal punto di partenza con la vita piena; se muore in aria prima cade a terra e poi parte l'animazione | Proposta di Claude, approvata dall'utente. Per ora il punto di partenza è quello della scena di prova, poi sarà l'inizio della micro area |
| 2026-12-25 | Gameplay | C'è un teletrasporto | Idea dell'utente: rende più facile tornare a cercare i segreti |
| 2026-12-25 | Arte | Demo, atmosfere: giardini al tramonto, castello con torce, torre di notte col vento | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Demo: 2-3 segreti nei giardini e nel castello, raggiungibili con le abilità successive, e una scorciatoia dalla torre ai giardini | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Demo: in ogni segreto un piccolo combattimento per guadagnare un cuore di vita in più | Idea dell'utente |
| 2026-12-25 | Gameplay | Vita del cavaliere mostrata con una barra a tacche: ogni colpo normale toglie una tacca, il cuore in più dei segreti ne aggiunge una | Idea dell'utente (barra della vita); forma a tacche scelta dall'utente tra tre proposte di Claude |
| 2026-12-25 | Gameplay | Il cavaliere parte con 3 tacche di vita: muore al terzo colpo | Proposta di Claude, scelta dall'utente |
| 2026-12-25 | Arte | Aspetto della barra della vita: riquadro con l'elmo del cavaliere e tacche rosse, in alto a sinistra, `Assets/Sprites/BarraVita_*.png`; la tacca persa lampeggia di bianco e si svuota, l'ultima rimasta pulsa | Scelta dell'utente tra due versioni di Claude (l'altra aveva un cuore) |
| 2026-12-25 | Gameplay | Il manichino non fa danni a contatto | Richiesta dell'utente; sostituisce la scelta precedente "toccando il manichino il cavaliere perde una tacca di vita" |
| 2026-12-25 | Gameplay | Toccando una guardia viva il cavaliere perde una tacca di vita | Richiesta dell'utente |
| 2026-12-25 | Gameplay | Area di prova corta: manichino, spuntoni da saltare e 2 guardie | Richiesta dell'utente: quella grande era troppo grande |
| 2026-12-25 | Gameplay | Colpo subito: spinta indietro di 1,5 unità, 0,3 secondi senza controllo, poi lampeggia; in tutto 1 secondo in cui non può essere ferito | Proposta di Claude, scelta dall'utente |
| 2026-12-25 | Gameplay | Durante la capriola non si subiscono danni e si attraversano i nemici | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Demo, re cavaliere in due fasi: prima fendenti lenti e carica; a metà vita anche salti e un'onda a terra da evitare col doppio salto | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Demo: circa 3 stanze per area più quella del boss, 10-15 minuti di gioco (stima a occhio) | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Giardini in 3 stanze, da sinistra a destra: ingresso (gradini, siepe da saltare, una guardia, in alto un segreto che si vede ma non si raggiunge ancora), cortile della fontana (due guardie, spuntoni, piattaforme su due altezze, in fondo la capriola), ponte del castello (nemico con lo scudo, leva, ponte, posto per la scorciatoia dalla torre) | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Nei giardini il cavaliere parte senza capriola, doppio salto e salto a muro: le abilità si sbloccano giocando | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Dopo aver ottenuto la capriola c'è un passaggio basso che si supera solo con quella: rotolando si passa sotto gli ostacoli | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Progetto | Giardini: prima la versione grezza giocabile in una scena a parte (`Assets/Scenes/Giardini.unity`), poi le prove dell'utente, poi la grafica | Proposta di Claude, approvata dall'utente |
| 2026-12-25 | Gameplay | Leva: si aziona colpendola con la spada (J), senza un tasto nuovo; finché il nemico con lo scudo è vivo trema e basta | Proposta di Claude, approvata dall'utente dopo la prova |
| 2026-12-25 | Gameplay | Dopo la morte la capriola ottenuta resta e il ponte abbassato resta giù; i nemici invece tornano | Proposta di Claude, approvata dall'utente dopo la prova |
| 2026-12-25 | Gameplay | Cadere nel fossato del ponte non fa danni: si risale da un gradino | Proposta di Claude, approvata dall'utente dopo la prova |
| 2026-12-25 | Gameplay | Giardini, dopo il primo sottopassaggio: viale tranquillo, una guardia con l'alabarda, un secondo passaggio basso sotto una siepe, uno spiazzo vuoto e solo dopo il nemico con lo scudo (circa 35 unità in più) | Richiesta dell'utente di far arrivare più tardi il nemico con lo scudo; disposizione proposta da Claude e approvata |
| 2026-12-25 | Arte | Giardini: erba, siepi, alberi, fiori, fontana e sfondo al tramonto fatti con Pixellab; nello sfondo non c'è il castello in lontananza | Richiesta dell'utente: al castello ci si sta andando ora |
| 2026-12-26 | Arte | Sfondo dei giardini: `Riferimenti/giardini_sfondo.png`, 512x216 (cielo dorato con nuvole, sole basso, alberi tondi, ciliegi, siepi e fiori). Da dividere in livelli che scorrono; sfondo più basso per nascondere i gradini d'erba, cielo quasi fermo per non vedere due soli | Seconda versione, approvata dall'utente. Inserito in Unity il 2026-12-26 come immagine unica quasi ferma, non ancora diviso in livelli |
| 2026-12-26 | Arte | Terreno dei giardini: `Riferimenti/giardini_terreno.png`, 16 tessere da 16x16 nello stesso ordine di `Pavimento_Castello.png`, terra scura con erba dal verde smorzato. Anteprima in `Riferimenti/giardini_anteprima.png` | Approvato dall'utente. Inserito in Unity il 2026-12-26 |
| 2026-12-26 | Progetto | Grafica dei giardini, passi rimasti: dividere lo sfondo in livelli (75 token), poi alberi, siepi, fiori, fontana, ponte, leva e oggetto della capriola (circa 100). Tetto di 300 token in tutto, 45 già usati | Stima di Claude, approvata dall'utente, che ha chiesto di fermarsi qui per ora |
| 2026-12-26 | Arte | Nei giardini gli spuntoni sono rovi: `Assets/Sprites/Giardini_Rovi.png` e `_RoviCorti.png`, con una parete di terra scura dietro | Richiesta dell'utente; disegno e parete di Claude |
| 2026-12-26 | Arte | Oggetto che dà la capriola: medaglione dorato a spirale, `Assets/Sprites/Giardini_Medaglione.png` | Proposta di Claude, approvata dall'utente |
| 2026-12-26 | Arte | Siepi, ponte, acqua, alberi, fiori, lampione e panchina dei giardini: `Assets/Sprites/Giardini_*.png`, inseriti in Unity | Proposta di Claude; l'utente ha fatto rifare solo fontana e leva |
| 2026-12-26 | Arte | Fontana e leva dei giardini: fontana A a vasca liscia (`Assets/Sprites/Giardini_Fontana.png`) e leva B col pomello rosso (`Giardini_LevaBase.png` e `_LevaManico.png`), inserite in Unity. Scelte in `Riferimenti/giardini_fontana_leva.png` | Seconda versione, approvata dall'utente: la prima fontana sembrava volare, la prima leva era troppo complicata |
| 2026-12-26 | Progetto | Grafica dei giardini, a che punto siamo: usati 95 token su 300; resta da dividere lo sfondo in livelli (75 token) | Aggiorna la stima precedente |
| 2026-12-26 | Arte | Sfondo dei giardini diviso in 4 livelli che scorrono, profondità media: cielo fermo, lontano 0,08, medio 0,2, vicino 0,4 del movimento della telecamera; `Assets/Sprites/Giardini_Sfondo_Cielo/Lontano/Medio/Vicino.png`. Anteprima in `Riferimenti/giardini_sfondo_anteprima.html` | Proposta di Claude, approvata dall'utente. Inserito in Unity il 2026-12-26, sostituisce l'immagine unica |
| 2026-12-26 | Progetto | Grafica dei giardini completa: usati 170 token su 300 | Aggiorna la riga precedente |
| 2026-12-26 | Arte | Inquadratura: resta quella provata nei giardini, alta 15 unità (240 pixel, circa 427x240 in 16:9) | Approvata dall'utente dopo la prova |
| 2026-12-26 | Gameplay | Nemico con lo scudo, valori: avanza a 1,2 unità al secondo fino a 4 unità dal suo posto; respinge chi salta di 2,5 unità senza togliere vita; toccarlo toglie una tacca come per le guardie; dopo la capriola si gira in 1-1,5 secondi; ferito, si rigira in fretta e fino ad allora non prende altri colpi | Proposta di Claude, approvata dall'utente dopo la prova |
| 2026-12-26 | Arte | I gradini d'erba dello sfondo che si vedono quando il cavaliere è in alto vanno bene così | Confermato dall'utente dopo la prova |
| 2026-12-26 | Gameplay | Cane da guardia nei giardini: più veloce del cavaliere (6,5 unità al secondo contro 5,5); quando è vicino si accuccia e ringhia per circa mezzo secondo, poi salta addosso per circa 4 unità e toglie una tacca; si schiva con la capriola o saltandolo; dopo il balzo scivola e resta scoperto per quasi un secondo; muore dopo 2 colpi; toccarlo toglie una tacca come per le guardie | Idea dell'utente; comportamento proposto da Claude e approvato, valori da provare |
| 2026-12-26 | Gameplay | Giardini più lunghi di circa 45 unità, tra la siepe da passare rotolando e il nemico con lo scudo: prima un cane da solo, poi rovi e piattaforme su due altezze, poi un cane insieme a una guardia, infine lo spiazzo tranquillo che c'è già. Fa parte del viale: le stanze restano 3 | Idea dell'utente; disposizione proposta da Claude e approvata |
| 2026-12-26 | Personaggi | Prime animazioni del cane da guardia, molto arrabbiato: `Assets/Sprites/Cane_Idle.png` (12 fotogrammi, 1,2 secondi: ringhia a denti scoperti con la testa bassa) e `Cane_Corsa.png` (9 fotogrammi, 0,45 secondi: galoppo), fotogrammi da 64x64 verso destra; la sinistra si ottiene specchiando in Unity. Anteprima in `Riferimenti/cane_animazioni/anteprima.html` | Approvate dall'utente. Inserite in Unity il 2026-12-26 come sprite, animazioni e controller; il cane è nei giardini dal 2026-12-26. Usati 34 token su 120 |
| 2026-12-26 | Personaggi | Animazioni delle azioni del cane da guardia: `Assets/Sprites/Cane_Ringhio.png` (8 fotogrammi, 0,5 secondi), `Cane_Balzo.png` (7, 0,4), `Cane_Scivolata.png` (13, 0,9), `Cane_Danno.png` (7, 0,45), `Cane_Morte.png` (11, 0,9; poi resta a terra 0,9 secondi e svanisce in 0,5), fotogrammi da 64x64 verso destra; la sinistra si ottiene specchiando. Anteprima in `Riferimenti/cane_animazioni/anteprima_azioni.html` | Approvate dall'utente. Inserite in Unity il 2026-12-26 al posto delle pose provvisorie. Usati 16 token, 50 su 120 in tutto |
| 2026-12-26 | Gameplay | Passando dai giardini al castello la vita resta invariata: le tacche perse restano perse | Scelta dell'utente; Claude proponeva la vita piena. In Unity dal 2026-12-26: si passa entrando nel portone, restano anche le abilità; se si muore nel castello si riparte dal suo ingresso con la vita piena, come già deciso |
| 2026-12-27 | Arte | Ponte levatoio e leva, variante B: ponte di legno con fasce e trave di ferro, catena dalla punta del ponte a una carrucola sul muro del castello; leva grande circa il doppio con anelli dorati e pomello rosso, freccia dorata sopra quando si può azionare. `Assets/Sprites/Giardini_Ponte/Catena/Carrucola/LevaBase/LevaManico/Freccia.png`, anteprima in `Riferimenti/ponte_leva/anteprima_B.gif` | Scelta dell'utente tra due varianti di Claude; sostituisce la leva B del 2026-12-26. In Unity dal 2026-12-27, con ciliegio e papaveri vicini spostati per far vedere la leva. Nessun token usato |
| 2026-12-26 | Personaggi | Aspetto del cane da guardia: `Riferimenti/cane.png`, mastino alto 30 pixel, muso scuro, collare di ferro, imbottitura verde con un piccolo stemma d'acciaio | Variante C2 scelta dall'utente, ripulita da Claude. Approvato dall'utente il 2026-12-27 dopo la prova |
| 2026-12-26 | Gameplay | Giardini allungati di 45 unità: cane da solo (x 135); gradino, due fosse di rovi con un'isola sicura in mezzo e piattaforme a 4 e 6 unità, quella alta permette di saltare l'isola; siepe bassa come riparo, poi guardia e cane insieme (x 171 e 175); spiazzo e nemico con lo scudo (x 187) | Proposta di Claude, sulla disposizione già decisa. Approvato dall'utente il 2026-12-27 dopo la prova |
| 2026-12-26 | Gameplay | Cane, valori aggiunti: vede a 10 unità, si allontana al massimo 9 unità dal suo posto, ringhia da 4,5 unità, balzo di 0,4 secondi, scoperto per 0,9 secondi; se morde rimbalza indietro, così non toglie subito una seconda tacca; se il cavaliere è troppo in alto lo aspetta sotto | Proposta di Claude. Approvato dall'utente il 2026-12-27 dopo la prova |
| 2026-12-27 | Gameplay | Mini tutorial nei giardini, in basso al centro, col tasto disegnato: A D muoviti, Spazio salta, J attacca, K capriola (dopo averla trovata), J colpisci la leva (quando si può azionare). Compaiono dove servono e spariscono andando avanti | Idea dell'utente; testi e posti proposti da Claude. Approvato dall'utente il 2026-12-27 dopo la prova |
| 2026-12-27 | Gameplay | Segreto dei giardini: dalla sporgenza in alto all'inizio si entra in una grotta nascosta nel muro di terra; si deve poter raggiungere già col salto a muro. Una volta entrati le radici chiudono l'uscita e compaiono nemici che circondano il cavaliere, un misto di tutti quelli dei giardini (guardia, cane, nemico con lo scudo). Alla fine un cuore: una tacca in più per sempre e vita piena. Se si muore si rifà il combattimento; preso il cuore, la grotta resta aperta e vuota | Proposta di Claude, approvata dall'utente, che ha voluto il combattimento più complicato, coi nemici tutti intorno. Numero e ordine dei nemici decisi il 2026-12-28. L'ingresso in alto col salto a muro non vale più: vale la riga del 2026-12-28 sul gradino. In Unity dal 2026-12-28, approvato dopo la prova |
| 2026-12-27 | Gameplay | Teletrasporto: un braciere di pietra per micro area, vicino all'inizio. Si accende colpendolo con J, fiamma azzurra; colpendone uno acceso si apre l'elenco delle zone già accese, si sceglie con W, S e Invio. Teletrasportandosi i nemici tornano e la vita si riempie. Non cambia il punto in cui si riparte dopo la morte | Proposta di Claude, approvata dall'utente, che ha voluto che curi. Il gioco deve ricordare ponte abbassato, bracieri accesi e cuori presi. In Unity dal 2026-12-28, approvato dopo la prova; dal 2026-12-28 ricorda anche i cuori presi |
| 2026-12-27 | Arte | Ingresso del castello, variante A di fronte: corpo di guardia con due torri, grande arco a punta con la grata alzata, due torce e due stendardi verdi con l'elmo; dentro l'arco il buio con luce calda. Davanti all'arco il cavaliere entra da solo e sparisce nel buio, lo schermo sfuma al nero, compare "Il castello" e si passa alla scena del castello. `Assets/Sprites/Giardini_IngressoCastello.png`, anteprima in `Riferimenti/ingresso_castello/anteprima.html` | Scelta dell'utente tra due varianti di Claude. In Unity dal 2026-12-27, approvato dopo la prova il 2026-12-28. Nessun token usato |
| 2026-12-27 | Gameplay | All'inizio della partita, premendo Gioca, compare la scritta "I giardini" sullo schermo nero, come quando si entra nel castello. Non compare ripartendo dopo la morte | Richiesta dell'utente; il "dopo la morte" è una scelta di Claude. In Unity dal 2026-12-27, provato con comandi automatici |
| 2026-12-28 | Arte | Braciere del teletrasporto, variante B: basso, a coppa liscia di pietra, base piatta a gradini, fiamma azzurra. `Assets/Sprites/Braciere.png`, 17 fotogrammi da 48x80 (9 di accensione, 8 di fiamma); anteprima in `Design/Riferimenti/braciere/anteprima.gif` | Scelta dell'utente tra due varianti di Claude fatte con Pixellab; base ridisegnata da Claude perché all'utente sembrava volare. In Unity dal 2026-12-28. Usati 14 token, ne restano 1421 |
| 2026-12-28 | Gameplay | Le guardie con l'alabarda si fermano a circa 4,5 unità da una fossa, anche mentre inseguono: chi salta i rovi ha sempre lo spazio per atterrare | Richiesta dell'utente: la seconda guardia dei giardini bloccava il salto dei rovi; distanza scelta da Claude. Approvato dall'utente il 2026-12-28 dopo la prova |
| 2026-12-28 | Gameplay | Segreto dei giardini, tre ondate: due cani, uno per lato; due guardie, una per lato; nemico con lo scudo davanti e un cane alle spalle. Ogni ondata parte quando è battuta la precedente | Proposta di Claude, approvata dall'utente |
| 2026-12-28 | Gameplay | Segreto dei giardini, ingresso: al posto della sporgenza in alto c'è un gradino, e per entrare nella grotta serve la capriola, non il doppio salto o il salto a muro | Richiesta dell'utente; sostituisce "in alto un segreto che si vede ma non si raggiunge ancora" (2026-12-25) e "raggiungibile già col salto a muro" (2026-12-27) |
| 2026-12-28 | Gameplay | Giardini chiusi in alto da un blocco invisibile a 20 unità, il bordo dell'inquadratura: con doppio salto e salto a muro non si scavalcano più i muri | Proposta di Claude, approvata dall'utente. Provato con comandi automatici sul muro iniziale e su quello del passaggio basso |
| 2026-12-28 | Arte | Segreto dei giardini, nuova grafica da vera grotta: roccia grigia con muschio che sfuma nel buio, parete di fondo a più profondità, soffitto irregolare con stalattiti, funghi azzurri che fanno luce, gocce d'acqua. Soffitto alzato di 2 unità, un masso a sinistra alto 2 e tre piattaforme larghe 4: due a 4 unità dal pavimento e una centrale a 6, raggiungibili dal masso col solo salto; il cuore compare su quella centrale. `Assets/Sprites/Giardini_Grotta*.png`, anteprima in `Riferimenti/grotta/anteprima.gif` | Idea dell'utente (sembri una grotta, qualche piattaforma); disegno, disposizione e cuore al centro proposti da Claude e approvati. Sostituisce la grafica provvisoria, tranne cuore, radici e mucchio di terra. In Unity dal 2026-12-28, approvato dopo la prova. Usati 6 token, ne restano 1415 |
| 2026-12-27 | Progetto | Menu iniziale (scena `Assets/Scenes/Menu.unity`: Gioca, Comandi, Esci) e pausa con Esc (Riprendi, Comandi, Menu iniziale). Si usano col mouse o con W, S e Invio. Tornando al menu iniziale la partita ricomincia da capo: non c'è ancora un salvataggio. Aspetto e carattere provvisori | Idea dell'utente; voci e aspetto proposti da Claude. Approvato dall'utente il 2026-12-28 dopo la prova |
| 2026-12-28 | Gameplay | Teletrasporto, dettagli: braciere a x 7,5 nei giardini e a x 1 nel castello; l'elenco ferma il gioco, segna la zona in cui si è e ha la voce "Resta qui" (anche Esc); scegliendo la zona in cui si è già ci si cura e i nemici tornano lo stesso; colpi di fila non aprono l'elenco subito dopo l'accensione; accendere non cura; suggerimenti "J Colpisci il braciere" e "J Vai in un'altra zona". Tutto si azzera con una nuova partita | Proposta di Claude. Approvato dall'utente il 2026-12-28 dopo la prova |
| 2026-12-28 | Gameplay | Segreto dei giardini, dettagli: gradino alto 2 unità, passaggio basso lungo 4 e arena larga 24 dietro il muro iniziale; da fuori si vede solo l'imbocco del passaggio, con qualche radice che pende, il resto è nascosto da un muro finto che svanisce entrando; il combattimento parte a metà arena; la terra trema 1 secondo dove spuntano i nemici, uno per lato e mai a meno di 5 unità al momento dell'avviso; 1 secondo di respiro tra le ondate; in grotta i nemici vedono e inseguono per tutta l'arena; le radici si aprono preso il cuore | Proposta di Claude. Approvato dall'utente il 2026-12-28 dopo la prova |
| 2026-12-28 | Arte | Segreto dei giardini, grafica definitiva di cuore, radici, radici che pendono e mucchio di terra, disegnati da Claude (`Giardini_Cuore/Radici/RadiciPendenti/Zolla.png`) | Proposta di Claude. Approvato dall'utente il 2026-12-28 dopo la prova: restano così. Nessun token usato |
| 2026-12-28 | Progetto | Giardini completati: percorso, nemici, segreto, teletrasporto e grafica. Restano per più avanti la scorciatoia dalla torre, quando la torre ci sarà, e musica e suoni | Confermato dall'utente dopo la prova |
| 2026-12-28 | Gameplay | Castello, tre nemici nuovi: balestriere, armatura vuota e carceriere. Per ora solo segnati: non si disegnano né si programmano finché l'utente non lo chiede | Proposte di Claude, scelte dall'utente |
| 2026-12-28 | Gameplay | Balestriere: sta lontano, spesso oltre una fossa o in alto; mira per circa mezzo secondo e tira un dardo dritto, da saltare o da passare con la capriola; muore dopo 2 colpi | Proposta di Claude, approvata dall'utente; valori da provare |
| 2026-12-28 | Gameplay | Armatura vuota: sembra una decorazione, si sveglia quando ci si passa accanto; spadone lento e largo; dopo 3 colpi cade a pezzi e dopo circa 3 secondi si ricompone, a meno di colpirla ancora mentre è a terra | Proposta di Claude, approvata dall'utente; valori da provare |
| 2026-12-28 | Gameplay | Carceriere, solo nelle prigioni: fa girare una catena rasoterra che arriva lontano, da saltare; tra un giro e l'altro è scoperto | Proposta di Claude, approvata dall'utente; valori da provare |

## Scartate

Per non riproporle.

| Data | Area | Idea | Motivo |
|---|---|---|---|
| 2026-12-25 | Gameplay | Capriola (o scatto) in aria | L'utente non vuole che si possa usare in aria |
| 2026-12-25 | Personaggi | Animazione apposta per il doppio salto (colpo di mantello con sbuffo sotto i piedi) | All'utente piace con l'animazione del salto |
| 2026-12-25 | Personaggi | Prima versione dell'animazione sul muro (posa ridisegnata da Pixellab, braccio alzato) | All'utente non piace: cambia troppo il personaggio |
| 2026-12-25 | Personaggi | Terza versione dell'animazione sul muro (gamba davanti tesa verso il muro) | All'utente non piace: il piede è troppo grande e sembra deformato |
| 2026-12-25 | Arte | Prima versione dello sfondo dei giardini (cipressi, siepi ad arco scure, tramonto viola) | L'utente l'ha fatta rifare |
| 2026-12-28 | Gameplay | Pipistrelli come nemici del castello | L'utente ha scelto gli altri tre nemici proposti |
