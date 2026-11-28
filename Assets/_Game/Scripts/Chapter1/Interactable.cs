using System;
using UnityEngine;

namespace ElGato
{
    // Something in the room El Gato can use. Glows softly while he stands close to it.
    public class Interactable : MonoBehaviour
    {
        public string prompt = "Interagir";
        public float radius = 1f;
        public Vector3 promptOffset = new Vector3(0, 1f, 0);
        public SpriteRenderer glow;
        public float glowAlpha = 0.45f;
        public Action onInteract;

        bool _focused;
        float _alpha;

        public void SetFocused(bool focused) => _focused = focused;

        void Update()
        {
            if (glow == null) return;
            float target = _focused ? glowAlpha + 0.12f * Mathf.Sin(Time.time * 5f) : 0f;
            _alpha = Mathf.Lerp(_alpha, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
            var c = glow.color;
            c.a = _alpha;
            glow.color = c;
        }
    }
}
