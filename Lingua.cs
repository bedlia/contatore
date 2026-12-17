using System;
using System.Globalization;

namespace ContatoreApp
{
    // Testi dell'interfaccia in italiano e inglese. Lingua "auto": segue Windows, inglese se non supportata.
    internal static class T
    {
        public static readonly string[] Codici = { "auto", "it", "en" };
        public static bool It;

        public static bool Risolvi(string lingua) =>
            lingua == "it" || (lingua != "en" && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "it");

        public static void Applica(string lingua) { It = Risolvi(lingua); }

        private static string X(string it, string en) => It ? it : en;

        // Nomi dei tasti come sono stampati sulla tastiera
        public static string TCanc => X("Canc", "Del");
        public static string TSi => X("S", "Y"); // conferma: Sì / Yes
        public static string TInvio => X("Invio", "Enter");
        public static string TMaiusc => X("Maiusc", "Shift");
        public static string TSpazio => X("Spazio", "Space");
        public static string TFine => X("Fine", "End");

        // Barre e viste
        public static string Lista => X("Lista", "List");
        public static string Nuovo => X("+ Nuovo", "+ New");
        public static string Indietro => X("‹ Indietro", "‹ Back");
        public static string Reset => "Reset";
        public static string NuovoContatore => X("Nuovo contatore", "New counter");
        public static string Contatori(int n) => X("Contatori (" + n + ")", "Counters (" + n + ")");
        public static string Posizione(int i, int n) => X(i + " di " + n, i + " of " + n);
        public static string Impostazioni => X("Impostazioni", "Settings");

        public static string SuggerimentiSingola =>
            X("↑↓ contatore · ←→ valore · R rinomina · S impostazioni · F1 tutti i tasti",
              "↑↓ counter · ←→ value · R rename · S settings · F1 all shortcuts");
        public static string SuggerimentiLista =>
            X("↑↓ contatore · ←→ valore · Ctrl+↑↓ sposta · Invio apri · F1 tutti i tasti",
              "↑↓ counter · ←→ value · Ctrl+↑↓ move · Enter open · F1 all shortcuts");
        public static string SuggerimentiImpostazioni =>
            X("↑↓ voce · ←→ cambia · Invio esegui · Esc indietro",
              "↑↓ item · ←→ change · Enter run · Esc back");

        // Impostazioni
        public static string Negativi => X("Valori sotto zero", "Values below zero");
        public static string NegativiDesc => X("Se bloccati, −1 si ferma a 0", "If blocked, −1 stops at 0");
        public static string[] OpzioniNegativi => It ? new[] { "Consentiti", "Bloccati" } : new[] { "Allowed", "Blocked" };
        public static string Tema => X("Tema", "Theme");
        public static string TemaDesc => X("Automatico segue Windows", "Automatic follows Windows");
        public static string[] OpzioniTema => It ? new[] { "Automatico", "Chiaro", "Scuro" } : new[] { "Automatic", "Light", "Dark" };
        public static string Lingua => X("Lingua", "Language");
        public static string LinguaDesc => X("Automatico segue Windows", "Automatic follows Windows");
        // Le lingue sono scritte ciascuna nella propria lingua
        public static string[] OpzioniLingua => new[] { X("Automatico", "Automatic"), "Italiano", "English" };
        public static string Esporta => X("Esporta in file CSV", "Export to CSV file");
        public static string EsportaDesc => X("Nomi e valori, si apre con Excel", "Names and values, opens in Excel");
        public static string EsportaPulsante => X("Esporta...", "Export...");
        public static string Copia => X("Copia negli appunti", "Copy to clipboard");
        public static string CopiaDesc => X("Da incollare in Excel, Teams...", "Paste into Excel, Teams...");
        public static string CopiaPulsante => X("Copia", "Copy");

        // Avvisi
        public static string AvvisoNegativi => X("Valori sotto zero bloccati · S per le impostazioni", "Values below zero are blocked · S for settings");
        public static string AvvisoNienteDaAnnullare => X("Niente da annullare", "Nothing to undo");
        public static string AvvisoEsportati(int n, string file) => X("Esportati " + n + " contatori in " + file, "Exported " + n + " counters to " + file);
        public static string AvvisoCopiati(int n) => X("Copiati " + n + " contatori negli appunti", "Copied " + n + " counters to clipboard");

        // Dialoghi
        public static string Nome => X("Nome:", "Name:");
        public static string Ok => "OK";
        public static string Annulla => X("Annulla", "Cancel");
        public static string Chiudi => X("Chiudi", "Close");
        public static string RinominaTitolo => X("Rinomina contatore", "Rename counter");
        public static string EliminaTitolo => X("Elimina contatore", "Delete counter");
        public static string Elimina => X("Elimina", "Delete");
        public static string AlmenoUno => X("Deve restare almeno un contatore.", "At least one counter must remain.");
        public static string ConfermaElimina(string nome, string valore) =>
            X("Eliminare il contatore \"" + nome + "\" (valore " + valore + ")?\n\nSi può annullare con Ctrl+Z.",
              "Delete counter \"" + nome + "\" (value " + valore + ")?\n\nYou can undo with Ctrl+Z.");
        public static string NomePredefinito(int k) => X("Contatore ", "Counter ") + k;
        public static string EsportaTitolo => X("Esporta contatori", "Export counters");
        public static string FiltroCsv => X("File CSV (*.csv)|*.csv|Tutti i file (*.*)|*.*", "CSV files (*.csv)|*.csv|All files (*.*)|*.*");
        public static string FileCsv => X("contatori-", "counters-") + DateTime.Now.ToString("yyyy-MM-dd") + ".csv";
        public static string IntestazioneNome => X("Nome", "Name");
        public static string IntestazioneValore => X("Valore", "Value");
        public static string EsportazioneFallita => X("Esportazione non riuscita", "Export failed");
        public static string CopiaFallita => X("Copia non riuscita", "Copy failed");

        // Guida: "#" = intestazione di sezione
        public static string GuidaTitolo => X("Scorciatoie da tastiera", "Keyboard shortcuts");
        public static string[][] Guida => It
            ? new[]
            {
                new[] { "#", "Contatori (vista contatore e lista)" },
                new[] { "↑  /  ↓", "contatore precedente / successivo" },
                new[] { "↓ sull'ultimo", "nuovo contatore" },
                new[] { "→  /  ←", "+1  /  −1" },
                new[] { "+  o  Spazio", "+1" },
                new[] { "−", "−1" },
                new[] { "0", "reset a 0" },
                new[] { "Ctrl + ↑  /  ↓", "sposta il contatore nell'ordine" },
                new[] { "Home  /  Fine", "primo / ultimo contatore" },
                new[] { "#", "Gestione" },
                new[] { "N", "nuovo contatore" },
                new[] { "R  o  F2", "rinomina" },
                new[] { "Canc", "elimina contatore (con conferma: S / N, ←→ e Invio)" },
                new[] { "Ctrl + Z", "annulla l'ultima modifica" },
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
                new[] { "0", "reset to 0" },
                new[] { "Ctrl + ↑  /  ↓", "move the counter in the order" },
                new[] { "Home  /  End", "first / last counter" },
                new[] { "#", "Manage" },
                new[] { "N", "new counter" },
                new[] { "R  or  F2", "rename" },
                new[] { "Del", "delete counter (confirm with Y / N, ←→ and Enter)" },
                new[] { "Ctrl + Z", "undo the last change" },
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
