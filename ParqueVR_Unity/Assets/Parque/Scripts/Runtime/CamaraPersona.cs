using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Primera y tercera persona con un cuerpo visible (avatar del estudiante) y animación de caminar procedural.
// V cambia de vista. En primera persona se ven el torso, los brazos y los pies al mirar hacia abajo
// (la cabeza solo proyecta sombra). En tercera persona la cámara va detrás y evita atravesar paredes.
[DefaultExecutionOrder(100)]   // después de JugadorFPS
public class CamaraPersona : MonoBehaviour
{
    public static CamaraPersona I;
    public static bool TerceraPersona;
    public Transform avatar;
    public float distancia = 3.0f, altura = 1.55f, lateral = 0.35f;
    public static float DistanciaActual { get; private set; }
    // Vista forzada a tercera persona mientras dura un gesto (emote), aunque el jugador esté en primera persona
    static bool forzada;
    public static bool Forzada { get => forzada; set { if (forzada == value) return; forzada = value; if (I != null) I.AplicarVisibilidad(); } }
    public static bool VistaTercera => TerceraPersona || forzada;
    public Transform Muneca { get; private set; }     // muñeca derecha (para sostener objetos en 3.ª persona)
    float pesoBrazo;
    public int Emote { get; set; }                    // 0 ninguno · 1 saludar · 2 bailar · 3 aplaudir · 4 gesto
    public bool TieneAnimator => animador != null && animador.runtimeAnimatorController != null;
    public void Comer() { if (TieneAnimator) animador.SetTrigger("Comer"); }
    public void Tomar() { if (TieneAnimator) animador.SetTrigger("Tomar"); }
    public void Lanzar() { if (TieneAnimator) animador.SetTrigger("Lanzar"); }

    JugadorFPS jug; CharacterController cc; Transform cam;
    Transform cadera, torso, cabeza, brazoI, brazoD, piernaI, piernaD, huesoCadera, huesoCabeza;
    Renderer[] rCabeza, rTodos;
    float fase, velSuave, distSuave;
    Vector3 ultimaPos;
    Animator animador;
    Animation anim; string clipCaminar, clipCorrer, clipQuieto, clipSentado;   // modelos con esqueleto (glTF con animaciones)

    void Awake() { I = this; TerceraPersona = PlayerPrefs.GetInt("vista_3p", 0) == 1; }

    void Start()
    {
        jug = GetComponent<JugadorFPS>(); cc = GetComponent<CharacterController>(); cam = jug.camara;
        Vincular();
        ultimaPos = transform.position; distSuave = TerceraPersona ? distancia : 0f;
        AplicarVisibilidad();
    }

    // Cambia el modelo visible (lo llama SkinsJugador)
    public void CambiarAvatar(Transform nuevo)
    {
        avatar = nuevo;
        if (jug == null) return;   // Start todavía no corrió: Vincular() se hará allí
        Vincular(); AplicarVisibilidad();
    }

    void Vincular()
    {
        cadera = torso = cabeza = brazoI = brazoD = piernaI = piernaD = huesoCadera = huesoCabeza = null; anim = null; animador = null; Muneca = null;
        clipCaminar = clipCorrer = clipQuieto = clipSentado = null;
        rCabeza = new Renderer[0]; rTodos = new Renderer[0];
        if (avatar != null)
        {
            anim = avatar.GetComponentInChildren<Animation>(); animador = avatar.GetComponentInChildren<Animator>();
            cadera = Buscar("Av_Cadera"); torso = Buscar("Av_Torso"); cabeza = Buscar("Av_Cabeza");
            brazoI = Buscar("Av_Brazo_I"); brazoD = Buscar("Av_Brazo_D"); piernaI = Buscar("Av_Pierna_I"); piernaD = Buscar("Av_Pierna_D");
            huesoCadera = Buscar("Hips"); huesoCabeza = Buscar("Head");
            Muneca = Buscar("Wrist.R") ?? Buscar("WristR") ?? Buscar("Hand.R") ?? Buscar("Av_Brazo_D");
            rCabeza = cabeza != null ? cabeza.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            rTodos = avatar.GetComponentsInChildren<Renderer>(true);
            foreach (var c in avatar.GetComponentsInChildren<Collider>(true)) Destroy(c);
            if (anim != null)
                foreach (AnimationState st in anim)
                {
                    st.wrapMode = WrapMode.Loop; string n = st.name.ToLowerInvariant();
                    if (clipCaminar == null && (n.Contains("walk") || n.Contains("caminar"))) clipCaminar = st.name;
                    if (clipCorrer == null && (n.Contains("run") || n.Contains("correr"))) clipCorrer = st.name;
                    if (clipQuieto == null && (n.Contains("idle") || n.Contains("quieto"))) clipQuieto = st.name;
                    if (clipSentado == null && (n.Contains("sit") || n.Contains("sentad"))) clipSentado = st.name;
                }
        }
    }

