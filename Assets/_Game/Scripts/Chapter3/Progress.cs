using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElGato
{
    // Chapter 3 run state: money, energy, day, what was studied, done and bought. Saved in PlayerPrefs.
    public static class Progress
    {
        [Serializable]
        public class Data
        {
            public int day = 1;
            public int money = 40;
            public int energy = 100;
            public bool energyDrinkToday;
            public bool introSeen;
            public List<string> lessons = new List<string>();
            public List<string> puzzles = new List<string>();
            public List<string> parts = new List<string>();
            // Entrega 3a: career systems (old saves load these with their defaults)
            public float reputation;                                  // 0..5 stars
            public List<string> setup = new List<string>();           // streamer gear bought
            public List<string> gameStages = new List<string>();      // own game milestones
            public List<string> missions = new List<string>();        // neighborhood favors done
            public int urgentDay;                                     // day the urgent contract belongs to
            public string urgentId = "";
            public bool freeCoffee, partsDiscount;
            // Carreira Freelancer (extra mode)
            public int earnedTotal, jobsTotal;
            public bool duck;                                         // rubber duck bought at the mercadinho
        }

        static string Key => FreelanceCareer.Active ? FreelanceCareer.SaveKey : "ElGato.Chapter3";
        public const int MaxEnergy = 100;
        static Data _data;

        public static Data D
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static event Action Changed;

        public static void Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            _data = string.IsNullOrEmpty(json) ? new Data() : JsonUtility.FromJson<Data>(json) ?? new Data();
        }

        public static void Unload() => _data = null;

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            _data = new Data();
            Save();
            Changed?.Invoke();
        }

        public static int Tier => GameData.TierFor(D.lessons.Count);
        public const float MaxReputation = 5f;

        public static void AddReputation(float delta)
        {
            D.reputation = Mathf.Clamp(D.reputation + delta, 0f, MaxReputation);
            Save();
            Changed?.Invoke();
        }

        public static string ReputationText => $"Reputação {D.reputation:0.#}/{MaxReputation:0}";

        // Today's urgent contract (one per day, any job of your level you have not done yet).
        public static CodePuzzle UrgentToday()
        {
            if (D.urgentDay == D.day && !string.IsNullOrEmpty(D.urgentId))
            {
                var kept = System.Array.Find(GameData.Puzzles, p => p.Id == D.urgentId);
                return kept != null && !D.puzzles.Contains(kept.Id) ? kept : null;
            }
            var options = System.Array.FindAll(GameData.Puzzles, p => p.Tier <= Tier && !D.puzzles.Contains(p.Id));
            if (options.Length == 0) return null;
            var pick = options[(D.day * 7 + 3) % options.Length];
            D.urgentDay = D.day;
            D.urgentId = pick.Id;
            Save();
            return pick;
        }
        // What a part costs now (the parrot's 10% friend discount after his favor).
        public static int PartPrice(ShopItem p) => D.partsDiscount ? Mathf.RoundToInt(p.Price * 0.9f / 10f) * 10 : p.Price;

        public static bool HasAllParts => D.parts.Count >= GameData.Parts.Length;

        public static void AddMoney(int amount)
        {
            D.money += amount;
            Save();
            Changed?.Invoke();
        }

        public static bool Spend(int amount)
        {
            if (D.money < amount) return false;
            D.money -= amount;
            Save();
            Changed?.Invoke();
            return true;
        }

        public static bool UseEnergy(int amount)
        {
            if (D.energy < amount) return false;
            D.energy -= amount;
            Save();
            Changed?.Invoke();
            return true;
        }

        public static void GainEnergy(int amount)
        {
            D.energy = Mathf.Min(MaxEnergy, D.energy + amount);
            Save();
            Changed?.Invoke();
        }

        public static void Mark(List<string> list, string id)
        {
            if (!list.Contains(id)) list.Add(id);
            Save();
            Changed?.Invoke();
        }

        public static void NextDay()
        {
            D.day++;
            D.energy = MaxEnergy;
            if (FreelanceCareer.Active)
            {
                D.puzzles.Clear(); // in the career the clients come back every day
                FreelanceCareer.SaveBest();
            }
            D.energyDrinkToday = false;
            Save();
            Changed?.Invoke();
        }
    }
}
