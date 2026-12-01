using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Objeto que el jugador sostiene: libros, comida y bebidas, herramientas y cables.
// - 1.ª persona: se ve abajo a la derecha; al comer o beber se acerca a la boca.
// - 3.ª persona: sigue la muñeca derecha del personaje (animación Sostener / Comer).
// Teclas: E tomar (lo que apuntas) · F usar (leer, comer, beber, examinar) · G soltar · clic izquierdo lanzar.
// Lo soltado cae con física simple y se puede volver a recoger; hay un máximo de objetos sueltos.
[DefaultExecutionOrder(200)]   // después de la animación y de CamaraPersona
public class ManoJugador : MonoBehaviour
{
    public static ManoJugador I;
    public List<GameObject> modelos = new List<GameObject>();   // modelos base (Comida_*, Libro_Pitch)
    public Material matHalo;

    public GameObject Objeto { get; private set; }
    public string Tipo { get; private set; }      // "libro" | "comida" | "bebida" | "objeto"
    public string Nombre { get; private set; }
    public string Descripcion { get; private set; }
    public int LibroId { get; private set; } = -1;
    public bool Ocupada => Objeto != null;
    public bool Comiendo => tComer >= 0;

    const float DurComer = 1.35f;
    int bocados; float tComer = -1; bool sonoBocado;
    Vector3 tamLocal; float escalaBocado = 1f;
    AudioSource fuente; AudioClip[] sComer, sSorber; AudioClip sTomar;
    JugadorFPS jug;

    void Awake() { I = this; }

    void Start()
    {
        jug = GetComponent<JugadorFPS>();
        Agarrable.MatHalo = matHalo;
        fuente = gameObject.AddComponent<AudioSource>(); fuente.playOnAwake = false; fuente.spatialBlend = 0;
        var todos = Resources.LoadAll<AudioClip>("Audio/Efectos");
        sComer = System.Array.FindAll(todos, c => c.name.StartsWith("comer"));
        sSorber = System.Array.FindAll(todos, c => c.name.StartsWith("sorber"));
        sTomar = System.Array.Find(todos, c => c.name == "tomar");
    }

    void Sonar(AudioClip c, float vol = 0.7f) { if (c != null) fuente.PlayOneShot(c, vol * AjustesJuego.VolEfectos); }
    void Sonar(AudioClip[] cs, float vol = 0.7f) { if (cs != null && cs.Length > 0) Sonar(cs[Random.Range(0, cs.Length)], vol); }

    public string VerboUso => Tipo == "libro" ? "Leer" : Tipo == "bebida" ? "Beber" : Tipo == "comida" ? "Comer" : "Examinar";

    // ---------------------------------------------------------------- tomar
    public void Tomar(string modelo, string tipo, string nombre, int libroId = -1, string descripcion = "")
    {
        var m = modelos.Find(x => x != null && x.name.StartsWith(modelo));
        if (m == null) { Debug.LogWarning("[Mano] No existe el modelo " + modelo); return; }
        TomarCopia(m, tipo, nombre, descripcion, libroId);
    }

    public void TomarDelMundo(Agarrable a)
    {
        if (a == null) return;
        if (a.tipo == "libro" && !a.suelto) Tomar("Libro_Pitch", "libro", a.nombre, a.libroId, a.descripcion);
        else TomarCopia(a.gameObject, a.tipo, a.nombre, a.descripcion, a.libroId);
        if (a.suelto) Destroy(a.gameObject);
        else if (a.enMundo && !a.conservarOriginal) { a.gameObject.SetActive(false); StartCoroutine(Reaparecer(a.gameObject, a.reaparecer)); }
    }

    public void Recoger(Interactuable it)
    {
        var a = it != null ? it.GetComponent<Agarrable>() : null;
        if (a != null) TomarDelMundo(a);
    }

    IEnumerator Reaparecer(GameObject go, float t)
    {
        yield return new WaitForSeconds(t);
        if (go != null) go.SetActive(true);
    }

    public void TomarCopiaPrueba(GameObject p, string tipo, string nombre) => TomarCopia(p, tipo, nombre, "", -1);

