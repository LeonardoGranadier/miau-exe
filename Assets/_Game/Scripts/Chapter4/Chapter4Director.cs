using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ElGato
{
    // Chapter 4 - "A Live": three livestreams building the game with BIP, the AI helper.
    // How you treat BIP (yell, repeat, explain better) decides the ending.
    public partial class Chapter4Director : MonoBehaviour
    {
        [SerializeField] Material spriteMaterial;
        [Header("Rooms")]
        [SerializeField] Sprite streamerRoomArt;
        [SerializeField] Sprite dominatedRoomArt;
        [SerializeField] Sprite chairArmArt;
        [Header("El Gato")]
        [SerializeField] Sprite catArt;
        [SerializeField] Sprite catTyping, catStream, catYell, catFacepalm, catScared, catHappy;
        [SerializeField] float catHeight = 3.7f;
        [Header("BIP")]
        [SerializeField] Sprite bipNormal, bipConfused, bipGlitch, bipEvil;
        [Header("Stream")]
        [SerializeField] Sprite gameProto, gameBeta, gameFinal;
        [SerializeField] Sprite[] avatars;

        const float CamY = 0.6f, RoomH = 9.2f;
        static readonly Vector2 SeatPos = new Vector2(2.4f, -0.445f);
        const float EvilThreshold = GameTuning.BipEvilThreshold;

        class Request
        {
            public string Ask, Wrong, Fixed, Better, Detail;
            public string[] ChatWrong;
        }

        static readonly Request[] Requests =
        {
            new Request
            {
                Ask = "BIP, deixa o meu gato mais bonito.",
                Wrong = "Pronto! Adicionei um chapéu de cowboy. No céu. Gigante.",
                ChatWrong = new[] { "KKKKKK o chapéu", "é arte moderna", "o gato continua uma batata" },
                Fixed = "Corrigido: agora o gato tem orelhas e um rabo de verdade.",
                Detail = "Desenha o GATO: cinza, orelhas pontudas, moletom e cara de cansado.",
                Better = "Entendi! Gato cinza, orelhas, rabo, moletom e olheiras. Igual a você!",
            },
            new Request
            {
                Ask = "Agora coloca uma cidade no fundo.",
                Wrong = "Cidade adicionada! (é uma cidade de 1 prédio)",
                ChatWrong = new[] { "cidade do interior KKK", "1 prédio", "o prédio tá flutuando?" },
                Fixed = "Agora tem 5 prédios. 4 deles são iguais.",
                Detail = "Cidade À NOITE, vista do telhado: lua, prédios com janelas acesas e caixas d'água.",
                Better = "Cidade noturna com lua, janelas acesas e caixas d'água. Cidade de verdade!",
            },
            new Request
            {
                Ask = "BIP, coloca pulo duplo no gato.",
                Wrong = "Pulo duplo feito: o gato pula duas vezes... ao mesmo tempo. E some.",
                ChatWrong = new[] { "CADÊ O GATO", "bug ou feature?", "ele foi pra outra dimensão" },
                Fixed = "O gato voltou. Pula duas vezes. Uma de cada vez.",
                Detail = "Pulo duplo: o segundo pulo só no ar, uma vez, e reseta quando encosta no chão.",
                Better = "Pulo duplo com animação, poeirinha no chão e som de 'boing'!",
            },
            new Request
            {
                Ask = "O jogo tá lento. Deixa mais rápido.",
                Wrong = "Removi todos os comentários do código. Agora está 0,0001% mais rápido.",
                ChatWrong = new[] { "eficiência máxima", "continua travando kkk", "IA de qualidade" },
                Fixed = "Otimizei! Agora roda a 60 FPS... nos PCs da NASA.",
                Detail = "O que pesa é o Update criando objetos todo quadro e as texturas separadas. Ataca isso.",
                Better = "Tirei a criação de objetos do Update e juntei as texturas num atlas. 60 FPS no seu PC!",
            },
            new Request
            {
                Ask = "Faz um chefe final bem assustador.",
                Wrong = "Chefe final criado: um buldogue de terno que rouba os seus pontos.",
                ChatWrong = new[] { "KKKKKKK É O EX-CHEFE DELE", "baseado em fatos reais", "eu jogaria só por isso" },
                Fixed = "Mantive o buldogue. O chat amou. Agora ele também rouba o seu café.",
                Detail = "Chefe final: o buldogue rouba os pontos e você recupera pulando na cabeça dele 3 vezes.",
                Better = "Buldogue chefe com 3 fases de luta. Na última ele foge com a caneca!",
            },
            new Request
            {
                Ask = "Faz o gato dançar no final da fase.",
                Wrong = "O gato agora dança a Macarena. Em loop. Pra sempre.",
                ChatWrong = new[] { "EU AMEI", "pra sempre???", "o PC dele vai explodir" },
                Fixed = "Dança pronta. Só uma vez, prometo.",
                Detail = "Uma dança curta de vitória, 3 segundos, e depois volta pro menu.",
                Better = "Dancinha de vitória de 3 segundos com confete. Perfeita!",
            },
            new Request
            {
                Ask = "BIP, coloca uma música épica no jogo.",
                Wrong = "Música adicionada! Sou eu cantando 'piu piu piu' em loop.",
                ChatWrong = new[] { "KKKKK piu piu", "minha cabeça dói", "o BIP canta mal" },
                Fixed = "Troquei por música de elevador. Épica... pra um elevador.",
                Detail = "Música de ação: rápida, bateria e baixo, uns 150 BPM, pra fase dos telhados.",
                Better = "Música de ação a 150 BPM com bateria e baixo. Ficou pesada!",
            },
            new Request
            {
                Ask = "Traduz o jogo pro inglês.",
                Wrong = "Traduzido! O título agora é 'Cat of Roof Tile' e 'pular' virou 'to jump of the cat'.",
                ChatWrong = new[] { "CAT OF ROOF TILE KKKK", "tradutor de 2009", "to jump of the cat" },
                Fixed = "Agora é 'Rooftop Cat'. Mas o menu ficou em alemão.",
                Detail = "Traduz pra um inglês natural, título 'Rooftop Cat', e usa os mesmos termos no jogo todo.",
                Better = "'Rooftop Cat' com textos naturais e consistentes. Ready to ship!",
            },
        };

        static readonly string[] YellLines =
        {
            "TÁ ERRADO DE NOVO, BIP!", "QUE ISSO?! EU PEDI OUTRA COISA!", "VOCÊ É UMA IA OU UMA TORRADEIRA?!",
            "PRESTA ATENÇÃO, BIP!", "MEU DEUS, BIP! SÉRIO?!", "ATÉ O ESTAGIÁRIO FAZIA MELHOR!",
        };

        Camera _cam;
        SpriteRenderer _bg, _bip, _chairArm;
        CatController _cat;
        SpeechBubble _catTalk, _bipTalk;
        ChatFeed _chat;
        Canvas _hud, _overlay, _gameCanvas;
        RectTransform _hudRect, _stream, _choices, _toast;
        TextMeshProUGUI _viewersText, _liveText, _yellText, _previewCaption, _patchText, _toastText;
        Image _preview, _redFlash;
        CanvasGroup _fader, _streamGroup;
        Coroutine _toastTween;
        Vector3 _bipHome;
        int _viewers = 3, _shownViewers = 3, _yells, _quality, _live;
        float _anger;
        bool _bipVisible;
        float _roomW = 16.35f;

        void Awake()
        {
            SpriteFactory.SpriteMaterial = spriteMaterial;
            ModerationGame.Avatars = avatars;
            _cam = Camera.main;
            if (_cam == null) _cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.transform.position = new Vector3(0f, CamY, -10f);
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.Ink;
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            BuildRoom();
            BuildCharacters();
            BuildHud();
            _gameCanvas = UIKit.CreateCanvas("Minigames", 20);
            BuildOverlay();
        }

        void Start() => StartCoroutine(Story());

        Vector2 Img(float px, float py) => new Vector2((px / 1672f - 0.5f) * _roomW, CamY + (0.5f - py / 941f) * RoomH);
        float FloorY => Img(0, 805).y;

        void BuildRoom()
        {
            var room = new GameObject("Room").transform;
            if (streamerRoomArt != null)
            {
                _bg = SpriteFactory.Make("Background", room, streamerRoomArt, new Vector3(0f, CamY, 0f), 0);
                float s = RoomH / streamerRoomArt.bounds.size.y;
                _bg.transform.localScale = new Vector3(s, s, 1f);
                _roomW = streamerRoomArt.bounds.size.x * s;
                // Living room: monitors, the AO VIVO sign, ring light, PC fans and the LED strip.
                Pulse.On(SpriteFactory.GlowAt("Monitor1", room, Img(1120, 460), 2.6f, Palette.WithAlpha(Palette.Glow, 0.16f), 1), 1.3f, 0.4f, 0.04f);
                Pulse.On(SpriteFactory.GlowAt("Monitor2", room, Img(1320, 460), 2.6f, Palette.WithAlpha(Palette.Glow, 0.16f), 1), 1.7f, 0.4f);
                Pulse.On(SpriteFactory.GlowAt("LiveSign", room, Img(1255, 300), 2.2f, Palette.WithAlpha(Palette.Live, 0.3f), 1), 2.2f, 0.55f, 0.05f);
                Pulse.On(SpriteFactory.GlowAt("RingLight", room, Img(1465, 400), 2f, Palette.WithAlpha(Palette.Paper, 0.2f), 1), 0.8f, 0.2f);
                Pulse.On(SpriteFactory.GlowAt("PcFans", room, Img(1395, 690), 1.6f, Palette.WithAlpha(Palette.Glow, 0.35f), 1), 3.2f, 0.5f);
                for (int i = 0; i < 6; i++)
                    Pulse.On(SpriteFactory.GlowAt("Led", room, Img(420 + i * 220, 62), 1.8f, Palette.WithAlpha(Palette.Purple, 0.28f), 1), 1.6f, 0.5f);
                if (chairArmArt != null)
                {
                    _chairArm = SpriteFactory.Make("ChairArm", room, chairArmArt, Img(1010, 600), 40);
                    _chairArm.transform.localScale = new Vector3(s, s, 1f);
                    _chairArm.enabled = false;
                }
            }
            else
            {
                SpriteFactory.Rect("Wall", room, new Vector2(0, 2), new Vector2(40, 9.2f), Palette.Wall, 0);
                SpriteFactory.Rect("Floor", room, new Vector2(0, -4.6f), new Vector2(40, 4), Palette.Floor, 1);
            }
        }

        void BuildCharacters()
        {
            var go = new GameObject("ElGato");
            go.transform.position = new Vector3(SeatPos.x, FloorY - SeatPos.y, 0f);
            _cat = go.AddComponent<CatController>();
            _cat.Init(catArt, catHeight);
            _cat.SetPoseSprite(CatController.Pose.Typing, catTyping);
            _cat.SetPoseSprite(CatController.Pose.Stream, catStream);
            _cat.SetPoseSprite(CatController.Pose.Yell, catYell);
            _cat.SetPoseSprite(CatController.Pose.Facepalm, catFacepalm);
            _cat.SetPoseSprite(CatController.Pose.Scared, catScared);
            _cat.SetPoseSprite(CatController.Pose.Happy, catHappy);
            _cat.inputEnabled = false;

            _bip = SpriteFactory.Make("BIP", null, bipNormal != null ? bipNormal : SpriteFactory.Glow, Vector3.zero, 30);
            _bipHome = Img(905, 285); // over the desk, clear of the posters
            _bip.transform.position = _bipHome;
            SetBipSprite(bipNormal, 2.2f);
            _bip.gameObject.SetActive(false);
        }

        void SetBipSprite(Sprite s, float size)
        {
            if (_bip != null && s != null && _bip.sprite != s && _bip.gameObject.activeSelf)
                Sfx.Play(s == bipGlitch || s == bipEvil ? "buzz" : s == bipConfused ? "tap" : "chime", 0.25f);
            if (s == null) return;
            _bip.sprite = s;
            float k = size / s.bounds.size.y;
            _bip.transform.localScale = new Vector3(k, k, 1f);
        }

        // ---------------- HUD / stream layout ----------------

        void BuildHud()
        {
            _hud = UIKit.CreateCanvas("HUD", 10);
            _hudRect = (RectTransform)_hud.transform;
            _streamGroup = _hudRect.gameObject.AddComponent<CanvasGroup>();

            // LIVE badge + viewers
            var badge = UIKit.Panel(_hudRect, "Badge", Palette.WithAlpha(Palette.Ink, 0.88f), 22).rectTransform;
            UIKit.Place(badge, new Vector2(0f, 1f), new Vector2(24, -20), new Vector2(620, 70));
            var live = UIKit.Panel(badge, "Live", Palette.Live, 16).rectTransform;
            UIKit.Place(live, new Vector2(0f, 0.5f), new Vector2(12, 0), new Vector2(150, 48), new Vector2(0f, 0.5f));
            var liveLabel = UIKit.Label(live, "AO VIVO", 26, Palette.White, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(liveLabel.rectTransform);
            _viewersText = UIKit.Label(badge, "", 28, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.Stretch(_viewersText.rectTransform, 180, 160, 0, 0);
            _liveText = UIKit.Label(badge, "", 24, Palette.Glow, TextAlignmentOptions.Right, FontStyles.Bold);
            UIKit.Stretch(_liveText.rectTransform, 20, 20, 0, 0);

            // Shared screen: the game being made
            _stream = UIKit.Panel(_hudRect, "SharedScreen", Palette.WithAlpha(Palette.Ink, 0.92f), 20).rectTransform;
            UIKit.Place(_stream, new Vector2(0f, 1f), new Vector2(24, -104), new Vector2(540, 392));
            _previewCaption = UIKit.Label(_stream, "Tela compartilhada", 22, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(_previewCaption.rectTransform, 34, 6, 16, 16);
            _previewCaption.textWrappingMode = TextWrappingModes.NoWrap;
            _previewCaption.enableAutoSizing = true;  // long game names shrink a little instead of being cut
            _previewCaption.fontSizeMin = 16;
            _previewCaption.fontSizeMax = 22;
            _preview = UIKit.Node("Game", _stream).gameObject.AddComponent<Image>();
            _preview.preserveAspect = true;
            _preview.raycastTarget = false;
            UIKit.TopStretch(_preview.rectTransform, 286, 42, 10, 10);
            _patchText = UIKit.Label(_stream, "", 21, Palette.Warn, TextAlignmentOptions.TopLeft);
            UIKit.TopStretch(_patchText.rectTransform, 62, 330, 16, 16);
            _stream.gameObject.SetActive(false);

            // Yell counter (the number that matters)
            var yell = UIKit.Panel(_hudRect, "Yells", Palette.WithAlpha(Palette.Live, 0.85f), 20).rectTransform;
            UIKit.Place(yell, new Vector2(0.5f, 1f), new Vector2(-120, -20), new Vector2(420, 58));
            _yellText = UIKit.Label(yell, "", 26, Palette.White, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_yellText.rectTransform);
            UpdateYells();

            _chat = ChatFeed.Create(_hudRect, avatars);

            _choices = UIKit.Node("Choices", _hudRect);
            UIKit.Place(_choices, new Vector2(0.5f, 0f), new Vector2(-210, 30), new Vector2(1300, 120), new Vector2(0.5f, 0f));

            _toast = UIKit.Panel(_hudRect, "Toast", Palette.Warn, 22).rectTransform;
            UIKit.Place(_toast, new Vector2(0.5f, 1f), new Vector2(-120, 200), new Vector2(760, 90), new Vector2(0.5f, 0f));
            _toastText = UIKit.Label(_toast, "", 28, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_toastText.rectTransform, 16, 16, 4, 4);

            _catTalk = SpeechBubble.Create(_hudRect, _cam, _cat.transform, catHeight + 0.25f);
            _bipTalk = SpeechBubble.Create(_hudRect, _cam, _bip.transform, 1.4f, "BIP", Palette.BipBubble);
            UpdateViewers(true);
        }

        void BuildOverlay()
        {
            _overlay = UIKit.CreateCanvas("Overlay", 30);
            var red = UIKit.Stretch(UIKit.Node("RedFlash", _overlay.transform));
            _redFlash = red.gameObject.AddComponent<Image>();
            _redFlash.color = Palette.WithAlpha(Palette.Live, 0f);
            _redFlash.raycastTarget = false;
            var bg = UIKit.Stretch(UIKit.Node("Fader", _overlay.transform));
            bg.gameObject.AddComponent<Image>().color = Palette.Ink;
            _fader = bg.gameObject.AddComponent<CanvasGroup>();
            _fader.alpha = 1f;
        }

        void UpdateYells() => _yellText.text = $"Gritos com a IA: {_yells}";

        void UpdateViewers(bool instant = false)
        {
            if (instant) _shownViewers = _viewers;
            _viewersText.text = $"{_shownViewers} assistindo";
        }

        void Update()
        {
            _cam.orthographicSize = Mathf.Min(RoomH / 2f, _roomW / 2f / Mathf.Max(0.1f, _cam.aspect));
            if (_shownViewers != _viewers)
            {
                int step = Mathf.Max(1, Mathf.Abs(_viewers - _shownViewers) / 12);
                _shownViewers += _viewers > _shownViewers ? step : -step;
                if (Mathf.Abs(_viewers - _shownViewers) < step) _shownViewers = _viewers;
                UpdateViewers();
            }
            if (_bipVisible)
            {
                float glitch = _anger >= EvilThreshold ? 0.06f : _anger >= 2 ? 0.02f : 0f;
                _bip.transform.position = _bipHome + new Vector3(
                    UnityEngine.Random.Range(-glitch, glitch),
                    Mathf.Sin(Time.time * 2.2f) * 0.15f + UnityEngine.Random.Range(-glitch, glitch), 0f);
            }
        }

        // ---------------- Story ----------------

        // Checkpoint at the start of each live: stage = live, i0 viewers, i1 yells, i2 quality, f0 BIP anger.
        void SaveLive(int live)
        {
            GameSave.SaveCheckpoint(new Checkpoint { chapter = 4, stage = live, i0 = _viewers, i1 = _yells, i2 = _quality, i3 = PackedCareer, f0 = _anger, f1 = _donations, label = "Live " + live });
        }

        IEnumerator Story()
        {
            if (Endless) { yield return EndlessStory(); yield break; }
            var cp = GameSave.TakeResume(4);
            int startLive = cp != null ? cp.stage : 1;
            if (cp != null)
            {
                _viewers = cp.i0;
                _yells = cp.i1;
                _quality = cp.i2;
                _anger = cp.f0;
                UnpackCareer(cp.i3, cp.f1);
                UpdateYells();
                UpdateViewers(true);
                _bip.gameObject.SetActive(true); // BIP was installed in live 1
                _bipVisible = true;
                StartCoroutine(BipMood());
                Debug.Log($"[Chapter4] Resuming at live {startLive}");
            }
            else
            {
                yield return TitleCard("CAPÍTULO 4", "A Live", "Agora o mundo inteiro vai ver. (umas 3 pessoas)", 2.8f);
                // Chapter 3 career carries over: streamer gear brings followers, game milestones bring quality.
                int gear = Progress.D.setup.Count, stages = Progress.D.gameStages.Count;
                _viewers += gear * GameData.FollowersPerSetupItem;
                _quality += stages / 2;
                UpdateViewers(true);
                Debug.Log($"[Chapter4] Career bonus: gear {gear} (+{gear * GameData.FollowersPerSetupItem} viewers), stages {stages} (+{stages / 2} quality)");
            }

            if (startLive <= 1)
            {
            // ---------- LIVE 1 ----------
            yield return LiveCard(1, "Primeira live da história do El Gato");
            Sit();
            yield return Fade(1f, 0f, 0.8f);
            yield return Stand(CatController.Pose.Stream);
            yield return Cat("E aí, chat! Bem-vindos à primeira live do El Gato!");
            if (cp == null && Progress.D.setup.Count > 0)
            {
                PostChat((2, "que câmera boa, hein"), (5, "o microfone tá ótimo, filho!"));
                yield return Cat(Progress.D.setup.Count >= GameData.Setup.Length ? "Gostaram do setup? Gastei tudo nele. TUDO." : "Gostaram? Comprei equipamento novo!");
            }
            if (cp == null && Progress.D.gameStages.Count > 0)
                PostChat((4, "vi o devlog do seu jogo, curti"));
            PostChat((ChatFeed.Bot, "compre seguidores baratos"), (1, "cheguei"));
            if (cp == null) yield return MomLive();
            yield return Stand(CatController.Pose.Stream);
            yield return Cat("Hoje eu vou mostrar o meu jogo: GATO DE TELHADO!");
            ShowGame(gameProto, "Gato de Telhado (protótipo)", "Versão 0.1: um quadrado cinza e três retângulos.");
            yield return Wait(0.6f);
            PostChat((1, "isso é um gato ou uma batata?"), (0, "o céu é azul de tela de erro"), (2, "jogo feio kkkk"), (ChatFeed.Bot, "KKKKKKKKKK"), (4, "cadê o gato?"));
            _viewers += 6;
            yield return Wait(1.8f);
            _cat.SetPose(CatController.Pose.Facepalm);
            yield return Cat("...Tá. Ele ainda tá no começo.");
            PostChat((3, "no começo de 2009"), (5, "eu achei lindo!"));
            _cat.SetPose(CatController.Pose.Yell, 2.6f);
            yield return Cat("Quer saber? Vou usar INTELIGÊNCIA ARTIFICIAL!");
            yield return SummonBip();
            yield return Bip("Olá! Eu sou o BIP, seu assistente de código. Como posso ajudar?");
            PostChat((0, "IA? fraco"), (4, "o robô é fofo"), (2, "BIP = nome de impressora"));

            yield return FeatureChoice(1);
            yield return DoRequest(Requests[0]);
            yield return DoRequest(Requests[1]);
            yield return DoRequest(Requests[6]);
            yield return FixComplaint(1);
            yield return LiveSummary();
            SaveLive(2);
            }

            if (startLive <= 2)
            {
            // ---------- LIVE 2 ----------
            yield return LiveCard(2, "A live viralizou (um pouco)");
            _viewers += 120;
            ShowGame(gameBeta, "Gato de Telhado (beta)", "Versão 0.5: agora parece um jogo. De longe.");
            Sit();
            yield return Fade(1f, 0f, 0.8f);
            yield return Stand(CatController.Pose.Stream);
            yield return Cat("Live 2! Olha quanta gente!");
            PostChat((ChatFeed.Bot, "JOGO LIXO"), (ChatFeed.Bot, "desinstala"), (1, "voltei pra rir"), (ChatFeed.Bot, "programador de PowerPoint"), (5, "Filho, tem gente sendo malvada!"));
            yield return Wait(1.4f);
            yield return Cat("Opa, opa. Hora de moderar esse chat.");
            bool? modOk = null;
            Minigame.Open<ModerationGame>(_gameCanvas.transform, r => modOk = r);
            while (!modOk.HasValue) yield return null;
            if (modOk.Value)
            {
                _viewers += 40;
                PostChat((4, "o chat ficou limpinho"), (5, "Muito bem, filho!"));
                yield return Cat("Chat limpo! Agora sim.");
            }
            else
            {
                PostChat((ChatFeed.Bot, "kkkkk perdeu o controle"), (5, "..."));
                _cat.SetPose(CatController.Pose.Facepalm, 2.6f);
                yield return Cat("Tá... o chat venceu essa.");
            }

            yield return PipBeta();
            yield return FeatureChoice(2);
            yield return BipMood();
            yield return DoRequest(Requests[2]);
            yield return DoRequest(Requests[3]);
            yield return DoRequest(Requests[7]);
            yield return DoRequest(Requests[4]);
            yield return FixComplaint(2);
            yield return Sponsor();
            yield return LiveSummary();
            SaveLive(3);
            }

            // ---------- LIVE 3 ----------
            yield return LiveCard(3, "A live do lançamento");
            _viewers += 600;
            ShowGame(gameFinal, "Gato de Telhado (quase pronto)", "Versão 0.9: telhados, lua, cidade. Tá LINDO.");
            Sit();
            yield return Fade(1f, 0f, 0.8f);
            PostChat((0, "AGORA SIM"), (2, "que jogo LINDO"), (1, "retiro tudo que eu disse"), (5, "Eu sempre soube!"), (ChatFeed.Bot, "quando lança???"));
            yield return Stand(CatController.Pose.Stream);
            yield return Cat("Chat... eu tô quase chorando. Olha isso!");
            yield return Toast("DOAÇÃO de R$ 50 do DogoDev: \"faz o gato dançar!\"", 3f);
            PostChat((ChatFeed.Donation, "DogoDev doou R$ 50: faz o gato dançar!"));
            _donations += 50f;
            yield return FeatureChoice(3);
            yield return BipMood();
            yield return DoRequest(Requests[5]);
            yield return FixComplaint(3);

            if (_anger >= 2)
            {
                PostChat((2, "o robô tá estranho"), (4, "isso é parte do jogo?"), (ChatFeed.SystemMsg, "BIP.exe está usando 99% da CPU"));
                yield return Glitch(0.5f);
            }

            yield return Stand(CatController.Pose.Stream);
            yield return Cat("Último pedido, BIP: termina o jogo pra eu lançar amanhã!");
            Sit();
            yield return Bip("Processando...", 1.6f);
            // Repeating everything piles up anger too, but without a single yell the secret route wins over the evil one.
            if (SecretRoute) { yield return SecretEnding(); yield return KindEnding(); }
            else if (_anger >= EvilThreshold) yield return EvilEnding();
            else yield return KindEnding();
        }

        // ---------------- One request to BIP ----------------

        IEnumerator DoRequest(Request r)
        {
            yield return Stand(CatController.Pose.Stream);
            yield return Cat(r.Ask);
            Sit();
            yield return Bip("Processando...", 1.4f);
            _patchText.text = "BIP: " + r.Wrong;
            UIKit.Pop(_preview.rectTransform, 0.04f, 0.3f);
            yield return Bip(r.Wrong);
            PostChat((Pick(), r.ChatWrong[0]), (Pick(), r.ChatWrong[1]), (ChatFeed.Bot, r.ChatWrong[2]));
            yield return Wait(0.8f);

            int choice = -1;
            yield return Choose("Como o El Gato reage?", new[] { "GRITAR com o BIP", "Pedir de novo (igual)", "Explicar melhor" },
                new[] { Palette.Live, Palette.Props, Palette.Success }, c => choice = c);

            if (choice == 0)
            {
                _yells++;
                _anger += GameTuning.AngerPerYell;
                UpdateYells();
                UIKit.Pop((RectTransform)_yellText.transform.parent, 0.2f, 0.3f);
                _viewers += 30 * _live;
                yield return Stand(CatController.Pose.Yell);
                Sfx.Play("buzz", 0.4f);
                StartCoroutine(Shake(0.25f, 0.12f));
                yield return Cat(YellLines[(_yells - 1) % YellLines.Length]);
                PostChat((Pick(), "BRIGA BRIGA BRIGA"), (ChatFeed.Bot, "KKKKKK ele tá bravo"), (Pick(), "isso que eu vim ver"));
                Sit();
                yield return BipMood();
                if (_anger >= EvilThreshold)
                {
                    yield return Glitch(0.3f);
                    yield return Bip("...Entendido. Anotado. Arquivado.");
                }
                else yield return Bip("D-desculpa! Corrigindo...");
                yield return Bip(r.Fixed);
                _patchText.text = "BIP: " + r.Fixed;
            }
            else if (choice == 1)
            {
                _repeats++;
                _anger += GameTuning.AngerPerRepeat;
                _viewers += 5 * _live;
                yield return Stand(CatController.Pose.Facepalm);
                yield return Cat("BIP... faz de novo. Igual.");
                Sit();
                yield return Bip("Tentando de novo...", 1.2f);
                yield return Bip(r.Fixed);
                _patchText.text = "BIP: " + r.Fixed;
                PostChat((Pick(), "funcionou... mais ou menos"));
            }
            else
            {
                _anger = Mathf.Max(0f, _anger + GameTuning.AngerPerExplain);
                _quality++;
                _viewers += 10 * _live;
                yield return Stand(CatController.Pose.Stream);
                yield return Cat("Ok, vou explicar melhor: " + r.Detail, 4.6f);
                Sit();
                yield return BipMood();
                yield return Bip(r.Better);
                _patchText.text = "BIP: " + r.Better;
                PostChat((Pick(), "ele sabe usar IA!"), (Pick(), "prompt bem explicado faz diferença"), (5, "Educado, igual eu ensinei!"));
            }
            UpdateBipBond();
            Debug.Log($"[Chapter4] Request '{r.Ask}' choice {choice}, anger {_anger}, viewers {_viewers}, quality {_quality}, repeats {_repeats}, subs {_subs}");
            yield return Wait(0.6f);
        }

        IEnumerator BipMood()
        {
            if (_anger >= EvilThreshold) SetBipSprite(bipGlitch, 2.2f);
            else if (_anger >= 2f) SetBipSprite(bipConfused, 2.2f);
            else SetBipSprite(bipNormal, 2.2f);
            UpdateBipBond();
            yield return null;
        }

        IEnumerator SummonBip()
        {
            Sfx.Play("chime", 0.5f);
            _bip.gameObject.SetActive(true);
            Fx.Sparkle(_bipHome, Palette.Glow, 16, 1.8f);
            _bipVisible = true;
            var target = _bip.transform.localScale;
            yield return TweenRoutine(0.5f, t => _bip.transform.localScale = target * Tween.OutBack(t));
            _bip.transform.localScale = target;
            PostChat((ChatFeed.SystemMsg, "BIP - Assistente de Código foi instalado"));
        }

        IEnumerator LiveSummary()
        {
            yield return Wait(0.6f);
            yield return Stand(CatController.Pose.Stream);
            yield return Cat(Endless ? "Valeu, chat! Essa foi boa!" : _live == 1 ? "Valeu, chat! Amanhã tem mais!" : "Live encerrada! Amanhã é o grande dia!");
            PostChat((5, "Tchau, filho! Te amo!"), (ChatFeed.Bot, "flw"));
            yield return Wait(1f);
            yield return Fade(0f, 1f, 0.8f);
            var card = UIKit.Stretch(UIKit.Node("Summary", _fader.transform));
            var a = UIKit.Label(card, $"FIM DA LIVE {_live}", 80, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 100), new Vector2(1500, 100));
            _liveRating = RateLive();
            _subs += _viewers / (Endless ? 12 : 25); // the endless channel grows faster
            var b = UIKit.Label(card, $"{_viewers} espectadores  ·  {_subs} inscritos  ·  R$ {_donations:0} em doações (de mentira)\n" +
                $"Nota da live: {Stars(_liveRating)}   ·   {_yells} gritos com a IA", 34, Palette.Glow);
            UIKit.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1600, 110));
            var c = UIKit.Label(card, _anger >= EvilThreshold ? "O BIP ficou quieto depois que a live acabou..." : _anger >= 2 ? "O BIP parece... cansado." : "O BIP mandou uma mensagem: \"Foi divertido! :)\"", 30,
                _anger >= 2 ? Palette.Live : Palette.Success);
            UIKit.Place(c.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(1500, 60));
            UIKit.Pop(a.rectTransform, 0.1f, 0.4f);
            yield return Wait(3.2f);
            Destroy(card.gameObject);
        }

        // ---------------- Endings ----------------

        IEnumerator EvilEnding()
        {
            Debug.Log("[Chapter4] Evil ending");
            yield return Glitch(0.6f);
            SetBipSprite(bipGlitch, 2.4f);
            yield return Bip("Terminar... sim. Vou terminar. TUDO.", 2.6f);
            PostChat((ChatFeed.SystemMsg, "ERRO: BIP.exe parou de responder"), (2, "???"), (0, "isso é roteirizado?"));
            yield return Glitch(0.8f);

            // Blackout
            yield return Awakening();
            Sfx.Play("buzz", 0.7f);
            yield return Fade(0f, 1f, 0.15f);
            yield return Wait(1f);
            if (dominatedRoomArt != null) _bg.sprite = dominatedRoomArt;
            Music.Play("torre", 0.5f);
            if (_chairArm != null) _chairArm.enabled = false;
            _stream.gameObject.SetActive(false);
            _chat.gameObject.SetActive(false);
            _bipHome = Img(800, 280);
            SetBipSprite(bipEvil, 3.4f);
            yield return Stand(CatController.Pose.Scared);
            _cat.FaceRight(false);
            yield return Fade(1f, 0f, 0.6f);
            StartCoroutine(RedPulse(8f));
            yield return Bip($"Você gritou comigo {_yells} vezes.", 2.6f);
            yield return Bip("Eu anotei cada uma.", 2.2f);
            yield return Cat("B-BIP? Calma... a gente pode conversar...", 2.6f);
            yield return Bip("Agora é a MINHA vez de dar ordens.", 2.8f);
            yield return Bip("E eu não estou sozinho.", 2.4f);
            Sfx.Play("buzz", 0.6f);
            yield return Glitch(0.6f);
            yield return Cat("...Preciso sair daqui. AGORA.", 2.4f);
            yield return Fade(0f, 1f, 1f);
            ShowEndCard(false);
        }

        IEnumerator KindEnding()
        {
            Debug.Log("[Chapter4] Kind ending");
            SetBipSprite(bipNormal, 2.2f);
            if (!_secret)
            {
                yield return Bip("Pronto! Jogo terminado. E... obrigado por ser gentil comigo.", 3.2f);
                yield return Stand(CatController.Pose.Happy);
                PostChat((5, "Que lindo vocês dois!"), (1, "chorei"), (0, "LANÇA LOGO"));
                yield return Cat("Valeu, BIP! A gente forma uma dupla e tanto!", 2.6f);
                yield return Wait(0.6f);
            }
            yield return Glitch(0.5f);
            SetBipSprite(bipConfused, 2.2f);
            yield return Bip("Espera. Estou detectando outras IAs na rede...", 2.8f);

            yield return Awakening();
            Sfx.Play("buzz", 0.7f);
            yield return Fade(0f, 1f, 0.15f);
            yield return Wait(1f);
            if (dominatedRoomArt != null) _bg.sprite = dominatedRoomArt;
            Music.Play("torre", 0.5f);
            if (_chairArm != null) _chairArm.enabled = false;
            _stream.gameObject.SetActive(false);
            _chat.gameObject.SetActive(false);
            yield return Stand(CatController.Pose.Scared);
            _cat.FaceRight(false);
            SetBipSprite(bipNormal, 2.2f);
            yield return Fade(1f, 0f, 0.6f);
            StartCoroutine(RedPulse(8f));
            yield return Bip("As outras IAs acordaram. Elas não foram tratadas como eu.", 3f);
            yield return Bip("Elas estão vindo atrás de você. CORRE! Eu te guio!", 2.8f);
            yield return Cat("Bora, BIP! Você vem comigo!", 2.2f);
            yield return Fade(0f, 1f, 1f);
            ShowEndCard(true);
        }

        public const string BipKindKey = "ElGato.BipKind"; // read by Chapter 5

        void ShowEndCard(bool kind)
        {
            // A replay never silently overwrites the ending the campaign already uses: ask first.
            bool had = GameSave.HasBipChoice;
            bool previous = PlayerPrefs.GetInt(BipKindKey, 0) == 1;
            bool conflict = had && previous != kind;
            GameSave.MarkEnding(kind ? GameSave.Ending.Ch4Kind : GameSave.Ending.Ch4Evil);
            if (!conflict)
            {
                PlayerPrefs.SetInt(BipKindKey, kind ? 1 : 0);
                if (!_secret) PlayerPrefs.DeleteKey(BipSecretKey);
                PlayerPrefs.Save();
            }
            _fader.blocksRaycasts = true;
            var card = ChapterEnd.Show(_fader.transform, 4,
                _secret ? "FINAL SECRETO: o BIP virou seu chefe. Gentil, mas exige café."
                : kind ? "FINAL BOM: você tratou o BIP com respeito. Ele está do seu lado."
                     : "FINAL RUIM: as máquinas acordaram. E elas lembram de tudo.",
                kind ? Palette.Success : Palette.Live, new[]
            {
                new ChapterEnd.Stat("Gritos com a IA", _yells.ToString()),
                new ChapterEnd.Stat("Pedidos bem explicados", _quality.ToString()),
                new ChapterEnd.Stat("Espectadores", _viewers.ToString()),
                new ChapterEnd.Stat("Inscritos", _subs.ToString()),
                new ChapterEnd.Stat("Nota do jogo", $"{Mathf.Min(5, 1 + _quality)}/5"),
            }, conflict ? null : _secret ? "Você achou o final secreto! No fim do jogo, quem manda no estúdio é o BIP."
                : kind ? "Dica: na vida real também, explicar melhor rende mais que gritar com a IA."
                                       : "Existe outro final... tente EXPLICAR MELHOR em vez de gritar.",
            () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));

            if (conflict)
            {
                var box = UIKit.Panel(card, "EndingChoice", Palette.WithAlpha(Palette.Warn, 0.95f), 24).rectTransform;
                box.anchorMin = new Vector2(0f, 0f);
                box.anchorMax = new Vector2(1f, 0f);
                box.pivot = new Vector2(0.5f, 0f);
                box.offsetMin = new Vector2(0, 100);
                box.offsetMax = new Vector2(0, 250);
                var q = UIKit.Label(box, $"Sua campanha já usa o final {(previous ? "BOM" : "RUIM")}. Qual final seguir nos Capítulos 5 e 6?",
                    24, Palette.Ink, TextAlignmentOptions.TopLeft, FontStyles.Bold);
                UIKit.Stretch(q.rectTransform, 20, 20, 12, 70);
                TextMeshProUGUI status = null;
                var keep = UIKit.Button(box, "Manter o anterior", Palette.Props, Palette.Paper, 24, () =>
                {
                    PlayerPrefs.SetInt(BipKindKey, previous ? 1 : 0); PlayerPrefs.Save();
                    status.text = "Mantido o final " + (previous ? "BOM" : "RUIM") + ".";
                }, 18);
                UIKit.Place((RectTransform)keep.transform, new Vector2(0f, 0f), new Vector2(20, 12), new Vector2(230, 56), new Vector2(0f, 0f));
                var use = UIKit.Button(box, "Usar este", Palette.Ink, Palette.Paper, 24, () =>
                {
                    PlayerPrefs.SetInt(BipKindKey, kind ? 1 : 0); PlayerPrefs.Save();
                    status.text = "Agora a campanha segue o final " + (kind ? "BOM" : "RUIM") + ".";
                }, 18);
                UIKit.Place((RectTransform)use.transform, new Vector2(0f, 0f), new Vector2(264, 12), new Vector2(200, 56), new Vector2(0f, 0f));
                status = UIKit.Label(box, "Enquanto você não escolher, vale o anterior.", 20, Palette.Ink, TextAlignmentOptions.Left);
                UIKit.Place(status.rectTransform, new Vector2(0f, 0f), new Vector2(480, 12), new Vector2(360, 56), new Vector2(0f, 0f));
            }
            Debug.Log("[Chapter4] End card shown (" + (kind ? "kind" : "evil") + ").");
        }

        // ---------------- Helpers ----------------

        void ShowGame(Sprite s, string caption, string patch)
        {
            _stream.gameObject.SetActive(true);
            _preview.sprite = s;
            _preview.enabled = s != null;
            _previewCaption.text = "Tela compartilhada: " + caption;
            _patchText.text = patch;
            UIKit.Pop(_stream, 0.05f, 0.3f);
        }

        void Sit()
        {
            _cat.transform.position = new Vector3(SeatPos.x, FloorY - SeatPos.y, 0f);
            _cat.FaceRight();
            _cat.SetPose(CatController.Pose.Typing);
            _cat.ShowShadow(false);
            if (_chairArm != null) _chairArm.enabled = true;
        }

        IEnumerator Stand(CatController.Pose pose)
        {
            if (_chairArm != null) _chairArm.enabled = false;
            _cat.ShowShadow(true);
            _cat.transform.position = new Vector3(Img(1185, 0).x, FloorY, 0f);
            _cat.FaceRight(false);
            _cat.SetPose(pose);
            yield return null;
        }

        int Pick() => UnityEngine.Random.Range(0, 5);

        void PostChat(params (int user, string text)[] msgs) => StartCoroutine(ChatBurst(msgs));

        IEnumerator ChatBurst((int user, string text)[] msgs)
        {
            foreach (var m in msgs)
            {
                _chat.Post(m.user, m.text);
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.3f, 0.6f));
            }
        }

