using System.Collections.Generic;
using UnityEngine;

// Ciclo de día, tarde y noche.
// Equivalencia: en la vida real serían 1 h de día, 1 h de tarde y 1 h de noche;
// en el juego cada tramo dura 6 minutos (10 veces más rápido) → un ciclo completo de 18 minutos.
//   Día   06:00 → 14:00   (6 min de juego)
//   Tarde 14:00 → 19:00   (6 min de juego, incluye el atardecer)
//   Noche 19:00 → 06:00   (6 min de juego)
public class CicloDiaNoche : MonoBehaviour
{
    public static CicloDiaNoche I;
    public enum Modo { Automatico, Dia, Tarde, Noche }
    public static Modo ModoActual = Modo.Automatico;

    public float minutosPorTramo = 6f;
    public float hora = 9f;                          // hora del juego (0–24)
    public Light sol;
    public Material cielo;
    public List<Light> lucesNocturnas = new List<Light>();   // farolas y postes
    public List<Light> reflectores = new List<Light>();      // letreros: más intensos de noche
    public List<Renderer> emisivosNocturnos = new List<Renderer>();

    static readonly Color cSolDia = new Color(1f, 0.96f, 0.88f), cSolTarde = new Color(1f, 0.6f, 0.32f), cLuna = new Color(0.55f, 0.65f, 1f);
    static readonly Color aCieloDia = new Color(0.78f, 0.83f, 0.92f), aEcuDia = new Color(0.62f, 0.62f, 0.60f), aSueloDia = new Color(0.38f, 0.36f, 0.33f);
    static readonly Color aCieloTarde = new Color(0.85f, 0.62f, 0.48f), aEcuTarde = new Color(0.62f, 0.48f, 0.40f), aSueloTarde = new Color(0.30f, 0.24f, 0.20f);
    static readonly Color aCieloNoche = new Color(0.10f, 0.13f, 0.24f), aEcuNoche = new Color(0.07f, 0.08f, 0.13f), aSueloNoche = new Color(0.04f, 0.04f, 0.06f);
    static readonly Color nieblaDia = new Color(0.78f, 0.85f, 0.94f), nieblaTarde = new Color(0.86f, 0.62f, 0.46f), nieblaNoche = new Color(0.05f, 0.06f, 0.10f);
    float tUI;

    void Awake() { I = this; }

    void Start()
    {
        Cargar();
        if (sol == null) sol = RenderSettings.sun;
        if (cielo == null) cielo = RenderSettings.skybox;
        Aplicar();
    }

    void Update()
    {
        if (ModoActual == Modo.Automatico)
        {
            // velocidad del reloj según el tramo (cada tramo dura lo mismo en tiempo real)
            float horasTramo = hora >= 6f && hora < 14f ? 8f : hora >= 14f && hora < 19f ? 5f : 11f;
            hora += horasTramo / (minutosPorTramo * 60f) * Time.deltaTime;
            if (hora >= 24f) hora -= 24f;
        }
        else hora = Mathf.MoveTowards(hora, ModoActual == Modo.Dia ? 10f : ModoActual == Modo.Tarde ? 17.6f : 22f, Time.deltaTime * 2f);
        Aplicar();
        tUI -= Time.unscaledDeltaTime;
        if (tUI <= 0 && UIParque.I != null) { tUI = 1f; UIParque.I.Reloj(Texto()); }
    }

    public string Tramo() => hora >= 6f && hora < 14f ? "Día" : hora >= 14f && hora < 19f ? "Tarde" : "Noche";
    public string Texto()
    {
        int h = Mathf.FloorToInt(hora), m = Mathf.FloorToInt((hora - h) * 60f);
        return h.ToString("00") + ":" + m.ToString("00") + "  ·  " + Tramo() + (ModoActual == Modo.Automatico ? "" : " (fija)");
    }

    public static void Fijar(Modo m) { ModoActual = m; PlayerPrefs.SetInt("hora_modo", (int)m); PlayerPrefs.Save(); }
    public static void Cargar() { ModoActual = (Modo)PlayerPrefs.GetInt("hora_modo", 0); }

    void Aplicar()
    {
        // 0 = día pleno, 1 = noche cerrada; atardecer entre 17:00 y 19:30, amanecer entre 05:00 y 07:00
        float noche = hora >= 19.5f || hora < 5f ? 1f : hora >= 17f ? Mathf.InverseLerp(17.5f, 19.5f, hora) : hora < 7f ? 1f - Mathf.InverseLerp(5f, 7f, hora) : 0f;
        float tarde = hora >= 14f && hora < 19.5f ? Mathf.Clamp01(Mathf.InverseLerp(14f, 18f, hora)) * (1f - noche) : hora >= 5f && hora < 7f ? 0.6f * (1f - noche) : 0f;

        if (sol != null)
        {
            bool esDeDia = noche < 0.999f;
            float elev;
            if (esDeDia) elev = Mathf.Lerp(-5f, 185f, Mathf.InverseLerp(5.5f, 19.5f, hora));          // de este a oeste
            else elev = 50f;                                                                            // la luna
            sol.transform.rotation = Quaternion.Euler(Mathf.Clamp(Mathf.Sin(elev * Mathf.Deg2Rad) * 70f, 4f, 70f), -38f + (esDeDia ? elev - 90f : 120f), 0f);
            Color cs = Color.Lerp(Color.Lerp(cSolDia, cSolTarde, tarde), cLuna, noche);
            sol.color = cs;
            sol.intensity = Mathf.Lerp(Mathf.Lerp(1.25f, 0.9f, tarde), 0.18f, noche);
            sol.shadowStrength = Mathf.Lerp(0.75f, 0.35f, noche);
        }
        RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(aCieloDia, aCieloTarde, tarde), aCieloNoche, noche);
        RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(aEcuDia, aEcuTarde, tarde), aEcuNoche, noche);
        RenderSettings.ambientGroundColor = Color.Lerp(Color.Lerp(aSueloDia, aSueloTarde, tarde), aSueloNoche, noche);
        RenderSettings.fogColor = Color.Lerp(Color.Lerp(nieblaDia, nieblaTarde, tarde), nieblaNoche, noche);
        if (cielo != null && cielo.HasProperty("_Mezcla"))
        {
            cielo.SetFloat("_Mezcla", noche);
            cielo.SetColor("_Tinte", Color.Lerp(Color.white, new Color(1f, 0.72f, 0.55f), tarde));
            cielo.SetFloat("_Exposicion", Mathf.Lerp(Mathf.Lerp(1.05f, 0.9f, tarde), 1f, noche));
        }
        bool encender = noche > 0.35f;
        foreach (var l in lucesNocturnas) if (l != null && l.enabled != encender) l.enabled = encender;
        foreach (var l in reflectores) if (l != null) l.intensity = Mathf.Lerp(3f, 9f, noche);
    }
}
