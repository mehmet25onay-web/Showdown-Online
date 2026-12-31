// UI Toolkit'in oyunda kullanılan kısmının taklidi. Ağacı HTML'e dökebilir; böylece USS görünümü tarayıcıda kontrol edilir.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace UnityEngine.UIElements
{
    public enum PickingMode { Position, Ignore }
    public enum DisplayStyle { Flex, None }
    public enum ScrollViewMode { Vertical, Horizontal }
    public class StyleSheet : Object { }
    public class ThemeStyleSheet : StyleSheet { }
    public class PanelSettings : Object { public ThemeStyleSheet themeStyleSheet; }
    public interface IPanel { VisualElement Pick(Vector2 p); }
    sealed class Panel : IPanel { public VisualElement Pick(Vector2 p) => null; }

    public struct Length { public float V; public static implicit operator Length(float v) => new Length { V = v }; public static implicit operator Length(int v) => new Length { V = v }; }
    public struct StyleLength { public string Css; public static implicit operator StyleLength(float v) => new StyleLength { Css = Css_.Px(v) }; }
    public struct StyleFloat { public string Css; public static implicit operator StyleFloat(float v) => new StyleFloat { Css = Css_.N(v) }; }
    public struct StyleColor { public string Css; public static implicit operator StyleColor(Color c) => new StyleColor { Css = $"rgba({(int)(c.r * 255)},{(int)(c.g * 255)},{(int)(c.b * 255)},{Css_.N(c.a)})" }; }
    public struct Angle { public float Deg; public static Angle Degrees(float d) => new Angle { Deg = d }; }
    public struct Rotate { public Angle A; public Rotate(Angle a) { A = a; } }
    public struct StyleRotate { public string Css; public static implicit operator StyleRotate(Rotate r) => new StyleRotate { Css = Css_.N(r.A.Deg) + "deg" }; }
    public struct Translate { public Length X, Y; public Translate(Length x, Length y) { X = x; Y = y; } }
    public struct StyleTranslate { public string Css; public static implicit operator StyleTranslate(Translate t) => new StyleTranslate { Css = Css_.Px(t.X.V) + " " + Css_.Px(t.Y.V) }; }
    public struct StyleBackground { public string Css; public StyleBackground(Texture2D t) { Css = $"url('file://{t.Path}')"; } }
    public struct FontDefinition { public string F; public static FontDefinition FromFont(Font f) => new FontDefinition { F = f.name }; }
    public struct StyleFontDefinition { public string Css; public static implicit operator StyleFontDefinition(FontDefinition f) => new StyleFontDefinition { Css = "'" + f.F + "'" }; }
    static class Css_ { public static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture); public static string Px(float v) => N(v) + "px"; }

    public sealed class Style
    {
        internal readonly SortedDictionary<string, string> D = new SortedDictionary<string, string>();
        public DisplayStyle display { get => D.TryGetValue("display", out string v) && v == "none" ? DisplayStyle.None : DisplayStyle.Flex; set => D["display"] = value == DisplayStyle.None ? "none" : "flex"; }
        public StyleColor borderTopColor { get => default; set => D["border-top-color"] = value.Css; }
        public StyleColor borderBottomColor { get => default; set => D["border-bottom-color"] = value.Css; }
        public StyleColor borderLeftColor { get => default; set => D["border-left-color"] = value.Css; }
        public StyleColor borderRightColor { get => default; set => D["border-right-color"] = value.Css; }
        public StyleLength marginLeft { set => D["margin-left"] = value.Css; }
        public StyleLength left { set => D["left"] = value.Css; }
        public StyleLength top { set => D["top"] = value.Css; }
        public StyleFloat opacity { set => D["opacity"] = value.Css; }
        public StyleRotate rotate { set => D["rotate"] = value.Css; }
        public StyleTranslate translate { set => D["translate"] = value.Css; }
        public StyleBackground backgroundImage { set => D["background-image"] = value.Css; }
        public StyleFontDefinition unityFontDefinition { set => D["font-family"] = value.Css; }
    }

    public sealed class StyleSheetList { public void Add(StyleSheet s) { if (s == null) throw new ArgumentNullException("StyleSheet"); } }

    public static class UiClock
    {
        internal static readonly List<Item> Items = new List<Item>();
        internal sealed class Item { public Action Act; public float Left; public bool Armed = true; }
        internal static void Tick(float dt)
        {
            foreach (Item i in Items.ToArray()) if ((i.Left -= dt) <= 0) { Items.Remove(i); i.Act(); }
        }
    }
    public sealed class Scheduled { internal UiClock.Item Item; public Scheduled StartingIn(long ms) { Item.Left = ms / 1000f; return this; } }
    public sealed class Scheduler { public Scheduled Execute(Action a) { var i = new UiClock.Item { Act = a }; UiClock.Items.Add(i); return new Scheduled { Item = i }; } }

    public class EventBase { }
    public class FocusInEvent : EventBase { }
    public class FocusOutEvent : EventBase { }
    public class ChangeEvent<T> : EventBase { public T newValue; }

    public class VisualElement
    {
        internal readonly List<VisualElement> Kids = new List<VisualElement>();
        internal readonly HashSet<string> Class = new HashSet<string>();
        internal VisualElement Parent;
        internal bool Root;
        public string name;
        public PickingMode pickingMode;
        public bool focusable;
        public Style style { get; } = new Style();
        public Scheduler schedule { get; } = new Scheduler();
        public StyleSheetList styleSheets { get; } = new StyleSheetList();
        public bool enabledSelf = true;
        public virtual VisualElement contentContainer => this;
        public int childCount => contentContainer.Kids.Count;
        public IPanel panel { get { VisualElement e = this; while (e.Parent != null) e = e.Parent; return e.Root ? new Panel() : null; } }
        public void Add(VisualElement e) { if (e == null) throw new ArgumentNullException(); VisualElement c = contentContainer; e.RemoveFromHierarchy(); c.Kids.Add(e); e.Parent = c; }
        public void RemoveAt(int i) { contentContainer.Kids[i].Parent = null; contentContainer.Kids.RemoveAt(i); }
        public void Clear() { foreach (VisualElement k in contentContainer.Kids) k.Parent = null; contentContainer.Kids.Clear(); }
        public void RemoveFromHierarchy() { Parent?.Kids.Remove(this); Parent = null; }
        public void AddToClassList(string c) => Class.Add(c);
        public void RemoveFromClassList(string c) => Class.Remove(c);
        public void ToggleInClassList(string c) { if (!Class.Remove(c)) Class.Add(c); }
        public void EnableInClassList(string c, bool on) { if (on) Class.Add(c); else Class.Remove(c); }
        public void SetEnabled(bool on) => enabledSelf = on;
        public void StretchToParentSize() { Class.Add("shim-stretch"); }
        public void RegisterCallback<T>(Action<T> a) where T : EventBase { }

        // ---- Test yardımcıları
        internal bool Shown { get { for (VisualElement e = this; e != null; e = e.Parent) if (e.style.display == DisplayStyle.None) return false; return true; } }
        internal IEnumerable<VisualElement> All() { yield return this; foreach (VisualElement k in Kids.ToArray()) foreach (VisualElement d in k.All()) yield return d; }
        protected virtual string Inner => "";
        internal void Html(StringBuilder sb)
        {
            if (style.display == DisplayStyle.None) return;
            string cls = string.Join(" ", Class) + " ve " + string.Join(" ", TypeClasses()) + (enabledSelf ? "" : " disabled");
            sb.Append($"<div class=\"{cls.Trim()}\" style=\"{string.Join(";", style.D.Where(p => p.Key != "display").Select(p => p.Key + ":" + p.Value))}\">{Inner}");
            foreach (VisualElement k in Kids) k.Html(sb);
            sb.Append("</div>");
        }
        IEnumerable<string> TypeClasses() { for (Type t = GetType(); t != typeof(VisualElement); t = t.BaseType) yield return "t-" + t.Name; }
        protected static string Esc(string s) => (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    public class Label : VisualElement { public string text; public Label(string t = "") { text = t; } protected override string Inner => Esc(text); }
    public class Button : VisualElement
    {
        public string text; readonly Action _act;
        public Button(Action a) { _act = a; }
        protected override string Inner => Esc(text);
        public void Click() { if (!enabledSelf) throw new Exception("Kapalı düğme"); _act?.Invoke(); }
    }
    public class TextField : VisualElement
    {
        string _v = ""; Action<ChangeEvent<string>> _cb; public int maxLength;
        public string value { get => _v; set { _v = value; _cb?.Invoke(new ChangeEvent<string> { newValue = value }); } }
        public void RegisterValueChangedCallback(Action<ChangeEvent<string>> cb) => _cb += cb;
        protected override string Inner => $"<div class=\"unity-base-text-field__input ve\">{Esc(_v)}</div>";
    }
    public class Slider : VisualElement
    {
        readonly float _min, _max; float _v; Action<ChangeEvent<float>> _cb;
        public Slider(float a, float b) { _min = a; _max = b; }
        public float value { get => _v; set { _v = value; _cb?.Invoke(new ChangeEvent<float> { newValue = value }); } }
        public void RegisterValueChangedCallback(Action<ChangeEvent<float>> cb) => _cb += cb;
        protected override string Inner => $"<div class=\"ve unity-base-slider__tracker\"></div><div class=\"ve unity-base-slider__dragger\" style=\"left:{Css_.N((_v - _min) / (_max - _min) * 100)}%\"></div>";
    }
    public class ScrollView : VisualElement
    {
        readonly VisualElement _content = new VisualElement();
        public Vector2 scrollOffset;
        public ScrollView(ScrollViewMode m) { _content.AddToClassList("unity-scroll-view__content-container"); Kids.Add(_content); _content.Parent = this; }
        public override VisualElement contentContainer => _content;
    }

    public class UIDocument : MonoBehaviour
    {
        public static VisualElement Current;
        public VisualElement rootVisualElement { get; }
        PanelSettings _p;
        public PanelSettings panelSettings { get => _p; set { if (value == null) throw new ArgumentNullException("PanelSettings"); _p = value; } }
        public UIDocument() { rootVisualElement = new VisualElement { Root = true }; Current = rootVisualElement; }
    }

    public static class RuntimePanelUtils
    {
        public static Vector2 CameraTransformWorldToPanel(IPanel p, Vector3 w, Camera c) { Vector3 v = c.WorldToViewportPoint(w); return new Vector2(v.x * 1920, (1 - v.y) * 1080); }
        public static Vector2 ScreenToPanel(IPanel p, Vector2 s) => s;
    }
}

namespace UnityEngine.InputSystem
{
    public class Btn { public bool Down, Held; public bool wasPressedThisFrame => Down; public bool isPressed => Held; }
    public class Axis { public float V; public float ReadValue() => V; }
    public class Axis2 { public Vector2 V; public Vector2 ReadValue() => V; }
    public class Keyboard { public static Keyboard current = new Keyboard(); public Btn spaceKey = new Btn(), enterKey = new Btn(), numpadEnterKey = new Btn(), rightArrowKey = new Btn(), leftArrowKey = new Btn(), upArrowKey = new Btn(), downArrowKey = new Btn(), aKey = new Btn(), dKey = new Btn(), escapeKey = new Btn(), lKey = new Btn(), leftShiftKey = new Btn(), qKey = new Btn(), eKey = new Btn(); }
    public class Mouse { public static Mouse current = new Mouse(); public Btn rightButton = new Btn(), middleButton = new Btn(), leftButton = new Btn(); public Axis2 delta = new Axis2(), scroll = new Axis2(), position = new Axis2(); }
    public class Dpad { public Btn left = new Btn(), right = new Btn(), up = new Btn(), down = new Btn(); }
    public class Gamepad { public static Gamepad current; public Btn buttonSouth = new Btn(), startButton = new Btn(); public Dpad dpad = new Dpad(); public Axis rightTrigger = new Axis(); public Axis2 rightStick = new Axis2(); }
}
