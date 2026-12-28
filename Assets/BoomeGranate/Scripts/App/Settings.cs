using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BoomeGranate
{
    /// <summary>Choices from the setup screen, kept on the phone between sessions.</summary>
    public sealed class Settings
    {
        public const int MinRounds = 3, MaxRounds = 30;
        /// <summary>Shortest and longest burn in seconds for each fuse option.</summary>
        public static readonly Vector2Int[] Fuses = { new Vector2Int(10, 40), new Vector2Int(10, 60), new Vector2Int(20, 90) };

        /// <summary>An empty name shows as "Player N" in the current language.</summary>
        public readonly List<string> Names;
        public int Rounds, FuseOption;
        public bool ShowGreek, ShowCypriot, ShowEnglish;

        public Settings()
        {
            Names = PlayerPrefs.GetString("names", "\n\n").Split('\n').Take(Match.MaxPlayers).ToList();
            while (Names.Count < Match.MinPlayers) Names.Add("");
            Rounds = Mathf.Clamp(PlayerPrefs.GetInt("rounds", 13), MinRounds, MaxRounds);
            FuseOption = Mathf.Clamp(PlayerPrefs.GetInt("fuse", 1), 0, Fuses.Length - 1);
            ShowGreek = PlayerPrefs.GetInt("greek", 1) == 1;
            ShowEnglish = PlayerPrefs.GetInt("english", 1) == 1 || !ShowGreek;
            ShowCypriot = PlayerPrefs.GetInt("cypriot", 1) == 1;
            Texts.Greek = PlayerPrefs.GetInt("uiGreek", Application.systemLanguage == SystemLanguage.Greek ? 1 : 0) == 1;
        }

        public void Save()
        {
            PlayerPrefs.SetString("names", string.Join("\n", Names));
            PlayerPrefs.SetInt("rounds", Rounds);
            PlayerPrefs.SetInt("fuse", FuseOption);
            PlayerPrefs.SetInt("greek", ShowGreek ? 1 : 0);
            PlayerPrefs.SetInt("english", ShowEnglish ? 1 : 0);
            PlayerPrefs.SetInt("cypriot", ShowCypriot ? 1 : 0);
            PlayerPrefs.SetInt("uiGreek", Texts.Greek ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>The unfinished game, or an empty text.</summary>
        public string SavedMatch
        {
            get { return PlayerPrefs.GetString("match", ""); }
            set { PlayerPrefs.SetString("match", value); PlayerPrefs.Save(); }
        }

        /// <summary>Letters of the cards from earlier games, so a new game starts with other cards.</summary>
        public IEnumerable<string> Played
        {
            get { return PlayerPrefs.GetString("played", "").Split(','); }
            set { PlayerPrefs.SetString("played", string.Join(",", value)); PlayerPrefs.Save(); }
        }

        public string NameOf(int i)
        {
            return Names[i].Trim().Length > 0 ? Names[i].Trim() : Texts.Get("player", i + 1);
        }
    }
}
