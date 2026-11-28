using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // The "VagasJá" job app on El Gato's phone.
    public class PhoneApp : MonoBehaviour
    {
        public event Action<int> Rejected;
        public event Action Approved;
        public event Action Closed;

        public int rejectionsToApproval = 6;
        public bool IsOpen { get; private set; }
        public int Sent { get; private set; }

        class JobCard
        {
            public RectTransform rt;
            public CanvasGroup group;
            public Image bg;
            public TextMeshProUGUI title, company, requirements, salary, buttonLabel;
            public Button button;
            public Image buttonImage;
            public bool isFinal;
        }

        static readonly Vector2 PhonePos = new Vector2(-190f, 0f);
        const float CardH = 190f, CardGap = 12f;

        RectTransform _phone, _cardsArea, _toast, _reaction, _sentLabel;
        CanvasGroup _group, _reactionGroup;
        TextMeshProUGUI _sentText, _toastText, _reactionText;
        Image _toastBg;
        readonly List<JobCard> _cards = new List<JobCard>();
        int _nextJob, _rejections;
        bool _busy, _finalShown, _done;
        Coroutine _toastTween;
        Image _portrait;
        Sprite _portraitSad, _portraitAngry, _portraitHappy;

        public static PhoneApp Create(Transform canvas)
        {
            var rt = UIKit.Node("PhoneApp", canvas);
            var app = rt.gameObject.AddComponent<PhoneApp>();
            app.Build();
            rt.gameObject.SetActive(false);
            return app;
        }

        void Build()
        {
            var root = UIKit.Stretch((RectTransform)transform);
            _group = gameObject.AddComponent<CanvasGroup>();
            var dim = gameObject.AddComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.Ink, 0.8f);

            // Phone body + screen
            _phone = UIKit.Panel(root, "Phone", Palette.Ink, 64).rectTransform;
            UIKit.Place(_phone, new Vector2(0.5f, 0.5f), PhonePos, new Vector2(600, 940));
            var screen = UIKit.Panel(_phone, "Screen", Palette.ScreenBg, 44).rectTransform;
            UIKit.Stretch(screen, 22, 22, 22, 22);
            screen.gameObject.AddComponent<RectMask2D>();

            // Header
            var header = UIKit.Panel(screen, "Header", Palette.Glow, 8).rectTransform;
            UIKit.TopStretch(header, 156, 0);
            var notch = UIKit.Panel(header, "Notch", Palette.Ink, 13).rectTransform;
            UIKit.Place(notch, new Vector2(0.5f, 1f), new Vector2(0, -10), new Vector2(150, 26));
            var title = UIKit.Label(header, "VagasJá", 56, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.TopStretch(title.rectTransform, 64, 40, 16, 16);
            var subtitle = UIKit.Label(header, "As melhores vagas que você não vai conseguir", 21, Palette.InkSoft);
            UIKit.TopStretch(subtitle.rectTransform, 30, 108, 16, 16);

            _sentText = UIKit.Label(screen, "Currículos enviados: 0", 26, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            _sentLabel = UIKit.TopStretch(_sentText.rectTransform, 40, 166, 16, 16);

            _cardsArea = UIKit.Node("Cards", screen);
            UIKit.Stretch(_cardsArea, 22, 22, 212, 100);
            for (int i = 0; i < 3; i++)
            {
                var card = CreateCard(i);
                Fill(card, JobBoard.NextJob(ref _nextJob), false);
                _cards.Add(card);
            }

            var close = UIKit.Button(screen, "Largar o celular", Palette.Props, Palette.Paper, 28, Close, 30);
            UIKit.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0, 20), new Vector2(380, 64));

            // Toast (company answers slide in from the top of the screen)
            _toastBg = UIKit.Panel(screen, "Toast", Palette.Danger, 26);
            _toast = _toastBg.rectTransform;
            UIKit.TopStretch(_toast, 176, -220, 18, 18);
            _toastText = UIKit.Label(_toast, "", 25, Palette.White, TextAlignmentOptions.Left);
            UIKit.Stretch(_toastText.rectTransform, 24, 24, 16, 16);

            // El Gato's reaction, next to the phone
            var reactionBg = UIKit.Panel(root, "Reaction", Palette.Paper, 32);
            _reaction = reactionBg.rectTransform;
            UIKit.Place(_reaction, new Vector2(0.5f, 0.5f), new Vector2(150, 160), new Vector2(560, 190), new Vector2(0f, 0.5f));
            _reactionGroup = reactionBg.gameObject.AddComponent<CanvasGroup>();
            _reactionGroup.alpha = 0f;
            _reactionText = UIKit.Label(_reaction, "", 32, Palette.Ink, TextAlignmentOptions.Left);
            UIKit.Stretch(_reactionText.rectTransform, 28, 28, 18, 18);

            // El Gato's face while he reads the answers (drawn poses, optional)
            var portraitRt = UIKit.Node("Portrait", root);
            UIKit.Place(portraitRt, new Vector2(0.5f, 0.5f), new Vector2(430, -490), new Vector2(400, 540), new Vector2(0.5f, 0f));
            _portrait = portraitRt.gameObject.AddComponent<Image>();
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;
            _portrait.enabled = false;
        }

        JobCard CreateCard(int slot)
        {
            var c = new JobCard();
            c.bg = UIKit.Panel(_cardsArea, "Card", Palette.Paper, 26);
            c.rt = UIKit.TopStretch(c.bg.rectTransform, CardH, slot * (CardH + CardGap));
            c.group = c.rt.gameObject.AddComponent<CanvasGroup>();

            c.title = UIKit.Label(c.rt, "", 30, Palette.Ink, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UIKit.TopStretch(c.title.rectTransform, 40, 14, 22, 22);
            c.company = UIKit.Label(c.rt, "", 22, Palette.Props, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UIKit.TopStretch(c.company.rectTransform, 30, 54, 22, 22);
            c.requirements = UIKit.Label(c.rt, "", 19, Palette.InkSoft, TextAlignmentOptions.TopLeft);
            UIKit.TopStretch(c.requirements.rectTransform, 46, 84, 22, 22);
            c.salary = UIKit.Label(c.rt, "", 19, Palette.Danger, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            UIKit.Place(c.salary.rectTransform, new Vector2(0f, 0f), new Vector2(22, 12), new Vector2(250, 46));

            var card = c;
            c.button = UIKit.Button(c.rt, "Candidatar-se", Palette.Glow, Palette.Ink, 24, () => Apply(card), 22);
            c.buttonImage = (Image)c.button.targetGraphic;
            UIKit.Place((RectTransform)c.button.transform, new Vector2(1f, 0f), new Vector2(-18, 12), new Vector2(210, 54));
            c.buttonLabel = c.button.GetComponentInChildren<TextMeshProUGUI>();
            return c;
        }

        void Fill(JobCard c, Job job, bool isFinal)
        {
            c.isFinal = isFinal;
            c.title.text = job.Title;
            c.company.text = job.Company;
            c.requirements.text = "Requisitos: " + job.Requirements;
            c.salary.text = "Salário: " + job.Salary;
            c.salary.color = isFinal ? Palette.Success : Palette.Danger;
            c.bg.color = isFinal ? Palette.SuccessSoft : Palette.Paper;
            c.buttonImage.color = isFinal ? Palette.Success : Palette.Glow;
            c.buttonLabel.text = "Candidatar-se";
            c.button.interactable = true;
        }

        void Apply(JobCard c)
        {
            if (_busy || _done) return;
            _busy = true;
            c.button.interactable = false;
            c.buttonLabel.text = "Enviando...";
            Sfx.Play("send");
            Sent++;
            _sentText.text = $"Currículos enviados: {Sent}";
            UIKit.Pop(_sentLabel);
            Tween.Delay(0.9f, () =>
            {
                if (c.isFinal) Approve(c);
                else Reject(c);
            });
        }

        void Reject(JobCard c)
        {
            _rejections++;
            ShowToast("Resposta da empresa", JobBoard.RandomRejection(), Palette.Danger, 2.4f);
            Sfx.Play("buzz", 0.45f);
            UIKit.Shake(_phone, PhonePos, 16f, 0.35f);
            ShowReaction(JobBoard.Reaction(_rejections));
            Rejected?.Invoke(_rejections);
            bool makeFinal = _rejections >= rejectionsToApproval && !_finalShown;
            Tween.Delay(1.3f, () => ReplaceCard(c, makeFinal));
        }

        void Approve(JobCard c)
        {
            _done = true;
            c.buttonLabel.text = "APROVADO!";
            ShowToast("Nova mensagem!", "PARABÉNS! Você foi aprovado na Latido S.A.! Comece segunda-feira, 8h em ponto.", Palette.Success, 6f);
            Sfx.Play("fanfare", 0.5f);
            UIKit.Pop(_phone, 0.06f, 0.4f);
            ShowReaction("ESPERA... EU FUI APROVADO?!");
            Approved?.Invoke();
        }

        void ReplaceCard(JobCard c, bool makeFinal)
        {
            var start = c.rt.anchoredPosition;
            Tween.Run(0.25f, t =>
            {
                c.rt.anchoredPosition = start + new Vector2(-700f * Tween.InCubic(t), 0f);
                c.group.alpha = 1f - t;
            }, () =>
            {
                if (makeFinal)
                {
                    _finalShown = true;
                    Fill(c, JobBoard.FinalJob, true);
                    Sfx.Play("chime", 0.4f);
                }
                else Fill(c, JobBoard.NextJob(ref _nextJob), false);

                Tween.Run(0.4f, t =>
                {
                    c.rt.anchoredPosition = start + new Vector2(700f * (1f - Tween.OutBack(t)), 0f);
                    c.group.alpha = Mathf.Clamp01(t * 2f);
                }, () =>
                {
                    c.rt.anchoredPosition = start;
                    _busy = false;
                });
            });
        }

        void ShowToast(string header, string body, Color color, float hold)
        {
            Tween.Stop(_toastTween);
            _toastBg.color = color;
            _toastText.text = $"<b>{header}</b>\n{body}";
            const float hidden = 220f, shown = -18f;
            float from = _toast.anchoredPosition.y;
            _toastTween = Tween.Run(0.35f, t => SetToastY(Mathf.Lerp(from, shown, Tween.OutBack(t))), () =>
            {
                _toastTween = Tween.Delay(hold, () =>
                {
                    _toastTween = Tween.Run(0.25f, t => SetToastY(Mathf.Lerp(shown, hidden, Tween.InCubic(t))));
                });
            });
        }

        void SetToastY(float y) => _toast.anchoredPosition = new Vector2(_toast.anchoredPosition.x, y);

        public void SetPortraits(Sprite sad, Sprite angry, Sprite happy)
        {
            _portraitSad = sad;
            _portraitAngry = angry;
            _portraitHappy = happy;
        }

        void UpdatePortrait()
        {
            var sprite = _done ? _portraitHappy : _rejections >= 3 ? _portraitAngry : _portraitSad;
            if (sprite == null) sprite = _portraitSad;
            _portrait.enabled = sprite != null;
            if (sprite == null || _portrait.sprite == sprite) return;
            _portrait.sprite = sprite;
            UIKit.Pop(_portrait.rectTransform, 0.08f, 0.3f);
        }

        public void ShowReaction(string text)
        {
            UpdatePortrait();
            _reactionText.text = "<b>El Gato:</b> " + text;
            _reactionGroup.alpha = 1f;
            UIKit.Pop(_reaction, 0.12f, 0.3f);
            Sfx.Play("talk", 0.3f);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            gameObject.SetActive(true);
            Sfx.Play("open", 0.4f);
            if (Sent == 0) ShowReaction(JobBoard.Reaction(0));
            Tween.Run(0.45f, t =>
            {
                _group.alpha = Mathf.Clamp01(t * 2.5f);
                _phone.anchoredPosition = PhonePos + new Vector2(0f, -1150f * (1f - Tween.OutBack(t)));
            }, () => _phone.anchoredPosition = PhonePos);
        }

        public void Close()
        {
            if (!IsOpen || (_busy && !_done)) return;
            IsOpen = false;
            Sfx.Play("close", 0.4f);
            Tween.Run(0.3f, t =>
            {
                _group.alpha = 1f - t;
                _phone.anchoredPosition = PhonePos + new Vector2(0f, -1150f * Tween.InCubic(t));
            }, () =>
            {
                gameObject.SetActive(false);
                Closed?.Invoke();
            });
        }
    }
}
