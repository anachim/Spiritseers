# Spiritseers: Rise of the Tribes

Documento di design. Ultimo aggiornamento: 28 dicembre 2026.

RTS in cui ogni tribù è guidata da uno **Spiritseer**, che unisce lo sciamano di *Populous: The
Beginning* e il thinker di *Kainga*. Incontra gli spiriti, ne riceve visioni e decide se
**insegnarle** alla tribù (tecnologia) o **legarle** a sé (incantesimo).

**Come leggere il documento**

- **[P]** fa parte del prototipo. **[G]** arriva con il gioco completo.
- **[?]** è una scelta mai confermata esplicitamente: vale finché non la cambiamo.
- Tutti i **numeri** sono valori di partenza da provare, non decisioni.

## 1. Principi

Quando una regola nuova è in dubbio, si controlla contro questi cinque punti.

1. **Rallentare sì, bloccare mai.** Barriere, scelte sbagliate e sconfitte parziali costano tempo e
   risorse, mai la possibilità di giocare.
2. **La fortuna del seed non decide la partita.** Tutto ciò che serve è garantito a tutti.
3. **Lo Spiritseer è in un posto solo.** Se esplora non difende, se combatte non medita.
4. **Base semplice, varietà dagli spiriti.** La complessità arriva poco alla volta.
5. **Una regola sola per molti casi.** Se una meccanica richiede eccezioni, va semplificata.

## 2. Lo Spiritseer [P]

- È unico per tribù e si controlla direttamente.
- Visita i luoghi sacri, medita al santuario del villaggio, sceglie le visioni, lancia incantesimi.
- È fragile: resta fermo mentre lancia.

### Successione

- Alla morte parte un'attesa di 30 secondi, che cresce a ogni morte fino a 90.
- Il giocatore sceglie **in quale casa** si risveglia il successore. Non c'è un punto fisso, quindi
  non esiste lo spawn kill.
- Il successore eredita Armonia, rami e scelte: appartengono alla tribù.
- La morte costa un po' di Armonia e le visioni non ancora scelte. [?]
- Senza Spiritseer non si vede l'Armonia, non si medita e non si lanciano incantesimi. In quel
  periodo **non si perdono livelli**.

## 3. Spiriti e visioni

### Patrono [P]

Si sceglie nella lobby ed è il primo spirito della tribù. Non esistono popoli con bonus propri: a
distinguere le tribù sono il patrono e gli spiriti incontrati. Più giocatori possono avere lo stesso
patrono.

Vicino alla partenza c'è un piccolo elemento legato al patrono (un'altura per l'Orso, una sorgente
per la Lontra). Nessuna visione di primo livello deve richiedere un terreno particolare.

### Uno spirito, tanti luoghi [P]

Lo spirito è uno, i luoghi sacri sono porte verso di lui. **I luoghi si visitano, non si abitano:** una
tribù può giocare con una sola base.

1. Lo Spiritseer medita sul luogo **una volta sola**, circa 30 secondi.
2. Il ramo dello spirito si apre per sempre, e lo spirito compare nel **santuario del villaggio**.
3. Meditazione, preghiere, offerte, visioni e riti avvengono tutti lì, per ogni spirito.

Il santuario del villaggio esiste dall'inizio con il patrono e, se distrutto, si può ricostruire.

**Totem.** Dopo la visita, sul luogo resta il totem della tribù, che accelera Armonia e mana. Non
richiede edifici, lavoratori o rifornimenti. Il nemico lo sostituisce portando lì il suo Spiritseer.
Chi lo perde perde **solo il bonus**: ramo, visioni e Armonia restano.

Tutti possono visitare lo stesso luogo e aprire il ramo, ma il totem è di una tribù alla volta. Un
secondo luogo dello stesso spirito **non dà un secondo ramo**, solo un altro totem.

| Totem | Velocità |
|---|---|
| 0 | 100% |
| 1 | 150% |
| 2 | 175% |
| 3 | 185% |

