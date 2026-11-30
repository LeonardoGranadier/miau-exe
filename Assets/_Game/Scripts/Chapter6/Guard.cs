using UnityEngine;

namespace ElGato
{
    // Patrolling security robot with a red flashlight cone. Sees El Gato in front of it unless he is hidden.
    public class Guard : MonoBehaviour
    {
        public float minX, maxX, speed = 1.7f, vision = 3.0f, pauseAtEnds = 1.1f;
        public bool Paused;

        Sprite[] _frames;
        SpriteRenderer _sr, _cone;
        Transform _visual;
        float _dir = 1f, _pause, _frameT, _startX, _startDir;
        int _frame;

        public float Facing => _dir;

        public static Guard Create(Sprite[] frames, float x, float y, float minX, float maxX, float height, bool startRight)
        {
            var go = new GameObject("Guard");
            go.transform.position = new Vector3(x, y, 0f);
            var g = go.AddComponent<Guard>();
            g._frames = frames;
            g.minX = minX;
            g.maxX = maxX;
            g._dir = startRight ? 1f : -1f;
            g.vision = GameTuning.GuardVision;
            g.speed *= GameTuning.GuardSpeedScale;
            g._startX = x;
            g._startDir = g._dir;
            g._visual = new GameObject("Visual").transform;
            g._visual.SetParent(go.transform, false);
            var first = frames != null && frames.Length > 0 ? frames[0] : SpriteFactory.Solid;
            g._sr = SpriteFactory.Make("Art", g._visual, first, Vector3.zero, 26);
            float k = height / first.bounds.size.y;
            g._sr.transform.localScale = new Vector3(k, k, 1f);
            Shadow.Add(go.transform, height * 0.5f, 25);
            // Flashlight cone: a stretched red glow in front, at eye height
            g._cone = SpriteFactory.GlowAt("Cone", g._visual, new Vector2(g.vision * 0.55f, height * 0.62f), 1f, Palette.WithAlpha(Palette.Live, 0.32f), 25);
            g._cone.transform.localScale = new Vector3(g.vision * 1.3f, height * 0.75f, 1f);
            return g;
        }

        float _stunned, _waddle;

        // The terminal shuts the robot down for a few seconds: it stops, its light goes out and it sees nothing.
        public void Stun(float seconds)
        {
            _stunned = seconds;
            _cone.enabled = false;
            _sr.color = Palette.Gray(0.55f);
        }

        public bool Stunned => _stunned > 0f;

        public void ResetPatrol()
        {
            _stunned = 0f;
            _cone.enabled = true;
            _sr.color = Color.white;
            transform.position = new Vector3(_startX, transform.position.y, 0f);
            _dir = _startDir;
            _pause = 0f;
        }

        void Update()
        {
            if (Paused) return;
            if (_stunned > 0f)
            {
                _stunned -= Time.deltaTime;
                if (_stunned > 0f) return;
                _cone.enabled = true;
                _sr.color = Color.white;
            }
            float dt = Time.deltaTime;
            if (_pause > 0f)
            {
                _pause -= dt;
                if (_pause <= 0f) _dir = -_dir;
            }
            else
            {
                var p = transform.position;
                p.x += _dir * speed * dt;
                if ((_dir > 0f && p.x >= maxX) || (_dir < 0f && p.x <= minX))
                {
                    p.x = Mathf.Clamp(p.x, minX, maxX);
                    _pause = pauseAtEnds;
                }
                transform.position = p;
                if (_frames != null && _frames.Length == 1)
                {
                    // One painted pose: a little waddle stands in for the walk cycle.
                    _waddle += dt * 9f;
                    _sr.transform.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_waddle)) * 0.12f, 0f);
                    _sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_waddle) * 5f);
                }
                _frameT += dt;
                if (_frameT > 0.12f && _frames != null && _frames.Length > 0)
                {
                    _frameT = 0f;
                    _frame = (_frame + 1) % _frames.Length;
                    _sr.sprite = _frames[_frame];
                }
            }
            _visual.localScale = new Vector3(_dir, 1f, 1f);
            var c = _cone.color;
            c.a = 0.26f + 0.08f * Mathf.Sin(Time.time * 6f);
            _cone.color = c;
        }

        // True when the point is inside the flashlight, in front of the guard.
        public bool Sees(float x)
        {
            if (_stunned > 0f) return false;
            float dx = (x - transform.position.x) * _dir;
            return dx > -0.3f && dx < vision;
        }

        public void Alert() => _cone.color = Palette.WithAlpha(Palette.Live, 0.7f);
    }
}
