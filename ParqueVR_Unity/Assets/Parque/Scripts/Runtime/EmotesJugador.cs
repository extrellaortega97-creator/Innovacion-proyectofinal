using UnityEngine;
using UnityEngine.InputSystem;

// Gestos del personaje: 1 saludar · 2 bailar · 3 aplaudir · 4 hablar · 5 puñetazo · 6 gancho · 7 espadazo · 8 hechizo · 9 voltereta · 0 desmayo.
// Se cancelan al moverse, saltar o sentarse. En primera persona la cámara pasa a tercera persona
// mientras dura el gesto, para que el jugador vea a su personaje, y luego vuelve sola.
public class EmotesJugador : MonoBehaviour
{
    public static EmotesJugador I;
    static readonly string[] Nombres = { "", "Saludar", "Bailar", "Aplaudir", "Hablar", "Puñetazo", "Gancho", "Espadazo", "Hechizo", "Voltereta", "Desmayo", "Asentir", "Negar", "Brazos cruzados", "Al teléfono", "Zombi", "Combo de espada" };
    static readonly float[] Duracion = { 0, 3.2f, 0, 3.5f, 0, 0.95f, 1.05f, 1.6f, 0.9f, 1.5f, 3.5f, 2.5f, 2.5f, 0, 0, 0, 3.0f };   // 0 = hasta que el jugador se mueva

    JugadorFPS jug; float hasta; Vector3 posInicio;
    public int Actual { get; private set; }

    void Awake() { I = this; }
    void Start() { jug = GetComponent<JugadorFPS>(); }

    public void Iniciar(int e)
    {
        var cp = CamaraPersona.I;
        if (cp == null || !cp.TieneAnimator || jug.Sentado || e < 1 || e > 16) return;
        if (Actual == e) { Detener(); return; }   // la misma tecla de nuevo lo detiene
        Actual = e; cp.Emote = e; posInicio = transform.position;
        hasta = Duracion[e] > 0 ? Time.time + Duracion[e] : float.MaxValue;
        CamaraPersona.Forzada = true;
        if (UIParque.I != null) UIParque.I.Toast(Nombres[e] + (Duracion[e] > 0 ? "" : "  (muévete para parar)"), 1.4f);
    }

    public void Detener()
    {
        if (Actual == 0) return;
        Actual = 0;
        if (CamaraPersona.I != null) CamaraPersona.I.Emote = 0;
        CamaraPersona.Forzada = false;
    }

    void Update()
    {
        var kb = Keyboard.current;
        bool bloqueado = UIParque.I != null && UIParque.I.Bloqueado;
        if (kb != null && !bloqueado && !jug.controlExterno)
        {
            Key[] teclas = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0 };
            Key[] num = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9, Key.Numpad0 };
            for (int k = 0; k < teclas.Length; k++)
                if (kb[teclas[k]].wasPressedThisFrame || kb[num[k]].wasPressedThisFrame) { Iniciar(k + 1); break; }
        }
        if (Actual == 0) return;
        Vector3 d = transform.position - posInicio; d.y = 0;
        if (Time.time > hasta || d.sqrMagnitude > 0.04f || jug.Sentado || jug.EnAire || jug.controlExterno) Detener();
    }
}