Per l'Armonia contano i totem dello stesso spirito, per il mana contano tutti.

Restare in base ed espandersi sono **due strategie valide**: la prima è più lenta ma sicura e arriva
alle stesse visioni, la seconda accelera ma espone lo Spiritseer.

### Armonia [P]

Funziona allo stesso modo per ogni spirito.

- **Sale** con la meditazione dello Spiritseer, le preghiere e le offerte al santuario del villaggio.
- **Scende** se si abusa degli incantesimi di quello spirito, se muore lo Spiritseer o se il santuario
  del villaggio viene danneggiato.
- **Ha un massimo**: più totem fanno arrivare prima, non più in alto.
- Prima di perdere un livello c'è sempre un **preavviso**.

Se si perde un livello:

- gli incantesimi di quel livello si bloccano
- ciò che è già costruito continua a funzionare, ma non se ne può costruire altro
- risalendo tornano **le stesse scelte**, senza riscegliere

### Visioni

Ogni livello di Armonia propone **3 visioni, una per categoria** (economia, guerra, movimento). Se ne
prende una e se ne sceglie il volto. **Ogni visione compare una volta sola.**

| | Livelli | Visioni per spirito | Prese | Effetti per spirito |
|---|---|---|---|---|
| **[P]** | 2 | 6 | 2 | 12 |
| **[G]** | 3 | 9 | 3 | 18 |

- A ogni partita cambia quale visione esce a quale livello. L'ordine è **uguale per tutti**.
- Le proposte dei livelli successivi sono visibili in anticipo. [?]
- Prima della conferma si vedono entrambi i volti, con gli effetti precisi.

### I due volti

| | Insegnata | Legata |
|---|---|---|
| **Diventa** | Tecnologia | Incantesimo |
| **Effetto** | Costante, per tutta la tribù | Forte e immediato, dove si trova lo Spiritseer |
| **Si può cambiare** | No, è definitiva | Sì, con il Rito del Ripensamento |

**Rito del Ripensamento.** Al santuario lo Spiritseer scioglie un incantesimo legato e sceglie di
nuovo tra le visioni di quel livello, anche cambiando volto. È uno scambio, mai un'aggiunta. Costa
mana e un po' di Armonia, ogni volta di più. Gli effetti già lanciati restano.

Regola di bilanciamento: se in una visione un volto è sempre migliore dell'altro, la visione va
cambiata.

### Orso (terra) [P]

| Visione | Categoria | Insegnata | Legata |
|---|---|---|---|
| **Terrazze** | Economia | Coltivare sui pendii | Spianare subito un'area |
| **Cava** | Economia | Più pietra per lavoratore | Far affiorare nuova roccia |
| **Baluardo** | Guerra | Mura di pietra | Muro di roccia istantaneo |
| **Frana** | Guerra | Massi da far rotolare a valle | Terremoto |
| **Passo** | Movimento | Strade veloci, rampe più rapide | Alzare o abbassare il terreno |
| **Ponte** | Movimento | Ponti di pietra | Lingua di terra che emerge dal mare |

### Lontra (acqua) [P]

| Visione | Categoria | Insegnata | Legata |
|---|---|---|---|
| **Pioggia** | Economia | Campi irrigati | Pioggia sui raccolti |
| **Sorgente** | Economia | Pozzi, villaggi più popolosi | Far sgorgare uno stagno |
| **Piena** | Guerra | Fossati allagati | Inondazione temporanea |
| **Nebbia** | Guerra | Imboscate | Banco di nebbia che nasconde le truppe |
| **Corrente** | Movimento | Barche | Guado temporaneo |
| **Fango** | Movimento | Passerelle, niente rallentamenti | Pantano che blocca i nemici |

### Altri spiriti [G]

| Spirito | Tema | Incantesimi possibili |
|---|---|---|
| **Falco** | Vento | Tornado, fulmine |
| **Salamandra** | Fuoco | Vulcano, pioggia di fuoco |
| **Gufo** | Inganno | Ipnosi, invisibilità |

