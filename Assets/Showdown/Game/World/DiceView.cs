using System.Collections;
using UnityEngine;

namespace Showdown.Game
{
    /// <summary>Dev zar. Sonuç kural motorundan gelir; atış animasyonu o yüzle biter.</summary>
    public sealed class DiceView : MonoBehaviour
    {
        const float Size = 1.35f;

        /// <summary>1-6 yüzlerinin zarın kendi eksenlerindeki yönü; karşılıklı yüzlerin toplamı 7.</summary>
        static readonly Vector3[] Faces =
        {
            Vector3.up, Vector3.forward, Vector3.right, Vector3.left, Vector3.back, Vector3.down
        };

        public static DiceView Create(Transform parent)
        {
            var dice = new GameObject("Zar").AddComponent<DiceView>();
            dice.transform.SetParent(parent, false);
            Art.Spawn("Dice", dice.transform, Vector3.zero);
            var ink = Art.Load<Material>("Base/Ink");
            for (int value = 1; value <= 6; value++)
            {
                Quaternion face = Quaternion.FromToRotation(Vector3.up, Faces[value - 1]);
                foreach (Vector2 p in Pips(value))
                {
                    GameObject pip = Shapes.Make("Nokta", dice.transform, Shapes.Disc(0.088f), ink, face * new Vector3(p.x, 0.503f, p.y));
                    pip.transform.localRotation = face;
                }
            }
            dice.gameObject.SetActive(false);
            return dice;
        }

        static Vector2[] Pips(int value)
        {
            const float d = 0.25f;
            Vector2 a = new Vector2(-d, -d), b = new Vector2(d, d), c = new Vector2(-d, d), e = new Vector2(d, -d);
            switch (value)
            {
                case 1: return new[] { Vector2.zero };
                case 2: return new[] { a, b };
                case 3: return new[] { a, Vector2.zero, b };
                case 4: return new[] { a, b, c, e };
                case 5: return new[] { a, b, c, e, Vector2.zero };
                default: return new[] { a, b, c, e, new Vector2(-d, 0), new Vector2(d, 0) };
            }
        }

        /// <summary>Verilen yüzü yukarı getiren dönüş.</summary>
        public static Quaternion RotationFor(int value) => Quaternion.FromToRotation(Faces[value - 1], Vector3.up);

        public IEnumerator Throw(Vector3 from, Vector3 landing, int value, System.Action bounced)
        {
            landing.y = BoardLayout.FeltY + Size / 2;
            gameObject.SetActive(true);
            transform.localScale = Vector3.one * Size;
            Vector3 dir = landing - from;
            dir.y = 0;
            Vector3 axis = Vector3.Cross(Vector3.up, dir.normalized);
            Quaternion final = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * RotationFor(value);

            // Üç yay: atış ve iki küçük sekme. Yatay ilerleme gittikçe yavaşlar.
            float[] until = { 0.58f, 0.84f, 1f }, height = { 1.6f, 0.75f, 0.22f }, reach = { 0.72f, 0.92f, 1f };
            int arc = 0;
            yield return Tween.Run(1.05f, t =>
            {
                while (arc < 2 && t > until[arc]) { arc++; bounced?.Invoke(); }
                float t0 = arc == 0 ? 0 : until[arc - 1], r0 = arc == 0 ? 0 : reach[arc - 1];
                float k = Mathf.Clamp01((t - t0) / (until[arc] - t0));
                Vector3 p = Vector3.Lerp(from, landing, Mathf.Lerp(r0, reach[arc], k));
                p.y = (arc == 0 ? Mathf.Lerp(from.y, landing.y, k) : landing.y) + 4 * height[arc] * k * (1 - k);
                transform.position = p;
                transform.rotation = Quaternion.AngleAxis(-900 * (1 - t) * (1 - t), axis) * final;
            });
            bounced?.Invoke();
            transform.SetPositionAndRotation(landing, final);
        }

        public IEnumerator Vanish()
        {
            if (!gameObject.activeSelf) yield break;
            yield return Tween.Run(0.25f, t => transform.localScale = Vector3.one * (Size * (1 - t)));
            gameObject.SetActive(false);
        }
    }
}
