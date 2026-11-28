using System;
using System.Collections;
using UnityEngine;

namespace ElGato
{
    public static class Tween
    {
        public static Coroutine Run(float duration, Action<float> step, Action done = null, bool unscaled = false)
        {
            return TweenRunner.Instance.StartCoroutine(Routine(duration, step, done, unscaled));
        }

        public static Coroutine Delay(float seconds, Action done) => Run(seconds, null, done);

        public static void Stop(Coroutine c)
        {
            if (c != null) TweenRunner.Instance.StopCoroutine(c);
        }

        static IEnumerator Routine(float duration, Action<float> step, Action done, bool unscaled)
        {
            float t = 0f;
            while (t < duration)
            {
                step?.Invoke(t / duration);
                yield return null;
                t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            }
            step?.Invoke(1f);
            done?.Invoke();
        }

        public static float OutCubic(float t)
        {
            t = 1f - t;
            return 1f - t * t * t;
        }

        public static float InCubic(float t) => t * t * t;

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;
    }
}
