using System.Collections.Generic; using UnityEngine;

public class Interpolator : MonoBehaviour {
  readonly List<(float t, Vector3 p, float yaw)> buf = new List<(float, Vector3, float)>();
  public void Push(Vector3 p, float yaw) { buf.Add((Time.unscaledTime, p, yaw)); if (buf.Count > 20) buf.RemoveAt(0); }
  public void Clear() => buf.Clear();
  void Update() {
    if (buf.Count == 0) return;
    float t = Time.unscaledTime - .15f; // задержка сглаживания ≈2 снапшота
    while (buf.Count > 1 && buf[1].t <= t) buf.RemoveAt(0);
    var a = buf[0]; var b = buf.Count > 1 ? buf[1] : a;
    float u = Vector3.Distance(a.p, b.p) > 15 ? 1 : Mathf.InverseLerp(a.t, b.t, t);
    transform.SetPositionAndRotation(Vector3.Lerp(a.p, b.p, u), Quaternion.Euler(0, Mathf.LerpAngle(a.yaw, b.yaw, u), 0));
  }
}

// Префаб Resources/Cars/<model> с дочерними Wheel_FL, FR, RL, RR
public class CarController : MonoBehaviour {
  public int Id, Driver; public float Speed, Steer;
  bool local; float spin, top; Rigidbody rb; Interpolator net; readonly Transform[] wheels = new Transform[4];
  readonly Vector3[] rest = new Vector3[4]; readonly float[] travel = new float[4];
  Vector3 safe; bool hasSafe, awaiting;
  const float RestDist = .802f; // длина луча в покое: .9 - вес на колесо / жёсткость
  static readonly string[] Names = { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };

