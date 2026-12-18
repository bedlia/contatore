using System;
using System.Globalization;

namespace CounterApp
{
    // Testi dell'interfaccia in italiano e inglese. Lingua "auto": segue Windows, inglese se non supportata.
    internal static class T
    {
        public static readonly string[] Codes = { "auto", "it", "en" };
        public static bool IsItalian;

        public static bool Resolve(string language) =>
            language == "it" || (language != "en" && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "it");

        public static void Apply(string language) { IsItalian = Resolve(language); }

        private static string X(string it, string en) => IsItalian ? it : en;

        // Nomi dei tasti come sono stampati sulla tastiera
        public static string KeyDel => X("Canc", "Del");
        public static string KeyYes => X("S", "Y"); // conferma: Sì / Yes
        public static string KeyEnter => X("Invio", "Enter");
        public static string KeyShift => X("Maiusc", "Shift");
        public static string KeySpace => X("Spazio", "Space");
        public static string KeyEnd => X("Fine", "End");

        // Barre e viste
        public static string ListLabel => X("Lista", "List");
        public static string NewLabel => X("+ Nuovo", "+ New");
        public static string BackLabel => X("‹ Indietro", "‹ Back");
        public static string ResetLabel => "Reset";
        public static string NewCounter => X("Nuovo contatore", "New counter");
        public static string CountersTitle(int n) => X("Contatori (" + n + ")", "Counters (" + n + ")");
        public static string Position(int i, int n) => X(i + " di " + n, i + " of " + n);
        public static string SettingsTitle => X("Impostazioni", "Settings");

        public static string HintsCounter =>
            X("↑↓ contatore · ←→ ±1 · 1–9 ±N · A importo · H storico · F1 tasti",
              "↑↓ counter · ←→ ±1 · 1–9 ±N · A amount · H history · F1 shortcuts");
        public static string HintsList =>
            X("↑↓ contatore · ←→ ±1 · A importo · H storico · Invio apri · F1 tasti",
              "↑↓ counter · ←→ ±1 · A amount · H history · Enter open · F1 shortcuts");
        public static string HintsHistory =>
            X("↑↓ scorri · Canc cancella storico · Ctrl+Z / Ctrl+Y · Esc indietro",
              "↑↓ scroll · Del clear history · Ctrl+Z / Ctrl+Y · Esc back");
        public static string HintsSettings =>
            X("↑↓ voce · ←→ cambia · Invio esegui · Esc indietro",
              "↑↓ item · ←→ change · Enter run · Esc back");

        // Impostazioni
        public static string Negatives => X("Valori sotto zero", "Values below zero");
        public static string NegativesDesc => X("Se bloccati, −1 si ferma a 0", "If blocked, −1 stops at 0");
        public static string[] NegativesOptions => IsItalian ? new[] { "Consentiti", "Bloccati" } : new[] { "Allowed", "Blocked" };
        public static string Theme => X("Tema", "Theme");
        public static string ThemeDesc => X("Automatico segue Windows", "Automatic follows Windows");
        public static string[] ThemeOptions => IsItalian ? new[] { "Automatico", "Chiaro", "Scuro" } : new[] { "Automatic", "Light", "Dark" };
        public static string Language => X("Lingua", "Language");
        public static string LanguageDesc => X("Automatico segue Windows", "Automatic follows Windows");
        // Le lingue sono scritte ciascuna nella propria lingua
        public static string[] LanguageOptions => new[] { X("Automatico", "Automatic"), "Italiano", "English" };
        public static string Export => X("Esporta in file CSV", "Export to CSV file");
        public static string ExportDesc => X("Nomi e valori, si apre con Excel", "Names and values, opens in Excel");
        public static string ExportButton => X("Esporta...", "Export...");
        public static string Copy => X("Copia negli appunti", "Copy to clipboard");
        public static string CopyDesc => X("Da incollare in Excel, Teams...", "Paste into Excel, Teams...");
        public static string CopyButton => X("Copia", "Copy");

