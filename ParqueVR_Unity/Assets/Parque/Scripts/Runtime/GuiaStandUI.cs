using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Diálogo con el guía de un stand: opciones cortas (no es un chatbot) y un gráfico simple por cada tema.
// Teclas 1-7 eligen el tema · Esc / F cierran. Recuerda los temas vistos, la prueba rápida y sugiere el siguiente stand.
public class GuiaStandUI : MonoBehaviour
{
    public static GuiaStandUI I;
    public static bool Abierto => I != null && I.raiz != null && I.raiz.activeSelf;
    public static int CerradoFrame = -1;

    public NPCGuiaStand npc;
    ContenidoFeria.Guia g;
    GameObject raiz; Font fuente;
    RectTransform grafico; Text tHabla, tNombre;
    readonly List<Text> textosOpcion = new List<Text>();
    string textoCompleto = ""; float escribeDesde;
    // animaciones de los gráficos
    readonly List<Image> cajasFlujo = new List<Image>();
    readonly List<(RectTransform barra, float valor)> barras = new List<(RectTransform, float)>();
    float graficoDesde;
    int tema = -1;

    static readonly string[] Opciones = { "¿Qué es?", "¿Cómo funciona?", "¿Para qué sirve?", "Resultados", "Dato curioso", "Ponte a prueba", "Votar" };

    public static void Abrir(NPCGuiaStand n)
    {
        if (I == null) I = new GameObject("GuiaStandUI").AddComponent<GuiaStandUI>();
        I.AbrirCon(n);
    }

    void Awake() { I = this; fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }

    string Clave(string k) => "guia_" + g.stand + "_" + k;
    bool Visto(int t) => (Persistencia.Entero(Clave("temas")) & (1 << t)) != 0;
    void MarcarVisto(int t) { int v = Persistencia.Entero(Clave("temas")); if ((v & (1 << t)) == 0) Persistencia.SumarEntero(Clave("temas"), 1 << t); }

    void AbrirCon(NPCGuiaStand n)
    {
        npc = n; g = n.Guia; tema = -1;
        Construir();
        int visitas = Persistencia.Entero(Clave("visitas"));
        Persistencia.SumarEntero(Clave("visitas"));
        int vistos = 0; for (int i = 0; i < 6; i++) if (Visto(i)) vistos++;
        string s;
        if (visitas == 0) s = g.saludo;
        else if (vistos >= 6) s = "¡Hola de nuevo! Ya conoces todo nuestro proyecto. ¿Repasamos algo o pruebas la pregunta otra vez?";
        else s = "¡Volviste! Ya viste " + vistos + " de 6 temas. Te sugiero: <b>" + Opciones[SiguienteTema()] + "</b>";
        Decir(s);
        MostrarPortada();
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }

    int SiguienteTema() { for (int i = 0; i < 6; i++) if (!Visto(i)) return i; return 5; }

    public void Cerrar()
    {
        if (raiz != null) Destroy(raiz);
        raiz = null; CerradoFrame = Time.frameCount;
        if (npc != null) { npc.Callar(); npc.Gesto(1, 1.6f); }
        string sug = SugerirStand();
        if (UIParque.I != null) UIParque.I.Toast(sug != null ? g.npc + ": ¡Gracias por visitarnos! Te recomiendo el stand de " + sug + "." : g.npc + ": ¡Gracias por visitarnos!", 3.5f);
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    string SugerirStand()
    {
        foreach (var o in ContenidoFeria.Guias)
            if (o != g && Persistencia.Entero("guia_" + o.stand + "_visitas") == 0) return o.titulo;
        return null;
    }

    // ---------------------------------------------------------------- texto con efecto de escritura
    void Decir(string s)
    {
        textoCompleto = s; escribeDesde = Time.unscaledTime;
        int letras = System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "").Length;
        if (npc != null) npc.Hablar(letras / 45f + 0.4f);
    }