**Manifestazione del patrono.** Al massimo dell'Armonia si evoca per poco tempo lo spirito in forma
gigante. Una sola carica, lentissima da riempire.

## 4. Incantesimi [P]

### Cariche

Il mana riempie da solo gli incantesimi, ognuno con un numero massimo di cariche. Non esiste una
riserva di mana da accumulare. Il giocatore può mettere in pausa un incantesimo per caricare prima gli
altri.

### Incantesimi base

Tutti li hanno dall'inizio. Sono deboli, non migliorano con l'Armonia, non modificano terreno né acqua
e non si perdono mai.

| Incantesimo | Effetto | Cariche |
|---|---|---|
| **Sciame** | Disperde i nemici, pochi danni, interrompe i Preti | 4 |
| **Soffio** | Colpo a corto raggio che ferisce e sbalza | 4 |
| **Occhio** | Rivela per poco una zona nella nebbia | 2 |
| **Vigore** | Unità alleate più veloci per un po'; risveglia chi ascolta un Prete | 2 |
| **Richiamo** | Converte subito un gruppetto di Erranti | 2 |

Con 4 visioni legate si arriva a **9 incantesimi**, sui tasti da 1 a 9.

### Regole comuni

- Breve preavviso visibile prima dell'effetto.
- Gli incantesimi colpiscono anche le proprie unità.
- Ci si ispira a *Populous* solo per le idee di gioco: nomi caratteristici, icone, suoni e grafica
  sono originali.

## 5. Economia e popolazione

### Risorse [P]

| Risorsa | Da dove | Uso |
|---|---|---|
| **Cibo** | Campi, raccolta | Crescita e mantenimento |
| **Legno** | Alberi | Case, zattere, palizzate |
| **Pietra** | Rocce | Edifici avanzati, difese |
| **Mana** | Tutti gli abitanti, molto di più chi prega; totem | Incantesimi e riti |

- Cibo, legno e pietra sono garantiti vicino a ogni partenza e non finiscono mai del tutto: gli alberi
  ricrescono, una cava esaurita rende lentamente.
- Si trasportano fisicamente ai depositi. [?]

### Materiali degli spiriti [G]

Aprendo il ramo di uno spirito affiora un giacimento **vicino al villaggio**. È un luogo fisico, da
difendere. Sono la prima aggiunta dopo il prototipo.

| Spirito | Materia prima | Ricetta | Materiale |
|---|---|---|---|
| **Orso** | Ferro | Ferro + legno | Metallo |
| **Lontra** | Argilla | Argilla + legno | Ceramica |
| **Falco** | Lana | Lana + cibo | Tessuto |
| **Salamandra** | Zolfo | Zolfo + legno | Polvere da sparo |
| **Gufo** | Da definire | | |

Due materiali diversi sbloccano un'unità o un edificio speciale:

| Combinazione | Sblocca |
|---|---|
| Metallo + polvere | Cannoni |
| Ceramica + polvere | Granate |
| Tessuto + polvere | Razzi |
| Metallo + ceramica | Armature d'acciaio al crogiolo |

Limite: **una sola lavorazione**. Le combinazioni consumano i materiali, senza creare altre risorse. I
materiali servono per versioni migliori, mai per le cose essenziali.

### Popolazione [P]

- Le case generano abitanti se ci sono posto e cibo. Più il villaggio è pieno, più si rallenta.
- **Il cibo è l'unico bisogno.** Se finisce nessuno muore: si fermano le nascite e tutti lavorano più
  lentamente.
- Ogni abitante **lavora, combatte o prega**. È la scelta economica centrale.
- Guerrieri, Frombolieri e Preti nascono da un abitante che si addestra.
- Il limite normale sono case e cibo. Esiste un massimo tecnico alto, modificabile nella lobby.

### Set iniziali [G] [?]

Stesso valore in punti, distribuito diversamente. Cambiano l'apertura, non le regole. Nel prototipo
tutti iniziano con 5 lavoratori.

