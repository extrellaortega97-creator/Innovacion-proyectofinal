using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Control en primera persona: WASD/flechas, ratón para mirar, Shift correr, Espacio saltar.
[RequireComponent(typeof(CharacterController))]
public class JugadorFPS : MonoBehaviour
{
    public Transform camara;
    public float velocidad = 4.5f, velocidadCorrer = 8.5f, sensibilidad = 0.12f;
    public float gravedad = -22f, alturaSalto = 1.0f;
    public bool Sentado { get; private set; }
    public GameObject Asiento { get; private set; }
    public float AsientoY { get; private set; }      // altura de la superficie del asiento
    float yawAsiento; bool corriendoAlt;
    public const float AlturaOjos = 1.62f;          // altura fija de la cámara en 1.ª persona
    public bool EnAire => cc != null && cc.enabled && !cc.isGrounded && (vy > 0f || tAire > 0.18f);
    float tAire; bool saltoPedido;
    public void Saltar() { saltoPedido = true; }   // pruebas automáticas
    [HideInInspector] public bool controlExterno;   // el simulador o una cinemática controla la cámara

    CharacterController cc;
    float yaw, pitch, vy;
    Vector3 posAntesDeSentarse;
    Vector3 inicio; float yawInicio;
    readonly Vector3[] seguros = new Vector3[8]; int iSeguro, nSeguros; float tSeguro;
    // Pisadas
    public float volumenPasos = 0.35f;
    AudioSource pasos; AudioClip[] pasosDuro, pasosTierra; float tPaso; int ultimoPaso = -1;

    void Start()
    {
        AjustesJuego.Cargar();
        cc = GetComponent<CharacterController>();
        if (camara == null) camara = GetComponentInChildren<Camera>().transform;
        yaw = transform.eulerAngles.y;
        inicio = transform.position; yawInicio = yaw;
        pasos = gameObject.AddComponent<AudioSource>(); pasos.playOnAwake = false; pasos.spatialBlend = 0f;
        var todos = Resources.LoadAll<AudioClip>("Audio/Pasos");
        pasosDuro = System.Array.FindAll(todos, c => c.name.StartsWith("duro"));
        pasosTierra = System.Array.FindAll(todos, c => c.name.StartsWith("tierra"));
    }

