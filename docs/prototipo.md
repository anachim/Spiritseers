# Piano del prototipo

Le regole sono in [design.md](design.md). Qui c'è l'ordine in cui costruirle.

**La domanda a cui rispondere:** scegliere tra insegnare e legare è divertente, e porta a partite
diverse?

## Contenuto

| Dentro | Fuori |
|---|---|
| Orso e Lontra, 2 livelli, 12 visioni | Altri spiriti, terzo livello, manifestazione |
| 5 incantesimi base, sistema a cariche | |
| Cibo, legno, pietra, mana | Materiali e combinazioni |
| Guerriero, Fromboliere, Prete, torre | Unità speciali |
| Successione, Erranti | Set iniziali diversi |
| Mondo senza bordi, terreno modificabile, nebbia | Varco automatico dei sentieri |
| 1v1 contro IA semplice e in rete | Squadre, più di 2 giocatori |
| Vittoria per eliminazione | Altre vittorie |
| Dati in file esterni | Mod, mod.io, console |

Grafica provvisoria: forme semplici e colori chiari.

## Struttura prevista

```
Spiritseers/
  docs/                      documenti
  src/Spiritseers.Simulation regole del gioco, senza dipendenze da Godot
  tests/                     test della simulazione
  game/                      progetto Godot: grafica, input, interfaccia, rete
  data/                      spiriti, visioni, unità, edifici
```

## Tappe

Ogni tappa si chiude solo quando le sue verifiche sono soddisfatte.

### 0. Esperimento tecnico

Codice usa e getta. Serve a confermare Godot e il pianeta.

- [x] Attraversare il confine del mondo non mostra salti
- [x] Lo zoom passa dal villaggio al pianeta intero senza stacchi né doppioni
- [x] Il clic seleziona l'oggetto giusto a ogni zoom, anche vicino all'orizzonte
- [x] Un pennello alza e abbassa il terreno in tempo reale
- [x] 2.000 unità in movimento restano fluide (obiettivo: 60 fps sul PC di sviluppo)

Se una verifica fallisce, si ripete la stessa prova in Unity prima di proseguire.

**Esito (28 dicembre 2026): superata, si prosegue con Godot.** Il codice è in `experiments/tappa0`. Misure su
RTX 4060 Laptop, a 1600x900, con grafica provvisoria.

- Le unità della prova si muovono in linea retta: il costo dei percorsi veri va misurato alla tappa 1.
- Con un mondo di 512 metri e montagne di 32, i doppioni restano nascosti con circa 5 metri di margine.
  Montagne più alte richiedono un mondo più grande.
- Selezionare unità sovrapposte dal pianeta intero può essere ambiguo.
- La camera va rivista quando ci saranno modelli definitivi.

### 1. Base della simulazione

- [x] Griglia senza bordi, altezze intere, pendenze, acqua collegata
- [x] Movimento e percorsi, ricalcolati solo dove cambia il terreno
- [x] Stessi comandi e stesso seed danno lo stesso checksum, tick per tick
- [x] Una partita registrata si può rivedere
- [x] Acqua che scorre: fiumi, laghi in quota, cascate, dighe e guadi
- [x] Collegata a Godot nella cartella `game`

**Esito (28 dicembre 2026): superata.** 73 test, stesso risultato in Debug e Release. Tempi per istante di
gioco (50 ms disponibili, 20 istanti al secondo), con 2.000 unità su mappa da 512:

| Scenario | Media | Peggiore |
|---|---|---|
| Tutti fermi | 0,3 ms | 2 ms |
| In marcia, 40 gruppi | 6 ms | 53 ms |
| Come sopra, con terreno modificato di continuo | 11 ms | 69 ms |
| 40 gruppi, 3 fiumi, dighe e canali di continuo | 10 ms | 50 ms |

- **Da migliorare:** con 2.000 persone in marcia i picchi superano a volte i 50 ms (99% degli istanti sotto
  31 ms). La causa va misurata e i picchi ridotti prima della tappa 6.
- Verificato su un solo PC: la prova su computer diversi arriva con la tappa 6.
- Le mappe sono provvisorie: partenze eque e spiriti arrivano con la tappa 5.
- Chi viene allagato nuota a riva. Le regole su chi annega arrivano con la tappa 4.

Comandi: `dotnet test` per i test, `dotnet run -c Release --project tests/Spiritseers.Simulation.Bench` per
i tempi. Prova automatica del gioco, dalla cartella `game`: Godot con `--path . -- --selftest cartella`.

### 2. Villaggio

- [ ] Raccolta, trasporto, costruzione, campi
- [ ] Priorità automatiche e ordini diretti
- [ ] Nascite, case, scarsità di cibo
- [ ] Rampa e zattera

### 3. Spiritseer e spiriti

- [ ] Santuario del villaggio, visita ai luoghi, totem, Armonia, preghiera
- [ ] Cariche e 5 incantesimi base
- [ ] Scelta delle visioni, 24 effetti, Rito del Ripensamento
- [ ] Successione ed Erranti

### 4. Combattimento e nebbia

- [ ] Tre unità militari, effetti del terreno, torre
- [ ] Canto, conversione e sfida tra Preti
- [ ] Nebbia con le tre opzioni

### 5. Partita completa

- [ ] Generatore di mappe con verificatore, provato su 1.000 seed
- [ ] IA semplice, capace di espandersi e attaccare
- [ ] Vittoria e sconfitta
- [ ] Prova: si può vincere senza prendere visioni

### 6. Rete

- [ ] 1v1 tra due PC in lockstep
- [ ] Rilevamento delle desincronizzazioni
- [ ] Una partita di 30 minuti finisce senza desincronizzarsi

### 7. Prove di gioco

Almeno 10 partite, con persone diverse. Si osserva:

- quante volte ogni visione viene presa, insegnata e legata
- se qualcuno si è sentito bloccato, e perché
- se restare in base ed espandersi sono entrambe strategie vincenti
- se chi va in vantaggio diventa irraggiungibile
- se i giocatori vogliono fare un'altra partita

## Prima di iniziare

- [x] Installare Godot, versione **.NET** (quella standard non supporta C#)
- [x] Inizializzare il repository git