| Set | Contenuto |
|---|---|
| **Coloni** | 5 lavoratori |
| **Predoni** | 3 lavoratori, 2 guerrieri |
| **Nomadi** | 3 lavoratori, 1 esploratore, zattera pronta |
| **Devoti** | 4 lavoratori, qualche carica già pronta |

### Erranti [P]

Gruppetti neutrali senza tribù. Il Richiamo li converte subito, un Prete uno alla volta. Stesso numero
vicino a ogni partenza, più alcuni contesi; pochi altri arrivano durante la partita. Contano nella
popolazione.

## 6. Controllo [P]

- **Niente stendardi.**
- Chi è libero lavora da solo secondo le **priorità** (per esempio 6 al cibo, 3 al legno, 4 in
  preghiera). Un progetto di casa richiama i lavoratori liberi più vicini.
- **L'ordine diretto vince sempre**, su una singola unità o un gruppo. Finito l'ordine, il lavoratore
  torna alle priorità.
- Le unità militari si muovono solo su ordine. Si difendono da sole, ma non inseguono lontano.
- Comandi: muovi, attacca, attacca avanzando, tieni la posizione, ritirati.

## 7. Combattimento [P]

| Unità | Batte | Perde contro |
|---|---|---|
| **Guerriero** | Fromboliere, se lo raggiunge; edifici | Prete |
| **Fromboliere** | Prete, da lontano | Guerriero |
| **Prete** (nome provvisorio) | Guerriero | Fromboliere |

I lavoratori si difendono, ma sono deboli.

### Terreno

- Dall'alto si tira più lontano e si colpisce più forte.
- In salita si avanza e si combatte peggio.
- Chi viene sbalzato da un pendio si ferisce, chi finisce in acqua profonda annega.

### Il Prete

- **Canta** restando fermo. Tutti i nemici a portata si siedono dopo circa 2 secondi.
- Si convertono **uno alla volta**, circa uno ogni 3 secondi, dal più vicino.
- Chi viene colpito mentre ascolta si risveglia.
- **Il danno non interrompe il canto.** Lo interrompono morte, spinte, Sciame, crollo della torre e
  movimento. Chi non è ancora convertito si rialza.
- Preti alleati: ognuno converte per conto suo, quindi in tre si va tre volte più veloci.
- Preti nemici: ognuno ne tiene impegnato uno, e i due impegnati non convertono.
- Immuni al canto: Preti e Spiritseer.
- La gittata del Fromboliere supera la portata del canto a terra. 4 Frombolieri abbattono un Prete in
  circa 6 secondi.
- I convertiti possono superare i posti nelle case, ma fermano le nascite.
- In preghiera al santuario vale più di un abitante comune.

### Torre

Edificio base. Ospita un'unità: +50% di portata per un Prete, più gittata per un Fromboliere. Protegge
dalla mischia finché è in piedi e rende più difficile colpire da lontano.

## 8. Il mondo

### Forma [P]

Un solo pianeta **senza bordi**: uscendo da est si rientra da ovest, e lo stesso da nord a sud.

Nella simulazione è una griglia piana con i lati collegati. Il pianeta è un effetto grafico: si disegna
la parte di mondo attorno al punto inquadrato e la si piega a sfera. Verso il bordo del disco le forme
risultano un po' deformate.

### Camera [P]

Lo zoom decide anche inclinazione e curvatura.

| Zoom | Vista |
|---|---|
| **Vicino** | Circa 30°, orizzonte appena curvo |
| **Medio** | Circa 50°, vista normale di gioco |
| **Lontano** | Il pianeta intero, da ruotare trascinandolo |

Rotazione orizzontale libera, con un tasto per tornare a nord. Minimappa per la faccia nascosta. Niente
vista laterale pura.

### Terreno [P]

Mappa delle altezze con valori **interi**, circa un metro per cella.

