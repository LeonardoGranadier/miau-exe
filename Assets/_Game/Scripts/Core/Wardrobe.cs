using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElGato
{
    // El Gato's wardrobe: 15 accessories in three slots (head, face, neck), each earned by playing.
    // An accessory stays owned once earned (a new game never takes it away). What is worn is saved and
    // drawn on every El Gato sprite in every chapter by Outfit.
    public static class Wardrobe
    {
        public enum Slot { Head, Face, Neck }

        public class Item
        {
            public string Id, Name, How;
            public Slot Slot;
            public Func<bool> Earned;
        }

        public const string OwnedKey = "ElGato.OutfitOwned", WornKey = "ElGato.OutfitWorn";

        static Item I(string id, string name, string how, Func<bool> earned) => new Item
        {
            Id = id, Name = name, How = how, Earned = earned,
            Slot = id.StartsWith("Head") ? Slot.Head : id.StartsWith("Face") ? Slot.Face : Slot.Neck,
        };
        static bool Seen(GameSave.Ending e) => (GameSave.EndingsSeen & e) != 0;

        public static readonly Item[] All =
        {
            I("Head_Cap", "Boné de dev", "Já vem com você", () => true),
            I("Head_Beanie", "Gorro de lã", "Termine o Capítulo 1", () => GameSave.Unlocked >= 2),
            I("Head_Headset", "Fone gamer RGB", "Termine o Capítulo 4", () => GameSave.Unlocked >= 5),
            I("Head_Party", "Chapéu de festa", "Corra 1000 m na corrida infinita", () => Chapter5Director.BestDistance >= 1000),
            I("Head_Wizard", "Chapéu de mago", "Descubra o código secreto do menu", () => PlayerPrefs.GetInt(MainMenuDirector.DevModeKey, 0) == 1),
            I("Head_Helmet", "Capacete de obra", "Chegue a Sênior na Carreira Freelancer", () => FreelanceCareer.BestRank >= 2),
            I("Head_Crown", "Coroa de papelão", "Chegue a Lenda na Carreira Freelancer", () => FreelanceCareer.BestRank >= FreelanceCareer.Ranks.Length - 1),
            I("Head_Bandana", "Bandana", "Suba 5 andares na Torre infinita", () => Chapter6Director.TowerBest >= 5),
            I("Head_Antenna", "Antenas do BIP", "Suba 15 andares na Torre infinita", () => Chapter6Director.TowerBest >= 15),
            I("Head_Halo", "Auréola", "Vença a Arena do chefão", () => Chapter6Director.ArenaWins >= 1),
            I("Face_Glasses", "Óculos de nerd", "Termine o Capítulo 3", () => GameSave.Unlocked >= 4),
            I("Face_Shades", "Óculos escuros", "Ganhe R$ 3.000 na Carreira Freelancer", () => FreelanceCareer.BestEarned >= 3000),
            I("Face_Visor", "Visor hacker", "Veja o final secreto", () => Seen(GameSave.Ending.FinalSecret)),
            I("Face_Mask", "Máscara de herói", "Suba 10 andares na Torre infinita", () => Chapter6Director.TowerBest >= 10),
            I("Face_Monocle", "Monóculo", "Vença a Arena em menos de 4 minutos", () => Chapter6Director.ArenaBestTime > 0f && Chapter6Director.ArenaBestTime < 240f),
            I("Neck_Tie", "Gravata", "Termine a missão da entrevista", () => MissionLog.IsDone("rh_curriculo")),
            I("Neck_Badge", "Crachá", "Termine o Capítulo 2", () => GameSave.Unlocked >= 3),
            I("Neck_Scarf", "Cachecol", "Faça a despedida da Renata", () => MissionLog.IsDone("rh_despedida")),
            I("Neck_Bowtie", "Gravata-borboleta", "Veja o final bom", () => Seen(GameSave.Ending.FinalKind)),
            I("Neck_Chain", "Cordão de ouro", "Ganhe R$ 10.000 na Carreira Freelancer", () => FreelanceCareer.BestEarned >= 10000),
            I("Neck_Medal", "Medalha de ouro", "Desbloqueie todas as outras conquistas", () => Achievements.UnlockedCount() >= Achievements.All.Length),
        };

        public static Item Find(string id) => Array.Find(All, i => i.Id == id);

        // Owned = earned at some point (remembered), so missions reset by a new game don't take items away.
        static HashSet<string> _owned;
        static HashSet<string> OwnedSet
        {
            get
            {
                if (_owned == null) _owned = new HashSet<string>(PlayerPrefs.GetString(OwnedKey, "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));
                return _owned;
            }
        }

        public static void Reload() { _owned = null; _worn = null; Version++; }

        // Checks every item and remembers the newly earned ones; returns them.
        public static List<Item> Refresh()
        {
            var fresh = new List<Item>();
            foreach (var it in All)
            {
                if (OwnedSet.Contains(it.Id)) continue;
                bool earned;
                try { earned = it.Earned(); } catch { earned = false; }
                if (!earned) continue;
                OwnedSet.Add(it.Id);
                fresh.Add(it);
            }
            if (fresh.Count > 0)
            {
                PlayerPrefs.SetString(OwnedKey, string.Join("|", OwnedSet));
                PlayerPrefs.Save();
            }
            return fresh;
        }

        public static bool Owns(string id) => OwnedSet.Contains(id);
        public static int OwnedCount => OwnedSet.Count;

        // What is worn: at most one item per slot.
        static Dictionary<Slot, string> _worn;
        static Dictionary<Slot, string> WornMap
        {
            get
            {
                if (_worn != null) return _worn;
                _worn = new Dictionary<Slot, string>();
                foreach (var id in PlayerPrefs.GetString(WornKey, "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var it = Find(id);
                    if (it != null) _worn[it.Slot] = it.Id;
                }
                return _worn;
            }
        }

        // Bumped on every change so the Outfit components redraw.
        public static int Version { get; private set; }

        public static string Worn(Slot slot) => WornMap.TryGetValue(slot, out var id) && Owns(id) ? id : null;

        public static IEnumerable<string> WornIds()
        {
            foreach (Slot s in Enum.GetValues(typeof(Slot)))
            {
                var id = Worn(s);
                if (id != null) yield return id;
            }
        }

        public static bool Wear(string id)
        {
            var it = Find(id);
            if (it == null || !Owns(id)) return false;
            WornMap[it.Slot] = id;
            SaveWorn();
            return true;
        }

        public static void TakeOff(Slot slot)
        {
            WornMap.Remove(slot);
            SaveWorn();
        }

        static void SaveWorn()
        {
            PlayerPrefs.SetString(WornKey, string.Join("|", WornMap.Values));
            PlayerPrefs.Save();
            Version++;
        }

        // ---------------- Where each piece goes on each pose ----------------
        // Measured on the art (percent of the sprite, x from the left, y from the top). Head = where a hat rests,
        // hw = head width (percent of the sprite width), ang = head tilt in degrees, eye = the visible eye, neck = under the chin.
        public struct Pose
        {
            public Vector2 Top, Eye, Neck;
            public float HeadWidth, Angle;
            public Pose(float tx, float ty, float hw, float ang, float ex, float ey, float nx, float ny)
            {
                Top = new Vector2(tx, ty); HeadWidth = hw; Angle = ang; Eye = new Vector2(ex, ey); Neck = new Vector2(nx, ny);
            }
        }

        // How each piece fits: width as a share of the head, the point of the art that sits on the anchor (0..1 from
        // the top-left), a horizontal squash (the cat is drawn in profile, the art from the front) and a nudge.
        public struct Fit
        {
            public float K, Ax, Ay, Squash, Dx, Dy;
            public Fit(float k, float ax, float ay, float sq, float dx, float dy) { K = k; Ax = ax; Ay = ay; Squash = sq; Dx = dx; Dy = dy; }
        }

        public static readonly Dictionary<string, Pose> Poses = new Dictionary<string, Pose>
        {
            { "Idle", new Pose(52f, 9f, 34f, 0f, 62f, 19.7f, 57f, 27f) },
            { "Happy", new Pose(54f, 9.5f, 36f, 0f, 64f, 19.5f, 57f, 27f) },
            { "Angry", new Pose(51f, 9f, 36f, -8f, 65.2f, 20.7f, 54f, 30f) },
            { "Phone", new Pose(52f, 9.5f, 36f, -15f, 61.7f, 23.7f, 55f, 30f) },
            { "Typing", new Pose(52f, 10f, 34f, 0f, 64.7f, 22.1f, 56f, 28.5f) },
            { "Money", new Pose(48f, 9f, 36f, 5f, 60f, 19f, 53f, 28.5f) },
            { "Facepalm", new Pose(54f, 9.5f, 36f, -5f, 60f, 21f, 57f, 29f) },
            { "Scared", new Pose(41f, 10f, 38f, 0f, 50.6f, 20.1f, 47f, 30f) },
            { "Shocked", new Pose(55f, 11f, 36f, 5f, 63.9f, 17.9f, 58f, 29f) },
            { "Streamer", new Pose(46f, 8.5f, 36f, 5f, 57.8f, 20.1f, 48f, 29f) },
            { "Tray", new Pose(54f, 9.5f, 36f, -5f, 62.4f, 19.5f, 59f, 28f) },
            { "Yell", new Pose(53f, 9f, 36f, -5f, 63.5f, 20.6f, 55f, 30f) },
            { "Victory", new Pose(36f, 7.6f, 36f, 10f, 42f, 16.5f, 41f, 25f) },
            { "Argue", new Pose(54f, 8.9f, 48f, -5f, 64.3f, 19.6f, 56f, 27f) },
            { "InterviewSit", new Pose(57f, 8.5f, 48f, 0f, 69.8f, 19f, 60.5f, 26.3f) },
            { "Hack", new Pose(53.7f, 14f, 25f, -5f, 62.2f, 34.2f, 53f, 46f) },
            { "Box", new Pose(55f, 10f, 34f, -10f, 61f, 21f, 60f, 28f) },
            { "Hide", new Pose(42f, 15.5f, 25f, -10f, 50.4f, 29.5f, 46f, 43f) },
            { "Sleep", new Pose(56f, 9.3f, 34f, 0f, 65f, 20.3f, 60f, 28f) },
            { "Walk_0", new Pose(60.5f, 9.3f, 46f, 0f, 71.7f, 21.2f, 64f, 28f) },
            { "Walk_1", new Pose(60.5f, 9.3f, 46f, 0f, 71.5f, 21.2f, 64f, 28f) },
            { "Walk_2", new Pose(60.5f, 9.3f, 46f, 0f, 72.6f, 21.2f, 64f, 28f) },
            { "Walk_3", new Pose(59f, 8.9f, 45f, 0f, 71.7f, 21.2f, 62.5f, 28f) },
            { "Walk_4", new Pose(59f, 8.9f, 45f, 0f, 71.1f, 21.2f, 62.5f, 28f) },
            { "Walk_5", new Pose(59f, 8.9f, 45f, 0f, 72.2f, 21.2f, 62.5f, 28f) },
            { "Run_Cat_0", new Pose(77.3f, 10.9f, 46f, 0f, 87.3f, 22.4f, 77.3f, 29.4f) },
            { "Run_Cat_1", new Pose(77.7f, 10.9f, 46f, 0f, 87.7f, 22.4f, 77.7f, 29.4f) },
            { "Run_Cat_2", new Pose(78.1f, 10.9f, 46f, 0f, 88.1f, 22.4f, 78.1f, 29.4f) },
            { "Run_Cat_3", new Pose(77f, 12.1f, 46f, 0f, 87f, 23.6f, 77f, 30.6f) },
            { "Run_Cat_4", new Pose(75.8f, 13f, 46f, 0f, 85.8f, 24.5f, 75.8f, 31.5f) },
            { "Run_Cat_5", new Pose(68.7f, 12.1f, 46f, 0f, 78.7f, 23.6f, 68.7f, 30.6f) },
        };

        public static readonly Dictionary<string, Fit> Fits = new Dictionary<string, Fit>
        {
            { "Head_Cap", new Fit(1.25f, 0.45f, 0.52f, 1f, 0f, 0f) },
            { "Head_Beanie", new Fit(1.15f, 0.5f, 0.6f, 1f, 0f, 0f) },
            { "Head_Crown", new Fit(0.8f, 0.5f, 1f, 1f, 0f, 0.08f) },
            { "Head_Headset", new Fit(0.9f, 0.5f, 0.15f, 0.45f, -0.22f, 0.05f) },
            { "Head_Helmet", new Fit(1.3f, 0.5f, 0.68f, 1f, 0f, 0f) },
            { "Head_Party", new Fit(0.55f, 0.5f, 0.9f, 1f, 0f, 0f) },
            { "Head_Wizard", new Fit(1.35f, 0.5f, 0.75f, 1f, 0.05f, 0f) },
            { "Face_Glasses", new Fit(0.72f, 0.75f, 0.5f, 0.55f, 0f, 0f) },
            { "Face_Shades", new Fit(0.6f, 0.72f, 0.5f, 0.55f, 0f, 0f) },
            { "Face_Visor", new Fit(0.6f, 0.65f, 0.5f, 0.6f, 0f, 0f) },
            { "Neck_Tie", new Fit(0.45f, 0.5f, 0.12f, 0.7f, 0f, 0f) },
            { "Neck_Bowtie", new Fit(0.4f, 0.5f, 0.5f, 0.7f, 0f, 0f) },
            { "Neck_Scarf", new Fit(0.6f, 0.5f, 0.2f, 0.85f, 0f, 0f) },
            { "Neck_Badge", new Fit(0.35f, 0.5f, 0.05f, 0.8f, 0f, 0f) },
            { "Head_Bandana", new Fit(1f, 0.6f, 0.5f, 1f, 0f, 0.22f) },
            { "Head_Halo", new Fit(0.85f, 0.5f, 0.5f, 1f, 0f, -0.3f) },
            { "Head_Antenna", new Fit(0.85f, 0.5f, 0.75f, 1f, 0f, 0.18f) },
            { "Face_Monocle", new Fit(0.45f, 0.46f, 0.4f, 0.85f, 0f, 0f) },
            { "Face_Mask", new Fit(0.7f, 0.73f, 0.35f, 1f, 0.07f, 0f) },
            { "Neck_Chain", new Fit(0.5f, 0.5f, 0.1f, 0.8f, 0f, 0f) },
            { "Neck_Medal", new Fit(0.45f, 0.5f, 0.05f, 0.85f, 0f, 0f) },
        };

        // The streamer pose already wears a headset.
        public static bool Hidden(string pose, string id) => pose == "Streamer" && id == "Head_Headset";

        static readonly Dictionary<string, Sprite> _art = new Dictionary<string, Sprite>();
        public static Sprite Art(string id)
        {
            if (!_art.TryGetValue(id, out var s) || s == null) _art[id] = s = Resources.Load<Sprite>("Outfit/Acc_" + id);
            return s;
        }
    }
}
