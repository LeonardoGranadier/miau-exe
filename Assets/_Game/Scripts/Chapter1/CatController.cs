using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElGato
{
    // El Gato: built from placeholder shapes, walks left/right (keyboard or on-screen buttons).
    public class CatController : MonoBehaviour
    {
        public float speed = 4.2f;
        public float minX = -7.2f, maxX = 7.2f;
        public bool inputEnabled = true;
        public HoldButton leftButton, rightButton;

        public bool IsMoving { get; private set; }

        Transform _visual, _head, _tail, _legBack, _legFront, _armBack, _armFront;
        Transform[] _lids = new Transform[2], _brows = new Transform[2];
        Transform _mouth, _earBack, _earFront;
        float _facing = 1f, _walkT, _jumpY, _squash = 1f, _lastStepPhase;
        float _lidBase = 0.45f, _browAngle, _browLift, _blink;
        bool _happy;
        SpriteRenderer _art;
        float _frustration;

        public enum Pose { Idle, Phone, Angry, Happy, Typing, Box, Sleep, Shocked, Tray, Point, Present, Money, Stream, Yell, Facepalm, Scared, Hide, Hack, Victory }
        Sprite _idleSprite;
        Sprite[] _walkFrames;
        Sprite[] _poses = new Sprite[24]; // indexed by Pose; an array survives editor hot reloads
        Pose _pose = Pose.Idle;
        float _poseUntil, _artHeight, _walkFrameTime;
        int _walkFrame;

        const int O = 18; // base sorting order

        // art == null: build the code-drawn placeholder cat. Otherwise use the drawn sprite, scaled to height.
        public void Init(Sprite art, float height)
        {
            if (art == null)
            {
                Build();
                StartCoroutine(BlinkLoop());
                Shadow = ElGato.Shadow.Add(transform, 1.5f, O - 1);
                return;
            }
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            _idleSprite = art;
            _artHeight = height;
            _art = SpriteFactory.Make("Art", _visual, art, Vector3.zero, artOrder);
            ShowSprite(art, false, true);
            Shadow = ElGato.Shadow.Add(transform, height * 0.42f, artOrder - 1);
        }

        // Contact shadow under the feet. Hide it when the character is not standing on the floor (sitting, asleep).
        public SpriteRenderer Shadow { get; private set; }
        public void ShowShadow(bool on) { if (Shadow != null) Shadow.enabled = on; }

        // Optional drawn poses and walk cycle (any can be null).
        public void SetPoseArt(Sprite[] walk, Sprite phone, Sprite angry, Sprite happy, Sprite typing)
        {
            if (walk != null && walk.Length > 0 && System.Array.TrueForAll(walk, f => f != null)) _walkFrames = walk;
            _poses[(int)Pose.Phone] = phone;
            _poses[(int)Pose.Angry] = angry;
            _poses[(int)Pose.Happy] = happy;
            _poses[(int)Pose.Typing] = typing;
        }

        readonly float[] _poseHeights = new float[24];

        // height > 0: scale this pose to that world height (for trimmed images drawn at another scale).
        public void SetPoseSprite(Pose pose, Sprite sprite, float height = 0f)
        {
            _poses[(int)pose] = sprite;
            _poseHeights[(int)pose] = height;
        }
        public bool HasPose(Pose pose) => _poses[(int)pose] != null;

        // Hold a pose for some seconds (0 = until changed). Walking interrupts timed poses.
        public void SetPose(Pose pose, float seconds = 0f)
        {
            _pose = pose;
            _poseUntil = seconds > 0f ? Time.time + seconds : float.MaxValue;
        }

        public void ClearPose() => _pose = Pose.Idle;

        float? _autoX;
        public float autoSpeedScale = 1f;
        public int artOrder = O + 5; // sorting order of the drawn sprite (set before Init)
        public Transform Visual => _visual;
        public bool IsAutoWalking => _autoX.HasValue;

        // Walk by itself to a world x (ignores player input until it arrives).
        public void WalkTo(float x) => _autoX = x;

        public IEnumerator WalkToRoutine(float x)
        {
            WalkTo(x);
            while (_autoX.HasValue) yield return null;
        }

        public void FaceRight(bool right = true)
        {
            _facing = right ? 1f : -1f;
            if (_visual != null) _visual.localScale = new Vector3(_facing, 1f, 1f);
        }

        // Full-canvas poses share the idle scale; walk frames are cropped, so they scale to the cat height.
        void ShowSprite(Sprite sprite, bool cropped, bool force = false)
        {
            if (_art.sprite == sprite && !force) return;
            _art.sprite = sprite;
            float s = cropped ? _artHeight / sprite.bounds.size.y * 0.985f : _artHeight / _idleSprite.bounds.size.y;
            _art.transform.localScale = new Vector3(s, s, 1f);
        }

        void ShowSpriteHeight(Sprite sprite, float height)
        {
            if (_art.sprite == sprite) return;
            _art.sprite = sprite;
            float s = height / sprite.bounds.size.y;
            _art.transform.localScale = new Vector3(s, s, 1f);
        }

        void UpdateArtSprite()
        {
            if (_pose != Pose.Idle && (Time.time > _poseUntil || (IsMoving && _poseUntil != float.MaxValue))) _pose = Pose.Idle;

            if (IsMoving && _walkFrames != null && _pose == Pose.Idle)
            {
                _walkFrameTime += Time.deltaTime;
                if (_walkFrameTime >= 0.1f)
                {
                    _walkFrameTime -= 0.1f;
                    _walkFrame = (_walkFrame + 1) % _walkFrames.Length;
                    if (_walkFrame % 3 == 0) Sfx.Play("step", 0.18f);
                }
                ShowSprite(_walkFrames[_walkFrame], true);
                return;
            }
            _walkFrameTime = 0f;
            var poseSprite = _poses[(int)_pose];
            if (_pose != Pose.Idle && poseSprite != null)
            {
                float hOverride = _poseHeights[(int)_pose];
                if (hOverride > 0f) ShowSpriteHeight(poseSprite, hOverride);
                else ShowSprite(poseSprite, false);
            }
            else ShowSprite(_idleSprite, false);
        }

        void Build()
        {
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            var ink = Palette.Ink;

            // Tail (behind everything)
            _tail = Part("Tail", _visual, 0.26f, 1.05f, 0.13f, Palette.FurPrimary, new Vector2(-0.4f, 0.72f), O, new Vector2(0.5f, 0f)).transform;
            Part("TailTip", _tail, 0.28f, 0.3f, 0.14f, Palette.FurShade, new Vector2(0f, 0.95f), O + 1);

            // Legs with sneakers
            _legBack = Part("LegBack", _visual, 0.26f, 0.58f, 0.12f, Palette.Pants, new Vector2(-0.16f, 0.6f), O + 2, new Vector2(0.5f, 1f)).transform;
            Part("ShoeBack", _legBack, 0.38f, 0.17f, 0.08f, Palette.Paper, new Vector2(0.06f, -0.54f), O + 3);
            _legFront = Part("LegFront", _visual, 0.26f, 0.58f, 0.12f, Palette.Pants, new Vector2(0.18f, 0.6f), O + 2, new Vector2(0.5f, 1f)).transform;
            Part("ShoeFront", _legFront, 0.38f, 0.17f, 0.08f, Palette.Paper, new Vector2(0.06f, -0.54f), O + 3);

            // Arms + hoodie body
            _armBack = Part("ArmBack", _visual, 0.22f, 0.62f, 0.11f, Palette.HoodieDark, new Vector2(-0.3f, 1.32f), O + 3, new Vector2(0.5f, 1f)).transform;
            Part("PawBack", _armBack, 0.22f, 0.2f, 0.1f, Palette.FurSecondary, new Vector2(0f, -0.6f), O + 3);
            Part("Body", _visual, 0.96f, 0.96f, 0.3f, Palette.Hoodie, new Vector2(0f, 0.97f), O + 4);
            Part("Pocket", _visual, 0.5f, 0.22f, 0.08f, Palette.HoodieDark, new Vector2(0.08f, 0.76f), O + 5, null, 0.03f);
            _armFront = Part("ArmFront", _visual, 0.22f, 0.62f, 0.11f, Palette.Hoodie, new Vector2(0.3f, 1.32f), O + 6, new Vector2(0.5f, 1f)).transform;
            Part("PawFront", _armFront, 0.22f, 0.2f, 0.1f, Palette.FurSecondary, new Vector2(0f, -0.6f), O + 7);

            // Headphones resting on the neck
            Part("Headband", _visual, 0.78f, 0.14f, 0.07f, ink, new Vector2(0.02f, 1.44f), O + 7);
            Part("HeadphoneCup", _visual, 0.24f, 0.3f, 0.1f, ink, new Vector2(0.32f, 1.44f), O + 8);
            Part("HeadphoneLed", _visual, 0.08f, 0.08f, 0.04f, Palette.Glow, new Vector2(0.32f, 1.44f), O + 9, null, 0f);

            // Head
            _head = new GameObject("Head").transform;
            _head.SetParent(_visual, false);
            _head.localPosition = new Vector3(0.08f, 1.98f, 0f);

            _earBack = Part("EarBack", _head, 0.32f, 0.48f, 0.1f, Palette.FurShade, new Vector2(-0.27f, 0.42f), O + 8).transform;
            _earBack.localRotation = Quaternion.Euler(0, 0, 18f);
            _earFront = Part("EarFront", _head, 0.32f, 0.48f, 0.1f, Palette.FurPrimary, new Vector2(0.2f, 0.45f), O + 9).transform;
            _earFront.localRotation = Quaternion.Euler(0, 0, -12f);
            Part("EarInner", _earFront, 0.15f, 0.26f, 0.07f, Palette.EarInner, new Vector2(0f, -0.02f), O + 10, null, 0f);

            Part("HeadShape", _head, 1.02f, 0.9f, 0.42f, Palette.FurPrimary, Vector2.zero, O + 11);
            Part("Muzzle", _head, 0.46f, 0.3f, 0.15f, Palette.FurSecondary, new Vector2(0.27f, -0.18f), O + 12, null, 0.03f);
            Part("Nose", _head, 0.14f, 0.1f, 0.05f, Palette.EarInner, new Vector2(0.45f, -0.1f), O + 13, null, 0.03f);
            _mouth = Part("Mouth", _head, 0.14f, 0.05f, 0.025f, ink, new Vector2(0.31f, -0.27f), O + 13, null, 0f).transform;
            var whiskerA = Part("Whisker", _head, 0.32f, 0.03f, 0.015f, ink, new Vector2(0.55f, -0.16f), O + 12, null, 0f).transform;
            whiskerA.localRotation = Quaternion.Euler(0, 0, 8f);
            var whiskerB = Part("Whisker", _head, 0.32f, 0.03f, 0.015f, ink, new Vector2(0.55f, -0.24f), O + 12, null, 0f).transform;
            whiskerB.localRotation = Quaternion.Euler(0, 0, -6f);

            float[] eyeX = { -0.02f, 0.3f };
            for (int i = 0; i < 2; i++)
            {
                var eyePos = new Vector2(eyeX[i], 0.08f);
                Part("EyeBag", _head, 0.2f, 0.07f, 0.035f, Palette.EyeBags, eyePos + new Vector2(0f, -0.15f), O + 12, null, 0f);
                var eye = Part("Eye", _head, 0.2f, 0.24f, 0.1f, Palette.Paper, eyePos, O + 13, null, 0.03f).transform;
                Part("Pupil", eye, 0.09f, 0.12f, 0.045f, ink, new Vector2(0.04f, -0.01f), O + 14, null, 0f);
                _lids[i] = Part("Lid", eye, 0.23f, 0.26f, 0.06f, Palette.FurPrimary, new Vector2(0f, 0.13f), O + 15, new Vector2(0.5f, 1f), 0.03f).transform;
                _brows[i] = Part("Brow", _head, 0.2f, 0.05f, 0.025f, ink, eyePos + new Vector2(0f, 0.2f), O + 16, null, 0f).transform;
            }
        }

        SpriteRenderer Part(string name, Transform parent, float w, float h, float r, Color fill, Vector2 pos, int order,
            Vector2? pivot = null, float outline = 0.05f)
        {
            var sprite = SpriteFactory.Shape(w, h, r, fill, Palette.Ink, outline, pivot);
            return SpriteFactory.Make(name, parent, sprite, pos, order);
        }

        void Update()
        {
            if (_visual == null) return;
            float x = 0f;
            if (inputEnabled)
            {
                var k = Controls.Kb;
                if (k != null)
                {
                    if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
                    if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
                }
                if (leftButton != null && leftButton.Held) x -= 1f;
                if (rightButton != null && rightButton.Held) x += 1f;
                x = Mathf.Clamp(x, -1f, 1f);
            }

            var p = transform.position;
            if (_autoX.HasValue)
            {
                // Scripted walk (cutscenes, NPCs)
                float target = _autoX.Value;
                x = Mathf.Sign(target - p.x);
                p.x = Mathf.MoveTowards(p.x, target, speed * autoSpeedScale * Time.deltaTime);
                if (Mathf.Approximately(p.x, target)) _autoX = null;
            }
            else p.x = Mathf.Clamp(p.x + x * speed * Time.deltaTime, minX, maxX);
            transform.position = p;

            bool wasMoving = IsMoving;
            IsMoving = x != 0f;
            if (IsMoving) _facing = Mathf.Sign(x);
            if (wasMoving && !IsMoving) _squash = 0.9f; // little settle on stop

            if (_art != null) AnimateArt();
            else Animate();
        }

        // Paper-puppet motion for the single drawn sprite: waddle, bob, breathe, squash.
        void AnimateArt()
        {
            UpdateArtSprite();
            bool framed = _walkFrames != null && _pose == Pose.Idle;
            float dt = Time.deltaTime;
            var s = _visual.localScale;
            s.x = Mathf.MoveTowards(s.x, _facing, dt * 9f);
            _squash = Mathf.Lerp(_squash, 1f, 1f - Mathf.Exp(-12f * dt));

            float bob, tilt, breathe = 0f;
            if (IsMoving)
            {
                _walkT += dt * 10f;
                bob = framed ? 0f : Mathf.Abs(Mathf.Sin(_walkT)) * 0.09f;
                tilt = framed ? 0f : Mathf.Sin(_walkT) * 3.5f - _facing * 2f;
                float phase = Mathf.Floor(_walkT / Mathf.PI);
                if (!framed && phase != _lastStepPhase)
                {
                    _lastStepPhase = phase;
                    Sfx.Play("step", 0.18f);
                }
            }
            else
            {
                _walkT = 0f;
                bob = 0f;
                breathe = Mathf.Sin(Time.time * 2f * Mathf.PI * 0.5f) * 0.012f;
                // Furious El Gato trembles a little.
                tilt = (_frustration > 0.6f || _pose == Pose.Angry) && !_happy ? Mathf.Sin(Time.time * 45f) * Mathf.Max(0.25f, _frustration - 0.6f) * 2.5f : 0f;
            }

            s.y = _squash + breathe;
            _visual.localScale = s;
            _visual.localPosition = new Vector3(0f, bob + _jumpY, 0f);
            _visual.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        void Animate()
        {
            float dt = Time.deltaTime;
            var s = _visual.localScale;
            s.x = Mathf.MoveTowards(s.x, _facing, dt * 12f);
            _squash = Mathf.Lerp(_squash, 1f, 1f - Mathf.Exp(-12f * dt));
            s.y = _squash;
            _visual.localScale = s;

            float bob, swing;
            if (IsMoving)
            {
                _walkT += dt * 11f;
                bob = Mathf.Abs(Mathf.Sin(_walkT)) * 0.1f;
                swing = Mathf.Sin(_walkT) * 28f;
                float phase = Mathf.Floor(_walkT / Mathf.PI);
                if (phase != _lastStepPhase)
                {
                    _lastStepPhase = phase;
                    Sfx.Play("step", 0.18f);
                }
            }
            else
            {
                _walkT = 0f;
                bob = Mathf.Sin(Time.time * 2f * Mathf.PI * 0.6f) * 0.02f; // breathing
                swing = 0f;
            }

            _visual.localPosition = new Vector3(0f, bob + _jumpY, 0f);
            _legBack.localRotation = Quaternion.Euler(0, 0, swing);
            _legFront.localRotation = Quaternion.Euler(0, 0, -swing);
            _armBack.localRotation = Quaternion.Euler(0, 0, -swing * 0.7f);
            _armFront.localRotation = Quaternion.Euler(0, 0, swing * 0.7f + (_happy ? 150f : 0f));
            _tail.localRotation = Quaternion.Euler(0, 0, 38f + Mathf.Sin(Time.time * 2f * Mathf.PI * 0.35f) * 9f + swing * 0.2f);
            _head.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 1.3f) * 2f);

            // Face
            float lid = Mathf.Max(_lidBase, _blink);
            for (int i = 0; i < 2; i++)
            {
                _lids[i].localScale = new Vector3(1f, lid, 1f);
                float sign = i == 0 ? -1f : 1f;
                _brows[i].localRotation = Quaternion.Euler(0, 0, sign * _browAngle);
                _brows[i].localPosition = new Vector3(_brows[i].localPosition.x, 0.28f + _browLift, 0f);
            }
            _mouth.localScale = _happy ? new Vector3(1.4f, 3.2f, 1f) : Vector3.one;
            float earDroop = _happy ? 0f : _browAngle * 0.6f;
            _earBack.localRotation = Quaternion.Euler(0, 0, 18f + earDroop);
            _earFront.localRotation = Quaternion.Euler(0, 0, -12f - earDroop);
        }

        IEnumerator BlinkLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(2.2f, 4.8f));
                _blink = 1f;
                yield return new WaitForSeconds(0.11f);
                _blink = 0f;
            }
        }

        // 0 = just tired, 1 = furious.
        public void SetFrustration(float v)
        {
            _happy = false;
            _frustration = v;
            _lidBase = Mathf.Lerp(0.45f, 0.3f, v);
            _browAngle = Mathf.Lerp(0f, 24f, v);
            _browLift = 0f;
        }

        public void SetHappy()
        {
            _happy = true;
            SetPose(Pose.Happy);
            _lidBase = 0f;
            _browAngle = -10f;
            _browLift = 0.06f;
        }

        public void Celebrate(int jumps = 3)
        {
            StartCoroutine(CelebrateRoutine(jumps));
        }

        IEnumerator CelebrateRoutine(int jumps)
        {
            for (int i = 0; i < jumps; i++)
            {
                _squash = 0.8f;
                yield return new WaitForSeconds(0.08f);
                float t = 0f;
                const float dur = 0.45f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    _jumpY = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI) * 0.9f;
                    yield return null;
                }
                _jumpY = 0f;
                _squash = 0.85f;
                Sfx.Play("step", 0.4f);
                yield return new WaitForSeconds(0.1f);
            }
        }
    }
}
