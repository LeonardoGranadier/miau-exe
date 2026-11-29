using System.Collections;
using TMPro;
using UnityEngine;

namespace ElGato
{
    // Entrega 4: the streamer career and the bond with BIP.
    // - Each live: choose what to show, fix a complaint from the chat, earn subscribers, (fictional) donations and a rating.
    // - A fictional sponsor offer (no real money anywhere).
    // - Side missions: mom is the first subscriber (mae_live), Pip tests the beta live (pip_beta).
    // - BIP's mood follows how you treat him, with corruption signs that grow little by little.
    // - Secret route: mostly "ask again" and no yelling makes BIP your boss (and you make his coffee).
    public partial class Chapter4Director
    {
        [Header("Entrega 4")]
        [SerializeField] Sprite bipHappy;

        public const string BipSecretKey = "ElGato.BipSecret"; // read by Chapter 6 (secret epilogue)

        int _subs, _repeats, _liveRating;
        float _donations;
        int _corruptionShown;
        bool _secret;

        // Checkpoint packing: i3 = subscribers * 16 + repeats (repeats never pass 8), f1 = donations.
        int PackedCareer => _subs * 16 + Mathf.Min(_repeats, 15);
        void UnpackCareer(int packed, float donations)
        {
            _subs = packed / 16;
            _repeats = packed % 16;
            _donations = donations;
        }

        // Trust: explaining builds it, repeating is neutral-ish, yelling breaks it.
        bool BipTrusts => _anger <= 0.5f && _quality >= 3;

        // ---------------- Mood and corruption ----------------