    Transform Buscar(string n)
    {
        foreach (var t in avatar.GetComponentsInChildren<Transform>(true)) if (t.name == n || t.name.StartsWith(n + ".") || t.name.StartsWith(n + "_")) return t;
        return null;
    }

    public void Alternar()
    {
        TerceraPersona = !TerceraPersona; PlayerPrefs.SetInt("vista_3p", TerceraPersona ? 1 : 0); PlayerPrefs.Save();
        AplicarVisibilidad();
        if (UIParque.I != null) UIParque.I.Toast(TerceraPersona ? "Tercera persona" : "Primera persona", 1.2f);
    }

    void AplicarVisibilidad()
    {
        if (rTodos == null) return;
        bool TerceraPersona = VistaTercera;
        foreach (var r in rTodos) { r.shadowCastingMode = ShadowCastingMode.On; r.enabled = true; }
        if (!TerceraPersona && piernaI == null)
        {
            // modelo con esqueleto (Quaternius): en 1.ª persona se ven piernas y pies; cabeza y torso solo dan sombra
            foreach (var r in rTodos)
            {
                string n = r.name;
                bool visible = n.Contains("Legs") || n.Contains("Feet") || n.Contains("Pants");
                if (!visible) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }
        else if (!TerceraPersona)
        {
            // primera persona: se ven las piernas y los pies al mirar hacia abajo; torso, brazos y cabeza solo dan sombra
            foreach (var r in rTodos)
            {
                string n = r.transform.name;
                bool visible = n.Contains("Pierna");
                for (var p = r.transform; p != null && !visible; p = p.parent) if (p.name.Contains("Pierna")) visible = true;
                if (!visible) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }
    }

    void Update()
    {
        var kb = Keyboard.current;
        bool bloqueado = UIParque.I != null && UIParque.I.Bloqueado;
        if (kb != null && kb.vKey.wasPressedThisFrame && !bloqueado && !jug.controlExterno) Alternar();
    }

    void LateUpdate()
    {
        if (jug == null || cam == null) return;
        if (jug.controlExterno) { DistanciaActual = 0; return; }   // cinemáticas y simulador manejan la cámara
        bool TerceraPersona = VistaTercera;

        // --- animación procedural
        Vector3 d = transform.position - ultimaPos; d.y = 0; ultimaPos = transform.position;
        float vel = Time.deltaTime > 0 ? d.magnitude / Time.deltaTime : 0f;
        velSuave = Mathf.Lerp(velSuave, Mathf.Min(vel, 9f), Time.deltaTime * 10f);
        if (avatar != null && animador != null && animador.runtimeAnimatorController != null && piernaI == null)
        {
            animador.SetFloat("Vel", velSuave); animador.SetBool("Sentado", jug.Sentado);
            animador.SetBool("Aire", jug.EnAire); animador.SetInteger("Emote", Emote);
            bool sost = ManoJugador.I != null && ManoJugador.I.Ocupada;
            animador.SetBool("Sosteniendo", sost);
            // la capa del brazo solo pesa mientras se sostiene algo (con peso 1 y estado vacío dejaba el brazo congelado)
            if (animador.layerCount > 1)
            {
                bool brazo = sost && !ManoJugador.I.Lanzando;
                pesoBrazo = Mathf.MoveTowards(pesoBrazo, brazo ? 1f : 0f, Time.deltaTime / (brazo ? 0.25f : 0.08f));
                animador.SetLayerWeight(1, pesoBrazo);
            }
            avatar.localPosition = new Vector3(0, 0f, TerceraPersona || jug.Sentado ? 0f : -0.15f); avatar.localRotation = Quaternion.identity;
            AlinearSentado();
        }
        else if (avatar != null && anim != null && piernaI == null)
        {
            string clip = jug.Sentado ? (clipSentado ?? clipQuieto) : velSuave > 6f ? (clipCorrer ?? clipCaminar) : velSuave > 0.4f ? (clipCaminar ?? clipCorrer) : clipQuieto;
            if (!string.IsNullOrEmpty(clip)) anim.CrossFade(clip, 0.2f);
            avatar.localPosition = new Vector3(0, 0f, TerceraPersona || jug.Sentado ? 0f : -0.15f); avatar.localRotation = Quaternion.identity;
            AlinearSentado();
        }
        else if (avatar != null)
        {
            if (jug.Sentado)
            {
                Rot(piernaI, -85f); Rot(piernaD, -85f); Rot(brazoI, -25f); Rot(brazoD, -25f);
                if (torso) torso.localRotation = Quaternion.identity;
            }
            else
            {
                float k = Mathf.Clamp01(velSuave / 4.5f);
                fase += velSuave * Time.deltaTime * 2.1f;
                float s = Mathf.Sin(fase) * 34f * k;
                Rot(piernaI, s); Rot(piernaD, -s); Rot(brazoI, -s * 0.85f); Rot(brazoD, s * 0.85f);
                if (torso) torso.localRotation = Quaternion.Euler(0, Mathf.Sin(fase) * 4f * k, 0);
                if (cadera) cadera.localPosition = new Vector3(cadera.localPosition.x, cadera.localPosition.y, cadera.localPosition.z);
            }
            // el avatar sigue el giro del jugador (yaw); en primera persona se corre un poco hacia atrás
            avatar.localPosition = new Vector3(0, 0, TerceraPersona ? 0f : -0.06f);
            avatar.localRotation = Quaternion.identity;
        }

        // --- cámara
        Vector3 cabezaPos = transform.position + Vector3.up * altura;
        if (jug.Sentado) cabezaPos = huesoCabeza != null ? huesoCabeza.position + Vector3.up * 0.06f : new Vector3(transform.position.x, jug.AsientoY + 0.75f, transform.position.z);
        float objetivo = TerceraPersona ? distancia : 0f;
        if (TerceraPersona)
        {
            Vector3 atras = -cam.forward * distancia + cam.right * lateral;
            if (Physics.SphereCast(cabezaPos, 0.2f, atras.normalized, out var h, atras.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                objetivo = Mathf.Max(0.4f, h.distance - 0.1f);
        }
        distSuave = Mathf.Lerp(distSuave, objetivo, Time.deltaTime * 12f);
        DistanciaActual = distSuave;
        if (distSuave > 0.05f)
        {
            Vector3 dir = (-cam.forward * distancia + cam.right * lateral).normalized;
            cam.position = cabezaPos + dir * distSuave;
        }
        else if (jug.Sentado) cam.position = cabezaPos + transform.forward * 0.1f + Vector3.up * 0.02f;
        else cam.localPosition = new Vector3(0, JugadorFPS.AlturaOjos, 0.08f);
    }

    // Sentado: mueve el modelo para que la cadera quede sobre la superficie del asiento (no atraviesa el piso ni el sillón)
    void AlinearSentado()
    {
        if (!jug.Sentado || huesoCadera == null) return;
        Vector3 objetivo = new Vector3(transform.position.x, jug.AsientoY + 0.09f, transform.position.z) - transform.forward * 0.08f;
        avatar.position += objetivo - huesoCadera.position;
    }

    static void Rot(Transform t, float x) { if (t) t.localRotation = Quaternion.Euler(x, 0, 0); }
}
