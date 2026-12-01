using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Niveles de calidad para que el parque corra en laptops de pocos recursos.
// Baja: resolución interna 70 %, sin sombras, sin pasto, distancia de dibujo corta, 30 FPS.
public static class OpcionesCalidad
{
    public enum Nivel { Baja = 0, Media = 1, Alta = 2 }
    public static Nivel Actual { get; private set; } = Nivel.Media;
    public static bool MostrarFPS;

    public static Nivel Recomendado()
    {
        string gpu = (SystemInfo.graphicsDeviceName ?? "").ToLowerInvariant();
        bool integrada = gpu.Contains("intel") || gpu.Contains("uhd") || gpu.Contains("hd graphics") || gpu.Contains("mali") || gpu.Contains("adreno") || gpu.Contains("swiftshader");
        if (Application.isMobilePlatform || integrada || SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 6000) return Nivel.Baja;
        return Nivel.Media;
    }

    public static void Cargar()
    {
        int v = PlayerPrefs.GetInt("calidad", -1);
        MostrarFPS = PlayerPrefs.GetInt("fps", 0) == 1;
        Aplicar(v < 0 ? Recomendado() : (Nivel)v, false);
    }

    public static void Aplicar(Nivel n, bool guardar = true)
    {
        Actual = n;
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        var cam = Camera.main;
        var sol = RenderSettings.sun;
        var pasto = GameObject.Find("V_Vegetacion-PASTO_BAJO_SIN_COLISION");
        float escala = n == Nivel.Baja ? 0.7f : n == Nivel.Media ? 0.85f : 1f;
        float sombras = n == Nivel.Baja ? 0f : n == Nivel.Media ? 45f : 80f;
        float lejos = n == Nivel.Baja ? 320f : n == Nivel.Media ? 520f : 900f;
        if (urp != null)
        {
            urp.renderScale = escala;
            urp.shadowDistance = sombras;
            urp.msaaSampleCount = 1;
        }
        if (sol != null) sol.shadows = n == Nivel.Baja ? LightShadows.None : n == Nivel.Media ? LightShadows.Hard : LightShadows.Soft;
        if (cam != null)
        {
            cam.farClipPlane = lejos;
            // árboles y plantas (capa 8): se dejan de dibujar a cierta distancia
            var dist = new float[32]; dist[8] = n == Nivel.Baja ? 75f : n == Nivel.Media ? 115f : 170f;
            cam.layerCullDistances = dist; cam.layerCullSpherical = true;
            var ad = cam.GetUniversalAdditionalCameraData();
            if (ad != null) ad.renderPostProcessing = n != Nivel.Baja;   // corrección de color solo en Media/Alta
        }
        RenderSettings.fogStartDistance = lejos * 0.35f; RenderSettings.fogEndDistance = lejos * 0.95f;
        if (pasto != null) foreach (var r in pasto.GetComponentsInChildren<Renderer>(true)) r.enabled = n != Nivel.Baja;
        QualitySettings.lodBias = n == Nivel.Baja ? 0.6f : 1f;
        Application.targetFrameRate = n == Nivel.Baja ? 30 : -1;
        if (guardar) { PlayerPrefs.SetInt("calidad", (int)n); PlayerPrefs.Save(); }
    }

    public static void AlternarFPS() { MostrarFPS = !MostrarFPS; PlayerPrefs.SetInt("fps", MostrarFPS ? 1 : 0); PlayerPrefs.Save(); }
}
