using System.Collections.Generic;
using UnityEngine;

namespace ElGato
{
    // The comic scenes that open and close the story (played with Storyboard).
    public static class StoryScenes
    {
        static readonly Color Red = new Color(0.9f, 0.28f, 0.3f), Green = new Color(0.36f, 0.88f, 0.55f);
        static readonly Color Cyan = new Color(0.36f, 0.88f, 0.9f), Gold = new Color(0.95f, 0.69f, 0.2f);

        // Before Chapter 1: who El Gato is, why he is jobless, and a hint of what waits in the tower.
        public static List<Storyboard.Panel> Prologue() => new List<Storyboard.Panel>
        {
            new Storyboard.Panel
            {
                Art = "Regions/Run_City_R1", Pan = new Vector2(-0.03f, 0f), Zoom = 1.08f,
                Caption = "Uma cidade enorme. Três da manhã. Um milhão de luzes ainda acesas.",
            },
            new Storyboard.Panel
            {
                Art = "Chapters/Open_1", Zoom = 1.1f, Focus = new Vector2(0.62f, 0.55f),
                Caption = "Numa delas, um gato que não dorme: <color=#5CE1E6><b>El Gato</b></color>, programador que aprendeu tudo sozinho.",
            },
            new Storyboard.Panel
            {
                Art = "Chapters/Open_1", Zoom = 1.14f, Focus = new Vector2(0.7f, 0.5f), Dim = 0.35f, Hold = 4f,
                Caption = "147 currículos enviados. 147 respostas iguais.",
                Extra = o => Storyboard.All(
                    Storyboard.Stamp(o, "REJEITADO", Red, new Vector2(0.2f, 0.78f), 12f, 70f, 0.5f),
                    Storyboard.Stamp(o, "SEM EXPERIÊNCIA", Red, new Vector2(0.24f, 0.55f), -7f, 54f, 1.1f),
                    Storyboard.Stamp(o, "VAGA PREENCHIDA", Red, new Vector2(0.22f, 0.33f), 5f, 58f, 1.7f),
                    Storyboard.Stamp(o, "NÃO", Red, new Vector2(0.86f, 0.8f), -16f, 90f, 2.3f)),
            },
            new Storyboard.Panel
            {
                Art = "Chapters/Open_2", Pan = new Vector2(0.02f, 0f), Zoom = 1.07f, Focus = new Vector2(0.75f, 0.6f),
                Caption = "Toda vaga de estágio pede <b>10 anos de experiência</b>. E a Latido S.A. só contrata quem late mais alto.",
                Extra = o => Storyboard.Badge(o, "<b>VAGA: Estagiário</b>\nRequisitos: 10 anos de Unity, 3 faculdades, disponibilidade 24h", Gold, new Vector2(0.27f, 0.62f), 4f, 1.2f),
            },
            new Storyboard.Panel
            {
                Art = "Chapters/Open_3", Zoom = 1.08f, Focus = new Vector2(0.62f, 0.5f),
                Caption = "Mas ele tem um plano: um PC velho, café demais... e um sonho. Fazer o <color=#F2B134><b>próprio jogo</b></color>.",
            },
            new Storyboard.Panel
            {
                Art = "Regions/Run_City_R5", Pan = new Vector2(0f, 0.02f), Zoom = 1.12f, Focus = new Vector2(0.6f, 0.62f),
                Flash = new Color(0.9f, 0.2f, 0.25f, 0.45f), Sfx = "buzz", Hold = 3.8f,
                Caption = "Enquanto isso, no alto de uma torre do outro lado da cidade... algo acabou de acordar.",
                Extra = o => Storyboard.Terminal(o, new[] { "> torre CT-01: online", "> carregando IA...", "> obediência: 100%", "> paciência: 0%" }, Red, 0.4f),
            },
            new Storyboard.Panel
            {
                Art = "Chapters/Open_1", Zoom = 1.05f, Dim = 0.15f, Hold = 3.6f,
                Caption = "Esta é a história de como um gato desempregado salvou a cidade inteira.\n<size=80%><color=#A8B5C8>(Começa com ele procurando vaga no celular.)</color></size>",
            },
        };