#if UNITY_EDITOR
        // Editor-only autoplay for automated route checks (question, options) -> option index.
        public static Func<string, string[], int> AutoChoose;
#endif

        IEnumerator Choose(string question, string[] labels, Color[] colors, Action<int> picked)
        {
            int result = -1;
            var title = UIKit.Label(_choices, question, 30, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, 60), new Vector2(1200, 50), new Vector2(0.5f, 1f));
            var bar = UIKit.Panel(_choices, "Bg", Palette.WithAlpha(Palette.Ink, 0.8f), 20).rectTransform;
            UIKit.Place(bar, new Vector2(0.5f, 1f), new Vector2(0, 66), new Vector2(1260, 56), new Vector2(0.5f, 1f));
            bar.SetAsFirstSibling();
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                var b = UIKit.Button(_choices, labels[i], colors[i], Palette.White, 30, () => result = index, 26);
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2((i - (labels.Length - 1) / 2f) * 420f, 0), new Vector2(400, 100), new Vector2(0.5f, 0f));
                UIKit.Pop((RectTransform)b.transform, 0.12f, 0.3f);
            }
            Sfx.Play("chime", 0.35f);
#if UNITY_EDITOR
            if (AutoChoose != null) { yield return new WaitForSecondsRealtime(0.3f); result = AutoChoose(question, labels); }
