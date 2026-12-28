using System.Collections.Generic;

namespace BoomeGranate
{
    /// <summary>Interface text in English and Greek.</summary>
    public static class Texts
    {
        public static bool Greek;

        static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>
        {
            { "tagline", new[] { "Say a word. Pass the phone.", "Πες μια λέξη. Δώσε το κινητό." } },
            { "players", new[] { "Players", "Παίκτες" } },
            { "player", new[] { "Player {0}", "Παίκτης {0}" } },
            { "rounds", new[] { "Rounds", "Γύροι" } },
            { "fuse", new[] { "Fuse", "Φιτίλι" } },
            { "seconds", new[] { "{0}-{1} s", "{0}-{1} δ" } },
            { "cards", new[] { "Cards in", "Κάρτες σε" } },
            { "greek", new[] { "Greek", "Ελληνικά" } },
            { "cypriot", new[] { "Cypriot", "Κυπριακά" } },
            { "english", new[] { "English", "Αγγλικά" } },
            { "play", new[] { "Start game", "Έναρξη" } },
            { "rules", new[] { "How to play", "Πώς παίζεται" } },
            { "round", new[] { "Round {0} of {1}", "Γύρος {0} από {1}" } },
            { "youngest", new[] { "The youngest player starts", "Ξεκινά ο νεότερος παίκτης" } },
            { "starts", new[] { "{0} starts", "Ξεκινά: {0}" } },
            { "roll", new[] { "Roll the die", "Ρίξε το ζάρι" } },
            { "light", new[] { "Light the fuse", "Άναψε το φιτίλι" } },
            { "Start", new[] { "Start", "Αρχή" } },
            { "End", new[] { "End", "Τέλος" } },
            { "Anywhere", new[] { "Anywhere", "Οπουδήποτε" } },
            { "StartRule", new[] { "The word begins with the letters on the card.", "Η λέξη αρχίζει με τα γράμματα της κάρτας." } },
            { "EndRule", new[] { "The word ends with the letters on the card.", "Η λέξη τελειώνει με τα γράμματα της κάρτας." } },
            { "AnywhereRule", new[] { "The letters on the card can be at the start, in the middle or at the end.", "Τα γράμματα της κάρτας μπαίνουν στην αρχή, στη μέση ή στο τέλος." } },
            { "example", new[] { "For example, with {0} on the card:", "Για παράδειγμα, με {0} στην κάρτα:" } },
            { "exampleLetters", new[] { "AN", "ΡΟ" } },
            { "StartWords", new[] { "ANT", "ΡΟΔΙ" } },
            { "EndWords", new[] { "PAN", "ΝΕΡΟ" } },
            { "AnywhereWords", new[] { "ANT BANK PAN", "ΡΟΔΙ ΒΡΟΧΗ ΝΕΡΟ" } },
            { "StartHint", new[] { "The word begins with these letters", "Η λέξη αρχίζει με αυτά τα γράμματα" } },
            { "EndHint", new[] { "The word ends with these letters", "Η λέξη τελειώνει με αυτά τα γράμματα" } },
            { "AnywhereHint", new[] { "The letters can be anywhere in the word", "Τα γράμματα είναι σε όποιο σημείο θέλεις" } },
            { "hold", new[] { "Hold to pause", "Κράτα για παύση" } },
            { "retake", new[] { "Hold for new card", "Κράτα για νέα κάρτα" } },
            { "paused", new[] { "Paused", "Παύση" } },
            { "pausedHint", new[] { "Settle the argument, then carry on. The fuse is not burning.", "Λύστε τη διαφωνία και συνεχίστε. Το φιτίλι δεν καίει." } },
            { "resume", new[] { "Carry on", "Συνέχεια" } },
            { "redo", new[] { "Replay this round", "Ξανά αυτός ο γύρος" } },
            { "quit", new[] { "End game", "Τέλος παιχνιδιού" } },
            { "askEnd", new[] { "End the game?", "Τέλος παιχνιδιού;" } },
            { "askEndHint", new[] { "The score of this game will be lost.", "Το σκορ αυτού του παιχνιδιού θα χαθεί." } },
            { "keep", new[] { "Keep playing", "Συνεχίζουμε" } },
            { "undo", new[] { "Undo", "Αναίρεση" } },
            { "unfinished", new[] { "Unfinished game", "Ημιτελές παιχνίδι" } },
            { "newGame", new[] { "New game", "Νέο παιχνίδι" } },
            { "boom", new[] { "Boom!", "Μπουμ!" } },
            { "who", new[] { "Who was holding the phone?", "Ποιος κρατούσε το κινητό;" } },
            { "StartSaid", new[] { "Letters at the start. You could have said:", "Γράμματα στην αρχή. Μπορούσες να πεις:" } },
            { "EndSaid", new[] { "Letters at the end. You could have said:", "Γράμματα στο τέλος. Μπορούσες να πεις:" } },
            { "AnywhereSaid", new[] { "Letters anywhere. You could have said:", "Γράμματα οπουδήποτε. Μπορούσες να πεις:" } },
            { "inCyprus", new[] { "In Cypriot: {0} ({1})", "Στα κυπριακά: {0} ({1})" } },
            { "wins", new[] { "{0} wins", "Νικά: {0}" } },
            { "tie", new[] { "Shared win: {0}", "Ισοπαλία: {0}" } },
            { "fewest", new[] { "Fewest cards after {0} rounds", "Οι λιγότερες κάρτες μετά από {0} γύρους" } },
            { "again", new[] { "Play again", "Παίξτε ξανά" } },
            { "setup", new[] { "Change players", "Αλλαγή παικτών" } },
            { "rule1", new[] { "Roll the die. It decides where the letters go: start, end or anywhere.", "Ρίξε το ζάρι. Δείχνει πού μπαίνουν τα γράμματα: αρχή, τέλος ή οπουδήποτε." } },
            { "rule2", new[] { "Light the fuse. The card turns over and the pomegranate starts to tick.", "Άναψε το φιτίλι. Η κάρτα γυρίζει και το ρόδι αρχίζει το τικ τακ." } },
            { "rule3", new[] { "Shout a word that fits, in any language on the card. Then hand the phone to the next player. Once per round, hold the button to get a new card.", "Φώναξε μια λέξη που ταιριάζει, σε όποια γλώσσα της κάρτας θέλεις. Μετά δώσε το κινητό στον επόμενο. Μια φορά τον γύρο, κράτα το κουμπί για νέα κάρτα." } },
            { "rule4", new[] { "The fuse has a random length. Whoever holds the phone when it bursts takes the card.", "Το φιτίλι έχει τυχαίο μήκος. Όποιος κρατά το κινητό όταν σκάσει, παίρνει την κάρτα." } },
            { "rule5", new[] { "That player starts the next round. After the last round, the fewest cards wins.", "Αυτός ο παίκτης ξεκινά τον επόμενο γύρο. Στο τέλος νικά όποιος έχει τις λιγότερες κάρτες." } },
            { "agree", new[] { "Agree before you start", "Συμφωνήστε πριν ξεκινήσετε" } },
            { "agreeList", new[] { "Do names and plurals count? Can a word be used twice in one round? In Greek, do letters that sound the same count (ι, η, υ)?", "Μετράνε τα κύρια ονόματα και ο πληθυντικός; Λέμε την ίδια λέξη δύο φορές στον ίδιο γύρο; Μετράνε τα γράμματα που ακούγονται ίδια (ι, η, υ);" } },
        };

        public static IEnumerable<string> Keys { get { return table.Keys; } }

        public static string Get(string key) { return table[key][Greek ? 1 : 0]; }
        public static string Get(string key, params object[] args) { return string.Format(Get(key), args); }
    }
}
