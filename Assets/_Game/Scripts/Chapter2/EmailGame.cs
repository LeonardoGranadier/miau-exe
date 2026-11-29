using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ElGato
{
    // "Caixa de entrada": reply to real emails, delete scams. Scams use real phishing tricks.
    public class EmailGame : Minigame
    {
        class Email
        {
            public string From, Address, Subject, Body, Tip;
            public bool Scam;
        }

        static readonly Email[] Pool =
        {
            new Email { From = "Chefe Buldogue", Address = "chefe@latido.com.br", Subject = "Relatório pra ontem", Body = "Quero o relatório na minha mesa. Ontem." },
            new Email { From = "RH Latido", Address = "rh@latido.com.br", Subject = "Ponto eletrônico", Body = "Lembrete: bata o ponto ao chegar e ao sair." },
            new Email { From = "Padaria Pão Quente", Address = "contato@paoquente.com.br", Subject = "Pedido de orçamento", Body = "Quanto custa um site pra minha padaria?" },
            new Email { From = "TI Latido", Address = "ti@latido.com.br", Subject = "Manutenção na sexta", Body = "O sistema fica fora do ar das 18h às 20h." },
            new Email { From = "Diretoria", Address = "diretoria@latido.com.br", Subject = "Reunião trimestral", Body = "Confirme presença na reunião de quinta." },
            new Email { From = "Colega Coruja", Address = "coruja@latido.com.br", Subject = "Café?", Body = "Bora no café às 15h? Eu pago (desta vez)." },

            new Email { Scam = true, From = "Banco do Brasill", Address = "seguranca@bancodobrasill-online.xyz", Subject = "SUA CONTA SERÁ BLOQUEADA",
                Body = "Clique no link em até 24h e digite sua senha.", Tip = "Domínio estranho (letra a mais, .xyz) e pedido de senha: golpe." },
            new Email { Scam = true, From = "Chefe Buldogue", Address = "chefe.buldogue.urgente@gmail.com", Subject = "URGENTE: gift cards",
                Body = "Compre 10 gift cards e me mande os códigos. Não conta pra ninguém.", Tip = "Chefe pedindo gift card por e-mail pessoal: golpe clássico." },
            new Email { Scam = true, From = "Prêmio Nacional", Address = "premio@ganhe-ja.top", Subject = "Você ganhou um celular!",
                Body = "Pague só o frete de R$ 9,90 pra receber.", Tip = "Prêmio que você nem disputou + pagar 'frete': golpe." },
            new Email { Scam = true, From = "Correios", Address = "rastreio@correios-entrega.info", Subject = "Encomenda retida",
                Body = "Pague a taxa de liberação pelo link abaixo.", Tip = "Endereço que não é do site oficial e cobrança por link: golpe." },
            new Email { Scam = true, From = "Suporte Microsoft", Address = "suporte@micr0soft-help.com", Subject = "VÍRUS DETECTADO",
                Body = "Ligue agora e instale nosso programa de limpeza.", Tip = "'micr0soft' com zero e pedido pra instalar programa: golpe." },
            new Email { Scam = true, From = "TI Latido", Address = "ti@latido.com.br.atualize-senha.ru", Subject = "Atualize sua senha",
                Body = "Sua senha expira hoje. Confirme aqui.", Tip = "Leia o endereço ATÉ O FIM: termina em .ru, não em latido.com.br." },
        };

        const int Goal = 8;
        readonly List<Email> _queue = new List<Email>();
        RectTransform _card;
        TextMeshProUGUI _from, _subject, _body, _counter, _tip;
        Email _current;
        int _done;
        bool _locked;

        protected override string Title => "A caixa de entrada do chefe";
        protected override string HowTo => "RESPONDA os e-mails de verdade e APAGUE os golpes. (A/seta esquerda: apagar · D/seta direita: responder)";

        protected override void Build()
        {
            Duration = 30f;
            Instructions.fontSize = 24;
            var pool = new List<Email>(Pool);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            _queue.AddRange(pool);

            _card = UIKit.Panel(Content, "Email", Palette.White, 24).rectTransform;
            UIKit.TopStretch(_card, 300, 0, 60, 60);
            _from = UIKit.Label(_card, "", 26, Palette.InkSoft, TextAlignmentOptions.TopLeft);
            UIKit.TopStretch(_from.rectTransform, 40, 20, 30, 30);
            _subject = UIKit.Label(_card, "", 38, Palette.Ink, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UIKit.TopStretch(_subject.rectTransform, 52, 70, 30, 30);
            _body = UIKit.Label(_card, "", 30, Palette.Ink, TextAlignmentOptions.TopLeft);
            UIKit.TopStretch(_body.rectTransform, 120, 140, 30, 30);

            _tip = UIKit.Label(Content, "", 24, Palette.Danger, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.TopStretch(_tip.rectTransform, 60, 310, 40, 40);

            var del = UIKit.Button(Content, "APAGAR (golpe)", Palette.Danger, Palette.White, 34, () => Decide(true), 26);
            UIKit.Place((RectTransform)del.transform, new Vector2(0.5f, 0f), new Vector2(-230, 60), new Vector2(400, 110), new Vector2(0.5f, 0f));
            var reply = UIKit.Button(Content, "RESPONDER", Palette.Success, Palette.White, 34, () => Decide(false), 26);
            UIKit.Place((RectTransform)reply.transform, new Vector2(0.5f, 0f), new Vector2(230, 60), new Vector2(400, 110), new Vector2(0.5f, 0f));

            _counter = UIKit.Label(Content, "", 30, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(_counter.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(800, 50), new Vector2(0.5f, 0f));
            UpdateCounter();
            _card.gameObject.SetActive(false);
        }

        protected override void OnStart()
        {
            _card.gameObject.SetActive(true);
            Next();
        }

        void UpdateCounter() => _counter.text = $"E-mails resolvidos: {_done}/{Goal}";

        void Next()
        {
            if (_queue.Count == 0) _queue.AddRange(Pool);
            _current = _queue[0];
            _queue.RemoveAt(0);
            _from.text = $"De: <b>{_current.From}</b>   ({_current.Address})";
            _subject.text = _current.Subject;
            _body.text = _current.Body;
            _card.anchoredPosition = new Vector2(0f, _card.anchoredPosition.y);
            UIKit.Pop(_card, 0.04f, 0.2f);
            _locked = false;
        }

        protected override void Tick(float dt)
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) Decide(true);
            if (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) Decide(false);
        }

        void Decide(bool delete)
        {
            if (!Running || _locked || _current == null) return;
            _locked = true;
            bool right = delete == _current.Scam;
            float y = _card.anchoredPosition.y;
            if (right)
            {
                _done++;
                UpdateCounter();
                _tip.color = Palette.Success;
                _tip.text = delete ? "Golpe apagado! " + _current.Tip : "Respondido!";
                Sfx.Play(delete ? "step" : "send", 0.45f);
                float dir = delete ? -1f : 1f;
                Tween.Run(0.22f, t => { if (_card != null) _card.anchoredPosition = new Vector2(dir * 900f * Tween.InCubic(t), y); }, () =>
                {
                    if (this == null) return;
                    if (_done >= Goal) Finish(true);
                    else Next();
                });
            }
            else
            {
                TimeLeft -= 3f;
                _tip.color = Palette.Danger;
                _tip.text = _current.Scam ? "Você respondeu um GOLPE! (-3s) " + _current.Tip : "Esse era de verdade! (-3s) Olha o endereço: é da empresa.";
                Sfx.Play("buzz", 0.45f);
                UIKit.Shake(_card, new Vector2(0f, y), 16f, 0.3f);
                Tween.Delay(0.9f, () => { if (this != null && Running) Next(); });
            }
        }
    }
}
