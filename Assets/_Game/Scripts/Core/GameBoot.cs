using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElGato
{
    // Runs on every scene load: saves which chapter you are on, adds the pause menu and starts its music.
    public static class GameBoot
    {
        static readonly string[] ChapterMusic = { "", "quarto", "escritorio", "bairro", "live", "fuga", "torre" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            // Phones default to 30 fps, which makes the scrolling run judder and tires the eyes.
            Application.targetFrameRate = 60;
#endif
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            Time.timeScale = 1f;
            // The scenes' EventSystem starts a drag after 10 px. On a phone that is under 1 mm, so a normal tap on a
            // button inside a scrolling list (answer choices, code lines) turns into a scroll and the tap is lost.
            // Use ~10 dp instead (about 1.6 mm, like Android's own touch slop).
            foreach (var es in Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None))
                es.pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt(UIKit.Dp(10f)));
            int chapter = GameSave.ChapterOf(scene.name);
            if (chapter > 0)
            {
                if (!(chapter == 5 && Chapter5Director.Endless) && !(chapter == 3 && FreelanceCareer.Active) && !(chapter == 6 && Chapter6Director.ExtraMode) && !(chapter == 4 && Chapter4Director.Endless)) GameSave.EnterChapter(chapter); // extra modes are not the campaign
                PauseMenu.Ensure();
                Music.Play(ChapterMusic[Mathf.Clamp(chapter, 0, ChapterMusic.Length - 1)]);
            }
            else if (scene.name == "MainMenu") Music.Play("menu");
        }
    }
}