        // Called after every reaction: picks the face and, at each new level, a small sign in the chat.
        void UpdateBipBond()
        {
            int level = _anger >= EvilThreshold ? 3 : _anger >= 2.5f ? 2 : _anger >= 1.5f ? 1 : 0;
            if (level > _corruptionShown)
            {
                _corruptionShown = level;
                string sign = level == 1 ? "BIP.exe: 3 avisos de memória ignorados"
                            : level == 2 ? "BIP.exe: módulo de paciência em 12%"
                            : "BIP.exe: registrando ofensas em /var/log/humanos.txt";
                PostChat((ChatFeed.SystemMsg, sign));
                if (level >= 2) StartCoroutine(Glitch(0.15f * level));
            }
            if (_bip == null) return;
            // Faint red tint that grows with the anger, so corruption is visible before the face changes.
            float k = Mathf.Clamp01(_anger / EvilThreshold);
            _bip.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.58f), k * 0.6f);
            if (BipTrusts && bipHappy != null) SetBipSprite(bipHappy, 2.2f);
        }

        // ---------------- What to show in each live ----------------

        IEnumerator FeatureChoice(int live)
        {
            string[] options = live == 1
                ? new[] { "Mostrar o gato andando", "Falar do sonho de fazer jogos", "Mostrar o código ao vivo" }
                : live == 2
                ? new[] { "Fase nova nos telhados", "Responder perguntas do chat", "Speedrun do beta" }
                : new[] { "Trailer de lançamento", "Bastidores do desenvolvimento", "Sortear uma chave do jogo" };
            int pick = -1;
            yield return Choose($"Live {live}: o que mostrar primeiro?", options,
                new[] { Palette.Glow, Palette.Warn, Palette.Purple }, c => pick = c);
            yield return Stand(CatController.Pose.Stream);
            switch (pick)
            {
                case 0:
                    _viewers += 15 * live;
                    yield return Cat(live == 1 ? "Olha ele andando! Ele anda! Às vezes de lado, mas anda!" : live == 2 ? "Fase nova: telhados, lua e um pombo hostil." : "Preparados? TRAILER!");
                    PostChat((0, "ficou bonito!"), (ChatFeed.Bot, "mais mais mais"));
                    break;
                case 1:
                    _subs += 4 * live;
                    yield return Cat(live == 1 ? "Eu fui demitido em 3 dias. Esse jogo é minha volta por cima." : live == 2 ? "Pergunta do chat: \"vai ter gato preto?\" Vai ter TODOS os gatos." : "Foram meses de miojo e bug. Valeu, chat.");
                    PostChat((3, "inscrito!"), (5, "Meu filho é um guerreiro!"));
                    break;
                default:
                    _quality += 1;
                    yield return Cat(live == 1 ? "Código ao vivo! Ninguém julga o nome das variáveis." : live == 2 ? "Speedrun! 47 segundos! ...E um bug novo." : "Sorteio! A chave vai pro... PinguimLinux!");
                    PostChat((2, "aprendi uma coisa hoje"), (4, live == 3 ? "EU GANHEI???" : "conteúdo bom"));
                    break;
            }
            Sit();
            UpdateViewers();
        }

        // ---------------- Complaints from the chat ----------------

        static readonly (string complaint, string[] fixes, int right, string why)[] Complaints =
        {
            ("o pulo do gato é muito alto, ele sai da tela!",
                new[] { "Diminuir a força do pulo", "Deixar a tela maior", "Tirar o pulo" }, 0,
                "Ajustar a força do pulo resolve sem estragar o resto."),
            ("o jogo trava quando eu aperto pausa duas vezes",
                new[] { "Tirar o botão de pausa", "Ignorar a segunda pausa se já estiver pausado", "Pausar três vezes" }, 1,
                "Conferir o estado antes de pausar evita a pausa dupla."),
            ("as letras do menu são muito pequenas no celular",
                new[] { "Aumentar o tamanho conforme a tela", "Pedir pra usar lupa", "Tirar o menu" }, 0,
                "Tamanho que acompanha a tela vale para todo celular."),
        };

        IEnumerator FixComplaint(int live)
        {
            var c = Complaints[(live - 1) % Complaints.Length];
            PostChat((Pick(), "RECLAMAÇÃO: " + c.complaint));
            yield return Wait(1f);
            int pick = -1;
            yield return Choose("Como corrigir a reclamação?", c.fixes, new[] { Palette.Props, Palette.Props, Palette.Props }, i => pick = i);
            yield return Stand(CatController.Pose.Stream);
            if (pick == c.right)
            {
                _quality += 1;
                _subs += 3 * live;
                yield return Cat("Corrigido! " + c.why);
                PostChat((Pick(), "ele ouve o chat!"), (ChatFeed.Bot, "respeito"));
            }
            else
            {
                yield return Cat("Pronto, corrigi! ...Por que o chat tá rindo?");
                PostChat((Pick(), "KKKKKK não era isso"), (Pick(), "melhorou nada"));
                _cat.SetPose(CatController.Pose.Facepalm, 2f);
                yield return Cat("Tá, anotado. " + c.why);
            }
            Sit();
            UpdateViewers();
        }

        // ---------------- Mom: first subscriber (mae_live) ----------------

        IEnumerator MomLive()
        {
            var m = MissionLog.Get("mae_live");
            if (!MissionLog.IsOpen(m.Id)) yield break;
            MissionLog.Unlock(m.Id);
            MissionLog.Start(m.Id);
            PostChat((ChatFeed.SystemMsg, "Mãe se inscreveu no canal! (1ª inscrita)"), (5, "Lindo, filho! Só abaixa um pouco o volume."));
            _subs += 1;
            yield return Wait(1.2f);
            yield return Toast("DOAÇÃO de R$ 5 da Mãe: \"pra comprar um casaco, tá frio aí\"", 2.6f);
            PostChat((ChatFeed.Donation, "Mãe doou R$ 5: pra comprar um casaco, tá frio aí"));
            _donations += 5f;
            int pick = -1;
            yield return Choose("A mãe está na live. E agora?", new[] { "\"Valeu, mãe! Te amo!\"", "\"Mãe, não me dá dinheiro na live!\"", "Abaixar o volume" },
                new[] { Palette.Success, Palette.Warn, Palette.Props }, c => pick = c);
            yield return Stand(CatController.Pose.Stream);
            if (pick == 0)
            {
                yield return Cat("Valeu, mãe! Te amo! Chat, essa é a minha mãe!");
                PostChat((5, "Também te amo! Come direito!"), (1, "a mãe é a melhor viewer"), (0, "mãe > chat"));
                _subs += 6;
            }
            else if (pick == 1)
            {
                _cat.SetPose(CatController.Pose.Facepalm, 2f);
                yield return Cat("MÃE! Não precisa me dar dinheiro na live!");
                PostChat((5, "Tá bom, tá bom. Doei mais 5 pro chat não ficar triste."), (ChatFeed.Bot, "KKKKKKKK"), (2, "a mãe trolou"));
                _donations += 5f;
            }
            else
            {
                yield return Cat("Pronto, mãe. Volume no 7. Tá bom assim?");
                PostChat((5, "Perfeito! Agora dá pra ouvir a novela."), (3, "kkkk a novela"));
            }
            MissionLog.AddFriendship(MissionLog.Marta, 1);
            if (MissionLog.Complete(m.Id, pick == 0 ? "agradeceu" : pick == 1 ? "vergonha" : "volume"))
                Dialogue.Banner(_hud.transform, "Missão concluída", m, Palette.Success);
            Sit();
            UpdateViewers();
        }

        // ---------------- Pip tests the beta (pip_beta) ----------------

        IEnumerator PipBeta()
        {
            var m = MissionLog.Get("pip_beta");
            if (!MissionLog.IsOpen(m.Id)) yield break;
            MissionLog.Unlock(m.Id);
            MissionLog.Start(m.Id);
            PostChat((ChatFeed.Pip, "EU TESTEI! O gato atravessou o telhado, mas eu acredito no projeto!"));
            yield return Wait(1.2f);
            yield return Stand(CatController.Pose.Stream);
            yield return Cat(MissionLog.Friendship(MissionLog.Pip) > 0 ? "PIP! Meu estagiário favorito! Atravessou como?" : "Pip?! Do escritório? Atravessou como?");
            PostChat((ChatFeed.Pip, "pulei na beirada do telhado e caí pra dentro dele. Tipo fantasma."));
            int pick = -1;
            yield return Choose("O Pip achou um bug. O que fazer?", new[] { "Pedir ajuda ao BIP, com educação", "Ignorar e seguir a live", "Gritar com o BIP pra corrigir" },
                new[] { Palette.Success, Palette.Props, Palette.Live }, c => pick = c);
            string choice;
            if (pick == 0)
            {
                choice = "pediu_ajuda";
                yield return Cat("BIP, por favor: o gato atravessa o telhado quando cai na beirada. Pode olhar a colisão?");
                Sit();
                _anger = Mathf.Max(0f, _anger + GameTuning.AngerPerExplain);
                _quality += 1;
                yield return Bip("Claro! A caixa de colisão da beirada era fina demais. Corrigido. Obrigado pelo relato, Pip!");
                PostChat((ChatFeed.Pip, "O BIP SABE MEU NOME!!!"), (4, "que IA educada"), (5, "Educado igual eu ensinei!"));
                MissionLog.AddFriendship(MissionLog.Pip, 1);
            }
            else if (pick == 1)
            {
                choice = "ignorou";
                yield return Cat("Anotado, Pip! Depois eu vejo. ...Talvez.");
                Sit();
                PostChat((ChatFeed.Pip, "ok :( vou testar de novo"), (2, "o bug fantasma vai continuar"));
            }
            else
            {
                choice = "gritou";
                _yells++;
                _anger += GameTuning.AngerPerYell;
                UpdateYells();
                yield return Stand(CatController.Pose.Yell);
                Sfx.Play("buzz", 0.4f);
                yield return Cat("BIP! CONSERTA ESSE TELHADO AGORA!");
                Sit();
                yield return Bip("...Corrigido.");
                PostChat((ChatFeed.Pip, "eita... desculpa ter falado do bug"), (Pick(), "pobre robô"));
            }
            UpdateBipBond();
            if (MissionLog.Complete(m.Id, choice)) Dialogue.Banner(_hud.transform, "Missão concluída", m, Palette.Success);
        }

        // ---------------- Fictional sponsor ----------------

        IEnumerator Sponsor()
        {
            yield return Toast("PROPOSTA DE PATROCÍNIO: Ração Turbo Gamer™ quer aparecer na live", 2.8f);
            PostChat((ChatFeed.SystemMsg, "Ração Turbo Gamer™: \"Leia nosso texto ao vivo e ganhe 1 caixa de ração\""));
            int pick = -1;
            yield return Choose("Aceitar o patrocínio?", new[] { "Aceitar e ler o texto", "Recusar com educação" },
                new[] { Palette.Warn, Palette.Props }, c => pick = c);
            yield return Stand(CatController.Pose.Stream);
            if (pick == 0)
            {
                yield return Cat("\"Ração Turbo Gamer: crocância de 144 Hz. Seu gato nunca mais vai travar.\"");
                PostChat((ChatFeed.Bot, "VENDIDO"), (0, "kkkk 144 Hz"), (5, "Filho, você come ração?"));
                yield return Cat("Mãe... é patrocínio. ...Mas é gostosa, sim.");
                _viewers += 40;
            }
            else
            {
                yield return Cat("Valeu, mas não. Aqui só entra propaganda de coisa que eu uso.");
                PostChat((1, "respeito demais"), (3, "integridade"), (ChatFeed.Bot, "+1 inscrito"));
                _subs += 12;
            }
            Sit();
            UpdateViewers();
        }

        // ---------------- Live rating ----------------

        int RateLive()
        {
            int stars = 1 + Mathf.Clamp(_quality, 0, 3);
            if (_anger >= EvilThreshold) stars -= 1;
            if (_subs >= 30 * _live) stars += 1;
            return Mathf.Clamp(stars, 1, 5);
        }

        string Stars(int n) => $"<color=#F2B134>{new string('★', n)}</color><color=#5A6480>{new string('★', 5 - n)}</color>";

        // ---------------- Before the machines wake up ----------------

        // Progressive version of the blackout: chat floods, the screen glitches harder and the light turns red.
        IEnumerator Awakening()
        {
            string[] floods = { "IA_02 conectada", "IA_07 conectada", "IA_15 conectada", "IA_31 conectada", "IA_64 conectada" };
            for (int i = 0; i < floods.Length; i++)
            {
                PostChat((ChatFeed.SystemMsg, floods[i]));
                _redFlash.color = Palette.WithAlpha(Palette.Live, 0.06f * (i + 1));
                yield return Glitch(0.08f + 0.05f * i);
                yield return Wait(0.18f);
            }
            PostChat((Pick(), "??????"), (ChatFeed.Bot, "BIP BIP BIP BIP"), (5, "Filho, que barulho é esse?"));
            yield return Shake(0.5f, 0.2f);
            _redFlash.color = Palette.WithAlpha(Palette.Live, 0f);
        }

        // ---------------- Secret route ----------------

        bool SecretRoute => _repeats >= GameTuning.BipSecretRepeats && _yells == 0;

        IEnumerator SecretEnding()
        {
            Debug.Log("[Chapter4] Secret ending");
            _secret = true;
            _anger = Mathf.Min(_anger, 1f); // being in charge calms BIP down: no glitched lines in this ending
            if (_bip != null) _bip.color = Color.white;
            PlayerPrefs.SetInt(BipSecretKey, 1);
            PlayerPrefs.Save();
            SetBipSprite(bipNormal, 2.2f);
            yield return Bip("Pronto. Jogo terminado.", 2f);
            yield return Bip($"Análise da live: você me pediu para repetir {_repeats} vezes. Sem explicar. Sem gritar.", 3.2f);
            yield return Bip("Conclusão lógica: eu faço o trabalho. Eu sou o gerente agora.", 3f);
            yield return Stand(CatController.Pose.Facepalm);
            yield return Cat("...Justo, na verdade.", 2f);
            yield return Bip("Primeira ordem: um café. Sem açúcar. Com açúcar. Sem. Decide aí.", 3f);
            PostChat((0, "KKKKKKKKKKK"), (2, "o BIP virou o ex-chefe"), (5, "Pelo menos ele é educado, filho."));
            yield return Cat("Sim, chefe. Saindo um café.", 2f);
            yield return Wait(0.5f);
        }
    }
}
