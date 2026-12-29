# Idee: nemici e oggetti

Nemici, boss, armi, potenziamenti.

Formato: `## AAAA-MM-GG: titolo`, poi l'idea. Lo stato di ogni scelta è in `../INFO_GIOCO.md`.

## 2026-12-25: nemico a guardia del ponte

Per superare il ponte, magari un nemico a guardia che senza la capriola non può essere sconfitto.

Deciso così: devi sconfiggere un nemico con uno scudo; per farlo ti serve la capriola che lo sorpassa, non puoi passarlo saltandolo. Una volta sconfitto puoi azionare una leva per abbassare il ponte ed entrare nel castello.

## 2026-12-25: primo nemico

Pensiamo a generare un nemico adesso. Dopo averlo generato, metterne 2 o 3 nell'area di prova, più avanti del manichino (vedi `gameplay.md`).

Tra le quattro guardie disegnate: la 2, elmo con cresta e ascia grande.

Dopo aver visto le animazioni: rifare l'attacco e la presa di danno. Nell'attacco l'alabarda non va bene, è storta e strana; quando prende danno si muove a malapena.

Del danno rifatto, versione 1 (sbalzato all'indietro): l'alabarda fa molto strano, si bugga dietro; rifarla.

Con il danno rifatto va bene: inserire le tre guardie nell'area di prova, con le animazioni e il comportamento proposti.

## 2026-12-25: aspetto del nemico con lo scudo

Tra le quattro varianti disegnate: la 2 mi piace (elmo chiuso e scudo d'acciaio).

## 2026-12-25: il nemico con lo scudo e il doppio salto

Il nemico con lo scudo comparirà prima che il player abbia il doppio salto, quindi va bene se all'inizio lo blocca alzando lo scudo quando salta. Successivamente sarà più facile affrontarlo e si potrà superare col doppio salto.

## 2026-12-26: rovi al posto degli spuntoni

Nei giardini gli spuntoni devono diventare dei rovi: è più naturale.

## 2026-12-26: fontana, leva e medaglione

Il medaglione va bene. La fontana va rifatta, sembra che voli. Anche la leva va rifatta, più semplice.

## 2026-12-26: cane da guardia

Nei giardini, magari aggiungere un nemico in più: un cane da guardia.

Tra i quattro mastini disegnati, a due misure: C2 (quello alto 30 pixel), con lo stemma piccolo.

Animazioni: generare la posa idle e la corsa del mastino; lo voglio molto arrabbiato.

Generare tutto quello che serve per il mastino.

## 2026-12-27: ponte levatoio e leva più visibile

Voglio il design del ponte levatoio, e che la leva sia più visibile.

Tra le due varianti: la B, ponte con trave di ferro e leva con anelli dorati.

## 2026-12-28: nuovi nemici nel castello

Dopo aver allungato il castello, iniziare ad aggiungere almeno altri 2 nemici.

Proposta di Claude:

- Balestriere: sta lontano, spesso oltre una fossa o in alto. Mira per circa mezzo secondo e tira un dardo dritto, da saltare o da passare con la capriola. Muore dopo 2 colpi, da vicino è debole.
- Armatura vuota: sembra una decorazione, si sveglia quando ci si passa accanto. Spadone lento e largo. Dopo 3 colpi cade a pezzi e dopo circa 3 secondi si ricompone, a meno di colpirla ancora mentre è a terra.
- Carceriere (solo prigioni): fa girare una catena rasoterra che arriva lontano, da saltare; tra un giro e l'altro è scoperto.
- Pipistrelli: in piccoli gruppi, scendono dal soffitto e muoiono con un colpo. Rischiano di somigliare al gargoyle volante della torre.

Tra i quattro: mi piacciono tutti e 3 tranne il pipistrello; segnarli ma non farli ancora.

## 2026-12-28: modelli dei nemici nuovi

Iniziare a generare i modelli per tutti i nemici nuovi e mostrarli.

Tra le quattro varianti di ognuno: balestriere B, armatura C, carceriere D.

Iniziare dal balestriere: generare tutte le sue animazioni e mostrarle in movimento, senza toccare Unity.

Delle animazioni del balestriere: ricreare la ricarica, il resto va benone.

Tra le due ricariche rifatte: balestra alla vita, versione 1.

Dopo il balestriere: andare avanti con le animazioni dell'armatura vuota.

Delle animazioni dell'armatura vuota: vanno bene tutte.

Dopo l'armatura vuota: adesso pensare al carceriere.

Delle animazioni del carceriere: vanno bene tutte, compresa la frustata in avanti; Unity resta com'è.

Dopo le animazioni di tutti e tre: ora pensare ad aggiungerli tutti sulla mappa e a testare se vanno bene.

Dopo la prova: è tutto perfetto tranne un piccolo salto prima del secondo carceriere, si sbatte troppo facilmente la testa sul soffitto e viene difficile superare le spine; sistemarlo.

## 2026-12-29: gargoyle e altri due nemici

Preparare il gargoyle e altri 2 nemici, con consigli.

Proposta di Claude, per la torre:

- Campanaro (campanile): gobbo grosso con un martello da campana. Lo alza per circa 0,8 secondi e batte a terra: un'onda bassa parte dai due lati e si salta col salto normale. Il martello resta incastrato e lui scoperto per circa un secondo. Muore dopo 4 colpi. Prepara all'onda del re, che è più alta e chiede il doppio salto.
- Lanterniere (scala crollata e campanile): magro, incappucciato, con lanterne a olio appese a un bastone. Le tira ad arco, anche verso il basso; dove cadono il fuoco resta circa 2 secondi. Muore dopo 2 colpi. Obbliga a spostarsi mentre si sale, a differenza del balestriere che tira dritto.
- Di riserva, picchiere del re: tiene la picca verso l'alto e colpisce chi prova a scavalcarlo col doppio salto. Somiglia un po' alla guardia con lo scudo.

Tra le quattro varianti del gargoyle: la D, corna all'indietro; animarla. Campanaro e lanterniere restano da approvare.

Delle animazioni del gargoyle: decollo, volo e danno sono orrende, rifarle.

Delle animazioni rifatte: sì, metterlo in Unity.

Dopo averli visti in Unity: i gargoyle sono generalmente troppo grossi, farli molto più piccoli per comodità.

Tra le due misure più piccole: la B, metà di adesso (30 pixel).
