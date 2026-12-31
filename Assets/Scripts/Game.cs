using System.Collections.Generic; using System.Linq; using Newtonsoft.Json.Linq; using UnityEngine;

public class Game : MonoBehaviour {
  public static Game I;
  public NetClient Net; public PlayerController Player; public Hud Hud;
  public int MyId = -1, Skin;
  public readonly Dictionary<int, CarController> Cars = new Dictionary<int, CarController>();
  public readonly Dictionary<int, Interpolator> Others = new Dictionary<int, Interpolator>();
  float sendAt; public string LastStatus = "";

  [RuntimeInitializeOnLoadMethod] static void Boot() => new GameObject("Game").AddComponent<Game>();

  void Awake() {
    I = this; Application.targetFrameRate = 60;
    Net = gameObject.AddComponent<NetClient>();
    Net.Message += Handle;
    Net.Status += s => { LastStatus = s; FindAnyObjectByType<AuthScreen>()?.Error(s); if (s == "офлайн") ClearOthers(); };
    BuildTestCity();
    new GameObject("Auth").AddComponent<AuthScreen>();
  }

  // Тестовый город из примитивов: заменяется префабом Resources/City
  void BuildTestCity() {
    if (!FindAnyObjectByType<Light>()) {
      var l = new GameObject("Sun").AddComponent<Light>(); l.type = LightType.Directional;
      l.shadows = LightShadows.Soft; l.transform.rotation = Quaternion.Euler(50, -30, 0);
    }
    var city = Resources.Load<GameObject>("City");
    if (city) { Instantiate(city); return; }
    Part(PrimitiveType.Cube, new Vector3(0, -.5f, 0), new Vector3(520, 1, 520), new Color(.35f, .5f, .3f));
    foreach (var z in new[] { 0f, 90f, -90f }) Part(PrimitiveType.Cube, new Vector3(0, -.49f, z), new Vector3(400, 1, 9), Color.gray);
    Part(PrimitiveType.Cube, new Vector3(65, .075f, 38), new Vector3(16, .15f, 1), Color.white); // бордюр для проверки подвески
    for (int x = -150; x <= 150; x += 30) foreach (var z in new[] { 60f, -45f }) {
      float h = 6 + Mathf.Abs(x * 7 + (int)z) % 9;
      Part(PrimitiveType.Cube, new Vector3(x + 12, h / 2, z), new Vector3(16, h, 14), new Color(.75f, .55f, .45f));
    }
  }
  static void Part(PrimitiveType t, Vector3 p, Vector3 s, Color c) {
    var g = GameObject.CreatePrimitive(t); g.transform.position = p; g.transform.localScale = s;
    g.GetComponent<Renderer>().material.color = c;
  }

  static Vector3 Pos(JToken t) => new Vector3((float)t["x"], (float)t["y"], (float)t["z"]);
  static float Deg(JToken t) => (float)t * Mathf.Rad2Deg;

  public void Enter(Vector3 pos) {
    if (!Player) {
      Player = new GameObject("Player").AddComponent<PlayerController>();
      Hud = new GameObject("Hud").AddComponent<Hud>();
    }
    Player.Teleport(pos);
  }
  public void PlayOffline() {
    Net.Stop(); Clear(); MyId = -1; Enter(new Vector3(55, 0, 24));
    var models = new[] { "classic", "sedan", "jeep" };
    for (int i = 0; i < 3; i++) Cars[-2 - i] = CarController.Create(-2 - i, models[i], new Vector3(60 + i * 5, 0, 30), 0);
    LastStatus = "тест без сети";
  }
  void ClearOthers() { foreach (var o in Others.Values) Destroy(o.gameObject); Others.Clear(); }
  void Clear() {
    if (Player) Player.LeaveCar();
    ClearOthers();
    foreach (var c in Cars.Values) Destroy(c.gameObject); Cars.Clear();
  }
  void AddOther(JToken p) {
    int id = (int)p["id"]; if (id == MyId) return;
    RemoveOther(id);
    var av = Figure.Create(Mathf.Abs(((string)p["nick"]).GetHashCode()) % Figure.Count);
    av.name = (string)p["nick"]; av.AddName(av.name); av.transform.position = Pos(p);
    var it = av.gameObject.AddComponent<Interpolator>(); it.Push(Pos(p), Deg(p["ry"])); Others[id] = it;
  }
  void RemoveOther(int id) { if (Others.TryGetValue(id, out var o)) { Destroy(o.gameObject); Others.Remove(id); } }

