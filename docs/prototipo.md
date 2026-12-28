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

- [ ] Attraversare il confine del mondo non mostra salti
- [ ] Lo zoom passa dal villaggio al pianeta intero senza stacchi né doppioni
- [ ] Il clic seleziona l'oggetto giusto a ogni zoom, anche vicino all'orizzonte
- [ ] Un pennello alza e abbassa il terreno in tempo reale
- [ ] 2.000 unità in movimento restano fluide (obiettivo: 60 fps sul PC di sviluppo)

Se una verifica fallisce, si ripete la stessa prova in Unity prima di proseguire.

### 1. Base della simulazione

- [ ] Griglia senza bordi, altezze intere, pendenze, acqua collegata
- [ ] Movimento e percorsi, ricalcolati solo dove cambia il terreno
- [ ] Stessi comandi e stesso seed danno lo stesso checksum, tick per tick
- [ ] Una partita registrata si può rivedere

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

- [ ] Installare Godot, versione **.NET** (quella standard non supporta C#)
- [ ] Inizializzare il repository git
