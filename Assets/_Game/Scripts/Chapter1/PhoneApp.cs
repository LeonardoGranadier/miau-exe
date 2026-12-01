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
            public TextMeshProUGUI title, company, requirements, salary, buttonLabel, iconText;
            public Image iconBg;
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

        float _k = 1f, _builtScale, _cardH = CardH;
        int _cardCount = 3;
        TextMeshProUGUI _tabSent, _tabNo;

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static readonly Color Frame = Hex("#2A1F4E"), FrameEdge = Hex("#8B5CF6"), Screen = Hex("#111827"), CardBg = Hex("#1E293B"),
            Soft = Hex("#A8B5C8"), Text = Hex("#F1F5F9"), Cyan = Hex("#56E2EA"), Green = Hex("#6EE7A3"), Coral = Hex("#FF747C");

        void Build()
        {
            // Small screens (phones in landscape): bigger text and fewer, taller cards.
            var canvas = GetComponentInParent<Canvas>();
            float s = canvas != null ? Mathf.Max(0.1f, canvas.rootCanvas.scaleFactor) : 1f;
            _builtScale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            _k = Mathf.Clamp(UIKit.MinPx(12.5f, 15f) / (19f * s), 1f, 1.5f);
            _cardCount = _k > 1.2f ? 2 : 3;
            _cardH = CardH * Mathf.Lerp(1f, 1.45f, (_k - 1f) / 0.5f);
            for (int i = transform.childCount - 1; i >= 0; i--) DestroyImmediate(transform.GetChild(i).gameObject);
            _cards.Clear();

            var root = UIKit.Stretch((RectTransform)transform);
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            var dim = GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.Ink, 0.8f);

            // Phone body (purple edge + dark frame) and screen
            float w = 600f * Mathf.Min(_k, 1.35f);
            _phone = UIKit.Panel(root, "Phone", FrameEdge, 66).rectTransform;
            UIKit.Place(_phone, new Vector2(0.5f, 0.5f), PhonePos, new Vector2(w, 960));
            var body = UIKit.Panel(_phone, "Body", Frame, 62).rectTransform;
            UIKit.Stretch(body, 6, 6, 6, 6);
            var screen = UIKit.Panel(body, "Screen", Screen, 44).rectTransform;
            UIKit.Stretch(screen, 18, 18, 18, 18);
            screen.gameObject.AddComponent<RectMask2D>();

            // Status bar: time, notch, signal/battery
            float sb = 34f * _k;
            var time = UIKit.Label(screen, "14:27", 22 * _k, Text, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(time.rectTransform, sb, 8, 30, 30);
            var icons = UIKit.Label(screen, "5G  87%", 20 * _k, Soft, TextAlignmentOptions.Right, FontStyles.Bold);
            UIKit.TopStretch(icons.rectTransform, sb, 8, 30, 30);
            var notch = UIKit.Panel(screen, "Notch", Frame, 13).rectTransform;
            UIKit.Place(notch, new Vector2(0.5f, 1f), new Vector2(0, -10), new Vector2(130, 26));

            // App header
            float y = sb + 16f;
            var title = UIKit.Label(screen, "<color=#56E2EA>[$]</color> VagasJá", 46 * Mathf.Min(_k, 1.2f), Text, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(title.rectTransform, 56 * _k, y, 26, 26);
            y += 54 * _k;
            var subtitle = UIKit.Label(screen, "As melhores vagas que você não vai conseguir", 19 * _k, Soft, TextAlignmentOptions.Left);
            subtitle.enableAutoSizing = true;
            subtitle.fontSizeMin = 12;
            subtitle.fontSizeMax = 19 * _k;
            UIKit.TopStretch(subtitle.rectTransform, 28 * _k, y, 26, 26);
            y += 36 * _k;

            // Tabs with counters (text labels, the active one is cyan)
            var tabs = UIKit.Node("Tabs", screen);
            UIKit.TopStretch(tabs, 44 * _k, y, 22, 22);
            TextMeshProUGUI Tab(string label, float x0, float x1, bool on)
            {
                var t = UIKit.Panel(tabs, "Tab", on ? Cyan : CardBg, 16).rectTransform;
                t.anchorMin = new Vector2(x0, 0f);
                t.anchorMax = new Vector2(x1, 1f);
                t.offsetMin = new Vector2(3, 0);
                t.offsetMax = new Vector2(-3, 0);
                var l = UIKit.Label(t, label, 19 * _k, on ? Screen : Text, TextAlignmentOptions.Center, FontStyles.Bold);
                l.enableAutoSizing = true;
                l.fontSizeMin = 11;
                l.fontSizeMax = 19 * _k;
                UIKit.Stretch(l.rectTransform, 6, 6, 0, 0);
                return l;
            }
            Tab("Vagas", 0f, 0.3f, true);
            _tabSent = Tab("", 0.3f, 0.65f, false);
            _tabNo = Tab("", 0.65f, 1f, false);
            y += 56 * _k;
            _sentText = _tabSent;
            _sentLabel = (RectTransform)_tabSent.transform.parent;
            RefreshTabs();

            _cardsArea = UIKit.Node("Cards", screen);
            float bottom = 18f + 64f * Mathf.Min(_k, 1.2f) + 16f;
            UIKit.Stretch(_cardsArea, 20, 20, y, bottom);
            // Cards always fit between the tabs and the "Largar" button (screen is 960 - 2*24 tall).
            float area = 960f - 48f - y - bottom;
            _cardH = Mathf.Min(_cardH, (area - CardGap * (_cardCount - 1)) / _cardCount);
            for (int i = 0; i < _cardCount; i++)
            {
                var card = CreateCard(i);
                bool fin = _finalShown && !_done && i == 0;
                Fill(card, fin ? JobBoard.FinalJob : JobBoard.NextJob(ref _nextJob), fin);
                _cards.Add(card);
            }

            var close = UIKit.Button(screen, "Largar o celular", CardBg, Text, 26 * Mathf.Min(_k, 1.3f), Close, 30);
            UIKit.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0, 18), new Vector2(w * 0.62f, 64 * Mathf.Min(_k, 1.2f)));

            // Toast (company answers slide in from the top of the screen)
            _toastBg = UIKit.Panel(screen, "Toast", Palette.Danger, 26);
            _toast = _toastBg.rectTransform;
            UIKit.TopStretch(_toast, 176 * _k, -240 * _k, 18, 18);
            _toastText = UIKit.Label(_toast, "", 25 * Mathf.Min(_k, 1.3f), Palette.White, TextAlignmentOptions.Left);
            UIKit.Stretch(_toastText.rectTransform, 24, 24, 16, 16);

            // El Gato's reaction, next to the phone
            var reactionBg = UIKit.Panel(root, "Reaction", Palette.Paper, 32);
            _reaction = reactionBg.rectTransform;
            UIKit.Place(_reaction, new Vector2(0.5f, 0.5f), new Vector2(w / 2f - 120f, 160), new Vector2(560, 190 * Mathf.Min(_k, 1.3f)), new Vector2(0f, 0.5f));
            _reactionGroup = reactionBg.gameObject.AddComponent<CanvasGroup>();
            _reactionGroup.alpha = 0f;
            _reactionText = UIKit.Label(_reaction, "", 32 * Mathf.Min(_k, 1.3f), Palette.Ink, TextAlignmentOptions.Left);
            UIKit.Stretch(_reactionText.rectTransform, 28, 28, 18, 18);

            // El Gato's face while he reads the answers (drawn poses, optional)
            var portraitRt = UIKit.Node("Portrait", root);
            UIKit.Place(portraitRt, new Vector2(0.5f, 0.5f), new Vector2(w / 2f + 130f, -490), new Vector2(400, 540), new Vector2(0.5f, 0f));
            _portrait = portraitRt.gameObject.AddComponent<Image>();
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;
            _portrait.enabled = false;
        }

        void RefreshTabs()
        {
            if (_tabSent == null) return;
            _tabSent.text = $"Enviadas {Sent}";
            _tabNo.text = $"Recusadas {_rejections}";
        }

        JobCard CreateCard(int slot)
        {
            var c = new JobCard();
            float k = _k, h = _cardH;
            c.bg = UIKit.Panel(_cardsArea, "Card", CardBg, 26);
            c.rt = UIKit.TopStretch(c.bg.rectTransform, h, slot * (h + CardGap));
            c.group = c.rt.gameObject.AddComponent<CanvasGroup>();

            // Company icon (initial in a colored square)
            var icon = UIKit.Panel(c.rt, "Icon", Cyan, 14).rectTransform;
            UIKit.Place(icon, new Vector2(0f, 1f), new Vector2(16, -16), new Vector2(54 * k, 54 * k), new Vector2(0f, 1f));
            c.iconText = UIKit.Label(icon, "", 30 * k, Screen, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(c.iconText.rectTransform);
            c.iconBg = icon.GetComponent<Image>();
            float left = 30f + 54f * k;

            c.title = UIKit.Label(c.rt, "", 29 * k, Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            c.title.enableAutoSizing = true;
            c.title.fontSizeMin = 14;
            c.title.fontSizeMax = 29 * k;
            UIKit.TopStretch(c.title.rectTransform, 38 * k, 12, left, 18);
            c.company = UIKit.Label(c.rt, "", 21 * k, Cyan, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            c.company.enableAutoSizing = true;
            c.company.fontSizeMin = 12;
            c.company.fontSizeMax = 21 * k;
            UIKit.TopStretch(c.company.rectTransform, 28 * k, 12 + 38 * k, left, 18);
            c.requirements = UIKit.Label(c.rt, "", 19 * k, Soft, TextAlignmentOptions.TopLeft);
            c.requirements.overflowMode = TextOverflowModes.Ellipsis;
            var req = c.requirements.rectTransform;
            req.anchorMin = Vector2.zero;
            req.anchorMax = Vector2.one;
            req.offsetMin = new Vector2(18, 16 + 44 * k);   // stops above the salary / button row
            req.offsetMax = new Vector2(-18, -(14 + 66 * k));
            c.requirements.enableAutoSizing = true;
            c.requirements.fontSizeMin = 15 * k;
            c.requirements.fontSizeMax = 19 * k;
            c.salary = UIKit.Label(c.rt, "", 19 * k, Coral, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            c.salary.enableAutoSizing = true;
            c.salary.fontSizeMin = 11;
            c.salary.fontSizeMax = 19 * k;
            c.salary.rectTransform.anchorMin = new Vector2(0f, 0f);
            c.salary.rectTransform.anchorMax = new Vector2(0.55f, 0f);
            c.salary.rectTransform.pivot = new Vector2(0f, 0f);
            c.salary.rectTransform.offsetMin = new Vector2(18, 12);
            c.salary.rectTransform.offsetMax = new Vector2(0, 12 + 44 * k);

            var card = c;
            c.button = UIKit.Button(c.rt, "Candidatar-se", Cyan, Screen, 22 * k, () => Apply(card), 22);
            c.buttonImage = (Image)c.button.targetGraphic;
            var brt = (RectTransform)c.button.transform;
            brt.anchorMin = new Vector2(0.57f, 0f);
            brt.anchorMax = new Vector2(1f, 0f);
            brt.pivot = new Vector2(1f, 0f);
            brt.offsetMin = new Vector2(0, 12);
            brt.offsetMax = new Vector2(-16, 12 + 44 * k);
            c.buttonLabel = c.button.GetComponentInChildren<TextMeshProUGUI>();
            c.buttonLabel.enableAutoSizing = true;
            c.buttonLabel.fontSizeMin = 12;
            c.buttonLabel.fontSizeMax = 22 * k;
            return c;
        }

        void Fill(JobCard c, Job job, bool isFinal)
        {
            c.isFinal = isFinal;
            c.title.text = job.Title;
            c.company.text = job.Company;
            c.requirements.text = "Requisitos: " + job.Requirements;
            c.salary.text = "<size=80%><color=#A8B5C8>Salário:</color></size> " + job.Salary;
            c.salary.color = isFinal ? Green : Coral;
            c.bg.color = isFinal ? Hex("#14352A") : CardBg;
            c.iconText.text = job.Company.Substring(0, 1).ToUpperInvariant();
            c.iconBg.color = isFinal ? Green : Cyan;
            c.buttonImage.color = isFinal ? Green : Cyan;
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
            RefreshTabs();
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
            RefreshTabs();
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
            c.buttonLabel.text = "ENTREVISTA!";
            ShowToast("Nova mensagem!", "Latido S.A.: gostamos do seu perfil! Venha para uma ENTREVISTA hoje à tarde.", Palette.Success, 6f);
            Sfx.Play("fanfare", 0.5f);
            UIKit.Pop(_phone, 0.06f, 0.4f);
            ShowReaction("ESPERA... UMA ENTREVISTA?!");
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
            var cv = GetComponentInParent<Canvas>();
            if (cv != null && Mathf.Abs(cv.rootCanvas.scaleFactor - _builtScale) > 0.01f && !_busy) Build(); // screen size changed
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
