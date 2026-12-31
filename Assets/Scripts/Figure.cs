using UnityEngine;

// Префаб Resources/Skins/skin0..3 (Animator: Speed, Grounded). Без ассетов: фигура из примитивов
public class Figure : MonoBehaviour {
  public const int Count = 4;
  GameObject model; Animator anim; Transform legL, legR; Vector3 last; float phase; public bool Grounded = true;

  public static Figure Create(int skin) {
    var a = new GameObject("Figure").AddComponent<Figure>(); a.gameObject.layer = 2;
    var prefab = Resources.Load<GameObject>("Skins/skin" + skin);
    a.model = prefab ? Instantiate(prefab) : new GameObject("Model");
    a.model.transform.SetParent(a.transform, false);
    a.anim = a.model.GetComponentInChildren<Animator>();
    if (!prefab) {
      var c = Color.HSVToRGB(skin / (float)Count, .6f, .75f);
      a.Part(PrimitiveType.Cube, 0, 1.15f, .55f, .7f, c);
      a.Part(PrimitiveType.Sphere, 0, 1.68f, .34f, .34f, new Color(.9f, .7f, .55f));
      a.legL = a.Part(PrimitiveType.Cube, -.14f, .4f, .22f, .8f, Color.black);
      a.legR = a.Part(PrimitiveType.Cube, .14f, .4f, .22f, .8f, Color.black);
    }
    return a;
  }
  Transform Part(PrimitiveType t, float x, float y, float w, float h, Color c) {
    var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>());
    g.transform.SetParent(model.transform, false);
    g.transform.localPosition = new Vector3(x, y, 0); g.transform.localScale = new Vector3(w, h, w * .7f);
    g.GetComponent<Renderer>().material.color = c; return g.transform;
  }
  public void AddName(string nick) {
    var t = new GameObject("Nick").AddComponent<TextMesh>(); t.transform.SetParent(transform, false);
    t.transform.localPosition = Vector3.up * 2.2f; t.text = nick; t.anchor = TextAnchor.MiddleCenter;
    t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.GetComponent<Renderer>().sharedMaterial = t.font.material;
    t.fontSize = 48; t.characterSize = .05f;
  }
  public void Show(bool on) => model.SetActive(on);
  void LateUpdate() {
    var d = transform.position - last; last = transform.position; d.y = 0;
    float speed = Mathf.Min(10, d.magnitude / Mathf.Max(Time.deltaTime, .001f));
    var name = transform.Find("Nick"); if (name && Camera.main) name.rotation = Camera.main.transform.rotation;
    if (anim && anim.runtimeAnimatorController) { anim.SetFloat("Speed", speed, .1f, Time.deltaTime); anim.SetBool("Grounded", Grounded); }
    if (!legL) return;
    phase += speed * 2 * Time.deltaTime;
    float s = speed > .2f ? Mathf.Sin(phase) * Mathf.Min(45, speed * 8) : 0;
    legL.localRotation = Quaternion.Euler(s, 0, 0); legR.localRotation = Quaternion.Euler(-s, 0, 0);
  }
}
