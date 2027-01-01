using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Showdown.Game
{
    /// <summary>Arayüz parçalarını kısa yoldan üretir. Görünüm Resources/UI/showdown.uss dosyasındadır.</summary>
    public static class Ui
    {
        public static VisualElement Box(string classes, params VisualElement[] children)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            Classes(box, classes);
            foreach (VisualElement child in children) if (child != null) box.Add(child);
            return box;
        }

        /// <summary>"title" ve "bold" sınıfları aynı yazı tipinin daha kalın kesimlerini kullanır.</summary>
        public static Label Text(string text, string classes = "")
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("text");
            Classes(label, classes);
            string font = classes.Contains("title") ? "Grandstander-Black" : classes.Contains("bold") ? "Grandstander-ExtraBold" : "Grandstander-SemiBold";
            SetFont(label, font);
            return label;
        }

        public static void SetFont(VisualElement element, string font) =>
            element.style.unityFontDefinition = FontDefinition.FromFont(Art.Load<Font>("Fonts/" + font));

        public static VisualElement Picture(Texture2D texture, string classes)
        {
            VisualElement picture = Box("picture " + classes);
            if (texture != null) picture.style.backgroundImage = new StyleBackground(texture);
            return picture;
        }

        public static Button Button(string text, string classes, Action clicked)
        {
            var button = new Button(clicked) { text = text, focusable = false };
            button.RemoveFromClassList("unity-button"); // Varsayılan tema karışmasın; görünüm tümüyle showdown.uss'ten gelir.
            button.AddToClassList("btn");
            Classes(button, classes);
            SetFont(button, "Grandstander-ExtraBold");
            return button;
        }

        /// <summary>İkonlu ya da çok parçalı tıklanabilir kutu.</summary>
        public static Button Tile(string classes, Action clicked, params VisualElement[] children)
        {
            Button tile = Button("", classes, clicked);
            foreach (VisualElement child in children) if (child != null) tile.Add(child);
            return tile;
        }

        public static VisualElement Coins(int amount, string classes = "") =>
            Box("coins " + classes, Picture(Art.Icon("coin"), "coin-icon"), Text(amount.ToString(), "bold coin-text"));

        public static VisualElement CardFace(Showdown.Core.Card card, string classes = "") => Picture(Art.CardFace(card), "card " + classes);

        public static void Show(VisualElement element, bool visible) =>
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>Eleman ekrana gelirken "in" sınıfını bir kare sonra ekler; USS geçişi oynar.</summary>
        public static void Appear(VisualElement element)
        {
            element.RemoveFromClassList("in");
            element.schedule.Execute(() => element.AddToClassList("in")).StartingIn(20);
        }

        static void Classes(VisualElement element, string classes)
        {
            foreach (string c in classes.Split(' ')) if (c.Length > 0) element.AddToClassList(c);
        }
    }
}