    void Pisadas(float vel, bool corriendo)
    {
        if (pasos == null || !cc.isGrounded || vel < 0.6f) { tPaso = 0.25f; return; }
        tPaso -= Time.deltaTime;
        if (tPaso > 0) return;
        tPaso = corriendo ? 0.31f : 0.47f;
        bool tierra = false;
        if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var h, 2.5f))
        {
            string n = h.collider.name;
            tierra = n.Contains("Terreno") || n.Contains("Explanada") || n.Contains("Pasto") || n.Contains("Cesped") || n.Contains("Jardin") || n.Contains("Perimetro");
        }
        var set = tierra && pasosTierra.Length > 0 ? pasosTierra : pasosDuro;
        if (set == null || set.Length == 0) return;
        int i = Random.Range(0, set.Length); if (set.Length > 1 && i == ultimoPaso) i = (i + 1) % set.Length; ultimoPaso = i;
        pasos.pitch = Random.Range(0.9f, 1.1f);
        pasos.PlayOneShot(set[i], volumenPasos * AjustesJuego.VolPasos * AjustesJuego.VolEfectos * (corriendo ? 1.15f : 1f));
    }

    static bool SobreUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    void Update()
    {
        if (controlExterno) return;
        var kb = Keyboard.current; var ms = Mouse.current;
        if (kb == null) return;
        var ui = UIParque.I;
        bool bloqueado = ui != null && ui.Bloqueado;

        // Clic en el juego: captura el ratón
        if (!bloqueado && ms != null && ms.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && !SobreUI())
        {
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            if (ui != null) ui.OcultarIntro();
        }

        if (Cursor.lockState == CursorLockMode.Locked && !bloqueado && ms != null)
        {
            Vector2 d = ms.delta.ReadValue() * AjustesJuego.Sensibilidad;
            if (AjustesJuego.InvertirY) d.y = -d.y;
            yaw += d.x; pitch = Mathf.Clamp(pitch - d.y, -85f, 85f);
        }
        if (Sentado)
        {
            // sentado: el cuerpo queda mirando al frente del asiento y solo gira la cabeza (±110°)
            yaw = yawAsiento + Mathf.Clamp(Mathf.DeltaAngle(yawAsiento, yaw), -110f, 110f);
            transform.rotation = Quaternion.Euler(0, yawAsiento, 0);
            camara.localRotation = Quaternion.Euler(pitch, Mathf.DeltaAngle(yawAsiento, yaw), 0);
            return;
        }
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        camara.localRotation = Quaternion.Euler(pitch, 0, 0);

        Vector2 mv = Vector2.zero;
        if (!bloqueado)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) mv.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) mv.y -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mv.x += 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mv.x -= 1;
        }
        if (AjustesJuego.CorrerAlternado) { if (kb.leftShiftKey.wasPressedThisFrame) corriendoAlt = !corriendoAlt; if (mv == Vector2.zero) corriendoAlt = false; }
        bool corre = AjustesJuego.CorrerAlternado ? corriendoAlt : kb.leftShiftKey.isPressed;
        float v = corre ? velocidadCorrer : velocidad;
        Vector3 mover = (transform.right * mv.x + transform.forward * mv.y);
        if (mover.sqrMagnitude > 1) mover.Normalize();
        mover *= v;

        if (cc.isGrounded)
        {
            vy = -2f;
            if ((!bloqueado && kb.spaceKey.wasPressedThisFrame) || saltoPedido) vy = Mathf.Sqrt(alturaSalto * -2f * gravedad);
        }
        saltoPedido = false;
        tAire = cc.isGrounded ? 0f : tAire + Time.deltaTime;
        vy += gravedad * Time.deltaTime;
        mover.y = vy;
        cc.Move(mover * Time.deltaTime);
        Pisadas(new Vector2(mover.x, mover.z).magnitude, corre);

        if (transform.position.y < -30f) Teletransportar(inicio, yawInicio);
        // último lugar seguro (para «Desatascar»)
        tSeguro -= Time.deltaTime;
        if (tSeguro <= 0 && cc.isGrounded && mover.sqrMagnitude > 0.5f)
        {
            tSeguro = 0.6f;
            if (!Physics.CheckCapsule(transform.position + Vector3.up * 0.45f, transform.position + Vector3.up * 1.4f, 0.36f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            { seguros[iSeguro] = transform.position; iSeguro = (iSeguro + 1) % seguros.Length; nSeguros = Mathf.Min(nSeguros + 1, seguros.Length); }
        }
    }

    // Orienta la cámara hacia un punto del mundo (pruebas automáticas y cinemáticas)
    public void Mirar(Vector3 punto)
    {
        Vector3 d = punto - camara.position;
        yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, yaw, 0); camara.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    public bool QuiereMoverse()
    {
        var kb = Keyboard.current;
        return kb != null && (kb.wKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame ||
                              kb.dKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
    }

    public void VolverAlInicio() => Teletransportar(inicio, yawInicio);

    // Lleva al jugador a un lugar seguro reciente (no al último: suele ser donde quedó atascado)
    public void Desatascar()
    {
        if (nSeguros == 0) { VolverAlInicio(); return; }
        int k = nSeguros >= 3 ? (iSeguro - 3 + seguros.Length) % seguros.Length : (iSeguro - 1 + seguros.Length) % seguros.Length;
        Teletransportar(seguros[k] + Vector3.up * 0.1f, yaw);
        if (UIParque.I != null) UIParque.I.Toast("Te movimos a un lugar seguro", 1.6f);
    }

    public void Teletransportar(Vector3 pos, float nuevoYaw)
    {
        if (Sentado) Levantarse();
        cc.enabled = false;
        transform.position = pos;
        yaw = nuevoYaw; pitch = 0; vy = 0;
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        cc.enabled = true;
    }

    public void Sentarse(GameObject asiento) => Sentarse(asiento, Vector3.positiveInfinity);
    public void Sentarse(GameObject asiento, Vector3 punto) => Sentarse(asiento, punto, Vector3.positiveInfinity);

    // Asientos chicos: al centro. Bancas/sofás largos: en el punto mirado. Se busca la superficie real del asiento
    // y el jugador queda mirando hacia el frente del asiento (o hacia «mirarHacia» si se indica, p. ej. la pantalla de una estación).
    public void Sentarse(GameObject asiento, Vector3 punto, Vector3 mirarHacia)
    {
        var rs = asiento.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        bool largo = Mathf.Max(b.size.x, b.size.z) > 1.6f && !float.IsInfinity(punto.x);
        float x = b.center.x, z = b.center.z;
        if (largo) { x = Mathf.Clamp(punto.x, b.min.x + 0.3f, b.max.x - 0.3f); z = Mathf.Clamp(punto.z, b.min.z + 0.3f, b.max.z - 0.3f); }
        // piso bajo el asiento (algunos asientos son solo el cojín y su base empieza a 0.5 m)
        float suelo = b.min.y;
        if (Physics.Raycast(new Vector3(b.max.x + 0.15f, b.min.y + 0.3f, b.max.z + 0.15f), Vector3.down, out var hs, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) suelo = Mathf.Min(suelo, hs.point.y);
        // superficie del asiento: el impacto más alto hacia abajo entre 25 y 80 cm sobre el piso
        float y = b.size.y < 0.25f ? b.max.y : suelo + 0.45f;
        var hits = Physics.RaycastAll(new Vector3(x, suelo + 0.85f, z), Vector3.down, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float mejor = -1;
        foreach (var h in hits)
        {
            float alt = h.point.y - suelo;
            if (alt > 0.22f && alt < 0.8f && h.point.y > mejor) mejor = h.point.y;
        }
        if (mejor > 0) y = mejor;
        AsientoY = y;
        // orientación
        Vector3 frente;
        if (!float.IsInfinity(mirarHacia.x)) frente = mirarHacia - new Vector3(x, y, z);
        else
        {
            Vector3 haciaJugador = transform.position - new Vector3(x, transform.position.y, z);
            frente = haciaJugador;
            // se ajusta al eje del asiento más parecido (los asientos están alineados con su propio transform)
            var t = asiento.transform;
            Vector3[] ejes = { t.forward, -t.forward, t.right, -t.right };
            float dm = -2; foreach (var e in ejes) { var e2 = new Vector3(e.x, 0, e.z).normalized; float dd = Vector3.Dot(e2, haciaJugador.normalized); if (dd > dm) { dm = dd; frente = e2; } }
        }
        frente.y = 0; if (frente.sqrMagnitude < 1e-4f) frente = transform.forward;
        yawAsiento = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg; yaw = yawAsiento; pitch = Mathf.Clamp(pitch, -30f, 30f);
        posAntesDeSentarse = transform.position;
        cc.enabled = false;
        // los pies en el piso bajo el asiento; la cadera se alinea con el asiento en CamaraPersona
        transform.position = new Vector3(x, suelo, z) - frente.normalized * 0.05f;
        transform.rotation = Quaternion.Euler(0, yawAsiento, 0);
        Asiento = asiento; Sentado = true;
    }

    public void Levantarse()
    {
        if (!Sentado) return;
        transform.position = posAntesDeSentarse;
        cc.enabled = true;
        Sentado = false; Asiento = null;
        camara.localRotation = Quaternion.Euler(pitch, 0, 0);
    }
}
