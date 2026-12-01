using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Carrusel de diapositivas en la pantalla de la Sala de Procesos Creativos:
// proyectos en proceso + últimas ideas dejadas a IDEA-bot. Cambia cada 8 s.
public class DiapositivasPantalla : MonoBehaviour
{
    public string nombrePantalla = "F_Procesos-Pantalla";
    public float segundos = 8f;
    Text titulo, cuerpo, pie; CanvasGroup grupo; int idx; float prox; List<string[]> slides = new List<string[]>();

    void Start()
    {
        var p = GameObject.Find(nombrePantalla);
        if (p == null || p.GetComponent<Renderer>() == null) { enabled = false; return; }
        var b = p.GetComponent<Renderer>().bounds;
        Vector3 n = b.size.x <= b.size.z ? Vector3.right : Vector3.forward;
        var centroSala = ContenidoParque.B2U(-128f, 1.5f, 3f);
        if (Vector3.Dot(centroSala - b.center, n) < 0) n = -n;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var go = new GameObject("CanvasDiapositivas", typeof(Canvas), typeof(CanvasGroup));
        go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        grupo = go.GetComponent<CanvasGroup>();
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(Mathf.Max(b.size.x, b.size.z) * 100f, b.size.y * 100f);
        rt.position = b.center + n * 0.12f; rt.rotation = Quaternion.LookRotation(-n, Vector3.up); rt.localScale = Vector3.one * 0.01f;
        var bg = new GameObject("Fondo", typeof(RectTransform), typeof(Image)); bg.transform.SetParent(go.transform, false);
        Estirar((RectTransform)bg.transform, 0, 0, 0, 0); bg.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.16f);
        var barra = new GameObject("Barra", typeof(RectTransform), typeof(Image)); barra.transform.SetParent(go.transform, false);
        var br = (RectTransform)barra.transform; br.anchorMin = new Vector2(0, 1); br.anchorMax = new Vector2(1, 1); br.sizeDelta = new Vector2(0, 14); br.anchoredPosition = new Vector2(0, -7);
        barra.GetComponent<Image>().color = new Color(0.96f, 0.62f, 0.18f);
        titulo = Txt(go.transform, font, 72, FontStyle.Bold, new Color(0.96f, 0.62f, 0.18f)); Estirar(titulo.rectTransform, 60, 60, 40, rt.sizeDelta.y * 0.68f);
        cuerpo = Txt(go.transform, font, 46, FontStyle.Normal, Color.white); Estirar(cuerpo.rectTransform, 60, 60, rt.sizeDelta.y * 0.3f, 70);
        pie = Txt(go.transform, font, 26, FontStyle.Italic, new Color(1, 1, 1, .6f)); Estirar(pie.rectTransform, 60, 60, rt.sizeDelta.y - 60, 10);
        Armar(); Mostrar();
    }

    static void Estirar(RectTransform r, float l, float d, float t, float b) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-d, -t); }
    static Text Txt(Transform p, Font f, int s, FontStyle st, Color c)
    {
        var g = new GameObject("Txt", typeof(RectTransform), typeof(Text)); g.transform.SetParent(p, false);
        var t = g.GetComponent<Text>(); t.font = f; t.fontSize = s; t.fontStyle = st; t.color = c; t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.alignment = TextAnchor.UpperLeft; return t;
    }

    void Armar()
    {
        slides.Clear();
        foreach (var d in ContenidoParque.Diapositivas) slides.Add(d);
        foreach (var p in ContenidoParque.ProyectosEnProceso) slides.Add(new[] { p[0], "<color=#9FD3FF>Estado: " + p[1] + "</color>\n\n" + p[2] });
        var ideas = Persistencia.Ideas();
        if (ideas.Count > 0)
        {
            string s = ""; for (int i = Mathf.Max(0, ideas.Count - 4); i < ideas.Count; i++) s += "• <b>" + ideas[i].proyecto + ":</b> " + ideas[i].idea + "\n";
            slides.Add(new[] { "Últimas ideas recibidas por IDEA-bot", s });
        }
    }

    void Mostrar()
    {
        if (slides == null || slides.Count == 0) return;
        var s = slides[idx % slides.Count];
        titulo.text = s[0]; cuerpo.text = s[1];
        pie.text = "Proyectos en proceso · Sala de Procesos Creativos · " + (idx % slides.Count + 1) + "/" + slides.Count;
        prox = Time.time + segundos;
    }

    void Update()
    {
        if (grupo == null || slides == null || slides.Count == 0) return;
        float r = prox - Time.time;
        grupo.alpha = r < 0.4f ? Mathf.Clamp01(r / 0.4f) : Mathf.Clamp01((segundos - r) / 0.4f);
        if (r <= 0) { idx++; if (idx % slides.Count == 0) Armar(); Mostrar(); }
    }
}
