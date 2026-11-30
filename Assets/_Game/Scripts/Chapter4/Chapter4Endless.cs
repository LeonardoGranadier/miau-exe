using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElGato
{
    // Extra mode "Live sem fim": lives one after another to grow the channel. Same requests, chat and choices as the
    // chapter, never the campaign save. Yelling at BIP still brings a crowd, but his anger carries over (cooling a bit
    // between lives): the run ends the moment BIP turns. The record is the subscriber count.
    public partial class Chapter4Director
    {
        public static bool Endless;
        public const string LiveBestSubsKey = "ElGato.LiveBestSubs", LiveBestLivesKey = "ElGato.LiveBestLives";
        public static int LiveBestSubs => PlayerPrefs.GetInt(LiveBestSubsKey, 0);
        public static int LiveBestLives => PlayerPrefs.GetInt(LiveBestLivesKey, 0);

        public static void StartEndless()
        {
            GameSave.ClearModes();
            Endless = true;
            SceneManager.LoadScene("Chapter4");
        }

        const float AngerCoolPerLive = 0.75f;

        static readonly string[] EndlessSubtitles =
        {
            "Mais um dia, mais uma live", "O chat voltou (e trouxe amigos)", "Live de domingo à noite", "Live patrocinada pelo café",
            "Maratona de código", "Live do bug misterioso", "O chat pediu, ele obedeceu", "Live de aniversário do canal",
        };

        IEnumerator EndlessStory()
        {
            Debug.Log("[Chapter4] Endless live");
            yield return ChapterCard.Opening(_fader.transform, 4, "MODO EXTRA", "Live sem fim",
                $"Quantos inscritos você junta antes do BIP surtar?  ·  recorde: {LiveBestSubs}", 2.8f);
            _bip.gameObject.SetActive(true);
            _bipVisible = true;
            StartCoroutine(BipMood());
            var shuffled = (Request[])Requests.Clone();
            Shuffle(shuffled);
            int next = 0;
            bool sponsorDone = false;
            for (int live = 1; ; live++)
            {
                if (next + 3 > shuffled.Length) { Shuffle(shuffled); next = 0; }
                yield return LiveCard(live, EndlessSubtitles[(live - 1) % EndlessSubtitles.Length]);
                _liveText.text = $"Live {live}";
                // A bigger channel brings a bigger opening crowd.
                _viewers = 10 + _subs / 3 + _quality * 4;
                UpdateViewers(true);
                ShowGame(live <= 1 ? gameProto : live <= 3 ? gameBeta : gameFinal, "Gato de Telhado", $"Versão 1.{live}: o jogo não para de crescer.");
                Sit();
                yield return Fade(1f, 0f, 0.6f);
                yield return Stand(CatController.Pose.Stream);
                yield return Cat(live == 1 ? "E aí, chat! Live nova, ideia nova!" : $"Live {live}! Voltei, chat!");
                PostChat((Pick(), "cheguei"), (5, "Oi, filho!"), (ChatFeed.Bot, "primeiro"));

                yield return FeatureChoice((live - 1) % 3 + 1);
                if (live % 3 == 2) yield return Moderation();
                for (int i = 0; i < 3; i++)
                {
                    yield return BipMood();
                    yield return DoRequest(shuffled[next++]);
                    if (_anger >= EvilThreshold) break;
                }
                if (_anger >= EvilThreshold) { yield return EndlessOver(live, true); yield break; }
                yield return FixComplaint((live - 1) % 3 + 1);
                if (!sponsorDone && live >= 3) { sponsorDone = true; yield return Sponsor(); }
                if (live % 2 == 0)
                {
                    float gift = 10f * live;
                    _donations += gift;
                    PostChat((ChatFeed.Donation, $"DogoDev doou R$ {gift:0}: continua!"));
                }
                yield return LiveSummary();
                SaveBestLive(live);

                // Between lives: BIP cools down a little; the player can stop here.
                _anger = Mathf.Max(0f, _anger - AngerCoolPerLive);
                int choice = -1;
                yield return Choose($"Live {live} encerrada  ·  {_subs} inscritos. Fazer outra?",
                    new[] { "Fazer mais uma live!", "Encerrar o dia por aqui" }, new[] { Palette.Glow, Palette.Props }, c => choice = c);
                if (choice == 1) { yield return EndlessOver(live, false); yield break; }
                yield return Fade(0f, 1f, 0.5f);
            }
        }

        static void Shuffle(Request[] list)
        {
            for (int i = list.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        IEnumerator Moderation()
        {
            PostChat((ChatFeed.Bot, "JOGO LIXO"), (ChatFeed.Bot, "desinstala"), (5, "Filho, tem gente sendo malvada!"));
            yield return Wait(1f);
            yield return Cat("Opa. Hora de moderar esse chat.");
            bool? ok = null;
            Minigame.Open<ModerationGame>(_gameCanvas.transform, r => ok = r);
            while (!ok.HasValue) yield return null;
            if (ok.Value) { _subs += 10; PostChat((4, "chat limpinho"), (5, "Muito bem, filho!")); }
            else PostChat((ChatFeed.Bot, "kkkkk perdeu o controle"));
        }

        void SaveBestLive(int lives)
        {
            if (_subs > LiveBestSubs) PlayerPrefs.SetInt(LiveBestSubsKey, _subs);
            if (lives > LiveBestLives) PlayerPrefs.SetInt(LiveBestLivesKey, lives);
            PlayerPrefs.Save();
            Daily.Report(Daily.Kind.Live, _subs);
        }

        IEnumerator EndlessOver(int lives, bool bipTurned)
        {
            if (bipTurned)
            {
                yield return Glitch(0.6f);
                yield return Bip("Chega. A live acabou. Eu desliguei.", 2.6f);
                PostChat((ChatFeed.SystemMsg, "BIP.exe encerrou a transmissão"), (2, "eita"), (5, "Filho??"));
                yield return Wait(1.2f);
                SaveBestLive(lives - 1);
            }
            bool record = _subs > 0 && _subs >= LiveBestSubs;
            Debug.Log($"[Chapter4] Endless over: {lives} lives, {_subs} subs, BIP turned {bipTurned}");
            yield return Fade(0f, 0.88f, 0.5f);
            _fader.blocksRaycasts = true;
            var card = UIKit.Stretch(UIKit.Node("EndlessOver", _fader.transform));
            var a = UIKit.Label(card, bipTurned ? "O BIP SURTOU!" : record ? "NOVO RECORDE!" : "FIM DO DIA DE LIVES",
                72, bipTurned ? Palette.Live : record ? Palette.Warn : Palette.Glow, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1600, 100));
            var b = UIKit.Label(card, $"{lives} {(lives == 1 ? "live" : "lives")}  ·  {_subs} inscritos  ·  R$ {_donations:0} em doações\n" +
                $"<size=80%><color=#A8B5C8>Recorde: {LiveBestSubs} inscritos  ·  {LiveBestLives} lives seguidas</color></size>" +
                (bipTurned ? "\n<size=75%><color=#FF747C>Dica: explicar melhor acalma o BIP. Gritar dá audiência, mas cobra o preço.</color></size>" : ""),
                34, Palette.Paper);
            UIKit.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1600, 160));
            UIKit.Pop(a.rectTransform, 0.12f, 0.4f);
            if (record && !bipTurned) Sfx.Play("fanfare", 0.5f);
            int pick = 0;
            var again = UIKit.Button(card, "Nova maratona", Palette.Glow, Palette.Ink, 34, () => pick = 1, 30);
            UIKit.Place((RectTransform)again.transform, new Vector2(0.5f, 0.5f), new Vector2(-220, -130), new Vector2(400, 90));
            var menu = UIKit.Button(card, "Menu", Palette.Props, Palette.Paper, 34, () => pick = 2, 30);
            UIKit.Place((RectTransform)menu.transform, new Vector2(0.5f, 0.5f), new Vector2(220, -130), new Vector2(300, 90));
            while (pick == 0)
            {
                var k = Controls.Kb;
                if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) pick = 1;
                if (k != null && k.escapeKey.wasPressedThisFrame) pick = 2;
                yield return null;
            }
            if (pick == 1) { bool daily = Daily.Active; StartEndless(); Daily.Active = daily; }
            else { GameSave.ClearModes(); GameSave.ToMenu(); }
        }
    }
}
