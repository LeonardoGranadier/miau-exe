using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ElGato
{
    // Draws the worn accessories on one El Gato sprite. Added automatically (see OutfitScanner) to every
    // SpriteRenderer showing an "ElGato_*" sprite, so all chapters get it without their own code.
    // The pieces are children of the sprite, so they follow its position, scale, flip and fades.
    public class Outfit : MonoBehaviour
    {
        SpriteRenderer _sr;
        Sprite _lastSprite;
        int _lastVersion = -1;
        readonly List<(Transform holder, SpriteRenderer sr, Wardrobe.Slot slot)> _pieces = new List<(Transform, SpriteRenderer, Wardrobe.Slot)>();

        void Awake() => _sr = GetComponent<SpriteRenderer>();

        void LateUpdate()
        {
            if (_sr == null) return;
            if (_sr.sprite != _lastSprite || Wardrobe.Version != _lastVersion) Rebuild();
            foreach (var p in _pieces)
            {
                if (p.sr == null) continue;
                p.sr.enabled = _sr.enabled;
                p.sr.color = _sr.color;
                p.sr.flipX = false;
                p.sr.sortingLayerID = _sr.sortingLayerID;
                p.sr.sortingOrder = _sr.sortingOrder + (p.slot == Wardrobe.Slot.Head ? 2 : 1);
            }
        }

        void Clear()
        {
            foreach (var p in _pieces) if (p.holder != null) Destroy(p.holder.gameObject);
            _pieces.Clear();
        }

        void Rebuild()
        {
            _lastSprite = _sr.sprite;
            _lastVersion = Wardrobe.Version;
            Clear();
            var s = _sr.sprite;
            if (s == null) return;
            string pose = s.name.StartsWith("ElGato_") ? s.name.Substring(7) : s.name;
            if (!Wardrobe.Poses.TryGetValue(pose, out var p)) return;
            float rw = s.rect.width, rh = s.rect.height, ppu = s.pixelsPerUnit;
            Vector2 pivot = s.pivot;
            Vector2 At(Vector2 pct) => new Vector2((pct.x / 100f * rw - pivot.x) / ppu, ((1f - pct.y / 100f) * rh - pivot.y) / ppu);
            float head = p.HeadWidth / 100f * rw / ppu;

            foreach (var id in Wardrobe.WornIds())
            {
                if (Wardrobe.Hidden(pose, id) || !Wardrobe.Fits.TryGetValue(id, out var fit)) continue;
                var art = Wardrobe.Art(id);
                if (art == null) continue;
                var item = Wardrobe.Find(id);
                Vector2 anchor = item.Slot == Wardrobe.Slot.Head ? At(p.Top) : item.Slot == Wardrobe.Slot.Face ? At(p.Eye) : At(p.Neck);
                var holder = new GameObject("Acc_" + id).transform;
                holder.SetParent(transform, false);
                holder.localPosition = new Vector3(anchor.x + fit.Dx * head, anchor.y - fit.Dy * head, 0f);
                holder.localRotation = Quaternion.Euler(0f, 0f, p.Angle);
                // the piece is drawn on a child so it can rotate around the anchor
                var pieceGo = new GameObject("Art");
                pieceGo.transform.SetParent(holder, false);
                var piece = pieceGo.AddComponent<SpriteRenderer>();
                piece.sprite = art;
                piece.sharedMaterial = _sr.sharedMaterial;
                float w = art.rect.width / art.pixelsPerUnit, h = art.rect.height / art.pixelsPerUnit;
                float k = fit.K * head / w;
                pieceGo.transform.localScale = new Vector3(k * fit.Squash, k, 1f);
                pieceGo.transform.localPosition = new Vector3(-(fit.Ax - 0.5f) * w * k * fit.Squash, (fit.Ay - 0.5f) * h * k, 0f);
                _pieces.Add((holder, piece, item.Slot));
            }
        }
    }

    // Finds every El Gato sprite in the open scenes and dresses it; also tells the player about new accessories.
    public class OutfitScanner : MonoBehaviour
    {
        float _nextScan, _nextUnlock = 1f;
        RectTransform _banner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<OutfitScanner>() != null) return;
            var go = new GameObject("OutfitScanner");
            DontDestroyOnLoad(go);
            go.AddComponent<OutfitScanner>();
        }

        void OnEnable() => SceneManager.sceneLoaded += OnLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnLoaded;
        void OnLoaded(Scene s, LoadSceneMode m) { _nextScan = 0f; _nextUnlock = Time.unscaledTime + 1.5f; }

        void Update()
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + 0.3f;
                foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                {
                    var sp = sr.sprite;
                    if (sp != null && (sp.name.StartsWith("ElGato_") || sp.name.StartsWith("Run_Cat_")) && sr.GetComponent<Outfit>() == null) sr.gameObject.AddComponent<Outfit>();
                }
            }
            if (Time.unscaledTime >= _nextUnlock)
            {
                _nextUnlock = Time.unscaledTime + 8f;
                var fresh = Wardrobe.Refresh();
                if (fresh.Count > 0) ShowBanner(fresh);
            }
        }

        void ShowBanner(List<Wardrobe.Item> items)
        {
            if (_banner != null) Destroy(_banner.root.gameObject);
            var canvas = UIKit.CreateCanvas("OutfitBanner", 90);
            _banner = UIKit.Panel(canvas.transform, "Banner", Palette.WithAlpha(Palette.Ink, 0.92f), 18).rectTransform;
            UIKit.Place(_banner, new Vector2(1f, 1f), new Vector2(-30, -30), new Vector2(660, 140), new Vector2(1f, 1f));
            var names = items.Count == 1 ? items[0].Name : $"{items[0].Name} e mais {items.Count - 1}";
            var t = UIKit.Label(_banner, $"<color=#F2B134><b>GUARDA-ROUPA</b></color>\nNovo acessório: {names}!\n<size=75%><color=#A8B5C8>Vista em Extras ▸ Guarda-roupa</color></size>", 28, Palette.Paper, TextAlignmentOptions.Left);
            UIKit.Stretch(t.rectTransform, 24, 24, 10, 10);
            var icon = Wardrobe.Art(items[0].Id);
            if (icon != null)
            {
                var img = UIKit.Node("Icon", _banner).gameObject.AddComponent<Image>();
                img.sprite = icon;
                img.preserveAspect = true;
                img.raycastTarget = false;
                UIKit.Place(img.rectTransform, new Vector2(1f, 0.5f), new Vector2(-16, 0), new Vector2(90, 90), new Vector2(1f, 0.5f));
            }
            Sfx.Play("chime", 0.45f);
            Debug.Log($"[Outfit] Unlocked: {string.Join(", ", items.ConvertAll(i => i.Id))}");
            var root = canvas.gameObject;
            Tween.Delay(4f, () => { if (root != null) Destroy(root); });
        }
    }
}
