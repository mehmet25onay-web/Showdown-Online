using System.Collections.Generic;
using Showdown.Core;
using UnityEngine;

namespace Showdown.Game
{
    /// <summary>Resources altındaki model, doku ve seslere tek yerden erişim.</summary>
    public static class Art
    {
        static readonly Dictionary<string, Object> Cache = new Dictionary<string, Object>();
        static readonly Dictionary<Object, Material> PrintedCache = new Dictionary<Object, Material>();
        static readonly Dictionary<Color, Material> PaintCache = new Dictionary<Color, Material>();

        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int ShadeColor = Shader.PropertyToID("_ShadeColor");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCaches()
        {
            Cache.Clear();
            PrintedCache.Clear();
            PaintCache.Clear();
        }

        public static T Load<T>(string path, bool required = true) where T : Object
        {
            string key = typeof(T).Name + ":" + path;
            if (Cache.TryGetValue(key, out Object cached) && cached != null) return (T)cached;
            T asset = Resources.Load<T>(path);
            if (asset != null) Cache[key] = asset;
            else if (required) Debug.LogError($"[Showdown] Eksik dosya: Assets/Showdown/Resources/{path}");
            return asset;
        }

        public static GameObject Spawn(string model, Transform parent, Vector3 position, float yaw = 0, float scale = 1)
        {
            GameObject prefab = Load<GameObject>("Models/" + model);
            GameObject go = prefab != null ? Object.Instantiate(prefab) : new GameObject();
            go.name = model;
            // FBX kökü kendi dönüş ve ölçeğini taşıyabilir; bozmamak için bir üst nesneyi hareket ettiriyoruz.
            var holder = new GameObject(model);
            holder.transform.SetParent(parent, false);
            go.transform.SetParent(holder.transform, false);
            holder.transform.localPosition = position;
            holder.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            holder.transform.localScale = Vector3.one * scale;
            return holder;
        }

        public static Texture2D CardFace(Card card) =>
            Load<Texture2D>($"Cards/{card.Suit.ToString().ToLowerInvariant()}_{card.RankName}");
        public static Texture2D CardBack => Load<Texture2D>("Cards/back");
        public static Texture2D TileFace(int cell) => Load<Texture2D>("Tiles/" + cell.ToString("00"));
        public static Texture2D Icon(string name) => Load<Texture2D>("UI/icon_" + name);
        public static Texture2D SuitIcon(Suit suit) => Load<Texture2D>("UI/suit_" + suit.ToString().ToLowerInvariant());
        public static Texture2D Portrait(string character) => Load<Texture2D>("Portraits/" + character);
        public static AudioClip Sound(string name) => Load<AudioClip>("Audio/" + name);

        /// <summary>Üzerine doku basılmış mat yüzey (kare yüzü, kart).</summary>
        public static Material Printed(Texture2D texture, string baseMaterial = "Printed")
        {
            if (texture == null) return Load<Material>("Base/" + baseMaterial);
            if (PrintedCache.TryGetValue(texture, out Material mat) && mat != null) return mat;
            mat = new Material(Load<Material>("Base/" + baseMaterial)) { name = "Printed " + texture.name };
            mat.SetTexture(BaseMap, texture);
            PrintedCache[texture] = mat;
            return mat;
        }

        /// <summary>Düz çizgi film rengi ve onun gölge tonu (oyuncu renkleri, konfeti).</summary>
        public static Material Paint(Color color)
        {
            if (PaintCache.TryGetValue(color, out Material mat) && mat != null) return mat;
            mat = new Material(Load<Material>("Base/Paint")) { name = "Paint" };
            mat.SetColor(BaseColor, color);
            mat.SetColor(ShadeColor, new Color(color.r * 0.66f, color.g * 0.52f, color.b * 0.72f));
            PaintCache[color] = mat;
            return mat;
        }

        /// <summary>Her çağrıda yeni, rengi canlı değiştirilebilen saydam parıltı malzemesi.</summary>
        public static Material NewGlow(Color color)
        {
            var mat = new Material(Load<Material>("Base/Glow"));
            mat.SetColor(BaseColor, color);
            return mat;
        }

        public static void SetColor(Material mat, Color color) => mat.SetColor(BaseColor, color);
    }
}