        // Avvisi
        public static string NoticeNegatives => X("Valori sotto zero bloccati · S per le impostazioni", "Values below zero are blocked · S for settings");
        public static string NoticeStoppedAtZero => X("Fermato a 0 · valori sotto zero bloccati", "Stopped at 0 · values below zero are blocked");
        public static string NoticeNothingToUndo => X("Niente da annullare", "Nothing to undo");
        public static string NoticeNothingToRedo => X("Niente da ripetere", "Nothing to redo");
        public static string NoticeExported(int n, string file) => X("Esportati " + n + " contatori in " + file, "Exported " + n + " counters to " + file);
        public static string NoticeCopied(int n) => X("Copiati " + n + " contatori negli appunti", "Copied " + n + " counters to clipboard");

        // Dialoghi
        public static string NameLabel => X("Nome:", "Name:");
        public static string Ok => "OK";
        public static string CancelLabel => X("Annulla", "Cancel");
        public static string CloseLabel => X("Chiudi", "Close");
        public static string RenameTitle => X("Rinomina contatore", "Rename counter");
        public static string DeleteTitle => X("Elimina contatore", "Delete counter");
        public static string DeleteLabel => X("Elimina", "Delete");
        public static string AtLeastOne => X("Deve restare almeno un contatore.", "At least one counter must remain.");
        public static string ConfirmDelete(string name, string value) =>
            X("Eliminare il contatore \"" + name + "\" (valore " + value + ")?\n\nSi può annullare con Ctrl+Z.",
              "Delete counter \"" + name + "\" (value " + value + ")?\n\nYou can undo with Ctrl+Z.");
        public static string DefaultName(int k) => X("Contatore ", "Counter ") + k;
        public static string ExportTitle => X("Esporta contatori", "Export counters");
        public static string CsvFilter => X("File CSV (*.csv)|*.csv|Tutti i file (*.*)|*.*", "CSV files (*.csv)|*.csv|All files (*.*)|*.*");
        public static string CsvFileName => X("contatori-", "counters-") + DateTime.Now.ToString("yyyy-MM-dd") + ".csv";
        public static string HeaderName => X("Nome", "Name");
        public static string HeaderValue => X("Valore", "Value");
        public static string ExportFailed => X("Esportazione non riuscita", "Export failed");
        public static string CopyFailed => X("Copia non riuscita", "Copy failed");

        // Storico
        public static string HistorySize => X("Storico", "History");
        public static string HistorySizeDesc => X("Operazioni tenute per contatore", "Operations kept per counter");
        public static string HistoryEmpty => X("Nessuna operazione", "No operations yet");
        public static string HistUndone => X("Annullato", "Undone");
        public static string HistRedone => X("Ripetuto", "Redone");
        public static string HistReset => "Reset";
        public static string HistCreated => X("Creato", "Created");
        public static string HistRestored => X("Ripristinato", "Restored");
        public static string HistDeleted => X("Eliminato", "Deleted");
        public static string HistRemoved => X("Rimosso", "Removed");
        public static string HistRenamed(string old) => X("Rinominato da “" + old + "”", "Renamed from “" + old + "”");
        public static string ClearLabel => X("Cancella", "Clear");
        public static string ClearHistoryTitle => X("Cancella storico", "Clear history");
        public static string ConfirmClearHistoryAll =>
            X("Cancellare tutto lo storico?\n\nNon si può annullare.", "Clear the whole history?\n\nThis cannot be undone.");
        public static string ConfirmClearHistoryOf(string name) =>
            X("Cancellare lo storico di “" + name + "”?\n\nNon si può annullare.", "Clear the history of “" + name + "”?\n\nThis cannot be undone.");

        // Finestra importo
        public static string AmountTitle => X("Aggiungi o sottrai", "Add or subtract");
        public static string AmountAdd => X("+  Aggiungi", "+  Add");
        public static string AmountSubtract => X("−  Sottrai", "−  Subtract");
        public static string AmountHint => X("+ / − operazione · ↑↓ ±1 · Invio conferma · Esc annulla",
                                             "+ / − operation · ↑↓ ±1 · Enter confirm · Esc cancel");

