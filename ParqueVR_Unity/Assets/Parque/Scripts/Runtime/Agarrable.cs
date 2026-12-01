using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Objeto que se puede agarrar: libros, comida, herramientas, cables...
// - Se distingue de lo estático con colores algo más vivos y un halo suave que aparece al acercarse (≈10 m)
//   y se intensifica al apuntarlo.
// - enMundo: el original está colocado en el escenario; al tomarlo se oculta y reaparece después de un rato.
// - suelto: copia que el jugador soltó o lanzó (con física). Hay un máximo; los más antiguos se desvanecen.
public class Agarrable : MonoBehaviour
{
    public string nombre, tipo = "objeto", descripcion;
    public int libroId = -1;
    public bool enMundo = true, suelto, conservarOriginal;   // conservarOriginal: el original no se oculta (pila de libros)
    public float reaparecer = 60f;

    public static Material MatHalo;
    public static readonly List<Agarrable> Sueltos = new List<Agarrable>();
    public const int MaxSueltos = 12;
    public const string NombreHalo = "Halo_AG";

    readonly List<Renderer> halos = new List<Renderer>();
    MaterialPropertyBlock mpb;
    Interactuable inter;
    float fase, ultimoGolpe; bool desvaneciendo;
    static AudioClip sGolpe;

    void Start()
    {
        inter = GetComponent<Interactuable>();
        fase = Random.value * 6f;
        mpb = new MaterialPropertyBlock();
        CrearHalo(); Vivido();
        if (sGolpe == null) sGolpe = Resources.Load<AudioClip>("Audio/Efectos/soltar");
    }

    void CrearHalo()
    {
        if (MatHalo == null) return;
        foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || mf.name == NombreHalo) continue;
            var go = new GameObject(NombreHalo); go.layer = 2;
            go.transform.SetParent(mf.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mats = new Material[Mathf.Max(1, mf.sharedMesh.subMeshCount)];
            for (int i = 0; i < mats.Length; i++) mats[i] = MatHalo;
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            mr.enabled = false;
            halos.Add(mr);
        }
    }

    // colores un poco más saturados y luminosos que el resto del escenario
    void Vivido()
    {
        var p = new MaterialPropertyBlock();
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r.name == NombreHalo) continue;
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                if (ms[i] == null || !ms[i].HasProperty("_BaseColor")) continue;
                Color c = ms[i].GetColor("_BaseColor");
                Color.RGBToHSV(c, out float h, out float s, out float v);
                Color n = Color.HSVToRGB(h, Mathf.Clamp01(s * 1.25f), Mathf.Clamp01(v * 1.12f + 0.03f)); n.a = c.a;
                r.GetPropertyBlock(p, i); p.SetColor("_BaseColor", n); r.SetPropertyBlock(p, i);
            }
        }
    }

    void Update()
    {
        if (halos.Count == 0) return;
        var cam = Camera.main;
        float a = 0f;
        if (cam != null && AjustesJuego.Halos && !desvaneciendo)
        {
            float d = Vector3.Distance(cam.transform.position, transform.position);
            a = Mathf.Clamp01((10f - d) / 6f);
            float pulso = 0.78f + 0.22f * Mathf.Sin(Time.time * 2.2f + fase);
            bool apuntado = inter != null && GestorInteraccion.Apuntado == inter;
            a = apuntado ? 1f : a * pulso * 0.7f;
        }
        bool on = a > 0.02f;
        mpb.SetFloat("_Alfa", a * 0.75f);
        foreach (var h in halos)
        {
            if (h == null) continue;
            if (h.enabled != on) h.enabled = on;
            if (on) h.SetPropertyBlock(mpb);
        }
    }

    void OnCollisionEnter(Collision c)
    {
        if (!suelto || sGolpe == null) return;
        float v = c.relativeVelocity.magnitude;
        if (v < 1.2f || Time.time - ultimoGolpe < 0.15f) return;
        ultimoGolpe = Time.time;
        AudioSource.PlayClipAtPoint(sGolpe, transform.position, Mathf.Clamp01(v / 6f) * 0.8f * AjustesJuego.VolEfectos);
    }

    public static void Registrar(Agarrable a)
    {
        Sueltos.RemoveAll(x => x == null);
        Sueltos.Add(a);
        while (Sueltos.Count > MaxSueltos) { var v = Sueltos[0]; Sueltos.RemoveAt(0); if (v != null) v.Desvanecer(); }
    }

    public void Desvanecer() { if (!desvaneciendo && isActiveAndEnabled) StartCoroutine(CoDesvanecer()); else if (!desvaneciendo) Destroy(gameObject); }

    IEnumerator CoDesvanecer()
    {
        desvaneciendo = true;
        var inter2 = GetComponent<Interactuable>(); if (inter2 != null) Destroy(inter2);
        Vector3 s0 = transform.localScale;
        for (float t = 0; t < 0.6f; t += Time.deltaTime) { transform.localScale = s0 * (1f - t / 0.6f); yield return null; }
        Destroy(gameObject);
    }

    void OnDestroy() { Sueltos.Remove(this); }
}
