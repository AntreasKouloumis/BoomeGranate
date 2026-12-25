using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Boomegranate
{
    public class RulesTests
    {
        static List<Card> Cards()
        {
            return Card.Parse(File.ReadAllText("Assets/Boomegranate/Resources/Boomegranate/Cards.txt"));
        }

        static Match NewMatch(int players = 3, int rounds = 13, int seed = 1)
        {
            return new Match(Enumerable.Range(1, players).Select(i => "P" + i), rounds, 10, 60, Cards(), new Random(seed));
        }

        static void PlayRound(Match m, Player loser)
        {
            m.Roll(); m.Light();
            while (!m.Burn(.1f)) { }
            m.GiveCard(loser);
        }

        [Test] public void DeckIsLargeEnoughForEverySpot()
        {
            var cards = Cards();
            Assert.GreaterOrEqual(cards.Count, 110);
            foreach (Spot s in Enum.GetValues(typeof(Spot))) Assert.GreaterOrEqual(cards.Count(c => c.Fits(s)), 60, s.ToString());
        }

        [Test] public void EveryCardHasAllThreeLanguages()
        {
            foreach (var c in Cards())
                foreach (var text in new[] { c.Greek, c.English, c.Cypriot, c.CypriotWord, c.MeaningEnglish, c.MeaningGreek })
                    Assert.IsNotEmpty(text);
        }

        [Test] public void ExamplesObeyTheDie()
        {
            foreach (var c in Cards())
                foreach (Spot spot in Enum.GetValues(typeof(Spot)))
                {
                    if (!c.Fits(spot)) continue;
                    var said = c.Example(spot);
                    Assert.AreEqual(2, said.Length, c.Greek);
                    Assert.IsTrue(Card.Obeys(said[0], c.Greek, spot), said[0] + " " + spot);
                    Assert.IsTrue(Card.Obeys(said[1], c.English, spot), said[1] + " " + spot);
                }
        }

        [Test] public void EveryCardWorksAnywhere()
        {
            foreach (var c in Cards())
            {
                Assert.IsTrue(c.Fits(Spot.Anywhere), c.Greek);
                Assert.IsTrue(Card.Obeys(c.CypriotWord, c.Cypriot, Spot.Anywhere), c.CypriotWord);
            }
        }

        [Test] public void AccentsDoNotCount()
        {
            Assert.IsTrue(Card.Obeys("παππούς", "ΟΥΣ", Spot.End));
            Assert.IsTrue(Card.Obeys("φαΐν", "ΦΑΙ", Spot.Start));
            Assert.IsFalse(Card.Obeys("τεράτσιν", "ΕΡΑ", Spot.End));
            Assert.IsFalse(Card.Obeys("ΟΥΣ", "ΟΥΣ", Spot.End));
        }

        [Test] public void DrawnCardAlwaysFitsAndDoesNotRepeat()
        {
            var deck = new Deck(Cards(), new Random(3));
            var seen = new HashSet<Card>();
            for (int i = 0; i < 60; i++)
            {
                var spot = (Spot)(i % 3);
                var c = deck.Draw(spot);
                Assert.IsTrue(c.Fits(spot));
                Assert.IsTrue(seen.Add(c));
            }
        }

        [Test] public void OldCardsComeBackWhenNoCardFits()
        {
            var deck = new Deck(Cards(), new Random(3));
            for (int i = 0; i < 500; i++) Assert.IsTrue(deck.Draw(Spot.End).Fits(Spot.End));
        }

        [Test] public void CypriotWordsAreUsedOnce()
        {
            CollectionAssert.AllItemsAreUnique(Cards().Select(c => c.CypriotWord));
            CollectionAssert.AllItemsAreUnique(Cards().Select(c => c.Greek));
        }

        [Test] public void NextGameStartsWithOtherCards()
        {
            var r = new Random(5);
            string[] played = null, last = new string[0];
            for (int game = 0; game < 200; game++)
            {
                var deck = new Deck(Cards(), r, played);
                var now = Enumerable.Range(0, 13).Select(i => deck.Draw((Spot)r.Next(3)).Greek).ToArray();
                CollectionAssert.AllItemsAreUnique(now);
                CollectionAssert.IsEmpty(now.Intersect(last));
                played = deck.Played.ToArray(); last = now;
            }
            Assert.AreEqual(Cards().Count, played.Length);
        }

        [Test] public void WrongAnswerCanBeTakenBack()
        {
            var m = NewMatch(3, 2);
            Assert.IsFalse(m.CanUndo);
            PlayRound(m, m.Players[0]);
            var card = m.Players[0].Cards[0];
            m.Undo();
            Assert.AreEqual(Phase.Blame, m.Phase);
            Assert.AreEqual(1, m.Round);
            Assert.IsNull(m.Starter);
            Assert.AreSame(card, m.Card);
            Assert.AreEqual(0, m.Players[0].Cards.Count);
            Assert.Throws<InvalidOperationException>(m.Undo);
            m.GiveCard(m.Players[2]);
            Assert.AreSame(m.Players[2], m.Starter);
            m.Roll();
            Assert.IsFalse(m.CanUndo);
            m.Light(); m.CancelRound();
            Assert.IsFalse(m.CanUndo);
            PlayRound(m, m.Players[2]);
            Assert.AreEqual(Phase.Finished, m.Phase);
            m.Undo();
            Assert.AreEqual(2, m.Round);
            m.GiveCard(m.Players[1]);
            Assert.AreEqual(Phase.Finished, m.Phase);
            CollectionAssert.AreEqual(new[] { 0, 1, 1 }, m.Players.Select(p => p.Cards.Count));
        }

        [Test] public void SavedGameCarriesOn()
        {
            var m = new Match(new[] { "Maria", "Player 2", "Κώστας, ο\tΒ" }, 5, 10, 40, Cards(), new Random(2));
            PlayRound(m, m.Players[2]); PlayRound(m, m.Players[0]); PlayRound(m, m.Players[2]);
            m.Roll(); m.Light();
            var n = Match.Load(m.Save(), Cards(), new Random(3), m.Played);
            Assert.AreEqual(m.Save(), n.Save());
            Assert.AreEqual(4, n.Round);
            Assert.AreEqual(Phase.Roll, n.Phase);
            Assert.AreEqual("Κώστας, ο\tΒ", n.Starter.Name);
            Assert.IsFalse(n.CanUndo);
            PlayRound(n, n.Players[1]); PlayRound(n, n.Players[1]);
            Assert.AreEqual(Phase.Finished, n.Phase);
            Assert.AreEqual(5, n.Players.SelectMany(p => p.Cards).Select(c => c.Greek).Distinct().Count());
        }

        [Test] public void DamagedSaveIsIgnored()
        {
            var m = NewMatch();
            PlayRound(m, m.Players[1]);
            var good = m.Save();
            Assert.IsNotNull(Match.Load(good, Cards(), new Random(1)));
            foreach (var bad in new[] { null, "", "x", good.Replace("13 2", "13 3"), good.Replace("13 2", "1 2"), good.Split('\n')[0], good.Replace("\t", " "), good.Replace(m.Players[1].Cards[0].Greek, "QQ") })
                Assert.IsNull(Match.Load(bad, Cards(), new Random(1)), bad);
        }

        [Test] public void DieIsFair()
        {
            var cards = Cards();
            var count = new int[3];
            for (int seed = 0; seed < 6000; seed++) count[(int)new Match(new[] { "A", "B" }, 1, 1, 2, cards, new Random(seed)).Roll()]++;
            foreach (int n in count) Assert.That(n, Is.InRange(1800, 2200));
        }

        [Test] public void FuseStaysInRangeAndFiresOnce()
        {
            var r = new Random(9);
            float low = 99, high = 0;
            for (int i = 0; i < 3000; i++)
            {
                var f = new Fuse(10, 60, r);
                Assert.That(f.Length, Is.InRange(10f, 60f));
                low = Math.Min(low, f.Length); high = Math.Max(high, f.Length);
            }
            Assert.Less(low, 11); Assert.Greater(high, 59);
            var fuse = new Fuse(1, 1, r);
            Assert.IsFalse(fuse.Burn(.5f));
            Assert.IsTrue(fuse.Burn(.6f));
            Assert.IsFalse(fuse.Burn(.6f));
        }

        [Test] public void PausedFuseDoesNotBurn()
        {
            var fuse = new Fuse(1, 1, new Random(1)) { Paused = true };
            Assert.IsFalse(fuse.Burn(100));
            Assert.AreEqual(0, fuse.Burned);
        }

        [Test] public void HolderTakesTheCardAndStartsNextRound()
        {
            var m = NewMatch();
            Assert.IsNull(m.Starter);
            PlayRound(m, m.Players[1]);
            Assert.AreEqual(1, m.Players[1].Cards.Count);
            Assert.AreSame(m.Players[1], m.Starter);
            Assert.AreEqual(2, m.Round);
            Assert.AreEqual(Phase.Roll, m.Phase);
        }

        [Test] public void FewestCardsWinsAfterTheLastRound()
        {
            var m = NewMatch(3, 4);
            PlayRound(m, m.Players[0]); PlayRound(m, m.Players[0]); PlayRound(m, m.Players[1]);
            Assert.AreNotEqual(Phase.Finished, m.Phase);
            PlayRound(m, m.Players[0]);
            Assert.AreEqual(Phase.Finished, m.Phase);
            CollectionAssert.AreEqual(new[] { m.Players[2] }, m.Leaders());
            CollectionAssert.AreEqual(new[] { m.Players[2], m.Players[1], m.Players[0] }, m.Standings());
        }

        [Test] public void TieSharesTheWin()
        {
            var m = NewMatch(3, 1);
            PlayRound(m, m.Players[0]);
            Assert.AreEqual(2, m.Leaders().Count);
        }

        [Test] public void OneNewCardPerRound()
        {
            var m = NewMatch();
            for (int round = 1; round <= 6; round++)
            {
                var spot = m.Roll();
                Assert.IsTrue(m.CanRetake);
                Assert.Throws<InvalidOperationException>(() => m.Retake());
                var first = m.Light();
                m.Burn(3);
                float length = m.Fuse.Length;
                var second = m.Retake();
                Assert.AreNotSame(first, second);
                Assert.AreSame(second, m.Card);
                Assert.IsTrue(second.Fits(spot));
                Assert.AreEqual(3, m.Fuse.Burned, .001f);
                Assert.AreEqual(length, m.Fuse.Length);
                Assert.IsFalse(m.CanRetake);
                Assert.Throws<InvalidOperationException>(() => m.Retake());
                Assert.IsTrue(m.Played.Contains(first.Greek) && m.Played.Contains(second.Greek));
                while (!m.Burn(.1f)) { }
                m.GiveCard(m.Players[0]);
                Assert.AreSame(second, m.Players[0].Cards.Last());
                Assert.AreEqual(round, m.Players[0].Cards.Count);
            }
        }

        [Test] public void ReplayedRoundKeepsTheNewCardUsed()
        {
            var m = NewMatch();
            m.Roll(); m.Light(); m.Retake(); m.CancelRound();
            m.Roll(); m.Light();
            Assert.IsFalse(m.CanRetake);
            while (!m.Burn(.1f)) { }
            m.GiveCard(m.Players[1]);
            Assert.IsTrue(m.CanRetake);
        }

        [Test] public void CancelledRoundIsReplayed()
        {
            var m = NewMatch();
            m.Roll(); m.Light(); m.CancelRound();
            Assert.AreEqual(1, m.Round);
            Assert.AreEqual(Phase.Roll, m.Phase);
            Assert.AreEqual(0, m.Players.Sum(p => p.Cards.Count));
        }

        [Test] public void StepsOutOfOrderAreRejected()
        {
            var m = NewMatch();
            Assert.Throws<InvalidOperationException>(() => m.Light());
            Assert.Throws<InvalidOperationException>(() => m.GiveCard(m.Players[0]));
            Assert.Throws<ArgumentException>(() => NewMatch(1));
            Assert.Throws<ArgumentException>(() => NewMatch(13));
        }
    }
}
