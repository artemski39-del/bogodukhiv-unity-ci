using UnityEngine;

public class PlayerController : MonoBehaviour {
  public CarController Car; public float Yaw, Pitch = 18, Hp = 100; public string Anim = "idle";
  CharacterController cc; Figure avatar; Vector3 move; float vy; Camera cam;

  void Awake() {
    gameObject.layer = 2; // не мешает лучам камеры и подвески
    cc = gameObject.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = .35f; cc.center = Vector3.up * .9f;
    avatar = Figure.Create(Game.I.Skin); avatar.transform.SetParent(transform, false);
    cam = Camera.main ? Camera.main : new GameObject("Cam") { tag = "MainCamera" }.AddComponent<Camera>();
    cam.farClipPlane = 250;
  }
  public void Teleport(Vector3 p) { bool on = cc.enabled; cc.enabled = false; transform.position = p; cc.enabled = on; vy = 0; }
  public void EnterCar(CarController c) { Car = c; cc.enabled = false; avatar.Show(false); c.SetLocal(true); }
  public void LeaveCar() {
    if (!Car) return;
    var t = Car.transform; Car.SetLocal(false); Car.Settle(); Car.Driver = 0; Car = null;
    Teleport(t.position + Quaternion.Euler(0, t.eulerAngles.y, 0) * Vector3.right * 2);
    cc.enabled = true; avatar.Show(true); move = Vector3.zero;
  }
  void Update() {
    float dt = Time.deltaTime; var h = Game.I.Hud; if (!h) return;
    Hp = Mathf.Min(100, Hp + dt);
    if (Car) { transform.position = Car.transform.position; return; }
    var j = h.Stick.Value;
    var want = Quaternion.Euler(0, Yaw, 0) * new Vector3(j.x, 0, j.y) * (h.Sprint ? 7f : 4f);
    move = Vector3.MoveTowards(move, want, (cc.isGrounded ? 30 : 6) * dt);
    bool jump = h.Jump.Take();
    if (cc.isGrounded && vy < 0) {
      if (vy < -12) Hp = Mathf.Max(1, Hp + (vy + 12) * 6); // урон от падения
      vy = -2; if (jump) vy = 6.5f;
    }
    vy -= 18 * dt;
    cc.Move((move + Vector3.up * vy) * dt);
    if (want.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(want), dt * 12);
    avatar.Grounded = cc.isGrounded;
    Anim = !cc.isGrounded ? "jump" : move.magnitude > 5 ? "run" : move.magnitude > .3f ? "walk" : "idle";
  }
  void LateUpdate() {
    if (Car && Mathf.Abs(Car.Speed) > 2) Yaw = Mathf.LerpAngle(Yaw, Car.transform.eulerAngles.y, Time.deltaTime * 2);
    var target = transform.position + Vector3.up * (Car ? 1.8f : 1.5f);
    var back = Quaternion.Euler(Pitch, Yaw, 0) * Vector3.back;
    float dist = Car ? 8 : 5;
    if (Physics.SphereCast(target, .25f, back, out var hit, dist, 1)) dist = hit.distance;
    cam.transform.position = target + back * dist;
    cam.transform.LookAt(target);
  }
}