    void TomarCopia(GameObject plantilla, string tipo, string nombre, string descripcion, int libroId)
    {
        if (Objeto != null) Soltar();   // lo que tenías en la mano cae al piso
        var copia = Instantiate(plantilla);
        copia.name = "Modelo"; copia.SetActive(true);
        foreach (var rb in copia.GetComponentsInChildren<Rigidbody>(true)) { rb.isKinematic = true; Destroy(rb); }
        foreach (var c in copia.GetComponentsInChildren<Collider>(true)) { c.enabled = false; Destroy(c); }
        foreach (var x in copia.GetComponentsInChildren<Agarrable>(true)) { x.enabled = false; Destroy(x); }
        foreach (var x in copia.GetComponentsInChildren<Interactuable>(true)) Destroy(x);
        foreach (var t in copia.GetComponentsInChildren<Transform>(true)) if (t.name == Agarrable.NombreHalo) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
        // envoltorio centrado en el objeto: así se sostiene y rueda desde su centro
        var raiz = new GameObject("EnMano_" + nombre);
        copia.transform.SetParent(raiz.transform, false);
        copia.transform.localRotation = Quaternion.identity;
        copia.transform.localScale = plantilla.transform.lossyScale;
        copia.transform.localPosition = Vector3.zero;
        var rs = new List<Renderer>();
        foreach (var r in copia.GetComponentsInChildren<Renderer>(true)) if (r.gameObject.activeSelf && r.name != Agarrable.NombreHalo) rs.Add(r);
        if (rs.Count > 0)
        {
            Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            copia.transform.localPosition = -b.center;
            tamLocal = b.size;
        }
        else tamLocal = Vector3.one * 0.15f;
        foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
        foreach (var r in rs) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Objeto = raiz; escalaBocado = 1f;
        Tipo = tipo; Nombre = nombre; Descripcion = descripcion; LibroId = libroId; bocados = 0; tComer = -1;
        Sonar(sTomar, 0.6f);
        if (CamaraPersona.I != null) CamaraPersona.I.Tomar();
    }

    // ---------------------------------------------------------------- soltar / lanzar
    public void Soltar(bool destruir = false) => Liberar(destruir, false);
    public void Lanzar() => Liberar(false, true);
    bool lanzando;
    public bool Lanzando => lanzando;
    // lanzar con animación: el objeto sale de la mano cuando el brazo pasa adelante
    public void LanzarAnimado()
    {
        if (Objeto == null || lanzando) return;
        bool tercera = CamaraPersona.VistaTercera;
        if (CamaraPersona.I != null) CamaraPersona.I.Lanzar();
        StartCoroutine(CoLanzar(tercera ? 0.5f : 0.12f));
    }
    IEnumerator CoLanzar(float espera) { lanzando = true; yield return new WaitForSeconds(espera); lanzando = false; Lanzar(); }

