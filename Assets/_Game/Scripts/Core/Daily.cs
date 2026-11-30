using System;
using UnityEngine;

namespace ElGato
{
    // Desafio diário: one goal per calendar day on one of the extra modes (run, tower or arena), picked from the date
    // so everyone gets the same one. Completing it counts toward a streak of consecutive days.
    public static class Daily
    {
        public enum Kind { Run, Tower, Arena, Live }

        public struct Challenge
        {
            public Kind Kind;
            public int Target;     // metres, floors, or seconds (arena: win under this time)
            public string Title, Goal;
        }

        public const string DoneKey = "ElGato.DailyDone", StreakKey = "ElGato.DailyStreak", BestKey = "ElGato.DailyBest", CountKey = "ElGato.DailyCount";

        // Set while a run was started from the daily menu; cleared by GameSave.ClearModes.
        public static bool Active;

        public static Func<DateTime> Now = () => DateTime.Now; // tests can move the clock

        public static int DayNumber(DateTime d) => d.Year * 10000 + d.Month * 100 + d.Day;
        public static int Today => DayNumber(Now());

        public static Challenge For(DateTime day)
        {
            int seed = DayNumber(day);
            var rng = new System.Random(seed);
            var kind = (Kind)(rng.Next(4));
            switch (kind)
            {
                case Kind.Run:
                    int m = 300 + rng.Next(8) * 100;
                    return new Challenge { Kind = kind, Target = m, Title = "Corrida infinita", Goal = $"Corra {m} m sem ser pego" };
                case Kind.Tower:
                    int f = 3 + rng.Next(5);
                    return new Challenge { Kind = kind, Target = f, Title = "Torre infinita", Goal = $"Suba {f} andares da torre" };
                case Kind.Live:
                    int subs = 40 + rng.Next(7) * 10;
                    return new Challenge { Kind = kind, Target = subs, Title = "Live sem fim", Goal = $"Junte {subs} inscritos numa maratona de lives" };
                default:
                    int s = 240 + rng.Next(5) * 30;
                    return new Challenge { Kind = Kind.Arena, Target = s, Title = "Arena do chefão", Goal = $"Vença a IA em menos de {s / 60}:{s % 60:00}" };
            }
        }

        public static Challenge TodayChallenge => For(Now());
        public static bool DoneToday => PlayerPrefs.GetInt(DoneKey, 0) == Today;
        public static int Streak
        {
            get
            {
                // A streak only survives if yesterday (or today) was done.
                int last = PlayerPrefs.GetInt(DoneKey, 0);
                int yesterday = DayNumber(Now().AddDays(-1));
                return last == Today || last == yesterday ? PlayerPrefs.GetInt(StreakKey, 0) : 0;
            }
        }
        public static int BestStreak => PlayerPrefs.GetInt(BestKey, 0);
        public static int Count => PlayerPrefs.GetInt(CountKey, 0);
        public static bool Unlocked => GameSave.GameFinished;

        public static void Start()
        {
            var c = TodayChallenge;
            if (c.Kind == Kind.Run) { GameSave.ClearModes(); Chapter5Director.StartEndless(); }
            else if (c.Kind == Kind.Live) Chapter4Director.StartEndless();
            else Chapter6Director.StartMode(c.Kind == Kind.Tower ? Chapter6Director.Mode.Tower : Chapter6Director.Mode.Arena);
            Active = true;
        }

        // Called by the modes with their result; returns true when today's challenge was just completed.
        public static bool Report(Kind kind, float value)
        {
            if (!Active || DoneToday) return false;
            var c = TodayChallenge;
            if (c.Kind != kind) return false;
            bool ok = kind == Kind.Arena ? value > 0f && value < c.Target : value >= c.Target;
            if (!ok) return false;
            int streak = Streak + 1;
            PlayerPrefs.SetInt(DoneKey, Today);
            PlayerPrefs.SetInt(StreakKey, streak);
            PlayerPrefs.SetInt(CountKey, Count + 1);
            if (streak > BestStreak) PlayerPrefs.SetInt(BestKey, streak);
            PlayerPrefs.Save();
            Banner.Show("DESAFIO DIÁRIO CUMPRIDO!", $"Sequência: {streak} {(streak == 1 ? "dia" : "dias")} seguidos", Resources.Load<Sprite>("Icons/Icon_Calendar"));
            Sfx.Play("fanfare", 0.5f);
            Debug.Log($"[Daily] Done {Today}: {c.Goal} (streak {streak})");
            return true;
        }
    }
}
