using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElGato
{
    public enum Difficulty { Easy, Normal, Hard, Senior }

    // A point inside a chapter to resume from ("Continuar"). Meaning of the fields is per chapter.
    [Serializable]
    public class Checkpoint
    {
        public int chapter, stage;
        public float f0, f1;
        public int i0, i1, i2, i3;
        public string label; // shown on the menu, e.g. "Dia 2" or "680 m"
    }

    // Saved across sessions: which chapter you are on, which are unlocked, difficulty and volumes.
    public static class GameSave
    {
        const string KCheckpoint = "ElGato.Checkpoint", KEndings = "ElGato.Endings";
        static bool _resuming;

        // ---------------- Checkpoints ----------------

        public static void SaveCheckpoint(Checkpoint c)
        {
            PlayerPrefs.SetString(KCheckpoint, JsonUtility.ToJson(c));
            PlayerPrefs.Save();
            Debug.Log($"[Save] Checkpoint chapter {c.chapter} stage {c.stage} ({c.label})");
        }

        public static Checkpoint PeekCheckpoint()
        {
            var json = PlayerPrefs.GetString(KCheckpoint, "");
            if (string.IsNullOrEmpty(json)) return null;
            var c = JsonUtility.FromJson<Checkpoint>(json);
            return c != null && c.chapter == CurrentChapter ? c : null;
        }

        public static void ClearCheckpoint()
        {
            PlayerPrefs.DeleteKey(KCheckpoint);
            PlayerPrefs.Save();
        }

        // Called once by a chapter on start: the checkpoint to resume from, or null to start from the beginning.
        public static Checkpoint TakeResume(int chapter)
        {
            if (!_resuming) return null;
            _resuming = false;
            var c = PeekCheckpoint();
            return c != null && c.chapter == chapter ? c : null;
        }

        // ---------------- Endings seen (gallery, replays) ----------------

        [Flags] public enum Ending { None = 0, Ch4Kind = 1, Ch4Evil = 2, FinalKind = 4, FinalEvil = 8, FinalSecret = 16 }

        public static Ending EndingsSeen => (Ending)PlayerPrefs.GetInt(KEndings, 0);

        public static void MarkEnding(Ending e)
        {
            if (IsSenior && (e == Ending.FinalKind || e == Ending.FinalEvil || e == Ending.FinalSecret)) PlayerPrefs.SetInt(SeniorFinishedKey, 1);
            PlayerPrefs.SetInt(KEndings, (int)(EndingsSeen | e));
            PlayerPrefs.Save();
        }

        public static bool HasBipChoice => PlayerPrefs.HasKey(Chapter4Director.BipKindKey);

        public const int ChapterCount = 6;
        const string KChapter = "ElGato.Chapter", KUnlocked = "ElGato.Unlocked", KDifficulty = "ElGato.Difficulty";
        const string KSfx = "ElGato.SfxVolume", KMusic = "ElGato.MusicVolume";

        public static readonly string[] ChapterNames =
        {
            "Procura-se Vaga", "O Emprego dos Sonhos", "Por Conta Própria", "A Live", "A Fuga", "O Servidor Central",
        };

        public static int CurrentChapter => PlayerPrefs.GetInt(KChapter, 0);
        public static int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt(KUnlocked, 1), 1, ChapterCount);
        public static bool HasSave => CurrentChapter > 0;

        public static Difficulty Difficulty
        {
            get
            {
                int d = Mathf.Clamp(PlayerPrefs.GetInt(KDifficulty, 1), 0, 3);
                return d == 3 && !SeniorUnlocked ? Difficulty.Hard : (Difficulty)d;
            }
            set { PlayerPrefs.SetInt(KDifficulty, (int)value); PlayerPrefs.Save(); }
        }

        public static string DifficultyName => Difficulty == Difficulty.Easy ? "Fácil" : Difficulty == Difficulty.Hard ? "Difícil" : Difficulty == Difficulty.Senior ? "Sênior" : "Normal";

        // Sênior: unlocked by finishing the game; harder than Difícil everywhere, and terminals have a timer.
        public static bool SeniorUnlocked => GameFinished;
        public static bool IsSenior => Difficulty == Difficulty.Senior;
        public const string SeniorFinishedKey = "ElGato.SeniorFinished";
        public static bool SeniorFinished => PlayerPrefs.GetInt(SeniorFinishedKey, 0) == 1;

        // Next/previous difficulty for the option rows (Sênior only once unlocked).
        public static void CycleDifficulty(int dir)
        {
            int n = SeniorUnlocked ? 4 : 3;
            Difficulty = (Difficulty)(((int)Difficulty + dir + n) % n);
        }

        // Value for the current difficulty.
        public static float Pick(float easy, float normal, float hard) =>
            Difficulty == Difficulty.Easy ? easy : Difficulty >= Difficulty.Hard ? hard : normal;

        public static int Pick(int easy, int normal, int hard) =>
            Difficulty == Difficulty.Easy ? easy : Difficulty >= Difficulty.Hard ? hard : normal;

        // Same, with its own value for Sênior.
        public static float Pick(float easy, float normal, float hard, float senior) => IsSenior ? senior : Pick(easy, normal, hard);
        public static int Pick(int easy, int normal, int hard, int senior) => IsSenior ? senior : Pick(easy, normal, hard);

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(KSfx, 0.8f);
            set { PlayerPrefs.SetFloat(KSfx, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        // Accessibility: text size for dialogues and bubbles (0 normal, 1 large, 2 huge) and fewer screen effects.
        const string KTextSize = "ElGato.TextSize", KReduceFx = "ElGato.ReduceFx";
        public static int TextSize
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KTextSize, 0), 0, 2);
            set { PlayerPrefs.SetInt(KTextSize, (value % 3 + 3) % 3); PlayerPrefs.Save(); }
        }
        public static float TextScale => TextSize == 2 ? 1.4f : TextSize == 1 ? 1.2f : 1f;
        public static string TextSizeName => TextSize == 2 ? "Enorme" : TextSize == 1 ? "Grande" : "Normal";
        public static bool ReduceEffects
        {
            get => PlayerPrefs.GetInt(KReduceFx, 0) == 1;
            set { PlayerPrefs.SetInt(KReduceFx, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(KMusic, 0.6f);
            set { PlayerPrefs.SetFloat(KMusic, Mathf.Clamp01(value)); PlayerPrefs.Save(); Music.ApplyVolume(); }
        }

        public static void EnterChapter(int n)
        {
            var cp = PeekCheckpoint();
            if (CurrentChapter != n || (cp != null && cp.chapter != n)) PlayerPrefs.DeleteKey(KCheckpoint);
            PlayerPrefs.SetInt(KChapter, n);
            if (n > Unlocked) PlayerPrefs.SetInt(KUnlocked, n);
            PlayerPrefs.Save();
        }

        // End of a chapter: unlock the next one and make it the one "Continuar" opens.
        public static void CompleteChapter(int n)
        {
            ClearCheckpoint();
            int next = Mathf.Min(n + 1, ChapterCount);
            if (next > Unlocked) PlayerPrefs.SetInt(KUnlocked, next);
            if (n < ChapterCount)
            {
                PlayerPrefs.SetInt(KChapter, next);
                if (next == 3) { FreelanceCareer.Active = false; Progress.ResetAll(); } // the freelance days start fresh
            }
            PlayerPrefs.Save();
        }

        // The extra modes (endless run, freelancer career) never leak into the campaign.
        public static void ClearModes()
        {
            Chapter5Director.Endless = false;
            FreelanceCareer.Active = false;
            Chapter6Director.CurrentMode = Chapter6Director.Mode.Campaign;
            Daily.Active = false;
            Chapter4Director.Endless = false;
        }

        // Any final ending seen: the post-game extras open up.
        public static bool GameFinished => (EndingsSeen & (Ending.FinalKind | Ending.FinalEvil | Ending.FinalSecret)) != 0;

        public static void NewGame()
        {
            ClearModes();
            _resuming = false;
            ClearCheckpoint();
            PlayerPrefs.SetInt(KChapter, 1);
            PlayerPrefs.DeleteKey(Chapter4Director.BipKindKey);
            PlayerPrefs.DeleteKey(Chapter4Director.BipSecretKey);
            Progress.ResetAll();
            MissionLog.ResetAll();
            PlayerPrefs.Save();
            SceneManager.LoadScene("Chapter1");
        }

        public static void Continue()
        {
            ClearModes();
            _resuming = true;
            SceneManager.LoadScene("Chapter" + Mathf.Clamp(CurrentChapter, 1, ChapterCount));
        }

        public static void LoadChapter(int n)
        {
            ClearModes();
            _resuming = false;
            if (n != CurrentChapter) ClearCheckpoint();
            if (n == 3 && CurrentChapter != 3) Progress.ResetAll();
            SceneManager.LoadScene("Chapter" + n);
        }

        public static void ToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        // Chapter number from a scene name like "Chapter4", or 0.
        public static int ChapterOf(string sceneName) =>
            sceneName.StartsWith("Chapter") && int.TryParse(sceneName.Substring(7), out var n) ? n : 0;
    }
}
