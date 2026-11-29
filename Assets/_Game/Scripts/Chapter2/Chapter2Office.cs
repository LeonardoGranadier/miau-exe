using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ElGato
{
    // Etapa 3c: the office gets people. Coworkers you can talk to, the boss's office for private talks,
    // the night office for overtime, the argue pose for confrontations, and four optional side missions
    // (Pip's commit, Rafa's sprint, Nestor's first bug, Renata's farewell). Nothing here blocks the story.
    public partial class Chapter2Director
    {
        [Header("Office people and rooms (3c)")]
        [SerializeField] Sprite nestorArt;
        [SerializeField] Sprite pipArt, rafaArt, renataArt, capivaraArt, ratoArt;
        [SerializeField] Sprite bossOfficeArt, officeNightArt, catArgue;

        Canvas _talkCanvas;
        Dialogue _dialogue;
        readonly List<GameObject> _npcs = new List<GameObject>();
        readonly Dictionary<string, SpriteRenderer> _npcBy = new Dictionary<string, SpriteRenderer>();
        SpriteRenderer _bossOfficeBg, _nightBg;

        Speaker Me => new Speaker("El Gato", catArt, Palette.Glow);
        Speaker NestorS => new Speaker("Nestor (dev sênior)", nestorArt, Palette.Warn);
        Speaker PipS => new Speaker("Pip (estagiário)", pipArt, Palette.Success);
        Speaker RafaS => new Speaker("Rafa (gerente)", rafaArt, Palette.Purple);
        Speaker RenataS => new Speaker("Renata (RH)", renataArt, Palette.Warn);

        void BuildOfficePeople()
        {
            _talkCanvas = UIKit.CreateCanvas("Dialogue", 25);
            _dialogue = Dialogue.Create(_talkCanvas.transform);
            if (catArgue != null) _cat.SetPoseSprite(CatController.Pose.Yell, catArgue);
            if (officeArt == null) return;

            // Extra rooms share the office camera; only one background is visible at a time.
            var room = _officeBg.transform.parent;
            _bossOfficeBg = ExtraRoom("BossOfficeBackground", room, bossOfficeArt);
            _nightBg = ExtraRoom("NightOfficeBackground", room, officeNightArt);

            // Coworkers along the office (behind El Gato and the boss).
            Npc("Nestor", nestorArt, 700f, 3.75f, true, "Falar com o Nestor", TalkNestor);
            Npc("Capivara", capivaraArt, 1105f, 3.6f, true, "Falar com a Capivara", () => Chat(new Speaker("Capivara", capivaraArt, Palette.Success),
                _day == 1 ? "Relaxa, novato. Aqui tudo é urgente, então nada é urgente." :
                _day == 2 ? "O chefe apresentou meu relatório como dele ano passado. Bem-vindo ao clube." :
                            "Se te chamarem na sala do chefe hoje... respira fundo."));
            Npc("Rato", ratoArt, 1390f, 3.5f, true, "Falar com o Rato", () => Chat(new Speaker("Rato", ratoArt, Palette.PropsLight),
                _day == 1 ? "Eu anoto tudo nesta prancheta. TUDO. Inclusive que você chegou 8h02." :
                _day == 2 ? "Reunião de 5 minutos? Anotei: duração prevista, 2 horas." :
                            "Ouvi a palavra \"reestruturação\" no corredor. Anotei com caneta vermelha."));
            Npc("Pip", pipArt, 300f, 3.3f, false, "Falar com o Pip", TalkPip);
        }

        SpriteRenderer ExtraRoom(string name, Transform parent, Sprite art)
        {
            if (art == null) return null;
            var bg = SpriteFactory.Make(name, parent, art, new Vector3(0f, CamY, 0f), 0);
            float s = RoomH / art.bounds.size.y;
            bg.transform.localScale = new Vector3(s, s, 1f);
            bg.enabled = false;
            return bg;
        }

        void Npc(string id, Sprite art, float px, float height, bool faceLeft, string prompt, System.Action talk)
        {
            if (art == null) return;
            var root = new GameObject("Npc_" + id);
            root.transform.position = new Vector3(Img(px, 0).x, FloorY, 0f);
            var sr = SpriteFactory.Make("Art", root.transform, art, Vector3.zero, 12);
            float s = height / art.bounds.size.y;
            sr.transform.localScale = new Vector3(faceLeft ? -s : s, s, 1f);
            Shadow.Add(root.transform, height * 0.38f, 11);
            Breathe.On(sr.transform, 0.012f, 1.8f + Random.Range(0f, 0.6f));
            _npcs.Add(root);
            _npcBy[id] = sr;

            var it = new GameObject("Interact_" + id).AddComponent<Interactable>();
            it.transform.SetParent(root.transform, false);
            it.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            it.prompt = prompt;
            it.radius = 0.55f;
            it.promptOffset = new Vector3(0f, height - 1.4f, 0f);
            it.glow = SpriteFactory.GlowAt("Highlight", it.transform, Vector2.zero, 2.4f, Palette.WithAlpha(Palette.Glow, 0f), 4);
            it.onInteract = () => StartCoroutine(TalkRoutine(talk));
            _interactables.Add(it);
        }

        void ShowNpcs(bool on)
        {
            foreach (var n in _npcs) if (n != null) n.SetActive(on);
        }

        // Shows only one background: "office", "boss", "night" or "meeting".
        void ShowRoom(string which)
        {
            if (_officeBg == null) return;
            _officeBg.enabled = which == "office";
            if (_meetingBg != null) _meetingBg.enabled = which == "meeting";
            if (_bossOfficeBg != null) _bossOfficeBg.enabled = which == "boss";
            if (_nightBg != null) _nightBg.enabled = which == "night";
            bool office = which == "office";
            foreach (var it in _interactables) if (it != null && !IsNpc(it)) it.gameObject.SetActive(office);
            ShowNpcs(office);
        }

        static bool IsNpc(Interactable it) => it.transform.parent != null && it.transform.parent.name.StartsWith("Npc_");

        // Talking pauses exploring and resumes it afterwards.
        IEnumerator TalkRoutine(System.Action talk)
        {
            if (_state != State.Explore) yield break;
            SetExplore(false);
            _talkRunning = true;
            talk();
            while (_talkRunning) yield return null;
            _dialogue.Close();
            SetExplore(true);
        }

        bool _talkRunning;
        void Chat(Speaker who, string line) => StartCoroutine(ChatRoutine(who, line));
        IEnumerator ChatRoutine(Speaker who, string line)
        {
            yield return _dialogue.Say(who, line);
            _talkRunning = false;
        }

        // ---------------- Nestor ----------------

        void TalkNestor() => StartCoroutine(NestorRoutine());
        IEnumerator NestorRoutine()
        {
            if (_day == 1)
            {
                yield return _dialogue.Say(NestorS, "Nestor. Dev sênior. Vinte anos de casa, dezoito de café.");
                if (MissionLog.Choice("rh_curriculo").StartsWith("honesto"))
                    yield return _dialogue.Say(NestorS, "A Renata comentou que você foi sincero na entrevista. Coisa rara. Gostei.");
                else
                    yield return _dialogue.Say(NestorS, "Ouvi dizer que você tem \"oito anos de experiência de vida\". Criativo.");
                yield return _dialogue.Say(NestorS, "Dica de graça: entende o problema antes de escrever código. O resto é detalhe.");
            }
            else if (_day == 2) yield return _dialogue.Say(NestorS, "Hoje vou ficar até tarde. Se quiser aprender alguma coisa de verdade, aparece.");
            else yield return _dialogue.Say(NestorS, "Hum. O chefe tá com aquela cara de reestruturação. Boa sorte, novato.");
            _talkRunning = false;
        }

        // Day 2 overtime: the night office. Nestor's mentoring mission (mentor_primeiro_bug).
        IEnumerator Overtime()
        {
            if (_nightBg == null) yield break;
            yield return DayCard("Dia 2", "Terça-feira, 21h (hora extra não paga)");
            ShowRoom("night");
            _boss.gameObject.SetActive(false);
            _cat.transform.position = new Vector3(DeskX - 0.6f, FloorY, 0f);
            _cat.FaceRight();
            yield return Fade(1f, 0f, 0.8f);
            yield return Cat("Todo mundo foi embora... e o chefe levou o crédito do meu dia inteiro.");

            var m = MissionLog.Get("mentor_primeiro_bug");
            if (nestorArt != null && MissionLog.IsOpen(m.Id))
            {
                // Nestor walks in from the elevator with his mug.
                var n = new GameObject("NestorNight");
                n.transform.position = new Vector3(ElevatorX, FloorY, 0f);
                var sr = SpriteFactory.Make("Art", n.transform, nestorArt, Vector3.zero, 12);
                float s = 3.75f / nestorArt.bounds.size.y;
                sr.transform.localScale = new Vector3(s, s, 1f);
                Shadow.Add(n.transform, 1.4f, 11);
                float t = 0f, from = ElevatorX, to = DeskX - 2.2f;
                while (t < 1.2f) { t += Time.deltaTime; n.transform.position = new Vector3(Mathf.Lerp(from, to, t / 1.2f), FloorY, 0f); yield return null; }
                _cat.FaceRight(false);

                yield return _dialogue.Say(NestorS, "O chefe pediu pra corrigir \"o bug\". Ele nem sabe qual é o bug.");
                yield return _dialogue.Say(Me, "E como eu descubro?");
                yield return _dialogue.Say(NestorS, "Primeiro entende o problema. Depois escreve código. Quer treinar comigo?");
                MissionLog.Unlock(m.Id);
                bool? accept = null;
                Dialogue.Offer(_talkCanvas.transform, m, () => accept = true, () => accept = false);
                while (accept == null) yield return null;
                if (accept == true)
                {
                    MissionLog.Start(m.Id);
                    Dialogue.Banner(_talkCanvas.transform, "Nova missão", m, Palette.Warn);
                    yield return _dialogue.Say(NestorS, "Regra do cliente: cupom de 10% só vale para compras ACIMA de R$ 50.");
                    int tries = 0;
                    yield return Quiz(NestorS, "Uma compra de R$ 60 com o cupom. Quanto o cliente paga?",
                        new[] { "R$ 54", "R$ 50", "R$ 60" }, 0, "10% de 60 é 6. 60 - 6 = ?", () => tries++);
                    yield return _dialogue.Say(NestorS, "O código atual é: SE compra >= 50 ENTÃO aplica o cupom.");
                    yield return Quiz(NestorS, "Qual compra mostra o bug?",
                        new[] { "Compra de R$ 50", "Compra de R$ 80", "Compra de R$ 20" }, 0,
                        "\"Acima de 50\" quer dizer que 50 ainda NÃO ganha. O código com >= deixa 50 ganhar?", () => tries++);
                    yield return Quiz(NestorS, "Qual é a correção?",
                        new[] { "SE compra > 50", "SE compra >= 60", "SE compra < 50" }, 0,
                        "Queremos 51, 52... ganhando, e 50 não. Qual sinal faz isso?", () => tries++);
                    yield return _dialogue.Say(NestorS, tries == 0 ? "De primeira. Você entendeu o problema antes de mexer. É isso." :
                        "Viu? Errar faz parte. O importante é que agora você sabe POR QUÊ.");
                    yield return _dialogue.Say(NestorS, "Quando estiver por conta própria, lembra de mim nos freelas. Eu deixo umas dicas.");
                    MissionLog.AddFriendship(MissionLog.Nestor, 2);
                    if (MissionLog.Complete(m.Id, tries == 0 ? "primeira" : "com_dicas"))
                        Dialogue.Banner(_talkCanvas.transform, "Missão concluída", m, Palette.Success);
                    AddFrustration(-0.08f);
                }
                else
                {
                    MissionLog.Dismiss(m.Id);
                    yield return _dialogue.Say(NestorS, "Tudo bem. Vai pra casa. Amanhã é outro dia.");
                }
                _dialogue.Close();
                Destroy(n);
            }
            yield return Fade(0f, 1f, 0.8f);
            ShowRoom("office");
            _boss.gameObject.SetActive(true);
        }

        IEnumerator Quiz(Speaker who, string q, string[] options, int correct, string hint, System.Action wrong)
        {
            while (true)
            {
                int pick = -1;
                yield return _dialogue.Ask(who, q, options, i => pick = i);
                if (pick == correct) { Sfx.Play("chime", 0.4f); yield return _dialogue.Say(who, "Isso."); yield break; }
                wrong();
                Sfx.Play("buzz", 0.3f);
                yield return _dialogue.Say(who, "Quase. " + hint);
            }
        }

        // ---------------- Pip ----------------

        void TalkPip() => StartCoroutine(PipRoutine());
        IEnumerator PipRoutine()
        {
            yield return _dialogue.Say(PipS, _day == 1 ? "Oi! Eu sou o Pip, o estagiário! Ainda não sei onde fica o banheiro!" :
                MissionLog.IsDone("pip_commit") ? "Graças a você eu testei meu código antes de mandar! Foi lindo!" :
                "Eu mandei meu código sem testar. Acho que derrubei o site. De novo.");
            _talkRunning = false;
        }

        // Day 1, after the first task: Pip's first delivery (pip_commit).
        IEnumerator PipCommit()
        {
            var m = MissionLog.Get("pip_commit");
            if (pipArt == null || !MissionLog.IsOpen(m.Id)) yield break;
            yield return _dialogue.Say(PipS, "Eu terminei minha primeira tarefa!");
            yield return _dialogue.Say(Me, "Boa! Você testou?");
            yield return _dialogue.Say(PipS, "...Teste é aquele botão de executar?");
            MissionLog.Unlock(m.Id);
            bool? accept = null;
            Dialogue.Offer(_talkCanvas.transform, m, () => accept = true, () => accept = false);
            while (accept == null) yield return null;
            if (accept == true)
            {
                MissionLog.Start(m.Id);
                yield return _dialogue.Say(Me, "Bora organizar. Uma entrega tem 4 passos. Me diz a ordem.");
                var steps = new List<string> { "Entender o que pediram", "Escrever o código", "Testar casos normais e estranhos", "Pedir para alguém revisar" };
                var left = new List<string>(steps);
                int mistakes = 0;
                for (int k = 0; k < steps.Count; k++)
                {
                    var shuffled = new List<string>(left);
                    for (int i = shuffled.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]); }
                    while (true)
                    {
                        int pick = -1;
                        yield return _dialogue.Ask(PipS, k == 0 ? "O que vem PRIMEIRO?" : $"E depois de \"{steps[k - 1]}\"?", shuffled.ToArray(), i => pick = i);
                        if (shuffled[pick] == steps[k]) { left.Remove(steps[k]); Sfx.Play("chime", 0.35f); break; }
                        mistakes++;
                        Sfx.Play("buzz", 0.3f);
                        yield return _dialogue.Say(PipS, k == 0 ? "Hmm... dá pra escrever código sem saber o que pediram?" : "Será? Pensa no que precisa estar pronto antes.");
                    }
                }
                yield return _dialogue.Say(PipS, "Entender, fazer, testar, revisar! Vou tatuar isso. Brincadeira. Talvez.");
                MissionLog.AddFriendship(MissionLog.Pip, 2);
                AddFrustration(0.04f); // helping took time out of the day
                if (MissionLog.Complete(m.Id, mistakes == 0 ? "ajudou" : "ajudou_com_erros"))
                    Dialogue.Banner(_talkCanvas.transform, "Missão concluída", m, Palette.Success);
            }
            else
            {
                MissionLog.Dismiss(m.Id);
                yield return _dialogue.Say(PipS, "Tudo bem! Eu me viro! ...Onde fica o botão de desfazer?");
            }
            _dialogue.Close();
        }

        // ---------------- Rafa ----------------

        // Day 2, before the meeting: the impossible sprint (rafa_sprint).
        IEnumerator RafaSprint()
        {
            var m = MissionLog.Get("rafa_sprint");
            if (rafaArt == null || !MissionLog.IsOpen(m.Id)) yield break;
            yield return _dialogue.Say(RafaS, "Novato! Rafa, gerente de projetos. Temos dez tarefas, dois dias e uma reunião de três horas.");
            yield return _dialogue.Say(Me, "Isso não fecha.");
            yield return _dialogue.Say(RafaS, "Fecha se você chamar de planejamento ágil.");
            MissionLog.Unlock(m.Id);
            bool? accept = null;
            Dialogue.Offer(_talkCanvas.transform, m, () => accept = true, () => accept = false);
            while (accept == null) yield return null;
            if (accept != true)
            {
                MissionLog.Dismiss(m.Id);
                yield return _dialogue.Say(RafaS, "Ok, ok. Eu me viro. Eu sempre me viro. (suando)");
                _dialogue.Close();
                yield break;
            }
            MissionLog.Start(m.Id);
            string[] tasks =
            {
                "Login (todo o resto depende dele)", "Carrinho de compras", "Pagamento",
                "Mudar a cor do botão para \"azul sinergia\"", "Animação do logo girando", "Página \"Nossa história\"",
            };
            int good = 0;
            while (true)
            {
                List<int> picked = null;
                yield return _dialogue.Pick(RafaS, "Só cabem 3 tarefas nesses dois dias. Quais entregam mais valor pro cliente?", tasks, 3, l => picked = l);
                good = picked.Count(i => i <= 2);
                if (good == 3) break;
                Sfx.Play("buzz", 0.3f);
                yield return _dialogue.Say(RafaS, picked.Contains(0)
                    ? "Hmm. O cliente consegue COMPRAR alguma coisa com isso? Pensa no que faz a loja funcionar."
                    : "Sem o login, nada mais funciona. Começa pelo que os outros dependem.");
            }
            Sfx.Play("chime", 0.4f);
            yield return _dialogue.Say(RafaS, "Login, carrinho e pagamento. A loja funciona. O azul sinergia espera.");
            int honest = 0;
            yield return _dialogue.Ask(RafaS, "E as outras sete? O chefe quer as dez.", new[]
            {
                "Avisar: dá pra entregar 3 bem feitas. O resto fica pra próxima.",
                "Prometer as dez. Dou um jeito. (não dá)",
            }, i => honest = i);
            if (honest == 0)
            {
                yield return _dialogue.Say(RafaS, "...Sabe que é a primeira vez que alguém me fala a verdade sobre prazo? Obrigado.");
                MissionLog.AddFriendship(MissionLog.Rafa, 2);
                AddFrustration(-0.06f);
            }
            else
            {
                yield return _dialogue.Say(RafaS, "Ótimo! Vou colocar no cronograma! (o cronograma pegou fogo)");
                AddFrustration(0.08f);
            }
            if (MissionLog.Complete(m.Id, honest == 0 ? "honesto" : "prometeu"))
                Dialogue.Banner(_talkCanvas.transform, "Missão concluída", m, Palette.Success);
            _dialogue.Close();
        }

        // ---------------- Renata (day 3, boss office) ----------------

        IEnumerator Farewell()
        {
            var m = MissionLog.Get("rh_despedida");
            if (renataArt == null) yield break;
            MissionLog.Unlock(m.Id);
            MissionLog.Start(m.Id);
            yield return _dialogue.Say(RenataS, "Lamento, Gato. A empresa decidiu reduzir custos.");
            yield return _dialogue.Say(Me, "Mas o projeto foi entregue!");
            yield return _dialogue.Say(RenataS, "Eu sei. E você pode usar isso no portfólio. Eu mesma escrevo uma recomendação.");
            int pick = 0;
            yield return _dialogue.Ask(RenataS, "Como você quer encerrar?", new[]
            {
                "Agradecer e sair de cabeça erguida.",
                "Pedir que o projeto conste no meu nome.",
                "Sair sem dizer nada.",
            }, i => pick = i);
            string choice = pick == 0 ? "agradeceu" : pick == 1 ? "pediu_credito" : "silencio";
            if (pick == 0) { yield return _dialogue.Say(RenataS, "Isso fala muito sobre você. Boa sorte, Gato. De verdade."); MissionLog.AddFriendship(MissionLog.Renata, 1); }
            else if (pick == 1) yield return _dialogue.Say(RenataS, "Vou registrar. O chefe não vai gostar, mas o histórico do repositório não mente.");
            else yield return _dialogue.Say(RenataS, "...Entendo. Se precisar de uma referência, meu e-mail continua o mesmo.");
            if (MissionLog.Complete(m.Id, choice)) Dialogue.Banner(_talkCanvas.transform, "Missão concluída", m, Palette.Success);
            _dialogue.Close();
        }

        // On the way out: coworkers who became friends say goodbye.
        IEnumerator Goodbyes()
        {
            if (MissionLog.Friendship(MissionLog.Pip) > 0 && pipArt != null)
                yield return _dialogue.Say(PipS, "Gato! Você me ensinou a testar antes de entregar. Eu nunca vou esquecer! Me chama no teu jogo!");
            if (MissionLog.Friendship(MissionLog.Nestor) > 0 && nestorArt != null)
                yield return _dialogue.Say(NestorS, "Lembra: entende o problema primeiro. E não aceita café de máquina nunca mais.");
            if (MissionLog.Friendship(MissionLog.Rafa) > 0 && rafaArt != null)
                yield return _dialogue.Say(RafaS, "Se precisar de freela, me chama. Conheço uns clientes que pagam (quase sempre).");
            _dialogue.Close();
        }
    }
}