    void Liberar(bool destruir, bool lanzar)
    {
        if (Objeto == null) return;
        var obj = Objeto;
        Objeto = null; tComer = -1;
        if (destruir) { Destroy(obj); Tipo = null; Nombre = null; LibroId = -1; return; }
        var cam = jug != null && jug.camara != null ? jug.camara : transform;
        Vector3 dir = cam.forward;
        Vector3 desde = cam.position;
        Vector3 pos = desde + dir * (lanzar ? 0.55f : 0.6f) + (lanzar ? Vector3.zero : Vector3.down * 0.25f);
        Vector3 d2 = pos - desde;
        if (Physics.Raycast(desde, d2.normalized, out var h, d2.magnitude + 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            pos = h.point - d2.normalized * 0.2f;
        obj.transform.SetParent(null);
        obj.transform.position = pos;
        obj.transform.rotation = Quaternion.Euler(0, cam.eulerAngles.y, 0);
        obj.transform.localScale = Vector3.one * escalaBocado;
        foreach (var t in obj.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
        foreach (var r in obj.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        var bc = obj.AddComponent<BoxCollider>(); bc.size = Vector3.Max(tamLocal, Vector3.one * 0.03f);
        var rb = obj.AddComponent<Rigidbody>();
        rb.mass = Mathf.Clamp(tamLocal.x * tamLocal.y * tamLocal.z * 600f, 0.15f, 3f);
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.linearDamping = 0.05f; rb.angularDamping = 0.3f;
        rb.linearVelocity = lanzar ? dir * 9f + Vector3.up * 1.6f : dir * 1.1f + Vector3.up * 0.4f;
        rb.angularVelocity = Random.insideUnitSphere * (lanzar ? 9f : 2.5f);
        var a = obj.AddComponent<Agarrable>();
        a.nombre = Nombre; a.tipo = Tipo; a.descripcion = Descripcion; a.libroId = LibroId; a.suelto = true; a.enMundo = false;
        var it = obj.AddComponent<Interactuable>();
        it.tipo = "recoger"; it.titulo = Nombre; it.interactId = "recoger#" + Nombre; it.seccion = LibroId.ToString(); it.texto = Descripcion;
        Agarrable.Registrar(a);
        Sonar(sTomar, lanzar ? 0.5f : 0.3f);
        Tipo = null; Nombre = null; Descripcion = null; LibroId = -1;
    }

    // ---------------------------------------------------------------- usar
    public void Usar()
    {
        if (Objeto == null || Time.frameCount == LibroUI.CerradoFrame || Time.frameCount == GuiaStandUI.CerradoFrame) return;
        if (Tipo == "libro") { LibroUI.Abrir(LibroId); return; }
        if (Tipo == "objeto")
        {
            var ui = UIParque.I;
            if (ui != null) ui.AbrirPanel(Nombre, string.IsNullOrEmpty(Descripcion) ? "Un objeto del parque." : Descripcion, ("Cerrar", () => ui.CerrarPanel()));
            return;
        }
        if (tComer >= 0) return;
        tComer = 0; sonoBocado = false;
        if (CamaraPersona.I != null) CamaraPersona.I.Comer();
    }

    void Update()
    {
        var ui = UIParque.I;
        bool externo = jug == null || jug.controlExterno;
        if (ui != null) ui.Mano(Objeto != null && !externo ? "<b>[F]</b> " + VerboUso + " " + Nombre + "    <b>[G]</b> Soltar    <b>[Clic]</b> Lanzar" : null);
        if (Objeto == null || externo || (ui != null && ui.Bloqueado) || Time.frameCount == LibroUI.CerradoFrame || Time.frameCount == GuiaStandUI.CerradoFrame) return;
        var kb = Keyboard.current; var ms = Mouse.current;
        if (kb != null && kb.fKey.wasPressedThisFrame) Usar();
        else if (kb != null && kb.gKey.wasPressedThisFrame) Soltar();
        else if (ms != null && ms.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked && tComer < 0) LanzarAnimado();
    }

    void LateUpdate()
    {
        if (Objeto == null || jug == null || jug.camara == null) return;
        var cam = jug.camara;

        float k = 0;
        if (tComer >= 0)
        {
            tComer += Time.deltaTime;
            float u = Mathf.Clamp01(tComer / DurComer);
            k = Mathf.Sin(u * Mathf.PI);
            if (!sonoBocado && u > 0.45f)
            {
                sonoBocado = true; bocados++;
                if (Tipo == "bebida") Sonar(sSorber, 0.8f); else Sonar(sComer, 0.9f);
                escalaBocado = Mathf.Lerp(1f, 0.55f, bocados / 3f);
            }
            if (tComer >= DurComer)
            {
                tComer = -1;
                if (bocados >= 3)
                {
                    Persistencia.SumarEntero("consumos");
                    if (UIParque.I != null) UIParque.I.Toast(Tipo == "bebida" ? "¡Te terminaste tu " + Nombre + "!" : "¡Qué rico! Te terminaste tu " + Nombre, 2f);
                    Soltar(true); return;
                }
            }
        }

        bool tercera = CamaraPersona.VistaTercera && !jug.controlExterno;
        float tam = Mathf.Max(tamLocal.x, Mathf.Max(tamLocal.y, tamLocal.z));
        float ajuste = tam > 0.35f ? 0.35f / tam : 1f;   // los objetos grandes se ven más chicos en la mano
        Objeto.transform.localScale = Vector3.one * escalaBocado * ajuste * (tercera ? 1f : 0.7f);
        Transform muneca = CamaraPersona.I != null ? CamaraPersona.I.Muneca : null;
        float yaw = transform.eulerAngles.y;
        if (tercera && muneca != null)
        {
            Vector3 frente = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Objeto.transform.position = muneca.position + frente * 0.06f + Vector3.down * 0.01f;
            Objeto.transform.rotation = Quaternion.Euler(Tipo == "libro" ? -65f : 0f, yaw, 0);
        }
        else
        {
            Vector3 reposo = Tipo == "libro" ? new Vector3(0.05f, -0.24f, 0.55f) : new Vector3(0.2f, -0.2f, 0.55f);
            Vector3 boca = new Vector3(0.02f, -0.08f, 0.32f);
            Objeto.transform.position = cam.TransformPoint(Vector3.Lerp(reposo, boca, k));
            Objeto.transform.rotation = Tipo == "libro" ? cam.rotation * Quaternion.Euler(-70f, 0, 0)
                                                         : Quaternion.Euler(0, cam.eulerAngles.y, 0) * Quaternion.Euler(-35f * k, 0, 0);
        }
    }
}
