using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Boomegranate
{
    public sealed class Player
    {
        public readonly string Name;
        public readonly List<Card> Cards = new List<Card>();
        public Player(string name) { Name = name; }
    }

    public enum Phase { Roll, Light, Burning, Blame, Finished }

    /// <summary>
    /// The rules of one game: roll, light the fuse and draw, burn, then the holder takes the card
    /// and starts the next round. The fewest cards after the last round wins.
    /// </summary>
    public sealed class Match
    {
        public const int MinPlayers = 2, MaxPlayers = 12;

        readonly Deck deck;
        readonly Random random;
        readonly float minFuse, maxFuse;
        Player lastHolder, lastStarter;
        Card lastCard;

        public readonly List<Player> Players;
        public readonly int Rounds;
        public int Round { get; private set; }
        public Phase Phase { get; private set; }
        public Spot Spot { get; private set; }
        public Card Card { get; private set; }
        public Fuse Fuse { get; private set; }
        /// <summary>Null in round 1, when the youngest player starts.</summary>
        public Player Starter { get; private set; }
        /// <summary>The last answer can be taken back until the die is rolled.</summary>
        public bool CanUndo { get { return lastHolder != null; } }
        /// <summary>One new card per round. A replayed round does not bring the chance back.</summary>
        public bool CanRetake { get; private set; }
        /// <summary>Letters of the played cards, for the deck of the next game.</summary>
        public IEnumerable<string> Played { get { return deck.Played; } }

        public Match(IEnumerable<string> names, int rounds, float minFuse, float maxFuse, IEnumerable<Card> cards, Random random, IEnumerable<string> played = null)
        {
            Players = names.Select(n => new Player(n)).ToList();
            if (Players.Count < MinPlayers || Players.Count > MaxPlayers) throw new ArgumentException("2 to 12 players");
            if (rounds < 1) throw new ArgumentException("At least 1 round");
            Rounds = rounds; this.minFuse = minFuse; this.maxFuse = maxFuse; this.random = random;
            deck = new Deck(cards, random, played);
            Round = 1;
            CanRetake = true;
        }

        public Spot Roll()
        {
            Need(Phase.Roll);
            lastHolder = null;
            Spot = (Spot)random.Next(3);
            Phase = Phase.Light;
            return Spot;
        }

        public Card Light()
        {
            Need(Phase.Light);
            Card = deck.Draw(Spot);
            Fuse = new Fuse(minFuse, maxFuse, random);
            Phase = Phase.Burning;
            return Card;
        }

        /// <summary>Puts the card aside and draws another one that fits the die. The fuse keeps burning.</summary>
        public Card Retake()
        {
            Need(Phase.Burning);
            if (!CanRetake) throw new InvalidOperationException("The new card of this round is already used");
            CanRetake = false;
            return Card = deck.Draw(Spot);
        }

        /// <summary>Returns true on the step that sets off the explosion.</summary>
        public bool Burn(float seconds)
        {
            if (Phase != Phase.Burning || !Fuse.Burn(seconds)) return false;
            Phase = Phase.Blame;
            return true;
        }

        /// <summary>Drops the current card and replays the same round.</summary>
        public void CancelRound()
        {
            Need(Phase.Burning);
            Card = null; Fuse = null;
            Phase = Phase.Roll;
        }

        public void GiveCard(Player holder)
        {
            Need(Phase.Blame);
            lastHolder = holder; lastStarter = Starter; lastCard = Card;
            holder.Cards.Add(Card);
            Starter = holder;
            Card = null; Fuse = null;
            CanRetake = true;
            if (Round == Rounds) Phase = Phase.Finished;
            else { Round++; Phase = Phase.Roll; }
        }

        /// <summary>Takes the last card back from its holder and asks again who was holding the phone.</summary>
        public void Undo()
        {
            if (!CanUndo) throw new InvalidOperationException("There is no answer to take back");
            lastHolder.Cards.Remove(lastCard);
            Starter = lastStarter;
            Card = lastCard;
            if (Phase == Phase.Roll) Round--;
            Phase = Phase.Blame;
            lastHolder = null;
        }

        /// <summary>
        /// The score as text. The first line holds rounds, round, both fuse limits and the number of the starter (-1 for none).
        /// Then one line per player: the letters of the cards, a tab, the name. A round that is not finished is played again.
        /// </summary>
        public string Save()
        {
            var head = string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4}", Rounds, Round, minFuse, maxFuse, Players.IndexOf(Starter));
            return head + "\n" + string.Join("\n", Players.Select(p => string.Join(",", p.Cards.Select(c => c.Greek)) + "\t" + p.Name));
        }

        /// <summary>Returns null when the text is empty or does not match the cards.</summary>
        public static Match Load(string saved, IEnumerable<Card> cards, Random random, IEnumerable<string> played = null)
        {
            var lines = (saved ?? "").Split('\n');
            var head = lines[0].Split(' ');
            var n = new float[5];
            if (head.Length != n.Length || lines.Length - 1 < MinPlayers || lines.Length - 1 > MaxPlayers) return null;
            for (int i = 0; i < n.Length; i++) if (!float.TryParse(head[i], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i])) return null;
            var players = lines.Skip(1).Select(l => l.Split(new[] { '\t' }, 2)).ToList();
            if (players.Any(p => p.Length != 2)) return null;

            int rounds = (int)n[0], round = (int)n[1], starter = (int)n[4];
            if (round < 1 || round > rounds || starter >= players.Count) return null;
            var all = cards.ToList();
            var m = new Match(players.Select(p => p[1]), rounds, n[2], n[3], all, random, played) { Round = round };
            for (int i = 0; i < players.Count; i++)
                foreach (var letters in players[i][0].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    m.Players[i].Cards.Add(all.Find(c => c.Greek == letters));
            if (starter >= 0) m.Starter = m.Players[starter];
            bool whole = m.Players.All(p => !p.Cards.Contains(null)) && m.Players.Sum(p => p.Cards.Count) == round - 1;
            return whole ? m : null;
        }

        /// <summary>Everyone tied on the fewest cards.</summary>
        public List<Player> Leaders()
        {
            int fewest = Players.Min(p => p.Cards.Count);
            return Players.Where(p => p.Cards.Count == fewest).ToList();
        }

        public List<Player> Standings() { return Players.OrderBy(p => p.Cards.Count).ToList(); }

        void Need(Phase phase)
        {
            if (Phase != phase) throw new InvalidOperationException("Expected " + phase + ", but the game is at " + Phase);
        }
    }
}
