using System.Text.RegularExpressions; using Newtonsoft.Json.Linq; using UnityEngine; using UnityEngine.UI;

public class AuthScreen : MonoBehaviour {
  const string DefaultUrl = "ws://10.0.2.2:8080"; // >>> АДРЕС СЕРВЕРА / ТУННЕЛЯ (wss://...) <<<
  static readonly Vector3 Stage = new Vector3(0, 500, 0);
  InputField nick, pass, url; Text error; Figure preview; float angle; Camera cam;

  void Start() {
    cam = Camera.main ? Camera.main : new GameObject("Cam") { tag = "MainCamera" }.AddComponent<Camera>();
    var ui = Ui.Canvas(transform);
    var panel = Ui.Box(ui, 1, .5f, -40, 0, 520, 760, Ui.Dark);
    Ui.Label(panel, "BOGODUKHIV RP", 44, TextAnchor.UpperCenter);
    nick = Ui.Field(panel, 240, "Имя_Фамилия (латиницей)", PlayerPrefs.GetString("nick"));
    pass = Ui.Field(panel, 165, "Пароль"); pass.contentType = InputField.ContentType.Password;
    url = Ui.Field(panel, 90, "Адрес сервера", PlayerPrefs.GetString("url", DefaultUrl));
    Ui.Button(panel, .5f, .5f, -115, 0, 210, 70, "◀ Скин", () => Skin(-1));
    Ui.Button(panel, .5f, .5f, 115, 0, 210, 70, "Скин ▶", () => Skin(1));
    Ui.Button(panel, .5f, .5f, 0, -90, 440, 70, "Войти", () => Submit("login"));
    Ui.Button(panel, .5f, .5f, 0, -170, 440, 70, "Регистрация", () => Submit("register"));
    Ui.Button(panel, .5f, .5f, 0, -250, 440, 60, "Тест без сети", () => { Game.I.PlayOffline(); Destroy(gameObject); });
    error = Ui.Label(panel, "", 24, TextAnchor.LowerCenter);
    Game.I.Skin = PlayerPrefs.GetInt("skin"); Skin(0);
  }
  void Skin(int step) {
    Game.I.Skin = (Game.I.Skin + step + Figure.Count) % Figure.Count;
    if (preview) Destroy(preview.gameObject);
    preview = Figure.Create(Game.I.Skin); preview.transform.position = Stage;
    PlayerPrefs.SetInt("skin", Game.I.Skin);
  }
  void Submit(string type) {
    var n = nick.text.Trim();
    if (n.Length > 16 || !Regex.IsMatch(n, "^[A-Z][a-z]+_[A-Z][a-z]+$")) { Error("Формат Ivan_Petrov, до 16 символов"); return; }
    if (pass.text.Length < 6 || pass.text.Length > 64) { Error("Пароль: 6-64 символа"); return; }
    if (!System.Uri.TryCreate(url.text, System.UriKind.Absolute, out var u) || !u.Scheme.StartsWith("ws")) { Error("Адрес начинается с ws:// или wss://"); return; }
    PlayerPrefs.SetString("nick", n); PlayerPrefs.SetString("url", url.text);
    Error("Подключение…");
    Game.I.Net.Connect(url.text, new JObject { ["t"] = type, ["v"] = 1, ["nick"] = n, ["pass"] = pass.text });
  }
  public void Error(string s) => error.text = s;
  void LateUpdate() {
    if (Game.I.Player) { Destroy(gameObject); return; }
    angle += Time.deltaTime * 30;
    cam.transform.position = Stage + Quaternion.Euler(0, angle, 0) * new Vector3(0, 1.4f, 4);
    cam.transform.LookAt(Stage + Vector3.up);
    cam.transform.Translate(.9f, 0, 0); // модель левее панели
  }
  void OnDestroy() { if (preview) Destroy(preview.gameObject); }
}