  public static CarController Create(int id, string model, Vector3 pos, float yaw) {
    var g = new GameObject("Car_" + model) { layer = 2 };
    var c = g.AddComponent<CarController>(); c.Id = id;
    c.top = model == "sedan" ? 33 : model == "jeep" ? 28 : 24;
    var box = g.AddComponent<BoxCollider>(); box.center = Vector3.up * .85f; box.size = new Vector3(1.9f, .8f, 4);
    c.rb = g.AddComponent<Rigidbody>(); c.rb.mass = 1200; c.rb.centerOfMass = Vector3.up * .4f; c.rb.isKinematic = true;
    c.net = g.AddComponent<Interpolator>();
    var prefab = Resources.Load<GameObject>("Cars/" + model);
    if (prefab) Instantiate(prefab, g.transform, false);
    else Shape(g.transform, PrimitiveType.Cube, new Vector3(0, .9f, 0), new Vector3(1.9f, .7f, 4), model == "jeep" ? Color.green : model == "sedan" ? Color.blue : Color.red);
    for (int i = 0; i < 4; i++) {
      foreach (var t in g.GetComponentsInChildren<Transform>()) if (t.name == Names[i]) c.wheels[i] = t;
      if (c.wheels[i]) continue;
      var w = c.wheels[i] = new GameObject(Names[i]).transform; w.SetParent(g.transform, false);
      w.localPosition = new Vector3(i % 2 == 0 ? -1 : 1, .42f, i < 2 ? 1.35f : -1.35f);
      Shape(w, PrimitiveType.Cylinder, Vector3.zero, new Vector3(.84f, .16f, .84f), Color.black).localRotation = Quaternion.Euler(0, 0, 90);
    }
    for (int i = 0; i < 4; i++) c.rest[i] = g.transform.InverseTransformPoint(c.wheels[i].position);
    c.Snap(pos, yaw); return c;
  }
  static Transform Shape(Transform parent, PrimitiveType type, Vector3 p, Vector3 s, Color color) {
    var g = GameObject.CreatePrimitive(type); Destroy(g.GetComponent<Collider>());
    g.transform.SetParent(parent, false); g.transform.localPosition = p; g.transform.localScale = s;
    g.GetComponent<Renderer>().material.color = color; return g.transform;
  }
  public void Snap(Vector3 p, float yaw) {
    awaiting = false;
    transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
    rb.position = p; rb.rotation = transform.rotation; net.Clear(); net.Push(p, yaw);
  }
  public void AwaitServer() => awaiting = true; // снапшоты до ответа на выход устарели
  // Ставит брошенную машину на опору: лучи от уровня кузова вниз, не дальше 30 м
  public void Settle() {
    var rot = Quaternion.Euler(0, transform.eulerAngles.y, 0); var p = transform.position;
    var y = new float[4]; int hits = 0; float min = float.MaxValue, max = float.MinValue, sum = 0;
    for (int i = 0; i < 4; i++) {
      var origin = p + rot * new Vector3(rest[i].x, 0, rest[i].z) + Vector3.up;
      if (!Physics.Raycast(origin, Vector3.down, out var hit, 30, 1)) continue;
      y[i] = hit.point.y; hits++; sum += y[i]; min = Mathf.Min(min, y[i]); max = Mathf.Max(max, y[i]);
    }
    if (hits == 0) { if (hasSafe) p = safe; } // край карты: назад на последнюю опору
    else if (hits == 4 && max - min < .8f) {
      p.y = sum / 4; // рампа или бордюр: наклоняем по четырём точкам
      float pitch = Mathf.Atan2((y[2] + y[3] - y[0] - y[1]) / 2, 2.7f) * Mathf.Rad2Deg;
      float roll = Mathf.Atan2((y[1] + y[3] - y[0] - y[2]) / 2, 2) * Mathf.Rad2Deg;
      rot *= Quaternion.Euler(pitch, 0, roll);
    } else p.y = max;
    net.Clear(); transform.SetPositionAndRotation(p, rot); rb.position = p; rb.rotation = rot;
  }
  public void Remote(Vector3 p, float yaw, float speed, float steer) { if (awaiting) return; net.Push(p, yaw); Speed = speed; Steer = steer * 32; }
  public void SetLocal(bool on) {
    local = on; rb.isKinematic = !on; net.enabled = !on; net.Clear();
    rb.interpolation = on ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
    if (!on) { Speed = Steer = 0; transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0); }
  }
  void FixedUpdate() {
    if (!local) return;
    var h = Game.I.Hud; var up = transform.up;
    Speed = Vector3.Dot(rb.GetPointVelocity(rb.worldCenterOfMass), transform.forward);
    float turn = (h.Right.Held ? 1 : 0) - (h.Left.Held ? 1 : 0);
    Steer = Mathf.MoveTowards(Steer, turn * Mathf.Lerp(32, 12, Mathf.Abs(Speed) / top), 120 * Time.fixedDeltaTime);
    float force = h.Gas.Held && Speed < top ? 9000 : 0;
    if (h.Brake.Held) force = Speed > 1 ? -16000 : Speed > -8 ? -4500 : 0;
    int grounded = 0;
    for (int i = 0; i < 4; i++) {
      var origin = transform.TransformPoint(new Vector3(i % 2 == 0 ? -.9f : .9f, .8f, i < 2 ? 1.35f : -1.35f));
      if (!Physics.Raycast(origin, -up, out var hit, .9f, 1)) continue;
      grounded++;
      var v = rb.GetPointVelocity(origin);
      rb.AddForceAtPosition(up * Mathf.Max(0, (.9f - hit.distance) * 30000 - Vector3.Dot(v, up) * 3500), origin);
      var side = transform.rotation * Quaternion.Euler(0, i < 2 ? Steer : 0, 0) * Vector3.right;
      float grip = i >= 2 && h.Hand.Held ? 1.5f : 9; // ручник срывает заднюю ось в занос
      rb.AddForceAtPosition(-side * Vector3.Dot(v, side) * grip * rb.mass / 4, hit.point + up * .25f);
    }
    if (grounded == 4 && up.y > .7f) { safe = rb.position; hasSafe = true; }
    if (grounded > 0) rb.AddForce(transform.forward * (force - Speed * (h.Hand.Held ? 900 : 120)));
  }
  void Update() {
    spin += Speed / .42f * Mathf.Rad2Deg * Time.deltaTime;
    for (int i = 0; i < 4; i++) {
      // визуальный ход: свой луч под каждым колесом, работает и для чужих машин
      var origin = transform.TransformPoint(new Vector3(rest[i].x, .8f, rest[i].z));
      float dist = Physics.Raycast(origin, -transform.up, out var hit, .9f, 1) ? hit.distance : .9f;
      float target = Mathf.Clamp(RestDist - dist, -.1f, .18f);
      travel[i] = Mathf.MoveTowards(travel[i], target, 2.5f * Time.deltaTime);
      wheels[i].position = transform.TransformPoint(rest[i] + Vector3.up * travel[i]);
      wheels[i].localRotation = Quaternion.Euler(spin % 360, i < 2 ? Steer : 0, 0);
    }
  }
}
