using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElGato
{
    public enum Difficulty { Easy, Normal, Hard }

    // Saved across sessions: which chapter you are on, which are unlocked, difficulty and volumes.
    public static class GameSave
    {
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
            get => (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(KDifficulty, 1), 0, 2);
            set { PlayerPrefs.SetInt(KDifficulty, (int)value); PlayerPrefs.Save(); }
        }

        public static string DifficultyName => Difficulty == Difficulty.Easy ? "Fácil" : Difficulty == Difficulty.Hard ? "Difícil" : "Normal";

        // Value for the current difficulty.
        public static float Pick(float easy, float normal, float hard) =>
            Difficulty == Difficulty.Easy ? easy : Difficulty == Difficulty.Hard ? hard : normal;

        public static int Pick(int easy, int normal, int hard) =>
            Difficulty == Difficulty.Easy ? easy : Difficulty == Difficulty.Hard ? hard : normal;

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(KSfx, 0.8f);
            set { PlayerPrefs.SetFloat(KSfx, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(KMusic, 0.6f);
            set { PlayerPrefs.SetFloat(KMusic, Mathf.Clamp01(value)); PlayerPrefs.Save(); Music.ApplyVolume(); }
        }

        public static void EnterChapter(int n)
        {
            PlayerPrefs.SetInt(KChapter, n);
            if (n > Unlocked) PlayerPrefs.SetInt(KUnlocked, n);
            PlayerPrefs.Save();
        }

        public static void NewGame()
        {
            PlayerPrefs.SetInt(KChapter, 1);
            PlayerPrefs.DeleteKey(Chapter4Director.BipKindKey);
            Progress.ResetAll();
            PlayerPrefs.Save();
            SceneManager.LoadScene("Chapter1");
        }

        public static void Continue() => SceneManager.LoadScene("Chapter" + Mathf.Clamp(CurrentChapter, 1, ChapterCount));

        public static void LoadChapter(int n)
        {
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