  void SetCar(JToken d) {
    int id = (int)d["id"], driver = (int?)d["driver"] ?? 0;
    if (!Cars.TryGetValue(id, out var c)) Cars[id] = c = CarController.Create(id, (string)d["model"], Pos(d), Deg(d["ry"]));
    c.Driver = driver;
    if (Player.Car == c) { if (driver == MyId) return; Player.LeaveCar(); }
    c.Snap(Pos(d), Deg(d["ry"]));
    if (driver == 0) c.Settle();
    if (driver == MyId) Player.EnterCar(c);
  }

  void Handle(JObject m) {
    switch ((string)m["t"]) {
      case "auth_ok":
        Clear(); MyId = (int)m["id"]; Enter(Pos(m["me"])); Hud.Profile(m["profile"]);
        foreach (var p in m["players"]) AddOther(p);
        foreach (var c in m["cars"]) SetCar(c);
        break;
      case "join": AddOther(m["player"]); break;
      case "leave": RemoveOther((int)m["id"]); break;
      case "car": SetCar(m["car"]); break;
      case "car_remove":
        if (Cars.TryGetValue((int)m["id"], out var gone)) {
          if (Player.Car == gone) Player.LeaveCar();
          Cars.Remove(gone.Id); Destroy(gone.gameObject);
        } break;
      case "car_pos": if (Cars.TryGetValue((int)m["id"], out var fix)) fix.Snap(Pos(m), Deg(m["ry"])); break;
      case "pos": Player.Teleport(Pos(m)); break;
      case "profile": Hud.Profile(m["profile"]); break;
      case "chat": Hud.Chat((int)m["id"], (string)m["nick"], (string)m["text"]); break;
      case "err": if (Hud) Hud.Line((string)m["msg"]); FindAnyObjectByType<AuthScreen>()?.Error((string)m["msg"]); break;
      case "snap":
        Hud.Online = (int)m["online"];
        foreach (var e in m["players"])
          if (Others.TryGetValue((int)e[0], out var o)) {
            o.Push(new Vector3((float)e[1], (float)e[2], (float)e[3]), Deg(e[4]));
            o.GetComponent<Figure>().Show((int?)e[6] == null);
          }
        foreach (var e in m["cars"])
          if (Cars.TryGetValue((int)e[0], out var car) && car != Player.Car) car.Remote(new Vector3((float)e[1], (float)e[2], (float)e[3]), Deg(e[4]), (float)e[5], (float)e[6]);
        break;
    }
  }

  public CarController Nearest() => Cars.Values.Where(c => c.Driver == 0 && Vector3.Distance(c.transform.position, Player.transform.position) < 3.8f)
    .OrderBy(c => Vector3.Distance(c.transform.position, Player.transform.position)).FirstOrDefault();

  public void Use() {
    if (Player.Car) {
      var car = Player.Car; Player.LeaveCar(); // здесь машина опускается на опору
      if (Net.Ready) {
        car.AwaitServer(); var p = car.transform.position;
        // порядок важен: сервер принимает car_state только пока мы за рулём
        Net.Send(new JObject { ["t"] = "car_state", ["v"] = 1, ["x"] = p.x, ["y"] = p.y, ["z"] = p.z,
          ["ry"] = car.transform.eulerAngles.y * Mathf.Deg2Rad, ["speed"] = 0, ["steer"] = 0 });
        Net.Send(new JObject { ["t"] = "car_exit" });
      }
      return;
    }
    var c = Nearest(); if (!c) return;
    if (Net.Ready) Net.Send(new JObject { ["t"] = "car_enter", ["id"] = c.Id }); // ждём подтверждения
    else { c.Driver = MyId; Player.EnterCar(c); }
  }

  void Update() {
    if (!Player || !Net.Ready || Time.unscaledTime < sendAt) return;
    sendAt = Time.unscaledTime + .1f;
    var c = Player.Car; var t = c ? c.transform : Player.transform; var p = t.position;
    var m = new JObject { ["t"] = c ? "car_state" : "state", ["v"] = 1, ["x"] = p.x, ["y"] = p.y, ["z"] = p.z, ["ry"] = t.eulerAngles.y * Mathf.Deg2Rad };
    if (c) { m["speed"] = c.Speed; m["steer"] = c.Steer / 32f; } else m["anim"] = Player.Anim;
    Net.Send(m);
  }
}
