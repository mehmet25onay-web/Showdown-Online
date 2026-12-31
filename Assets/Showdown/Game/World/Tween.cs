using System;
using System.Collections;
using UnityEngine;

namespace Showdown.Game
{
    /// <summary>Coroutine ile kısa animasyonlar. Süreler oyun hızına (Time.timeScale) uyar.</summary>
    public static class Tween
    {
        public static IEnumerator Run(float seconds, Action<float> step)
        {
            float t = 0;
            while (t < 1)
            {
                t = seconds <= 0 ? 1 : Mathf.Min(1, t + Time.deltaTime / seconds);
                step(t);
                yield return null;
            }
        }

        public static float InOut(float t) => t * t * (3 - 2 * t);
        public static float Out(float t) => 1 - (1 - t) * (1 - t) * (1 - t);

        /// <summary>Hedefi biraz aşıp geri gelen yumuşatma; binaların belirmesinde kullanılır.</summary>
        public static float BackOut(float t)
        {
            const float s = 1.9f;
            t -= 1;
            return t * t * ((s + 1) * t + s) + 1;
        }

        public static Vector3 Arc(Vector3 from, Vector3 to, float height, float t)
        {
            Vector3 p = Vector3.Lerp(from, to, t);
            p.y += 4 * height * t * (1 - t);
            return p;
        }
    }
}