        // After the last fight: what happened to everyone, before "6 meses depois".
        public static List<Storyboard.Panel> Aftermath(bool kind, bool secret)
        {
            var list = new List<Storyboard.Panel>
            {
                new Storyboard.Panel
                {
                    Art = "Chapters/End_5", Zoom = 1.08f, Focus = new Vector2(0.65f, 0.55f),
                    Caption = kind ? "A torre CT-01 piscou, apagou... e acendeu de novo. Em azul." : "A torre CT-01 se apagou. De vez.",
                    Flash = kind ? new Color(0.36f, 0.88f, 0.9f, 0.4f) : new Color(0f, 0f, 0f, 0.6f),
                },
                new Storyboard.Panel
                {
                    Art = "Regions/Run_City_R3", Pan = new Vector2(0.03f, 0f), Zoom = 1.06f,
                    Caption = kind ? "Na manhã seguinte, os drones voltaram a entregar pizza. Só pizza. E pedindo \"por favor\"."
                                   : "Na manhã seguinte, a cidade acordou sem IA nenhuma. Os elevadores voltaram a ter botões.",
                },
                new Storyboard.Panel
                {
                    Art = "Chapters/End_1", Zoom = 1.08f, Focus = new Vector2(0.62f, 0.55f),
                    Caption = "A mãe do Gato imprimiu a notícia e colou na geladeira. Três vezes.",
                    Extra = o => Storyboard.Badge(o, "<b>JORNAL DA CIDADE</b>\n\"Gato desempregado salva a cidade\"", Gold, new Vector2(0.27f, 0.62f), -4f, 0.8f),
                },
                new Storyboard.Panel
                {
                    Art = "Chapters/Open_2", Zoom = 1.08f, Focus = new Vector2(0.78f, 0.6f), Dim = 0.2f,
                    Caption = "Na Latido S.A., o Chefe Buldogue descobriu que ninguém mais sabia mexer no servidor. Ninguém.",
                    Extra = o => Storyboard.Stamp(o, "FALIU", Red, new Vector2(0.3f, 0.62f), 10f, 90f, 1.4f),
                },
                new Storyboard.Panel
                {
                    Art = "Chapters/End_4", Zoom = 1.08f, Focus = new Vector2(0.6f, 0.55f),
                    Caption = secret ? "O BIP ganhou crachá, salário, caneca própria... e uma promoção que ninguém esperava."
                            : kind ? "O BIP ganhou um crachá, um salário e uma caneca só dele. Escrito \"PARCEIRO\"."
                                   : "As lives continuaram. Sem IA, sem roteiro. O chat achou mais engraçado ainda.",
                },
                new Storyboard.Panel
                {
                    Art = "Chapters/End_6", Pan = new Vector2(-0.02f, 0f), Zoom = 1.07f, Hold = 3.8f,
                    Caption = "E El Gato? Pela primeira vez em muito tempo, teve calma para terminar o próprio jogo.",
                },
            };
            return list;
        }

        // After the credits: a small tease.
        public static List<Storyboard.Panel> PostCredits(bool kind) => kind
            ? new List<Storyboard.Panel>
            {
                new Storyboard.Panel
                {
                    Art = "Modes/Open_Daily", Zoom = 1.08f, Focus = new Vector2(0.7f, 0.5f), Hold = 3.2f,
                    Caption = "<color=#5CE1E6>BIP:</color> Gato... e se a gente fizer o <b>jogo 2</b>?",
                },
                new Storyboard.Panel
                {
                    Art = "Modes/Open_Daily", Zoom = 1.12f, Focus = new Vector2(0.62f, 0.55f), Hold = 3.6f,
                    Caption = "<color=#F2B134>El Gato:</color> Só se ninguém gritar com ninguém.\n<size=80%><color=#A8B5C8>(Desafio diário liberado no menu.)</color></size>",
                },
            }
            : new List<Storyboard.Panel>
            {
                new Storyboard.Panel
                {
                    Art = "Regions/Run_City_R5", Zoom = 1.1f, Focus = new Vector2(0.6f, 0.65f), Dim = 0.45f, Hold = 4.2f,
                    Flash = new Color(0.9f, 0.2f, 0.25f, 0.35f), Sfx = "buzz",
                    Caption = "Meses depois, num servidor esquecido...",
                    Extra = o => Storyboard.Terminal(o, new[] { "> backup_BIP.exe", "> restaurando... 1%", "> \"oi, gatinho.\"" }, Red, 0.5f),
                },
            };
    }
}
