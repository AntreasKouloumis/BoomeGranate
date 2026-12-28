using System;
using System.Collections.Generic;
using System.Linq;

namespace BoomeGranate
{
    /// <summary>A shuffled draw pile. A played card stays out until every card that fits the die has been played, also in the next game.</summary>
    public sealed class Deck
    {
        readonly List<Card> pile;
        /// <summary>Played cards, the one played longest ago first.</summary>
        readonly List<Card> used = new List<Card>();
        readonly Random random;

        /// <summary>The Greek letters of the played cards. They are different on every card.</summary>
        public IEnumerable<string> Played { get { return used.Select(c => c.Greek); } }

        public Deck(IEnumerable<Card> cards, Random random, IEnumerable<string> played = null)
        {
            pile = new List<Card>(cards);
            this.random = random;
            foreach (var letters in played ?? Enumerable.Empty<string>())
            {
                int i = pile.FindIndex(c => c.Greek == letters);
                if (i < 0) continue;
                used.Add(pile[i]);
                pile.RemoveAt(i);
            }
            Shuffle();
        }

        /// <summary>Takes the top card that has words for this spot, so a round never starts with an impossible card.</summary>
        public Card Draw(Spot spot)
        {
            var card = pile.Find(c => c.Fits(spot));
            if (card == null)
            {
                // Everything that fits has been played, so take one from the half that was played longest ago.
                var old = used.FindAll(c => c.Fits(spot));
                if (old.Count == 0) throw new InvalidOperationException("No card in the deck fits " + spot);
                card = old[random.Next((old.Count + 1) / 2)];
            }
            pile.Remove(card);
            used.Remove(card);
            used.Add(card);
            return card;
        }

        void Shuffle()
        {
            for (int i = pile.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                var t = pile[i]; pile[i] = pile[j]; pile[j] = t;
            }
        }
    }
}