| Pendenza | Movimento | Costruzione |
|---|---|---|
| **Lieve** | Normale | Sì |
| **Media** | Lento in salita | Solo con le terrazze |
| **Ripida** | Impossibile a piedi | No |

- Il mare ha un livello fisso e non si esaurisce. Il resto dell'acqua è una **quantità per cella** che scorre
  verso il basso: uno scavo si allaga **solo se è collegato all'acqua**, e si riempie dal fondo.
- L'acqua corre tanto più in fretta quanto più grandi sono salto e profondità. Per 30 metri di canale: circa
  20 secondi se è profondo mezzo metro, 6 a tre metri, 5 a sei metri. Una persona ne impiega 7 o 8.
- Le **sorgenti** in montagna creano fiumi, laghi in quota e cascate, senza regole a parte.
- Il terreno assorbe solo i veli d'acqua sottili, e lentamente: un fiume perde circa il 10% lungo la discesa.
- Una diga trattiene l'acqua, che si accumula e poi la scavalca nel punto più basso.
- Fino a circa 40 cm d'acqua si **guada**; oltre non si passa a piedi.
- Se cambia il terreno sotto un edificio, le piccole variazioni non hanno effetto, le medie
  danneggiano, le forti fanno crollare.
- Le unità scivolano dai pendii troppo ripidi.
- Niente grotte o strapiombi. I ponti sono oggetti speciali.

### Mai bloccati [P]

Tutti, dal primo minuto, possono:

- **scavare una rampa** in qualunque pendio (1-2 minuti con 5 lavoratori)
- **costruire una zattera** lenta, per lo Spiritseer e pochi compagni
- coltivare campi semplici, costruire palizzate e torri, addestrare le tre unità militari

Prova di bilanciamento: **un giocatore senza visioni deve poter ancora vincere**, con più fatica.

**Rito di evocazione. [?]** Al santuario, con molto mana, si chiama uno spirito senza raggiungerlo. È
l'ultima risorsa se il nemico presidia i luoghi con le truppe.

### Luoghi sacri [P]

- L'area attorno non si può modificare e non ci si può costruire. Ospita solo il totem.
- Lo Spiritseer percepisce direzione e intensità degli spiriti attraverso la nebbia.
- Dai luoghi partono 2-3 **sentieri degli spiriti**, visibili a chi li ha scoperti.
- **[G]** Se tutti i sentieri sono murati, dopo un preavviso lo spirito ne riapre uno. Solo se murare
  si rivela troppo conveniente.

### Generazione delle mappe [P]

La mappa si genera **dopo la scelta dei patroni** e viene verificata in automatico. Ogni giocatore ha:

- lo stesso spazio edificabile e le stesse risorse iniziali
- a distanza simile, un luogo di uno spirito **diverso dal proprio patrono**
- lo stesso numero di Erranti vicini

Al centro ci sono luoghi contesi a pari distanza, uno per ogni patrono in gioco. Il verificatore misura
i tempi di arrivo e scarta le mappe squilibrate. **[G]** Mappe simmetriche per il competitivo.

### Nebbia [P]

| Stato | Cosa si vede |
|---|---|
| **Inesplorato** | Nuvole |
| **Esplorato** | Terreno ed edifici come visti l'ultima volta |
| **Visibile** | Tutto, in tempo reale |

- Tre opzioni nella lobby: **inesplorata**, **esplorata ma non visibile**, **tutto visibile**.
- I percorsi usano solo il terreno conosciuto, così non rivelano cambiamenti mai visti.
- I grandi incantesimi si notano anche nella nebbia. Gli alleati condividono la visuale.

## 9. Partita e vittoria

### Eliminazione [P]

Una tribù è eliminata quando non ha **né abitanti né Spiritseer**. Con il solo Spiritseer si può
rifondare. Una tribù ridotta a pochissimi e senza case viene rivelata a tutti.

### Altre vittorie [G]

Si attivano e combinano nella lobby, e le mod possono aggiungerne.

