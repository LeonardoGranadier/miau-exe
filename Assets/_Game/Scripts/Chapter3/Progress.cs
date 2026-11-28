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
        }

        const string Key = "ElGato.Chapter3";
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
            D.energyDrinkToday = false;
            Save();
            Changed?.Invoke();
        }
    }
}
