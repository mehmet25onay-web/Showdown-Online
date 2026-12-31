using UnityEngine;

namespace Showdown.Game
{
    /// <summary>Deste ya da atılan kart yığını; kalınlığı kart sayısını gösterir.</summary>
    public sealed class CardPile
    {
        const float CardThickness = 0.021f;

        readonly Transform _body, _top;
        readonly MeshRenderer _face;
        int _count;

        public Vector3 Top => _top.position + Vector3.up * 0.1f;
        public int Count => _count;

        public CardPile(Transform parent, Vector3 localPosition)
        {
            var root = new GameObject("Yığın").transform;
            root.SetParent(parent, false);
            root.localPosition = localPosition;
            _body = Shapes.Make("Kenar", root, Shapes.Box(CardShape.Width * 0.97f, 1, CardShape.Depth * 0.97f), Art.Load<Material>("Base/CardEdge"), Vector3.zero, true).transform;
            GameObject top = Shapes.Make("Üst", root, Shapes.Quad(CardShape.Width, CardShape.Depth), Art.Printed(Art.CardBack, "Card"), Vector3.zero);
            _top = top.transform;
            _face = top.GetComponent<MeshRenderer>();
        }

        /// <summary>top null ise en üstte kart arkası görünür.</summary>
        public void Set(int count, Texture2D top = null)
        {
            _count = count;
            bool any = count > 0;
            _body.gameObject.SetActive(any);
            _top.gameObject.SetActive(any);
            float height = Mathf.Max(0.02f, count * CardThickness);
            _body.localScale = new Vector3(1, height, 1);
            _top.localPosition = new Vector3(0, height + 0.006f, 0);
            _face.sharedMaterial = Art.Printed(top != null ? top : Art.CardBack, "Card");
        }
    }
}
