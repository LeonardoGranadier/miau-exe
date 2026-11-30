using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ElGato
{
    // Entrega 7: endless run, unlocked after chapter 5. Same scene and rules as the escape, but the five regions
    // cycle forever, speed keeps rising and the goal is a local record. It never touches the campaign save.
    public partial class Chapter5Director
    {
        public static bool Endless;
        public const string EndlessBestKey = "ElGato.EndlessBest", EndlessBestScoreKey = "ElGato.EndlessBestScore";
        public static int BestDistance => PlayerPrefs.GetInt(EndlessBestKey, 0);
        public static int BestScore => PlayerPrefs.GetInt(EndlessBestScoreKey, 0);
        public static bool EndlessUnlocked => GameSave.Unlocked >= 6;

        const float EndlessRegionLength = 220f;

        public static void StartEndless()
        {
            Endless = true;
            SceneManager.LoadScene("Chapter5");
        }

        // Regions cycle; the speed grows a little every 100 m, up to a ceiling.
        int EndlessRegion() => (int)(_distance / EndlessRegionLength) % PhaseLength.Length;
        float EndlessSpeed() => Mathf.Min(7f + _distance * 0.004f, 13.5f) * SpeedScale;
        int EndlessScore() => Mathf.RoundToInt(_distance) + _fish * 10;

        IEnumerator EndlessStory()
        {
            Debug.Log("[Chapter5] Endless run");
            yield return Fade(1f, 0f, 0.6f);
            Toast(Daily.Active ? $"DESAFIO DO DIA: {Daily.TodayChallenge.Goal}" : $"CORRIDA INFINITA  ·  recorde: {BestDistance} m", Palette.Warn, 2.6f);
            // No finish line: the progress bar gives way to the distance and the record.
            var bar = _progressFill != null ? _progressFill.parent : null;
            if (bar != null) bar.gameObject.SetActive(false);
            if (_distText != null) _distText.alignment = TextAlignmentOptions.Center;
            yield return Countdown();
            _touchRoot.gameObject.SetActive(_isTouch);
            _bipTalk.target = _bip.transform;
            _bipTalk.headHeight = 0.9f;
            BeginRun(0f);
        }

        IEnumerator EndlessOver()
        {
            _running = false;
            int dist = Mathf.RoundToInt(_distance), score = EndlessScore();
            bool record = dist > BestDistance;
            if (record) PlayerPrefs.SetInt(EndlessBestKey, dist);
            if (score > BestScore) PlayerPrefs.SetInt(EndlessBestScoreKey, score);
            PlayerPrefs.Save();
            Daily.Report(Daily.Kind.Run, dist);
            Debug.Log($"[Chapter5] Endless over: {dist} m, score {score}, record {record}");
            yield return Wait(0.4f);
            yield return Fade(0f, 0.85f, 0.4f);
            _fader.blocksRaycasts = true;
            var card = UIKit.Stretch(UIKit.Node("EndlessOver", _fader.transform));
            var a = UIKit.Label(card, record ? "NOVO RECORDE!" : "AS MÁQUINAS TE PEGARAM!", 76, record ? Palette.Warn : Palette.Live, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1600, 100));
            var b = UIKit.Label(card, $"{dist} m  ·  {_fish} peixinhos  ·  pontos: {score}\n<size=80%><color=#A8B5C8>Recorde: {BestDistance} m  ·  melhor pontuação: {BestScore}</color></size>",
                36, Palette.Paper);
            UIKit.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1600, 130));
            UIKit.Pop(a.rectTransform, 0.12f, 0.4f);
            if (record) { Sfx.Play("fanfare", 0.5f); Fx.Sparkle(new Vector2(0f, 2f), Palette.Warn, 20, 2.4f); }
            int choice = 0;
            var again = UIKit.Button(card, "Correr de novo", Palette.Glow, Palette.Ink, 34, () => choice = 1, 30);
            UIKit.Place((RectTransform)again.transform, new Vector2(0.5f, 0.5f), new Vector2(-220, -110), new Vector2(400, 90));
            var menu = UIKit.Button(card, "Menu", Palette.Props, Palette.Paper, 34, () => choice = 2, 30);
            UIKit.Place((RectTransform)menu.transform, new Vector2(0.5f, 0.5f), new Vector2(220, -110), new Vector2(300, 90));
            while (choice == 0)
            {
                var k = Controls.Kb;
                if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) choice = 1;
                if (k != null && k.escapeKey.wasPressedThisFrame) choice = 2;
                yield return null;
            }
            if (choice == 2) { Endless = false; GameSave.ToMenu(); yield break; }
            Destroy(card.gameObject);
            _fader.blocksRaycasts = false;
            _fish = 0;
            yield return Fade(0.85f, 0f, 0.3f);
            BeginRun(0f);
        }
    }
}
