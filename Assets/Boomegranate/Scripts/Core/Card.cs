using System;
using System.Collections.Generic;

namespace Boomegranate
{
    /// <summary>Where the letters must sit in the word. Each value is one face pair of the die.</summary>
    public enum Spot { Start, End, Anywhere }

    /// <summary>One syllable in three languages, plus a Cypriot word shown after the explosion.</summary>
    public sealed class Card
    {
        public readonly string Greek, English, Cypriot, CypriotWord, MeaningEnglish, MeaningGreek;
        readonly bool start, end, anywhere;

        public Card(string greek, string english, string cypriot, string spots, string word, string meaningEnglish, string meaningGreek)
        {
            Greek = greek; English = english; Cypriot = cypriot; CypriotWord = word;
            MeaningEnglish = meaningEnglish; MeaningGreek = meaningGreek;
            start = spots.IndexOf('S') >= 0; end = spots.IndexOf('E') >= 0; anywhere = spots.IndexOf('A') >= 0;
        }

        /// <summary>True when enough common Greek and English words exist for this spot.</summary>
        public bool Fits(Spot spot)
        {
            return spot == Spot.Start ? start : spot == Spot.End ? end : anywhere;
        }

        /// <summary>Reads Cards.txt: seven fields per line split by '|', '#' starts a comment.</summary>
        public static List<Card> Parse(string text)
        {
            var cards = new List<Card>();
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                var f = line.Split('|');
                if (f.Length != 7) throw new FormatException("Cards.txt needs 7 fields per line: " + line);
                cards.Add(new Card(f[0], f[1], f[2], f[3], f[4], f[5], f[6]));
            }
            return cards;
        }
    }
}
