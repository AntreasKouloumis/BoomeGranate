using System;
using System.Collections.Generic;

namespace BoomeGranate
{
    /// <summary>Where the letters must sit in the word. Each value is one face pair of the die.</summary>
    public enum Spot { Start, End, Anywhere }

    /// <summary>One syllable in three languages, with example words for the sides of the die it is drawn for.</summary>
    public sealed class Card
    {
        public readonly string Greek, English, Cypriot, CypriotWord, MeaningEnglish, MeaningGreek;
        readonly string[] start, end, anywhere;

        Card(string[] f)
        {
            Greek = f[0]; English = f[1]; Cypriot = f[2];
            start = Words(f[3]); end = Words(f[4]); anywhere = Words(f[5]);
            CypriotWord = f[6]; MeaningEnglish = f[7]; MeaningGreek = f[8];
        }

        static string[] Words(string field) { return field.Length == 0 ? null : field.Split(' '); }

        /// <summary>One Greek and one English word that obey the die, or null when the card is not drawn for this side.</summary>
        public string[] Example(Spot spot)
        {
            return spot == Spot.Start ? start : spot == Spot.End ? end : anywhere ?? start ?? end;
        }

        /// <summary>True when enough common Greek and English words exist for this side of the die.</summary>
        public bool Fits(Spot spot) { return Example(spot) != null; }

        /// <summary>True when the word has the letters on this side. Accents do not count.</summary>
        public static bool Obeys(string word, string letters, Spot spot)
        {
            word = Plain(word);
            if (word.Length <= letters.Length) return false;
            return spot == Spot.Start ? word.StartsWith(letters, StringComparison.Ordinal)
                : spot == Spot.End ? word.EndsWith(letters, StringComparison.Ordinal)
                : word.Contains(letters);
        }

        static string Plain(string word)
        {
            const string Marked = "άέήίόύώϊϋΐΰς", Bare = "αεηιουωιυιυσ";
            var letters = word.ToLowerInvariant().ToCharArray();
            for (int i = 0; i < letters.Length; i++)
            {
                int at = Marked.IndexOf(letters[i]);
                if (at >= 0) letters[i] = Bare[at];
            }
            return new string(letters).ToUpperInvariant();
        }

        /// <summary>Reads Cards.txt: nine fields per line split by '|', '#' starts a comment.</summary>
        public static List<Card> Parse(string text)
        {
            var cards = new List<Card>();
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                var f = line.Split('|');
                if (f.Length != 9) throw new FormatException("Cards.txt needs 9 fields per line: " + line);
                cards.Add(new Card(f));
            }
            return cards;
        }
    }
}
