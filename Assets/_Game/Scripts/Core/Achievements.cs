using System;
using UnityEngine;

namespace ElGato
{
    // Achievements are read from what the save already records (chapters, endings, missions, chapter 3 run),
    // so they need no storage of their own and old saves get credit for what they already did.
    public static class Achievements
    {
        public class Item
        {
            public string Title, Description;
            public Func<bool> Unlocked;
        }

        static Item A(string t, string d, Func<bool> f) => new Item { Title = t, Description = d, Unlocked = f };
        static bool Seen(GameSave.Ending e) => (GameSave.EndingsSeen & e) != 0;

        public static readonly Item[] All =
        {
            A("Contratado!", "Termine o Capítulo 1.", () => GameSave.Unlocked >= 2),
            A("Recorde de demissão", "Termine o Capítulo 2.", () => GameSave.Unlocked >= 3),
            A("PC novo", "Termine o Capítulo 3.", () => GameSave.Unlocked >= 4),
            A("Ao vivo", "Termine o Capítulo 4.", () => GameSave.Unlocked >= 5),
            A("Fuga pelos telhados", "Termine o Capítulo 5.", () => GameSave.Unlocked >= 6),
            A("Menos gritos, mais por favor", "Veja o final bom.", () => Seen(GameSave.Ending.FinalKind)),
            A("Do jeito difícil", "Veja o final ruim.", () => Seen(GameSave.Ending.FinalEvil)),
            A("O café do chefe", "Descubra o final secreto.", () => Seen(GameSave.Ending.FinalSecret)),
            A("Primeira inscrita", "Responda a mãe na primeira live.", () => MissionLog.IsDone("mae_live")),
            A("Testador oficial", "Ajude o Pip com o bug do beta, com educação.", () => MissionLog.Choice("pip_beta") == "pediu_ajuda"),
            A("Sinceridade", "Seja sincero na entrevista.", () => MissionLog.Choice("rh_curriculo").StartsWith("honesto")),
            A("Antes de desistir", "Atenda a ligação da mãe.", () => MissionLog.IsDone("mae_primeira_ligacao")),
            A("Amigo do estagiário", "Ajude o Pip com o commit de sexta.", () => MissionLog.IsDone("pip_commit")),
            A("Prazo de verdade", "Seja honesto com o Rafa sobre a sprint.", () => MissionLog.Choice("rafa_sprint") == "honesto"),
            A("Aprendiz do Nestor", "Faça a mentoria das horas extras.", () => MissionLog.IsDone("mentor_primeiro_bug")),
            A("Freelancer", "Entregue 10 freelas no Capítulo 3.", () => Progress.D.puzzles.Count >= 10),
            A("Sênior", "Chegue ao nível Sênior estudando.", () => Progress.Tier >= GameData.TierNames.Length - 1),
            A("Corredor infinito", "Corra 1000 m na corrida infinita.", () => Chapter5Director.BestDistance >= 1000),
            A("sudo miau", "Descubra o código secreto no menu.", () => PlayerPrefs.GetInt(MainMenuDirector.DevModeKey, 0) == 1),
            A("Bairro amigo", "Ajude a Dona Tartaruga e o Papagaio.", () => Progress.D.missions.Count >= 2),
            A("Carreira solo", "Chegue a Pleno na Carreira Freelancer.", () => FreelanceCareer.BestRank >= 1),
            A("Lenda dos freelas", "Chegue a Lenda na Carreira Freelancer.", () => FreelanceCareer.BestRank >= FreelanceCareer.Ranks.Length - 1),
            A("Boleto em dia", "Sobreviva 30 dias na Carreira Freelancer.", () => FreelanceCareer.BestDay >= 30),
            A("Alpinista", "Suba 10 andares na Torre infinita.", () => Chapter6Director.TowerBest >= 10),
            A("Rei da arena", "Vença a Arena do chefão.", () => Chapter6Director.ArenaWins >= 1),
            A("Rotina de dev", "Cumpra o desafio diário 7 dias seguidos.", () => Daily.BestStreak >= 7),
            A("Pescador", "Ache todos os peixinhos dourados escondidos.", () => Collectibles.FishFound >= Collectibles.FishTotal),
            A("Caça-bugs", "Resolva todos os contratos secretos.", () => Collectibles.BugsFound >= Collectibles.BugTotal),
            A("Influencer", "Junte 150 inscritos na Live sem fim.", () => Chapter4Director.LiveBestSubs >= 150),
            A("Sênior de verdade", "Termine o jogo na dificuldade Sênior.", () => GameSave.SeniorFinished),
            A("Streamer de respeito", "Compre o setup completo de streamer.", () => Progress.D.setup.Count >= GameData.Setup.Length),
        };

        public static int UnlockedCount()
        {
            int n = 0;
            foreach (var a in All) if (a.Unlocked()) n++;
            return n;
        }
    }
}
