using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElGato
{
    // Extra mode "Carreira Freelancer": the chapter 3 days without a story or an end. Its own save (Progress uses
    // another key while Active), jobs come back every day, a career rank grows with what you earned in total,
    // every PC part you buy is a permanent pay bonus, and the rent comes every few days. Never touches the campaign.
    public static class FreelanceCareer
    {
        public const string SaveKey = "ElGato.Freelance";
        public const string BestRankKey = "ElGato.FreelanceBestRank", BestEarnedKey = "ElGato.FreelanceBestEarned", BestDayKey = "ElGato.FreelanceBestDay";

        public static readonly string[] Ranks = { "Júnior", "Pleno", "Sênior", "Lenda" };
        public static readonly int[] RankEarned = { 0, 1500, 5000, 12000 };   // total earned to reach each rank
        public static readonly float[] RankPay = { 1f, 1.3f, 1.7f, 2.2f };     // pay multiplier per rank
        public const float PayPerPart = 0.1f;                                  // +10% pay per PC part owned
        public const int RentEvery = 3, RentBase = 40, RentPerRank = 30;

        static bool _active;
        public static bool Active
        {
            get => _active;
            set
            {
                if (_active == value) return;
                _active = value;
                Progress.Unload(); // the next read loads the right save
            }
        }

        public static bool Unlocked => (GameSave.EndingsSeen & (GameSave.Ending.FinalKind | GameSave.Ending.FinalEvil | GameSave.Ending.FinalSecret)) != 0;
        public static bool HasCareer => PlayerPrefs.HasKey(SaveKey);

        public static int BestRank => PlayerPrefs.GetInt(BestRankKey, -1);
        public static int BestEarned => PlayerPrefs.GetInt(BestEarnedKey, 0);
        public static int BestDay => PlayerPrefs.GetInt(BestDayKey, 0);

        public static int RankFor(int earned)
        {
            int r = 0;
            for (int i = 0; i < RankEarned.Length; i++) if (earned >= RankEarned[i]) r = i;
            return r;
        }

        public static int Rank => RankFor(Progress.D.earnedTotal);
        public static string RankName => Ranks[Rank];
        public static int NextRankAt => Rank + 1 < RankEarned.Length ? RankEarned[Rank + 1] : -1;

        public static float PayMultiplier(int rank, int parts) => RankPay[Mathf.Clamp(rank, 0, RankPay.Length - 1)] * (1f + PayPerPart * parts);
        public static float PayMultiplier() => PayMultiplier(Rank, Progress.D.parts.Count);

        public static int RentFor(int rank) => RentBase + RentPerRank * rank;
        public static bool RentDay(int day) => day > 1 && day % RentEvery == 0;

        // A finished job: adds to the lifetime total; returns true when it reached a new rank.
        public static bool AddEarned(int pay)
        {
            int before = Rank;
            Progress.D.earnedTotal += pay;
            Progress.D.jobsTotal++;
            Progress.Save();
            SaveBest();
            return Rank > before;
        }

        public static void SaveBest()
        {
            var d = Progress.D;
            if (Rank > BestRank) PlayerPrefs.SetInt(BestRankKey, Rank);
            if (d.earnedTotal > BestEarned) PlayerPrefs.SetInt(BestEarnedKey, d.earnedTotal);
            if (d.day > BestDay) PlayerPrefs.SetInt(BestDayKey, d.day);
            PlayerPrefs.Save();
        }

        public static void Start(bool fresh)
        {
            Chapter5Director.Endless = false;
            Active = true;
            if (fresh) Progress.ResetAll();
            SceneManager.LoadScene("Chapter3");
        }

        public static string Summary()
        {
            if (!HasCareer) return "";
            bool was = Active;
            Active = true;
            var d = Progress.D;
            string s = $"Dia {d.day}  ·  {RankName}  ·  R$ {d.money}";
            Active = was;
            return s;
        }
    }
}
