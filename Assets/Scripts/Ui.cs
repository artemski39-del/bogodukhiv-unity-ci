using System; using UnityEngine; using UnityEngine.EventSystems; using UnityEngine.UI;

public static class Ui {
  static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  public static RectTransform Canvas(Transform owner) {
    if (!EventSystem.current) new GameObject("Events", typeof(EventSystem), typeof(StandaloneInputModule));
    var c = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
    c.transform.SetParent(owner); c.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
    var s = c.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    s.referenceResolution = new Vector2(1600, 900); s.matchWidthOrHeight = .5f;
    var safe = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>(); safe.SetParent(c.transform, false);
    var a = Screen.safeArea; var size = new Vector2(Screen.width, Screen.height);
    safe.anchorMin = a.min / size; safe.anchorMax = a.max / size; safe.offsetMin = safe.offsetMax = Vector2.zero;
    return safe;
  }
  // anchor (0..1) задаёт и якорь, и pivot
  public static RectTransform Box(Transform p, float ax, float ay, float x, float y, float w, float h, Color c) {
    var r = new GameObject("Box", typeof(Image)).GetComponent<RectTransform>(); r.SetParent(p, false);
    r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
    r.GetComponent<Image>().color = c; return r;
  }
  public static readonly Color Dark = new Color(.08f, .12f, .18f, .75f);
  public static Text Label(Transform p, string s, int size = 26, TextAnchor align = TextAnchor.MiddleCenter) {
    var t = new GameObject("Text", typeof(Text)).GetComponent<Text>(); var r = t.rectTransform; r.SetParent(p, false);
    r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(8, 4); r.offsetMax = new Vector2(-8, -4);
    t.font = Font; t.fontSize = size; t.alignment = align; t.color = Color.white; t.text = s;
    t.supportRichText = false; t.raycastTarget = false; return t;
  }
  public static Hold Button(Transform p, float ax, float ay, float x, float y, float w, float h, string s, Action click = null) {
    var r = Box(p, ax, ay, x, y, w, h, Dark); Label(r, s);
    var b = r.gameObject.AddComponent<Hold>(); b.Click = click; return b;
  }
  public static InputField Field(Transform p, float y, string hint, string value = "") {
    var r = Box(p, .5f, .5f, 0, y, 440, 60, Dark);
    var f = r.gameObject.AddComponent<InputField>();
    var ph = Label(r, hint); ph.color = Color.gray; f.placeholder = ph; f.textComponent = Label(r, ""); f.text = value;
    return f;
  }
}

public class Hold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler {
  public bool Held; bool pressed; public Action Click;
  public void OnPointerDown(PointerEventData e) { Held = pressed = true; }
  public void OnPointerUp(PointerEventData e) => Held = false;
  public void OnPointerClick(PointerEventData e) => Click?.Invoke();
  public bool Take() { var p = pressed; pressed = false; return p; }
  void OnDisable() => Held = pressed = false;
}

public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler {
  public Vector2 Value; public RectTransform Knob; int? finger;
  public void OnPointerDown(PointerEventData e) { if (finger == null) { finger = e.pointerId; OnDrag(e); } }
  public void OnDrag(PointerEventData e) {
    if (e.pointerId != finger) return;
    var r = (RectTransform)transform;
    RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, null, out var p);
    var v = Vector2.ClampMagnitude((p - r.rect.center) / 110, 1);
    Knob.anchoredPosition = v * 90;
    Value = v.magnitude < .15f ? Vector2.zero : v.normalized * ((v.magnitude - .15f) / .85f);
  }
  public void OnPointerUp(PointerEventData e) { if (e.pointerId == finger) OnDisable(); }
  void OnDisable() { finger = null; Value = Vector2.zero; if (Knob) Knob.anchoredPosition = Vector2.zero; }
}

public class Swipe : MonoBehaviour, IDragHandler {
  public void OnDrag(PointerEventData e) {
    var p = Game.I.Player; float k = 180f / Screen.width;
    p.Yaw += e.delta.x * k; p.Pitch = Mathf.Clamp(p.Pitch - e.delta.y * k, -5, 65);
  }
}
