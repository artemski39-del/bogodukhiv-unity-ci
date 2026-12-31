using System.Collections.Generic; using Newtonsoft.Json.Linq; using UnityEngine; using UnityEngine.UI;

public class Hud : MonoBehaviour {
  public Joystick Stick; public Hold Jump, Left, Right, Gas, Brake, Hand; public bool Sprint; public int Online;
  Hold use, run; Text stats, quest, log; InputField input; RectTransform radar;
  GameObject foot, drive; string money = "–", level = "–"; int step; float fps = 60;
  readonly List<string> lines = new List<string>(); readonly List<RectTransform> dots = new List<RectTransform>();

  void Awake() {
    var ui = Ui.Canvas(transform);
    var look = Ui.Box(ui, 0, 0, 0, 0, 0, 0, Color.clear); look.anchorMax = Vector2.one; look.gameObject.AddComponent<Swipe>();

    var tex = new Texture2D(128, 128);
    for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
      tex.SetPixel(x, y, Vector2.Distance(new Vector2(x, y), Vector2.one * 63.5f) < 63 ? Color.white : Color.clear);
    tex.Apply();
    var circle = Sprite.Create(tex, new Rect(0, 0, 128, 128), Vector2.one * .5f);
    radar = Ui.Box(ui, 0, 1, 20, -20, 240, 240, Ui.Dark); radar.GetComponent<Image>().sprite = circle;
    Ui.Label(radar, "▲", 28);

    var chat = Ui.Box(ui, 0, 1, 280, -20, 560, 250, Ui.Dark);
    log = Ui.Label(chat, "", 22, TextAnchor.LowerLeft); log.verticalOverflow = VerticalWrapMode.Truncate;
    log.rectTransform.offsetMin = new Vector2(8, 60);
    input = Ui.Field(chat, -92, "/me, /b или сообщение"); input.characterLimit = 120;
    Ui.Button(chat, 1, 0, 0, 3, 56, 60, "➤", Say);

    stats = Ui.Label(Ui.Box(ui, 1, 1, -20, -20, 420, 120, Ui.Dark), "", 26);
    quest = Ui.Label(Ui.Box(ui, 1, 1, -20, -160, 420, 130, Ui.Dark), "", 24);

    foot = Group(ui); drive = Group(ui);
    var pad = Ui.Box(foot.transform, 0, 0, 40, 40, 260, 260, Ui.Dark); pad.GetComponent<Image>().sprite = circle;
    Stick = pad.gameObject.AddComponent<Joystick>();
    Stick.Knob = Ui.Box(pad, .5f, .5f, 0, 0, 100, 100, new Color(1, 1, 1, .6f));
    Stick.Knob.GetComponent<Image>().sprite = circle; Stick.Knob.GetComponent<Image>().raycastTarget = false;
    Jump = Ui.Button(foot.transform, 1, 0, -40, 40, 170, 130, "Прыжок");
    run = Ui.Button(foot.transform, 1, 0, -230, 40, 170, 130, "Бег", () => { Sprint = !Sprint; run.GetComponent<Image>().color = Sprint ? Color.gray : Ui.Dark; });
    Left = Ui.Button(drive.transform, 0, 0, 40, 40, 170, 170, "◀");
    Right = Ui.Button(drive.transform, 0, 0, 230, 40, 170, 170, "▶");
    Gas = Ui.Button(drive.transform, 1, 0, -40, 40, 160, 190, "Газ");
    Brake = Ui.Button(drive.transform, 1, 0, -220, 40, 160, 130, "Тормоз\nназад");
    Hand = Ui.Button(drive.transform, 1, 0, -400, 40, 160, 100, "Ручник");
    use = Ui.Button(ui, 1, 0, -40, 250, 170, 100, "Авто", Game.I.Use);
  }
  static GameObject Group(Transform p) {
    var r = new GameObject("Group", typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(p, false);
    r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r.gameObject;
  }
  public void Profile(JToken p) { money = (string)p["money"]; level = p["level"] + "  EXP " + p["exp"] + "/" + p["need"]; }
  public void Line(string s) { lines.Add(s); if (lines.Count > 6) lines.RemoveAt(0); log.text = string.Join("\n", lines); }
  public void Chat(int id, string nick, string text) =>
    Line(text.StartsWith("/me ") ? $"* {nick} {text.Substring(4)}" : text.StartsWith("/b ") ? $"(( {nick}[{id}]: {text.Substring(3)} ))" : $"[{id}] {nick}: {text}");
  void Say() {
    var t = input.text.Trim(); if (t.Length == 0) return;
    Game.I.Net.Send(new JObject { ["t"] = "chat", ["text"] = t }, true); input.text = "";
  }
  void Update() {
    var g = Game.I; var p = g.Player; var pos = p.transform.position;
    foot.SetActive(!p.Car); drive.SetActive(p.Car);
    use.gameObject.SetActive(p.Car || g.Nearest());
    fps = Mathf.Lerp(fps, 1 / Mathf.Max(Time.unscaledDeltaTime, .001f), .05f);
    stats.text = $"$ {money}   HP {p.Hp:0}\nLVL {level}\nОнлайн {Online} · {g.LastStatus} · {fps:0} FPS";

    var goal = step == 0 ? new Vector3(60, 0, 30) : new Vector3(0, 0, 12);
    bool done = step == 0 ? Vector3.Distance(pos, goal) < 8 : step == 1 ? p.Car : step == 2 && p.Car && Vector3.Distance(pos, goal) < 10;
    if (done) step++;
    quest.text = "КВЕСТ\n" + new[] { "Дойди до автовокзала", "Сядь в машину", "Доедь до площади", "Выполнено!" }[step];

    int n = 0;
    void Dot(Vector3 world, Color c) {
      var d = Quaternion.Euler(0, -p.Yaw, 0) * (world - pos);
      var v = Vector2.ClampMagnitude(new Vector2(d.x, d.z) * 1.5f, 110);
      if (n == dots.Count) dots.Add(Ui.Box(radar, .5f, .5f, 0, 0, 14, 14, c));
      dots[n].gameObject.SetActive(true); dots[n].anchoredPosition = v; dots[n].GetComponent<Image>().color = c; n++;
    }
    foreach (var c in g.Cars.Values) if (c != p.Car) Dot(c.transform.position, Color.cyan);
    foreach (var o in g.Others.Values) Dot(o.transform.position, Color.white);
    if (step < 3 && step != 1) Dot(goal, Color.yellow);
    for (; n < dots.Count; n++) dots[n].gameObject.SetActive(false);
  }
}
