using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElGato
{
    public enum MissionState { Locked, Available, Active, Done, Dismissed }

    // One optional side mission: who gives it, where, what to do and what you get. Content only, no UI.
    public class SideMission
    {
        public string Id, Npc, Title, Objective, Reward;
        public int Chapter;
    }

    // Side missions of the whole campaign (MIAU_EXE_NPCS_E_MISSOES.md). Ids are stable: they live in saves.
    // State, choices and NPC friendship are saved in PlayerPrefs; a reward is only ever handed out once.
    public static class MissionLog
    {
        public const string Renata = "Renata", Marta = "Dona Marta", Nestor = "Nestor", Pip = "Pip", Rafa = "Rafa", Boss = "Chefe";

        public static readonly SideMission[] All =
        {
            M("rh_curriculo", 1, Renata, "Currículo impossível",
                "Escolher 3 habilidades, montar o portfólio e responder 3 perguntas de lógica.",
                "Entrada no emprego e uma conversa diferente no escritório"),
            M("mae_primeira_ligacao", 1, Marta, "Antes de desistir",
                "Atender a ligação da mãe.", "Um respiro: menos frustração"),
            M("mentor_primeiro_bug", 2, Nestor, "O bug que ninguém viu",
                "Entender o problema antes de corrigir.", "Dicas do Nestor nos freelas do Cap. 3"),
            M("pip_commit", 2, Pip, "O commit de sexta",
                "Ajudar o Pip a organizar a entrega.", "A amizade do Pip"),
            M("rafa_sprint", 2, Rafa, "Sprint infinita",
                "Priorizar as tarefas da sprint.", "Reputação e contatos para freelas"),
            M("rh_despedida", 2, Renata, "A reestruturação",
                "Encerrar o vínculo do seu jeito.", "Mensagens de despedida dos colegas"),
            M("mentor_freela", 3, Nestor, "Mentoria de madrugada",
                "Resolver 2 exercícios de lógica com o Nestor.", "Uma aula de graça e um freela novo"),
            M("pip_primeiro_jogo", 3, Pip, "Meu primeiro jogo",
                "Descobrir por que o jogo do Pip não pula.", "Pagamento e um fã na live"),
            M("rafa_cliente", 3, Rafa, "Cliente indeciso",
                "Definir uma entrega mínima para o cliente.", "Dinheiro e reputação"),
            M("mae_descanso", 3, Marta, "Dia de descanso",
                "Conversar com a mãe.", "Energia"),
            M("pip_beta", 4, Pip, "Beta ao vivo",
                "Lidar com o relato de bug do Pip na live.", "Qualidade do jogo"),
            M("mae_live", 4, Marta, "Primeira inscrita",
                "Responder a mãe no chat.", "Apoio (e humor)"),
            M("epilogo_reencontro", 6, Boss, "A vaga dos sonhos",
                "Decidir o que fazer com o currículo do ex-chefe.", "Um final para essa história"),
        };

        static SideMission M(string id, int ch, string npc, string title, string objective, string reward)
            => new SideMission { Id = id, Chapter = ch, Npc = npc, Title = title, Objective = objective, Reward = reward };

        public static SideMission Get(string id) => Array.Find(All, m => m.Id == id);

        [Serializable] class Entry { public string id; public MissionState state; public string choice = ""; }
        [Serializable] class Friend { public string npc; public int value; }
        [Serializable]
        class Data
        {
            public List<Entry> missions = new List<Entry>();
            public List<Friend> friends = new List<Friend>();
            public List<string> claimed = new List<string>();
        }

        public const string Key = "ElGato.Missions";
        static Data _d;
        static Data D { get { if (_d == null) Load(); return _d; } }

        public static event Action<SideMission, MissionState> Changed;

        public static void Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            _d = string.IsNullOrEmpty(json) ? new Data() : JsonUtility.FromJson<Data>(json) ?? new Data();
        }

        static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }

        // New game: missions, choices and friendships start over.
        public static void ResetAll()
        {
            _d = new Data();
            Save();
        }

        static Entry Find(string id, bool create)
        {
            var e = D.missions.Find(x => x.id == id);
            if (e == null && create)
            {
                if (Get(id) == null) throw new ArgumentException("Missão desconhecida: " + id);
                e = new Entry { id = id, state = MissionState.Locked };
                D.missions.Add(e);
            }
            return e;
        }

        public static MissionState State(string id) => Find(id, false)?.state ?? MissionState.Locked;
        public static string Choice(string id) => Find(id, false)?.choice ?? "";
        public static bool IsDone(string id) => State(id) == MissionState.Done;
        public static bool IsOpen(string id) => State(id) == MissionState.Locked || State(id) == MissionState.Available;

        // Locked -> Available (never moves a mission backwards).
        public static void Unlock(string id) => Move(id, MissionState.Available, s => s == MissionState.Locked);

        // Locked/Available -> Active.
        public static bool Start(string id) => Move(id, MissionState.Active, s => s == MissionState.Locked || s == MissionState.Available);

        // Available/Active -> Dismissed. A dismissed mission is not offered again.
        public static bool Dismiss(string id) => Move(id, MissionState.Dismissed, s => s == MissionState.Available || s == MissionState.Active || s == MissionState.Locked);

        // Any open state -> Done. Returns true only the first time, so callers hand out rewards only once.
        public static bool Complete(string id, string choice = "")
        {
            var e = Find(id, true);
            if (e.state == MissionState.Done) return false;
            e.state = MissionState.Done;
            e.choice = choice ?? "";
            Save();
            Changed?.Invoke(Get(id), e.state);
            Debug.Log($"[Missions] {id} done ({choice})");
            return true;
        }

        static bool Move(string id, MissionState to, Func<MissionState, bool> allowedFrom)
        {
            var e = Find(id, true);
            if (!allowedFrom(e.state)) return false;
            e.state = to;
            Save();
            Changed?.Invoke(Get(id), to);
            return true;
        }

        public static int Friendship(string npc) => D.friends.Find(f => f.npc == npc)?.value ?? 0;

        public static void AddFriendship(string npc, int delta)
        {
            var f = D.friends.Find(x => x.npc == npc);
            if (f == null) D.friends.Add(f = new Friend { npc = npc });
            f.value = Mathf.Clamp(f.value + delta, -5, 5);
            Save();
        }

        // A one-time bonus that is applied later (e.g. in another chapter). True only the first time.
        public static bool Claim(string key)
        {
            if (D.claimed.Contains(key)) return false;
            D.claimed.Add(key);
            Save();
            return true;
        }
    }
}
