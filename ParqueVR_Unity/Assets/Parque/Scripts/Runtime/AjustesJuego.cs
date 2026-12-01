using UnityEngine;

// Ajustes del jugador (QoL) guardados en el navegador: audio, controles, pantalla y tema de los menús.
public static class AjustesJuego
{
    public static float VolGeneral = 1f, VolEfectos = 1f, VolPasos = 1f;
    public static float Sensibilidad = 0.12f;
    public static bool InvertirY, CorrerAlternado, MostrarTeclas = true, Halos = true, TemaClaro;
    public static int FOV = 70;
    static bool cargado;

    public static void Cargar()
    {
        if (cargado) return; cargado = true;
        VolGeneral = PlayerPrefs.GetFloat("aj_vol_general", 1f);
        VolEfectos = PlayerPrefs.GetFloat("aj_vol_efectos", 1f);
        VolPasos = PlayerPrefs.GetFloat("aj_vol_pasos", 1f);
        Sensibilidad = PlayerPrefs.GetFloat("aj_sens", 0.12f);
        InvertirY = PlayerPrefs.GetInt("aj_invy", 0) == 1;
        CorrerAlternado = PlayerPrefs.GetInt("aj_correr_alt", 0) == 1;
        MostrarTeclas = PlayerPrefs.GetInt("aj_teclas", 1) == 1;
        Halos = PlayerPrefs.GetInt("aj_halos", 1) == 1;
        TemaClaro = PlayerPrefs.GetInt("aj_tema_claro", 0) == 1;
        FOV = PlayerPrefs.GetInt("aj_fov", 70);
        Aplicar();
    }

    public static void Guardar()
    {
        PlayerPrefs.SetFloat("aj_vol_general", VolGeneral); PlayerPrefs.SetFloat("aj_vol_efectos", VolEfectos); PlayerPrefs.SetFloat("aj_vol_pasos", VolPasos);
        PlayerPrefs.SetFloat("aj_sens", Sensibilidad); PlayerPrefs.SetInt("aj_invy", InvertirY ? 1 : 0); PlayerPrefs.SetInt("aj_correr_alt", CorrerAlternado ? 1 : 0);
        PlayerPrefs.SetInt("aj_teclas", MostrarTeclas ? 1 : 0); PlayerPrefs.SetInt("aj_halos", Halos ? 1 : 0); PlayerPrefs.SetInt("aj_tema_claro", TemaClaro ? 1 : 0);
        PlayerPrefs.SetInt("aj_fov", FOV); PlayerPrefs.Save();
        Aplicar();
    }

    public static void Aplicar()
    {
        AudioListener.volume = Mathf.Clamp01(VolGeneral);
        var cam = Camera.main;
        if (cam != null && !SimuladorPitch.EnCurso) cam.fieldOfView = FOV;
    }
}

// Colores de los menús según el tema (oscuro o claro). Fondo sólido; el texto se adapta.
public static class Tema
{
    public static bool Claro => AjustesJuego.TemaClaro;
    public static Color Fondo => Claro ? new Color(0.955f, 0.96f, 0.97f) : new Color(0.067f, 0.078f, 0.098f);
    public static Color Panel => Claro ? Color.white : new Color(0.10f, 0.115f, 0.14f);
    public static Color Barra => Claro ? new Color(0.89f, 0.90f, 0.92f) : new Color(0.045f, 0.055f, 0.07f);
    public static Color Boton => Claro ? new Color(0.93f, 0.94f, 0.95f) : new Color(0.15f, 0.17f, 0.21f);
    public static Color BotonHover => Claro ? new Color(1f, 0.93f, 0.84f) : new Color(0.24f, 0.21f, 0.17f);
    public static Color Texto => Claro ? new Color(0.07f, 0.09f, 0.13f) : new Color(0.92f, 0.93f, 0.95f);
    public static Color TextoSec => Claro ? new Color(0.30f, 0.34f, 0.40f) : new Color(0.62f, 0.66f, 0.72f);
    public static Color Linea => Claro ? new Color(0, 0, 0, 0.12f) : new Color(1, 1, 1, 0.12f);
    public static Color Acento => Claro ? new Color(0.85f, 0.45f, 0.05f) : new Color(0.96f, 0.62f, 0.18f);
    public static Color AcentoTexto => Claro ? Color.white : new Color(0.07f, 0.06f, 0.05f);
    public static string HexVerde => Claro ? "#15803D" : "#7CFC8A";
    public static string HexRojo => Claro ? "#B91C1C" : "#FF8A8A";
    public static string HexAzul => Claro ? "#1D4ED8" : "#9FD3FF";
    public static string HexAcento => Claro ? "#C2410C" : "#F59E2E";
    public static string HexSec => Claro ? "#6B7280" : "#999999";
    public static string HexAlerta => Claro ? "#DC2626" : "#FF5050";
}
