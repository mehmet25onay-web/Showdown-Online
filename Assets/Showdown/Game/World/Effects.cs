using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Showdown.Game
{
    /// <summary>Uçan altınlar, uçan kartlar ve konfeti.</summary>
    public sealed class Effects : MonoBehaviour
    {
        sealed class Bit
        {
            public Transform T;
            public Vector3 Velocity, Spin;
            public float Life, Age, Size, Gravity;
        }

        static readonly Color[] Festive =
        {
            new Color(1f, 0.79f, 0.3f), new Color(0.9f, 0.28f, 0.3f), new Color(0.23f, 0.65f, 0.36f),
            new Color(0.3f, 0.55f, 1f), new Color(0.98f, 0.95f, 0.85f)
        };

        readonly List<Bit> _bits = new List<Bit>();

        public static Effects Create(Transform parent)
        {
            var fx = new GameObject("Efektler").AddComponent<Effects>();
            fx.transform.SetParent(parent, false);
            return fx;
        }

        public void Confetti(Vector3 at, int count = 40, float power = 6f)
        {
            for (int i = 0; i < count; i++) Emit(at, Festive[i % Festive.Length], power, 0.16f, 9f, 1.5f);
        }

        public void Sparks(Vector3 at, Color color, int count = 18)
        {
            for (int i = 0; i < count; i++) Emit(at, color, 3.4f, 0.11f, 5f, 0.8f);
        }

        void Emit(Vector3 at, Color color, float power, float size, float gravity, float life)
        {
            GameObject go = Shapes.Make("Parça", transform, Shapes.Box(1, 0.18f, 0.6f), Art.Paint(color), Vector3.zero);
            go.transform.position = at;
            go.transform.rotation = Random.rotation;
            Vector2 side = Random.insideUnitCircle;
            _bits.Add(new Bit
            {
                T = go.transform,
                Velocity = new Vector3(side.x * power * 0.6f, power * Random.Range(0.6f, 1.15f), side.y * power * 0.6f),
                Spin = Random.insideUnitSphere * 540,
                Life = life * Random.Range(0.75f, 1.3f),
                Size = size * Random.Range(0.7f, 1.3f),
                Gravity = gravity
            });
            go.transform.localScale = Vector3.one * size;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                Bit b = _bits[i];
                b.Age += dt;
                if (b.Age >= b.Life)
                {
                    Destroy(b.T.gameObject);
                    _bits.RemoveAt(i);
                    continue;
                }
                b.Velocity += Vector3.down * (b.Gravity * dt);
                b.Velocity *= 1 - 0.9f * dt;
                b.T.position += b.Velocity * dt;
                b.T.Rotate(b.Spin * dt, Space.World);
                b.T.localScale = Vector3.one * (b.Size * Mathf.Clamp01((1 - b.Age / b.Life) * 3));
            }
        }

        /// <summary>Altınları bir yerden diğerine uçurur; ilk altın varınca arrived çağrılır.</summary>
        public IEnumerator FlyCoins(Vector3 from, Vector3 to, int amount, Action arrived)
        {
            int count = Mathf.Clamp(amount, 1, 7);
            var coins = new List<Transform>();
            for (int i = 0; i < count; i++)
            {
                Transform coin = Art.Spawn("Coin", transform, from, Random.Range(0, 360), 0.62f).transform;
                coin.localScale = Vector3.zero;
                coins.Add(coin);
            }
            const float flight = 0.55f, gap = 0.07f;
            float total = flight + gap * (count - 1);
            bool told = false;
            yield return Tween.Run(total, t =>
            {
                for (int i = 0; i < count; i++)
                {
                    float k = Mathf.Clamp01((t * total - i * gap) / flight);
                    coins[i].position = Tween.Arc(from, to, 1.9f + 0.25f * (i % 3), Tween.InOut(k));
                    coins[i].rotation = Quaternion.Euler(k * 540 + i * 40, i * 70, 0);
                    coins[i].localScale = Vector3.one * (k <= 0 || k >= 1 ? 0 : 0.62f);
                    if (k >= 1 && !told) { told = true; arrived?.Invoke(); }
                }
            });
            if (!told) arrived?.Invoke();
            foreach (Transform coin in coins) Destroy(coin.gameObject);
        }

        /// <summary>Tek kart uçurur. faceUpAtEnd: varışta yüzü yukarı mı.</summary>
        public IEnumerator FlyCard(Texture2D face, Vector3 from, Vector3 to, bool faceUpAtStart, bool faceUpAtEnd, float seconds = 0.5f, float endScale = 1f)
        {
            GameObject card = CardShape.Make(transform, face, 1.05f);
            float startRoll = faceUpAtStart ? 0 : 180, endRoll = faceUpAtEnd ? 0 : 180;
            if (faceUpAtStart == faceUpAtEnd) endRoll += 360;
            yield return Tween.Run(seconds, t =>
            {
                float k = Tween.InOut(t);
                card.transform.position = Tween.Arc(from, to, 1.7f, k);
                card.transform.rotation = Quaternion.Euler(0, k * 200, Mathf.Lerp(startRoll, endRoll, k));
                card.transform.localScale = Vector3.one * Mathf.Lerp(1, endScale, k * k);
            });
            Destroy(card);
        }
    }

    /// <summary>3B oyun kartı: yatarken yüzü yukarı, üst kenarı +Z.</summary>
    public static class CardShape
    {
        public const float Width = 1.4f, Depth = 1.96f;

        public static GameObject Make(Transform parent, Texture2D face, float scale = 1)
        {
            var card = new GameObject("Kart");
            card.transform.SetParent(parent, false);
            card.transform.localScale = Vector3.one;
            float w = Width * scale, d = Depth * scale;
            Shapes.Make("Ön", card.transform, Shapes.Quad(w, d), Art.Printed(face, "Card"), new Vector3(0, 0.008f, 0), true);
            Shapes.Make("Arka", card.transform, Shapes.Quad(w, d, true), Art.Printed(Art.CardBack, "Card"), new Vector3(0, -0.008f, 0), true);
            return card;
        }
    }
}