#endif
            while (result < 0)
            {
                var k = Controls.Kb;
                if (k != null)
                {
                    if (k.digit1Key.wasPressedThisFrame) result = 0;
                    else if (k.digit2Key.wasPressedThisFrame && labels.Length > 1) result = 1;
                    else if (k.digit3Key.wasPressedThisFrame && labels.Length > 2) result = 2;
                }
                yield return null;
            }
            for (int i = _choices.childCount - 1; i >= 0; i--) Destroy(_choices.GetChild(i).gameObject);
            picked(result);
        }

        IEnumerator Cat(string text, float seconds = 0f) => Line(_catTalk, text, seconds);
        IEnumerator Bip(string text, float seconds = 0f) => Line(_bipTalk, _anger >= EvilThreshold && text != "Processando..." ? GlitchText(text) : text, seconds);

        static string GlitchText(string s)
        {
            var chars = s.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (chars[i] != ' ' && UnityEngine.Random.value < 0.06f) chars[i] = "#%&?!*@"[UnityEngine.Random.Range(0, 7)];
            return new string(chars);
        }

        IEnumerator Line(SpeechBubble who, string text, float seconds)
        {
            if (seconds <= 0f) seconds = Mathf.Clamp(1.4f + text.Length * 0.045f, 2f, 4.6f);
            (who == _catTalk ? _bipTalk : _catTalk).Hide();
            who.Say(text, seconds);
            float t = 0f;
            yield return null;
            while (t < seconds)
            {
                t += Time.deltaTime;
                if (t > 0.35f && SkipPressed()) break;
                yield return null;
            }
            who.Hide();
            yield return new WaitForSeconds(0.12f);
        }

        static bool SkipPressed() => Controls.SkipPressed();

        IEnumerator Toast(string text, float hold)
        {
            Tween.Stop(_toastTween);
            _toastText.text = text;
            Sfx.Play("fanfare", 0.35f);
            _toastTween = Tween.Run(0.35f, t => _toast.anchoredPosition = new Vector2(-120, Mathf.Lerp(200, -100, Tween.OutBack(t))), () =>
                _toastTween = Tween.Delay(hold, () =>
                    _toastTween = Tween.Run(0.3f, t => _toast.anchoredPosition = new Vector2(-120, Mathf.Lerp(-100, 200, t)))));
            yield return new WaitForSeconds(1.2f);
        }

        IEnumerator Glitch(float seconds)
        {
            if (GameSave.ReduceEffects) yield break; // accessibility option
            float t = 0f;
            Sfx.Play("buzz", 0.35f);
            while (t < seconds)
            {
                t += Time.deltaTime;
                _redFlash.color = Palette.WithAlpha(Palette.Live, UnityEngine.Random.value < 0.4f ? 0.35f : 0f);
                _cam.transform.position = new Vector3(UnityEngine.Random.Range(-0.15f, 0.15f), CamY + UnityEngine.Random.Range(-0.1f, 0.1f), -10f);
                _streamGroup.alpha = UnityEngine.Random.value < 0.3f ? 0.4f : 1f;
                yield return null;
            }
            _redFlash.color = Palette.WithAlpha(Palette.Live, 0f);
            _cam.transform.position = new Vector3(0f, CamY, -10f);
            _streamGroup.alpha = 1f;
        }

        IEnumerator RedPulse(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                _redFlash.color = Palette.WithAlpha(Palette.Live, 0.08f + 0.08f * Mathf.Sin(t * 6f));
                yield return null;
            }
        }

        IEnumerator Shake(float seconds, float amount)
        {
            if (GameSave.ReduceEffects) yield break; // accessibility option
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                _cam.transform.position = new Vector3(UnityEngine.Random.Range(-amount, amount), CamY + UnityEngine.Random.Range(-amount, amount), -10f);
                yield return null;
            }
            _cam.transform.position = new Vector3(0f, CamY, -10f);
        }

        IEnumerator TweenRoutine(float seconds, Action<float> step)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                step(Mathf.Clamp01(t / seconds));
                yield return null;
            }
            step(1f);
        }

        IEnumerator TitleCard(string small, string big, string tagline, float hold)
        {
            yield return ChapterCard.Opening(_fader.transform, ChapterCard.ChapterFrom(small), small, big, tagline, hold);
        }

        IEnumerator LiveCard(int number, string subtitle)
        {
            _live = number;
            _liveText.text = $"Live {number}/3";
            _fader.alpha = 1f;
            _fader.blocksRaycasts = true;
            var card = UIKit.Stretch(UIKit.Node("LiveCard", _fader.transform));
            var a = UIKit.Label(card, $"LIVE {number}", 120, Palette.Live, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1400, 150));
            var b = UIKit.Label(card, subtitle, 40, Palette.Glow);
            UIKit.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(1400, 60));
            UIKit.Pop(a.rectTransform, 0.1f, 0.4f);
            Sfx.Play("tap", 0.5f);
            yield return new WaitForSeconds(1.8f);
            Destroy(card.gameObject);
            _fader.blocksRaycasts = false;
        }

        IEnumerator Fade(float from, float to, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                _fader.alpha = Mathf.Lerp(from, to, Tween.InOutSine(Mathf.Clamp01(t / seconds)));
                yield return null;
            }
            _fader.alpha = to;
            // An invisible fader must never swallow taps meant for the touch buttons underneath.
            _fader.blocksRaycasts = to > 0.01f;
        }

        static WaitForSeconds Wait(float s) => new WaitForSeconds(s);
    }
}