    static string Visible(string s, int n)
    {
        // corta el texto en n letras visibles sin romper las etiquetas <b>
        var sb = new System.Text.StringBuilder(); int c = 0; bool abierta = false;
        for (int i = 0; i < s.Length && c < n; i++)
        {
            if (s[i] == '<') { int f = s.IndexOf('>', i); if (f > i) { string tag = s.Substring(i, f - i + 1); sb.Append(tag); abierta = tag == "<b>"; i = f; continue; } }
            sb.Append(s[i]); c++;
        }
        if (abierta) sb.Append("</b>");
        return sb.ToString();
    }

    // ---------------------------------------------------------------- interfaz
    RectTransform R(string n, Transform p, Vector2 a0, Vector2 a1, Vector2 pos, Vector2 tam)
    {
        var rt = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); rt.SetParent(p, false);
        rt.anchorMin = a0; rt.anchorMax = a1; rt.anchoredPosition = pos; rt.sizeDelta = tam; return rt;
    }
    static RectTransform Lleno(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; return rt; }
    static Image Img(RectTransform rt, Color c) { var i = rt.gameObject.AddComponent<Image>(); i.color = c; return i; }
    Text T(RectTransform rt, string s, int tam, TextAnchor al, Color c, FontStyle fs = FontStyle.Normal)
    {
        var t = rt.gameObject.AddComponent<Text>(); t.font = fuente; t.text = s; t.fontSize = tam; t.alignment = al; t.color = c; t.fontStyle = fs;
        t.supportRichText = true; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
    }
    Text Hijo(RectTransform p, string s, int tam, TextAnchor al, Color c, FontStyle fs = FontStyle.Normal)
        => T(Lleno(R("t", p, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero)), s, tam, al, c, fs);
    Button Clic(RectTransform rt, Action a) { var b = rt.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => a()); var n = b.navigation; n.mode = Navigation.Mode.None; b.navigation = n; return b; }
    static Color Mezcla(Color a, Color b, float t) => Color.Lerp(a, b, t);

    void Construir()
    {
        if (raiz != null) Destroy(raiz);
        textosOpcion.Clear();
        var cgo = new GameObject("CanvasGuia", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform);
        var cv = cgo.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 38;
        var sc = cgo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
        raiz = cgo;

        // clic fuera del panel = cerrar
        var fuera = Lleno(R("Fuera", cgo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero)); Img(fuera, new Color(0, 0, 0, 0.18f)); Clic(fuera, Cerrar);

        var panel = R("Panel", cgo.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 186), new Vector2(1120, 344));
        Img(panel, Tema.Panel); panel.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;   // bloquea el clic de «fuera»
        Img(R("Franja", panel, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -2), new Vector2(0, 4)), g.color);

        // retrato: cuadro de color con la inicial
        var ret = R("Retrato", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(62, -60), new Vector2(84, 84)); Img(ret, g.color);
        Hijo(ret, g.npc.Substring(0, 1), 46, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        tNombre = T(R("Nombre", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(384, -36), new Vector2(520, 28)), "<b>" + g.npc + "</b>  ·  " + g.rol, 19, TextAnchor.MiddleLeft, Tema.Texto);
        T(R("Stand", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(384, -62), new Vector2(520, 24)), "Stand de " + g.titulo, 15, TextAnchor.MiddleLeft, g.color, FontStyle.Bold);
        var x = R("X", panel, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-26, -24), new Vector2(34, 30)); Img(x, Tema.Boton);
        Hijo(x, "Esc", 12, TextAnchor.MiddleCenter, Tema.TextoSec); Clic(x, Cerrar);

        // globo de diálogo
        var globo = R("Globo", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(300, -186), new Vector2(560, 160)); Img(globo, Tema.Fondo);
        tHabla = T(R("Texto", globo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "", 18, TextAnchor.UpperLeft, Tema.Texto);
        var rh = tHabla.rectTransform; rh.offsetMin = new Vector2(16, 12); rh.offsetMax = new Vector2(-16, -12);
        // pico del globo hacia el retrato
        var pico = R("Pico", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(62, -114), new Vector2(14, 14)); Img(pico, Tema.Fondo); pico.localRotation = Quaternion.Euler(0, 0, 45);

        // área del gráfico
        grafico = R("Grafico", panel, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-262, -170), new Vector2(500, 236)); Img(grafico, Tema.Fondo);

        // opciones
        float ancho = 1120f - 40f, w = (ancho - 6 * 8) / 7f;
        for (int i = 0; i < Opciones.Length; i++)
        {
            int ii = i;
            var b = R("Op" + i, panel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(20 + w / 2 + i * (w + 8), 34), new Vector2(w, 44));
            var img = Img(b, Tema.Boton);
            var barra = Img(R("Acento", b, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1.5f), new Vector2(0, 3)), g.color);
            var bt = b.gameObject.AddComponent<BotonTema>(); bt.fondo = img; bt.barra = barra; bt.normal = Tema.Boton; bt.resaltado = Tema.BotonHover; bt.Pintar();
            textosOpcion.Add(Hijo(b, "", 14, TextAnchor.MiddleCenter, Tema.Texto));
            Clic(b, () => Elegir(ii));
        }
        PintarOpciones();
    }

    void PintarOpciones()
    {
        for (int i = 0; i < textosOpcion.Count; i++)
        {
            bool visto = i < 6 && Visto(i);
            string marca = visto ? "  <color=" + Tema.HexVerde + ">●</color>" : "";
            textosOpcion[i].text = "<color=" + Tema.HexSec + ">" + (i + 1) + "</color>  " + (i == tema ? "<b>" + Opciones[i] + "</b>" : Opciones[i]) + marca;
        }
    }

    void LimpiarGrafico()
    {
        for (int i = grafico.childCount - 1; i >= 0; i--) Destroy(grafico.GetChild(i).gameObject);
        cajasFlujo.Clear(); barras.Clear(); graficoDesde = Time.unscaledTime;
    }

    RectTransform Caja(RectTransform p, Vector2 pos, Vector2 tam, Color c) { var r = R("c", p, new Vector2(0, 1), new Vector2(0, 1), pos, tam); Img(r, c); return r; }
    Text Etiqueta(RectTransform p, Vector2 pos, Vector2 tam, string s, int t, TextAnchor al, Color c, FontStyle fs = FontStyle.Normal)
        => T(R("e", p, new Vector2(0, 1), new Vector2(0, 1), pos, tam), s, t, al, c, fs);

    void MostrarPortada()
    {
        LimpiarGrafico();
        var ic = Caja(grafico, new Vector2(250, -96), new Vector2(130, 130), g.color);
        Hijo(ic, g.icono, 44, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        Etiqueta(grafico, new Vector2(250, -188), new Vector2(460, 26), g.titulo, 19, TextAnchor.MiddleCenter, Tema.Texto, FontStyle.Bold);
        Etiqueta(grafico, new Vector2(250, -214), new Vector2(460, 22), "Elige un tema con el ratón o las teclas 1-7", 13, TextAnchor.MiddleCenter, Tema.TextoSec);
    }

    public void Elegir(int t)
    {
        tema = t;
        if (t < 6) MarcarVisto(t);
        LimpiarGrafico();
        switch (t)
        {
            case 0: // ¿Qué es? — icono grande + palabras clave
                {
                    Decir(g.queEs);
                    var ic = Caja(grafico, new Vector2(100, -118), new Vector2(150, 150), g.color);
                    Hijo(ic, g.icono, 48, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
                    Etiqueta(grafico, new Vector2(345, -36), new Vector2(260, 22), "PALABRAS CLAVE", 12, TextAnchor.MiddleLeft, Tema.TextoSec, FontStyle.Bold);
                    for (int i = 0; i < 3; i++)
                    {
                        var ch = Caja(grafico, new Vector2(345, -80 - i * 52), new Vector2(250, 40), Mezcla(Tema.Panel, g.color, 0.22f));
                        Img(R("b", ch, new Vector2(0, 0), new Vector2(0, 1), new Vector2(3, 0), new Vector2(6, 0)), g.color);
                        Hijo(ch, g.claves[i], 17, TextAnchor.MiddleCenter, Tema.Texto, FontStyle.Bold);
                    }
                    break;
                }
            case 1: // ¿Cómo funciona? — diagrama de flujo de 4 pasos con resaltado que avanza
                {
                    Decir(g.comoFunciona);
                    Etiqueta(grafico, new Vector2(250, -24), new Vector2(470, 22), "CÓMO FUNCIONA", 12, TextAnchor.MiddleCenter, Tema.TextoSec, FontStyle.Bold);
                    for (int i = 0; i < 4; i++)
                    {
                        float cx = 64 + i * 124;
                        var c = Caja(grafico, new Vector2(cx, -112), new Vector2(104, 74), Mezcla(Tema.Panel, g.color, 0.18f));
                        cajasFlujo.Add(c.GetComponent<Image>());
                        var n = Caja(c, new Vector2(16, -14), new Vector2(24, 24), g.color); n.anchorMin = n.anchorMax = new Vector2(0, 1);
                        Hijo(n, (i + 1).ToString(), 14, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
                        var te = T(R("t", c, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), g.flujo[i], 14, TextAnchor.MiddleCenter, Tema.Texto, FontStyle.Bold);
                        te.rectTransform.offsetMin = new Vector2(6, 4); te.rectTransform.offsetMax = new Vector2(-6, -22);
                        if (i < 3) Etiqueta(grafico, new Vector2(cx + 62, -112), new Vector2(22, 30), "›", 30, TextAnchor.MiddleCenter, g.color, FontStyle.Bold);
                    }
                    Etiqueta(grafico, new Vector2(250, -196), new Vector2(470, 40), "Los datos viajan de izquierda a derecha, paso a paso.", 13, TextAnchor.MiddleCenter, Tema.TextoSec);
                    break;
                }
            case 2: // ¿Para qué sirve? — tres tarjetas
                {
                    Decir("Este proyecto se puede usar en: <b>" + g.usos[0] + "</b>, <b>" + g.usos[1] + "</b> y <b>" + g.usos[2] + "</b>. ¿Te imaginas otro uso?");
                    for (int i = 0; i < 3; i++)
                    {
                        var c = Caja(grafico, new Vector2(250, -44 - i * 70), new Vector2(460, 58), Mezcla(Tema.Panel, g.color, 0.14f));
                        var ic = Caja(c, new Vector2(30, -29), new Vector2(42, 42), g.color); ic.anchorMin = ic.anchorMax = new Vector2(0, 1);
                        Hijo(ic, ((char)('A' + i)).ToString(), 20, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
                        var t1 = T(R("t1", c, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "<b>" + g.usos[i] + "</b>\n<color=" + Tema.HexSec + ">" + g.usosDesc[i] + "</color>", 15, TextAnchor.MiddleLeft, Tema.Texto);
                        t1.rectTransform.offsetMin = new Vector2(64, 4); t1.rectTransform.offsetMax = new Vector2(-10, -4);
                    }
                    break;
                }
            case 3: // Resultados — barras que crecen
                {
                    Decir(g.datosTexto);
                    Etiqueta(grafico, new Vector2(250, -24), new Vector2(470, 22), "RESULTADOS DEL PROTOTIPO", 12, TextAnchor.MiddleCenter, Tema.TextoSec, FontStyle.Bold);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = -66 - i * 50;
                        Etiqueta(grafico, new Vector2(90, y), new Vector2(160, 30), g.datosNombre[i], 14, TextAnchor.MiddleRight, Tema.Texto);
                        var fondo = Caja(grafico, new Vector2(320, y), new Vector2(260, 22), Tema.Linea);
                        var b = R("v", fondo, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(0, 0)); b.pivot = new Vector2(0, .5f); Img(b, g.color);
                        barras.Add((b, g.datosValor[i] / 100f));
                        Etiqueta(grafico, new Vector2(476, y), new Vector2(50, 30), g.datosValor[i] + " %", 14, TextAnchor.MiddleLeft, Tema.Texto, FontStyle.Bold);
                    }
                    Etiqueta(grafico, new Vector2(250, -214), new Vector2(470, 22), "Valores referenciales de las pruebas del prototipo", 12, TextAnchor.MiddleCenter, Tema.TextoSec, FontStyle.Italic);
                    break;
                }
            case 4: // Dato curioso
                {
                    Decir(g.curioso);
                    var c = Caja(grafico, new Vector2(250, -100), new Vector2(120, 120), g.color);
                    Hijo(c, "!", 72, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
                    c.localRotation = Quaternion.Euler(0, 0, 8);
                    Etiqueta(grafico, new Vector2(250, -196), new Vector2(460, 26), "¿Sabías que…?", 20, TextAnchor.MiddleCenter, Tema.Texto, FontStyle.Bold);
                    break;
                }
            case 5: // Ponte a prueba
                {
                    bool yaAcerto = Persistencia.Entero(Clave("quiz")) > 0;
                    Decir((yaAcerto ? "Ya la acertaste antes, ¿otra vez? " : "A ver si prestaste atención… ") + "<b>" + g.pregunta + "</b>");
                    Etiqueta(grafico, new Vector2(250, -22), new Vector2(470, 22), "PONTE A PRUEBA", 12, TextAnchor.MiddleCenter, Tema.TextoSec, FontStyle.Bold);
                    var imgs = new List<Image>();
                    for (int i = 0; i < 3; i++)
                    {
                        int ii = i;
                        var r = Caja(grafico, new Vector2(250, -70 - i * 58), new Vector2(460, 48), Tema.Boton);
                        var img = r.GetComponent<Image>(); imgs.Add(img);
                        var tt = T(R("t", r, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "<b>" + (char)('A' + i) + ")</b>  " + g.respuestas[i], 15, TextAnchor.MiddleLeft, Tema.Texto);
                        tt.rectTransform.offsetMin = new Vector2(14, 2); tt.rectTransform.offsetMax = new Vector2(-10, -2);
                        Clic(r, () => Responder(ii, imgs));
                    }
                    break;
                }
            case 6: // Votar
                {
                    string clave = "voto_stand#G_Feria-Stand_" + g.stand;
                    Persistencia.SumarEntero(clave);
                    int votos = Persistencia.Entero(clave);
                    Decir("¡Muchas gracias por tu voto! Nos ayuda a seguir mejorando el proyecto.");
                    if (npc != null) npc.Gesto(3, 2.2f);
                    var c = Caja(grafico, new Vector2(250, -96), new Vector2(150, 110), g.color);
                    Hijo(c, votos.ToString(), 56, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
                    Etiqueta(grafico, new Vector2(250, -176), new Vector2(460, 24), votos == 1 ? "voto tuyo para este stand" : "votos tuyos para este stand", 15, TextAnchor.MiddleCenter, Tema.Texto);
                    Etiqueta(grafico, new Vector2(250, -204), new Vector2(460, 22), "Puedes votar por todos los stands que te gusten", 12, TextAnchor.MiddleCenter, Tema.TextoSec);
                    break;
                }
        }
        PintarOpciones();
        // después de ver los 6 temas, el guía lo reconoce una sola vez
        int vistos = 0; for (int i = 0; i < 6; i++) if (Visto(i)) vistos++;
        if (vistos == 6 && Persistencia.Entero(Clave("completo")) == 0)
        {
            Persistencia.SumarEntero(Clave("completo"));
            UIParque.I?.Toast("Conociste todo el stand de " + g.titulo, 2.5f);
        }
    }

    public void ResponderPrueba(int i)
    {
        var imgs = new List<Image>();
        foreach (var b in grafico.GetComponentsInChildren<Button>()) imgs.Add(b.GetComponent<Image>());
        if (imgs.Count == 3) Responder(i, imgs);
    }

    void Responder(int i, List<Image> imgs)
    {
        bool ok = i == g.correcta;
        for (int k = 0; k < imgs.Count; k++)
        {
            if (k == g.correcta) imgs[k].color = new Color(0.13f, 0.62f, 0.32f, 0.85f);
            else if (k == i) imgs[k].color = new Color(0.80f, 0.20f, 0.20f, 0.85f);
            var b = imgs[k].GetComponent<Button>(); if (b) b.interactable = false;
        }
        if (ok)
        {
            Decir("<b>¡Correcto!</b> " + g.explicacion);
            if (npc != null) npc.Gesto(11, 2.0f);
            if (Persistencia.Entero(Clave("quiz")) == 0)
            {
                Persistencia.SumarEntero(Clave("quiz"));
                int aciertos = 0; foreach (var o in ContenidoFeria.Guias) if (Persistencia.Entero("guia_" + o.stand + "_quiz") > 0) aciertos++;
                if (aciertos == ContenidoFeria.Guias.Length) { Persistencia.MarcarLogro("Experto de la Feria"); UIParque.I?.Toast("Logro: Experto de la Feria (6 de 6 preguntas)", 3.5f); }
                else UIParque.I?.Toast("Preguntas de la feria acertadas: " + aciertos + " de " + ContenidoFeria.Guias.Length, 2.5f);
            }
        }
        else
        {
            Decir("Casi… la respuesta es <b>" + (char)('A' + g.correcta) + "</b>. " + g.explicacion);
            if (npc != null) npc.Gesto(12, 1.8f);
        }
    }

    void Update()
    {
        if (!Abierto) return;
        if (Cursor.lockState == CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        // efecto de escritura
        int n = Mathf.FloorToInt((Time.unscaledTime - escribeDesde) * 45f);
        tHabla.text = Visible(textoCompleto, n);
        // animaciones del gráfico
        float tg = Time.unscaledTime - graficoDesde;
        for (int i = 0; i < cajasFlujo.Count; i++)
        {
            float paso = Mathf.Repeat(tg * 1.2f, cajasFlujo.Count + 1);
            bool act = Mathf.FloorToInt(paso) == i;
            cajasFlujo[i].color = Mezcla(Tema.Panel, g.color, act ? 0.55f : 0.18f);
        }
        foreach (var (b, v) in barras)
        {
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(tg / 0.9f));
            var p = b.parent as RectTransform; b.sizeDelta = new Vector2(p.rect.width * v * k, 0);
        }
        var kb = Keyboard.current; if (kb == null) return;
        if (kb.escapeKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame) { Cerrar(); return; }
        Key[] teclas = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7 };
        Key[] tnum = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7 };
        for (int i = 0; i < teclas.Length; i++) if (kb[teclas[i]].wasPressedThisFrame || kb[tnum[i]].wasPressedThisFrame) { Elegir(i); break; }
        // en la prueba: A, B, C también responden
        if (tema == 5 && grafico.childCount > 1)
        {
            int r = kb.aKey.wasPressedThisFrame ? 0 : kb.bKey.wasPressedThisFrame ? 1 : kb.cKey.wasPressedThisFrame ? 2 : -1;
            if (r >= 0)
            {
                var bs = grafico.GetComponentsInChildren<Button>();
                if (r < bs.Length && bs[r].interactable) bs[r].onClick.Invoke();
            }
        }
    }
}
