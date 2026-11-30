using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ElGato
{
    // Extras > Guarda-roupa: the closet art, El Gato in the middle wearing the outfit, slots on the left
    // (Enter or left/right swaps the piece) and the pieces of the focused slot on the right (click to wear).
    public partial class MainMenuDirector
    {
        Transform _closet;
        SpriteRenderer _mannequin;
        bool _keepCloset;
        Wardrobe.Slot _wardSlot;
        int _poseIndex;
        [SerializeField] Sprite[] wardrobePoses; // El Gato poses for the preview (set in the MainMenu scene)

        void ShowWardrobe(Wardrobe.Slot slot)
        {
            Wardrobe.Refresh();
            _keepCloset = true;
            Clear();
            _keepCloset = false;
            EnterCloset();
            _wardSlot = slot;
            string[] names = { "Cabeça", "Rosto", "Pescoço" };
            for (int i = 0; i < 3; i++)
            {
                var sl = (Wardrobe.Slot)i;
                var it = Add(iconLayers, names[i], () => Cycle(sl, 1), WornName(sl));
                it.left = () => Cycle(sl, -1);
                it.right = () => Cycle(sl, 1);
                it.focus = () => { _wardSlot = sl; WardrobePanel(); };
            }
            if (wardrobePoses != null && wardrobePoses.Length > 1)
                Add(iconPlay, "Trocar pose", () => { _poseIndex = (_poseIndex + 1) % wardrobePoses.Length; DressMannequin(); }, "veja a roupa em outra pose");
            BackItem(() => { LeaveCloset(); ShowExtras(); });
            _sel = (int)slot;
            WardrobePanel();
        }

        static string WornName(Wardrobe.Slot slot)
        {
            var id = Wardrobe.Worn(slot);
            return id != null ? $"{Wardrobe.Find(id).Name}  ·  ◀ ▶ troca" : "nada  ·  ◀ ▶ troca";
        }

        // Next owned piece of the slot (nothing is a stop in the cycle too).
        void Cycle(Wardrobe.Slot slot, int dir)
        {
            var options = new System.Collections.Generic.List<string> { null };
            foreach (var it in Wardrobe.All) if (it.Slot == slot && Wardrobe.Owns(it.Id)) options.Add(it.Id);
            int at = options.IndexOf(Wardrobe.Worn(slot));
            var next = options[(at + dir + options.Count) % options.Count];
            Put(slot, next);
        }

        void Put(Wardrobe.Slot slot, string id)
        {
            if (id == null) Wardrobe.TakeOff(slot); else Wardrobe.Wear(id);
            Sfx.Play("tap", 0.4f);
            _wardSlot = slot;
            int i = (int)slot;
            if (i < _items.Count && _items[i].sub != null) _items[i].sub.text = WornName(slot);
            WardrobePanel();
        }

        void EnterCloset()
        {
            // Narrow panel on the right so El Gato stands in the middle of the closet.
            _content.offsetMin = new Vector2(Mathf.Max(1180f, _root.rect.width * 0.6f), 70);
            if (_closet != null) return;
            var art = Resources.Load<Sprite>("Outfit/Room_Closet");
            _closet = new GameObject("Closet").transform;
            if (art != null)
            {
                var bg = SpriteFactory.Make("Background", _closet, art, new Vector3(0f, CamY, 0f), 20);
                float s = RoomH / art.bounds.size.y;
                bg.transform.localScale = new Vector3(s, s, 1f);
            }
            _mannequin = SpriteFactory.Make("ElGato", _closet, null, Vector3.zero, 22);
            DressMannequin();
        }

        void DressMannequin()
        {
            if (_mannequin == null) return;
            var sprite = wardrobePoses != null && wardrobePoses.Length > 0 ? wardrobePoses[_poseIndex % wardrobePoses.Length] : null;
            _mannequin.sprite = sprite;
            if (sprite == null) return;
            // Stand on the rug, between the left column and the panel.
            float leftEdge = 720f / _root.rect.width, rightEdge = _content.offsetMin.x / _root.rect.width;
            var cam = Camera.main;
            float x = cam.ViewportToWorldPoint(new Vector3((leftEdge + rightEdge) / 2f, 0f, 0f)).x;
            float h = RoomH * 0.58f, s = h / sprite.bounds.size.y;
            _mannequin.transform.localScale = new Vector3(s, s, 1f);
            float floor = CamY + (0.5f - 855f / 941f) * RoomH; // the rug
            _mannequin.transform.position = new Vector3(x - (sprite.bounds.center.x * s), floor - sprite.bounds.min.y * s, 0f);
        }

        void LeaveCloset()
        {
            if (_closet != null) Destroy(_closet.gameObject);
            _closet = null;
            _mannequin = null;
            if (_content != null) _content.offsetMin = new Vector2(740, 70);
        }

        void WardrobePanel()
        {
            string[] titles = { "CABEÇA", "ROSTO", "PESCOÇO" };
            var panel = BigPanel($"{titles[(int)_wardSlot]}  ·  {Wardrobe.OwnedCount}/{Wardrobe.All.Length} peças");
            var grid = UIKit.Node("Grid", panel);
            UIKit.Stretch(grid, 34, 34, 86, 30);
            var list = new System.Collections.Generic.List<Wardrobe.Item> { null };
            foreach (var it in Wardrobe.All) if (it.Slot == _wardSlot) list.Add(it);
            int cols = 2, rows = Mathf.Max(4, Mathf.CeilToInt(list.Count / (float)cols));
            string worn = Wardrobe.Worn(_wardSlot);
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                bool owned = it == null || Wardrobe.Owns(it.Id);
                bool on = it == null ? worn == null : worn == it.Id;
                var cell = UIKit.Node("Piece", grid);
                cell.anchorMin = new Vector2((i % cols) / (float)cols, 1f - (i / cols + 1) / (float)rows);
                cell.anchorMax = new Vector2((i % cols + 1) / (float)cols, 1f - (i / cols) / (float)rows);
                cell.offsetMin = new Vector2(6, 6);
                cell.offsetMax = new Vector2(-6, -6);
                var bg = cell.gameObject.AddComponent<NeonPanel>();
                bg.skew = 10f;
                bg.accents = false;
                bg.glow = on ? 0.6f : 0f;
                bg.Set(new Color(0.05f, 0.07f, 0.14f, owned ? 0.92f : 0.6f), Palette.WithAlpha(on ? Cyan : owned ? Purple : Soft, on ? 1f : owned ? 0.7f : 0.3f),
                    Palette.WithAlpha(Cyan, on ? 0.2f : 0f));
                var ic = UIKit.Node("Icon", cell).gameObject.AddComponent<Image>();
                ic.sprite = it == null ? iconBack : owned ? Wardrobe.Art(it.Id) : iconLock;
                ic.color = it == null ? Soft : owned ? Color.white : Palette.WithAlpha(Soft, 0.6f);
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                ic.rectTransform.anchorMin = new Vector2(0f, 0.12f);
                ic.rectTransform.anchorMax = new Vector2(0.38f, 0.88f);
                ic.rectTransform.offsetMin = new Vector2(18f, 0f);
                ic.rectTransform.offsetMax = Vector2.zero;
                string title = it == null ? "Nada" : it.Name;
                string hint = it == null ? "tirar a peça" : on ? "vestindo" : owned ? "clique para vestir" : it.How;
                var t = UIKit.Label(cell, $"<b>{title}</b>\n<size=74%><color=#{(on ? "56E2EA" : "A8B5C8")}>{hint}</color></size>", 24, owned ? Text : Soft, TextAlignmentOptions.Left);
                t.enableAutoSizing = true;
                t.fontSizeMin = 13;
                t.fontSizeMax = 24;
                t.rectTransform.anchorMin = new Vector2(0.4f, 0f);
                t.rectTransform.anchorMax = Vector2.one;
                t.rectTransform.offsetMin = new Vector2(4f, 4f);
                t.rectTransform.offsetMax = new Vector2(-14f, -4f);
                if (!owned) continue;
                var slot = _wardSlot;
                var id = it?.Id;
                var trig = cell.gameObject.AddComponent<EventTrigger>();
                var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
                click.callback.AddListener(_ => Put(slot, id));
                trig.triggers.Add(click);
            }
        }
    }
}
