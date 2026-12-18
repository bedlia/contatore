# Contatore

App Windows per tenere più contatori, pensata per essere usata **interamente da tastiera**.

<p>
  <img src="docs/counter.png" width="49%" alt="Vista contatore">
  <img src="docs/list-dark.png" width="49%" alt="Lista, tema scuro">
</p>

## Funzioni

- **Più contatori** con nome, riordinabili (tastiera o trascinamento)
- **Due viste**: contatore singolo (vicini sopra/sotto) e lista con +1 / −1 / elimina per riga
- **Annulla e ripeti** (Ctrl+Z / Ctrl+Y) su ogni modifica: valori, eliminazioni, riordino, rinomina
- **Storico** delle operazioni per contatore o complessivo, con limite impostabile (predefinito 50 per contatore)
- **Impostazioni**: blocco valori sotto zero, tema automatico/chiaro/scuro, lingua italiano/inglese, dimensione dello storico
- **Esportazione** in CSV (apribile con Excel) o negli appunti
- Dati salvati a ogni modifica in `%APPDATA%\Contatore\counters.txt`, storico in `history.txt`
- Nessun runtime da installare: usa **.NET Framework 4.8**, già presente su Windows 10/11

## Installazione

- Scarica `Contatore-Setup-x.y.z.exe` dalla pagina **Releases**
- Installazione per l'utente corrente, **senza permessi di amministratore**
- L'installer non è firmato: SmartScreen può bloccarlo → *Ulteriori informazioni* → *Esegui comunque*

## Tasti

Stessi tasti nella vista contatore e nella lista.

| Tasto | Azione |
|---|---|
| ↑ / ↓ | contatore precedente / successivo |
| ↓ sull'ultimo | nuovo contatore |
| → / ← | +1 / −1 |
| + o Spazio / − | +1 / −1 |
| 1 … 9 / Maiusc + 1 … 9 | +N / −N |
| A / Maiusc + A | aggiungi / sottrai un importo a scelta (anche click sul numero) |
| 0 | reset a 0 |
| Ctrl + ↑ / ↓ | sposta il contatore nell'ordine |
| Home / Fine | primo / ultimo contatore |
| N | nuovo contatore |
| R o F2 | rinomina |
| Canc | elimina (conferma con S/Y, N, ←→ e Invio) |
| Ctrl + Z | annulla l'ultima modifica |
| Ctrl + Y | ripeti (anche Ctrl + Maiusc + Z) |
| H | storico del contatore (dalla lista: di tutti); Canc lo cancella |
| L | lista ⇄ contatore |
| Invio / Esc | dalla lista: apri il contatore selezionato |
| S | impostazioni (↑↓ voce, ←→ cambia, Invio esegue) |
| F1 | guida ai tasti |

<img src="docs/settings-dark.png" width="49%" alt="Impostazioni, tema scuro">

## Compilazione

**Windows** (Visual Studio 2022 o .NET SDK):

```
dotnet build -c Release
```

**Linux** (Mono + NSIS), produce anche l'installer:

```
sudo apt install mono-devel nsis
./build.sh
```

Output in `out/`: `Contatore.exe` e `Contatore-Setup-x.y.z.exe`.

## Struttura

| File | Contenuto |
|---|---|
| `Program.cs` | avvio, istanza unica, tema, palette colori, salvataggio dati (`Storage`) |
| `MainForm.cs` | finestra principale, tasti, operazioni sui contatori, esportazione |
| `Views.cs` | vista contatore, lista, impostazioni (disegnate a mano) |
| `Dialogs.cs` | finestre nome, conferma, guida |
| `History.cs` | registro delle operazioni e vista storico |
| `Strings.cs` | testi in italiano e inglese |
| `installer.nsi` | installer NSIS (italiano/inglese) |
