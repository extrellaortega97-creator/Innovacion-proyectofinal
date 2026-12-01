using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Botón de menú arriba a la derecha (≡). Se abre con clic, TAB o C y despliega:
// mapa y teletransporte, personaje, gestos, vista, gráficos, audio, controles, pasaporte y ayuda.
// Al pasar el ratón sobre una opción aparece a su izquierda una pequeña explicación.
public class MenuRapido : MonoBehaviour
{
    public static MenuRapido I;
    public static bool Abierto => I != null && I.panel != null && I.panel.activeSelf;
    public static int CerradoFrame = -1;

    class Item { public string titulo, desc; public Action accion; public bool sub; }

    Font fuente; Canvas canvas; RectTransform boton, lista; GameObject panel, tip; Text tipTxt, tituloTxt;
    Image iconoFondo; float ultimoClicBoton;
    string seccion = "";

    void Awake() { I = this; fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }

    void Start() { Construir(); }

    RectTransform R(string n, Transform p, Vector2 a0, Vector2 a1, Vector2 pos, Vector2 tam)
    {
        var rt = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); rt.SetParent(p, false);
        rt.anchorMin = a0; rt.anchorMax = a1; rt.anchoredPosition = pos; rt.sizeDelta = tam; return rt;
    }
    Image Img(RectTransform rt, Color c) { var i = rt.gameObject.AddComponent<Image>(); i.color = c; return i; }
    Text T(RectTransform rt, string s, int tam, TextAnchor al, Color c, FontStyle fs = FontStyle.Normal)
    {
        var t = rt.gameObject.AddComponent<Text>(); t.font = fuente; t.text = s; t.fontSize = tam; t.alignment = al; t.color = c; t.fontStyle = fs;
        t.supportRichText = true; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false; return t;
    }

    void Construir()
    {
        var cgo = new GameObject("CanvasMenuRapido", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform);
        canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 15;
        var sc = cgo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;

        // botón ≡ (arriba a la derecha, debajo del reloj)
        boton = R("BotonMenu", cgo.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -92), new Vector2(52, 52));
        iconoFondo = Img(boton, new Color(0.07f, 0.08f, 0.11f, 0.78f));
        for (int k = 0; k < 3; k++) Img(R("Barra", boton, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 10 - k * 10), new Vector2(26, 4)), Color.white).raycastTarget = false;
        var bt = boton.gameObject.AddComponent<Button>(); bt.transition = Selectable.Transition.None;
        bt.onClick.AddListener(() => { ultimoClicBoton = Time.unscaledTime; Alternar(); });
        var et = boton.gameObject.AddComponent<EventTrigger>();
        void Hover(EventTriggerType t, Action a) { var e = new EventTrigger.Entry { eventID = t }; e.callback.AddListener(_ => a()); et.triggers.Add(e); }
        Hover(EventTriggerType.PointerEnter, () => { iconoFondo.color = new Color(0.96f, 0.62f, 0.18f, 0.95f); MostrarTip(boton, "<b>Menú</b>  (TAB o C)\nMapa, personaje, gestos y opciones"); });
        Hover(EventTriggerType.PointerExit, () => { iconoFondo.color = new Color(0.07f, 0.08f, 0.11f, 0.78f); OcultarTip(); });
        var et2 = R("Etiqueta", boton, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, -10), new Vector2(80, 16));
        T(et2, "TAB", 11, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.75f), FontStyle.Bold);

        // panel desplegable
        var pr = R("Panel", cgo.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-150, -140), new Vector2(270, 10));
        pr.pivot = new Vector2(0.5f, 1f);
        Img(pr, new Color(0.07f, 0.08f, 0.11f, 0.94f));
        Img(R("Acento", pr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -1.5f), new Vector2(0, 3)), new Color(0.96f, 0.62f, 0.18f));
        var tt = R("Titulo", pr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -20), new Vector2(-28, 30));
        tituloTxt = T(tt, "MENÚ", 15, TextAnchor.MiddleLeft, new Color(0.96f, 0.62f, 0.18f), FontStyle.Bold);
        lista = R("Lista", pr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -38), new Vector2(0, 0));
        lista.pivot = new Vector2(0.5f, 1f);
        panel = pr.gameObject; panel.SetActive(false);

        // explicación al pasar el ratón
        var tp = R("Tip", cgo.transform, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(250, 60));
        tp.pivot = new Vector2(1, 1);
        Img(tp, new Color(0.13f, 0.15f, 0.19f, 0.97f)).raycastTarget = false;
        var tx = R("Texto", tp, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); tx.offsetMin = new Vector2(10, 6); tx.offsetMax = new Vector2(-10, -6);
        tipTxt = T(tx, "", 13, TextAnchor.UpperLeft, new Color(0.9f, 0.92f, 0.95f));
        tip = tp.gameObject; tip.SetActive(false);
    }

    List<Item> Items()
    {
        var ui = UIParque.I; var l = new List<Item>();
        switch (seccion)
        {
            case "personaje":
                var s = SkinsJugador.I;
                if (s != null)
                    for (int i = 0; i < s.skins.Count; i++)
                    {
                        int ii = i;
                        l.Add(new Item { titulo = (i == s.Actual ? "● " : "    ") + s.nombres[i], desc = "Cambiar a este personaje.", accion = () => { s.Seleccionar(ii, true); } });
                    }
                break;
            case "gestos":
                string[] g = { "Saludar", "Bailar", "Aplaudir", "Hablar", "Puñetazo", "Gancho", "Espadazo", "Hechizo", "Voltereta", "Desmayo", "Asentir", "Negar", "Brazos cruzados", "Al teléfono", "Zombi", "Combo de espada" };
                for (int i = 0; i < g.Length; i++)
                {
                    int ii = i + 1;
                    l.Add(new Item { titulo = g[i] + (ii <= 10 ? "   <color=#8A93A3>[" + (ii % 10) + "]</color>" : ""), desc = ii <= 10 ? "Tu personaje hace este gesto. Atajo: tecla " + (ii % 10) + ". Se cancela al moverte." : "Tu personaje hace este gesto (solo desde el menú). Se cancela al moverte.",
                        accion = () => { Cerrar(); EmotesJugador.I?.Iniciar(ii); } });
                }
                break;
            default:
                l.Add(new Item { titulo = "Mapa y teletransporte", desc = "Viaja al instante a cualquier zona del parque. Atajo: M.", accion = () => { Cerrar(); ui?.AbrirMapa(); } });
                l.Add(new Item { titulo = "Personaje", sub = true, desc = "Elige con qué personaje recorres el parque (11 disponibles).", accion = () => { seccion = "personaje"; Pintar(); } });
                l.Add(new Item { titulo = "Gestos", sub = true, desc = "Saludar, bailar, aplaudir y gestos de lucha. Atajos: teclas 1 a 0.", accion = () => { seccion = "gestos"; Pintar(); } });
                l.Add(new Item { titulo = "Vista: " + (CamaraPersona.TerceraPersona ? "tercera persona" : "primera persona"), desc = "Cambia entre ver por los ojos del personaje o verlo desde atrás. Atajo: V.",
                    accion = () => { CamaraPersona.I?.Alternar(); Pintar(); } });
                l.Add(new Item { titulo = "Gráficos", desc = "Calidad, FPS, halos de objetos y pantalla completa.", accion = () => AbrirOpciones(0) });
                l.Add(new Item { titulo = "Audio", desc = "Volumen general, efectos y pisadas.", accion = () => AbrirOpciones(2) });
                l.Add(new Item { titulo = "Controles", desc = "Sensibilidad del ratón, invertir eje Y y forma de correr.", accion = () => AbrirOpciones(3) });
                l.Add(new Item { titulo = "Pasaporte de zonas", desc = "Las zonas del parque que ya visitaste.", accion = () => { Cerrar(); ui?.AbrirPasaporte(); } });
                l.Add(new Item { titulo = "Ayuda: todas las teclas", desc = "Lista completa de controles.", accion = () => { Cerrar(); ui?.AbrirAyuda(); } });
                l.Add(new Item { titulo = "¿Atascado? Desatascar", desc = "Te lleva a un lugar seguro cercano.", accion = () => { Cerrar(); FindAnyObjectByType<JugadorFPS>()?.Desatascar(); } });
                break;
        }
        return l;
    }

    void AbrirOpciones(int pestana) { Cerrar(); MenuOpciones.Abrir(); MenuOpciones.I?.IrPestana(pestana); }

    void Pintar()
    {
        foreach (Transform x in lista) Destroy(x.gameObject);
        OcultarTip();
        var items = Items();
        float y = 0;
        tituloTxt.text = seccion == "" ? "MENÚ" : seccion == "personaje" ? "PERSONAJE" : "GESTOS";
        if (seccion != "")
        {
            CrearFila(new Item { titulo = "◄  Volver", desc = "Volver al menú principal.", accion = () => { seccion = ""; Pintar(); } }, ref y, true);
        }
        foreach (var it in items) CrearFila(it, ref y, false);
        var pr = (RectTransform)panel.transform; pr.sizeDelta = new Vector2(270, 46 + y);
    }

    void CrearFila(Item it, ref float y, bool volver)
    {
        float h = 34;
        var row = R("Fila", lista, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -y - h / 2), new Vector2(-12, h));
        var img = Img(row, new Color(1, 1, 1, 0));
        var acento = Img(R("A", row, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1.5f, 0), new Vector2(3, 0)), new Color(0.96f, 0.62f, 0.18f)); acento.enabled = false;
        var t = R("T", row, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); t.offsetMin = new Vector2(14, 0); t.offsetMax = new Vector2(-24, 0);
        T(t, it.titulo, 15, TextAnchor.MiddleLeft, volver ? new Color(0.75f, 0.8f, 0.88f) : Color.white);
        if (it.sub) T(R("Flecha", row, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-14, 0), new Vector2(20, 0)), "►", 12, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
        var b = row.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = img;
        var accion = it.accion; b.onClick.AddListener(() => accion?.Invoke());
        var et = row.gameObject.AddComponent<EventTrigger>();
        var e1 = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        e1.callback.AddListener(_ => { img.color = new Color(1, 1, 1, 0.08f); acento.enabled = true; MostrarTip(row, it.desc); }); et.triggers.Add(e1);
        var e2 = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        e2.callback.AddListener(_ => { img.color = new Color(1, 1, 1, 0); acento.enabled = false; OcultarTip(); }); et.triggers.Add(e2);
        y += h + 2;
    }

    void MostrarTip(RectTransform junto, string texto)
    {
        if (string.IsNullOrEmpty(texto)) { OcultarTip(); return; }
        tip.SetActive(true); tipTxt.text = texto;
        var tr = (RectTransform)tip.transform;
        // a la izquierda del elemento, alineado con su borde superior
        Vector3[] c = new Vector3[4]; junto.GetWorldCorners(c);
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, new Vector2(c[1].x, c[1].y), null, out var lp);
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
        tr.anchoredPosition = lp + new Vector2(-8, 0);
        tipTxt.text = texto;
        tr.sizeDelta = new Vector2(250, Mathf.Max(40, tipTxt.preferredHeight + 14));
    }
    void OcultarTip() { if (tip != null) tip.SetActive(false); }

    public void Abrir()
    {
        if (panel == null) Construir();
        var ui = UIParque.I;
        if (ui != null && (ui.PanelAbierto || MenuOpciones.Abierto || LibroUI.Abierto || SimuladorPitch.EnCurso)) return;
        seccion = ""; panel.SetActive(true); Pintar();
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }

    public void Cerrar()
    {
        if (!Abierto) return;
        panel.SetActive(false); OcultarTip(); CerradoFrame = Time.frameCount;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    public void Alternar() { if (Abierto) Cerrar(); else Abrir(); }

    void Update()
    {
        if (boton != null)
        {
            var ui = UIParque.I;
            bool ocultar = SimuladorPitch.EnCurso || Cinematica.Activa || MenuOpciones.Abierto || LibroUI.Abierto;
            if (boton.gameObject.activeSelf == ocultar) boton.gameObject.SetActive(!ocultar);
        }
        var kb = Keyboard.current; if (kb == null) return;
        if (kb.tabKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame)
        {
            var ui = UIParque.I;
            if (Abierto) Cerrar();
            else if (ui == null || (!ui.Bloqueado || ui.PausaVisible)) { if (ui != null) ui.CerrarPausa(); Abrir(); }
        }
        else if (Abierto && kb.escapeKey.wasPressedThisFrame) Cerrar();
        if (Abierto)
        {
            if (Cursor.lockState == CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            // clic fuera del panel lo cierra
            var ms = Mouse.current;
            if (ms != null && ms.leftButton.wasPressedThisFrame && Time.unscaledTime - ultimoClicBoton > 0.05f)
            {
                var pr = (RectTransform)panel.transform; var p = ms.position.ReadValue();
                if (!RectTransformUtility.RectangleContainsScreenPoint(pr, p, null) && !RectTransformUtility.RectangleContainsScreenPoint(boton, p, null)) Cerrar();
            }
        }
    }
}