        // Guida: "#" = intestazione di sezione
        public static string HelpTitle => X("Scorciatoie da tastiera", "Keyboard shortcuts");
        public static string[][] Help => IsItalian
            ? new[]
            {
                new[] { "#", "Contatori (vista contatore e lista)" },
                new[] { "↑  /  ↓", "contatore precedente / successivo" },
                new[] { "↓ sull'ultimo", "nuovo contatore" },
                new[] { "→  /  ←", "+1  /  −1" },
                new[] { "+  o  Spazio", "+1" },
                new[] { "−", "−1" },
                new[] { "1 … 9", "+1 … +9" },
                new[] { "Maiusc + 1 … 9", "−1 … −9" },
                new[] { "A", "aggiungi un importo a scelta (anche click sul numero)" },
                new[] { "Maiusc + A", "sottrai un importo a scelta" },
                new[] { "0", "reset a 0" },
                new[] { "Ctrl + ↑  /  ↓", "sposta il contatore nell'ordine" },
                new[] { "Home  /  Fine", "primo / ultimo contatore" },
                new[] { "#", "Gestione" },
                new[] { "N", "nuovo contatore" },
                new[] { "R  o  F2", "rinomina" },
                new[] { "Canc", "elimina contatore (con conferma: S / N, ←→ e Invio)" },
                new[] { "Ctrl + Z", "annulla l'ultima modifica" },
                new[] { "Ctrl + Y", "ripeti (anche Ctrl + Maiusc + Z)" },
                new[] { "H", "storico (del contatore, o di tutti dalla lista)" },
                new[] { "#", "Viste" },
                new[] { "L", "lista ⇄ contatore" },
                new[] { "Invio  /  Esc", "dalla lista: apri il contatore selezionato" },
                new[] { "S", "impostazioni (↑↓ voce, ←→ cambia, Invio esegue)" },
                new[] { "F1", "questa guida" },
                new[] { "#", "Mouse" },
                new[] { "Trascina", "le righe della lista per riordinarle" },
                new[] { "Doppio click", "su una riga della lista per aprirla, sul nome per rinominarlo" },
            }
            : new[]
            {
                new[] { "#", "Counters (counter view and list)" },
                new[] { "↑  /  ↓", "previous / next counter" },
                new[] { "↓ on the last one", "new counter" },
                new[] { "→  /  ←", "+1  /  −1" },
                new[] { "+  or  Space", "+1" },
                new[] { "−", "−1" },
                new[] { "1 … 9", "+1 … +9" },
                new[] { "Shift + 1 … 9", "−1 … −9" },
                new[] { "A", "add a custom amount (or click the number)" },
                new[] { "Shift + A", "subtract a custom amount" },
                new[] { "0", "reset to 0" },
                new[] { "Ctrl + ↑  /  ↓", "move the counter in the order" },
                new[] { "Home  /  End", "first / last counter" },
                new[] { "#", "Manage" },
                new[] { "N", "new counter" },
                new[] { "R  or  F2", "rename" },
                new[] { "Del", "delete counter (confirm with Y / N, ←→ and Enter)" },
                new[] { "Ctrl + Z", "undo the last change" },
                new[] { "Ctrl + Y", "redo (also Ctrl + Shift + Z)" },
                new[] { "H", "history (of the counter, or of all from the list)" },
                new[] { "#", "Views" },
                new[] { "L", "list ⇄ counter" },
                new[] { "Enter  /  Esc", "from the list: open the selected counter" },
                new[] { "S", "settings (↑↓ item, ←→ change, Enter runs)" },
                new[] { "F1", "this guide" },
                new[] { "#", "Mouse" },
                new[] { "Drag", "list rows to reorder them" },
                new[] { "Double click", "a list row to open it, the name to rename it" },
            };
    }
}