| Modalità | Obiettivo |
|---|---|
| **Grande Rito** | Rito in un luogo sacro conteso, sacrificando risorse |
| **Meraviglia** | Costruirla ovunque e difenderla |
| **Re della collina** | Tenere un luogo sacro |
| **Cattura la bandiera** | Rubare il totem nemico |
| **Punti** | Punteggio più alto allo scadere del tempo |
| **Risorse** | Raggiungere una quota |

| | Grande Rito | Meraviglia |
|---|---|---|
| **Richiede** | Spiritseer presente, Armonia alta | Molti materiali e lavoratori |
| **Durata** | Breve e intensa | Lunga |
| **Si ferma** | Uccidendo o scacciando lo Spiritseer | Distruggendola |

Entrambi sono annunciati, visibili nella nebbia e con conto alla rovescia. Nessun singolo incantesimo
può distruggere una Meraviglia.

### Giocatori

- **[P]** 1v1, contro l'IA o un'altra persona.
- **[G]** Squadre libere, anche asimmetriche, e tutti contro tutti: fino a 8 supportati, 16
  sperimentali. Nessun numero fisso nel codice. IA nei posti vuoti e al posto di chi si disconnette.

## 10. Tecnica

### Scelte

- **Motore: Godot con C#.** Licenza MIT, nessuna royalty. Confermato con l'esperimento della tappa 0.
- **Simulazione separata**: libreria C# senza dipendenze da Godot, testabile da sola.
- **Multiplayer lockstep deterministico**: in rete viaggiano solo i comandi.
- **Dati esterni**: spiriti, visioni, unità ed edifici stanno in file dati. Il gioco base è esso stesso
  una mod.

### Regole della simulazione

- Solo interi o virgola fissa, mai `float` o `double`.
- Casualità solo dal generatore con seed della partita.
- Nessuna dipendenza da orologio, frame rate o ordine di iterazione non definito.
- Checksum periodico dello stato, per scoprire subito le desincronizzazioni.
- Tutte le distanze passano da funzioni che conoscono il mondo senza bordi.

### Mod [G]

| Livello | Contenuto | Dove |
|---|---|---|
| **Dati** | Spiriti, visioni, unità, bilanciamento | Ovunque, se approvato |
| **Mappe e grafica** | Mappe, modelli, suoni | Ovunque, se approvato |
| **Script** | Regole e modalità nuove | Solo PC, in sandbox |

Distribuzione prevista con **mod.io**, più eventualmente Steam Workshop. Condizioni, costi e supporto a
Godot sono da verificare. La lobby controlla che tutti abbiano le stesse mod.

### Piattaforme

Prima PC. Le console dopo: servono comandi pensati per il controller e, con Godot, un porting tramite
terze parti.

### Rischi

| Rischio | Come lo affrontiamo |
|---|---|
| Troppe unità per Godot | Prova con 2.000 unità alla tappa 0 |
| Selezione col mouse sul mondo curvo | Prova alla tappa 0 |
| Desincronizzazioni | Checksum e test di ripetizione dal primo giorno |
| Insegnare o legare non è una scelta interessante | È la domanda principale del prototipo |
| Maphack, dato che ogni PC conosce tutta la partita | Accettato tra amici, limite per le classificate |

## 11. Punti aperti

**Da chiarire durante il prototipo**

1. Quanto deve durare la visita per sostituire un totem nemico? Proposta: come la prima, 30 secondi.
2. Come pagano il mana i riti, ora che non c'è una riserva? Proposta: si caricano come un incantesimo.
3. Cosa conta come "abuso" di un incantesimo per l'Armonia?
4. Costi di edifici, unità e offerte.

**Più avanti**

5. Durata obiettivo di una partita.
6. Quanti rami può aprire al massimo una tribù con 5 o più spiriti?
7. Cosa condividono gli alleati, oltre alla visuale e ai materiali.
8. Livelli di difficoltà dell'IA.
9. Stile grafico, ambientazione e storia.
10. Nome definitivo del Prete (per esempio "Cantore").
