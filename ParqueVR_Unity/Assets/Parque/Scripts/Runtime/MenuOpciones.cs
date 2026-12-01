using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Menú de opciones con pestañas (estilo menú de videojuego): Gráficos · Pantalla · Audio · Controles · Juego.
// Fondo sólido con tema claro u oscuro; a la izquierda las opciones, a la derecha la explicación de la opción elegida.
// Q / E cambian de pestaña · ↑ ↓ eligen · ← → cambian el valor · T cambia el tema · Esc cierra.
public class MenuOpciones : MonoBehaviour
{
    public static MenuOpciones I;
    public static bool Abierto => I != null && I.raiz != null && I.raiz.activeSelf;
    public static int CerradoFrame = -1;

    class Fila
    {
        public string nombre, desc;
        public Func<string> valor;          // texto del valor (null = botón)
        public Func<float> fraccion;        // 0..1 para barras (null = lista)
        public Action<int> cambiar;         // -1 / +1
        public Action<float> fijar;         // barra: valor 0..1 al hacer clic o arrastrar
        public Action accion;               // botón
    }

    static readonly string[] Pestanas = { "GRÁFICOS", "PANTALLA", "AUDIO", "CONTROLES", "JUEGO" };
    int pestana, sel;
    GameObject raiz; Font fuente; Text tDetTitulo, tDetCuerpo;
    readonly List<GameObject> filasGO = new List<GameObject>();
    List<Fila> filas = new List<Fila>();

    public static void Abrir()
    {
        if (I == null) I = new GameObject("MenuOpciones").AddComponent<MenuOpciones>();
        I.AbrirMenu();
    }

    void Awake() { I = this; fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }

    void AbrirMenu()
    {
        sel = 0; Construir();
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }

    public void IrPestana(int p) { pestana = Mathf.Clamp(p, 0, Pestanas.Length - 1); sel = 0; Construir(); }

    public void Cerrar()
    {
        if (raiz != null) Destroy(raiz);
        raiz = null; CerradoFrame = Time.frameCount;
        AjustesJuego.Guardar();
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    // ---------------------------------------------------------------- filas por pestaña
    static string SiNo(bool b) => b ? "Sí" : "No";
    static float Paso(float v, int d, float paso, float min, float max) => Mathf.Clamp(Mathf.Round((v + d * paso) / paso) * paso, min, max);

    List<Fila> CrearFilas()
    {
        var l = new List<Fila>();
        switch (pestana)
        {
            case 0:
                l.Add(new Fila { nombre = "Calidad gráfica", desc = "Ajusta resolución interna, sombras, pasto y distancia de dibujo.\n\n<b>Baja</b>: para laptops sencillas (30 FPS).\n<b>Media</b>: equilibrada.\n<b>Alta</b>: sombras suaves y resolución completa.\n\nRecomendado para este equipo: <b>" + OpcionesCalidad.Recomendado() + "</b>",
                    valor = () => OpcionesCalidad.Actual.ToString(), cambiar = d => OpcionesCalidad.Aplicar((OpcionesCalidad.Nivel)(((int)OpcionesCalidad.Actual + d + 3) % 3)) });
                l.Add(new Fila { nombre = "Mostrar FPS", desc = "Muestra los cuadros por segundo en la esquina superior derecha. Útil para elegir la calidad.",
                    valor = () => SiNo(OpcionesCalidad.MostrarFPS), cambiar = d => OpcionesCalidad.AlternarFPS() });
                l.Add(new Fila { nombre = "Halo de objetos agarrables", desc = "Un brillo suave alrededor de los objetos que puedes tomar (libros, comida, herramientas, cables). Aparece al acercarte y se intensifica cuando los apuntas.",
                    valor = () => SiNo(AjustesJuego.Halos), cambiar = d => AjustesJuego.Halos = !AjustesJuego.Halos });
                break;
            case 1:
                l.Add(new Fila { nombre = "Pantalla completa", desc = "Activa o desactiva la pantalla completa del navegador. También puedes usar el botón de itch.io.",
                    valor = () => SiNo(Screen.fullScreen), cambiar = d => Screen.fullScreen = !Screen.fullScreen });
                l.Add(new Fila { nombre = "Campo de visión", desc = "Qué tan amplia es la vista (grados). Un valor alto muestra más a los lados; uno bajo se siente más cercano.",
                    valor = () => AjustesJuego.FOV + "°", fraccion = () => (AjustesJuego.FOV - 55) / 45f,
                    cambiar = d => AjustesJuego.FOV = Mathf.Clamp(AjustesJuego.FOV + d * 5, 55, 100), fijar = f => AjustesJuego.FOV = Mathf.RoundToInt(55 + f * 45) });
                l.Add(new Fila { nombre = "Vista", desc = "Primera persona (ves tus pies y lo que sostienes) o tercera persona (ves a tu personaje). Atajo: V.",
                    valor = () => CamaraPersona.TerceraPersona ? "Tercera persona" : "Primera persona", cambiar = d => { if (CamaraPersona.I != null) CamaraPersona.I.Alternar(); } });
                l.Add(new Fila { nombre = "Tema de los menús", desc = "Oscuro o claro. Se aplica a este menú y a la pantalla de las estaciones de pitch. Atajo: T dentro de los menús.",
                    valor = () => AjustesJuego.TemaClaro ? "Claro" : "Oscuro", cambiar = d => AjustesJuego.TemaClaro = !AjustesJuego.TemaClaro });
                l.Add(new Fila { nombre = "Indicaciones de teclas", desc = "La barra inferior con los controles principales (WASD, E, F, G...).",
                    valor = () => SiNo(AjustesJuego.MostrarTeclas), cambiar = d => AjustesJuego.MostrarTeclas = !AjustesJuego.MostrarTeclas });
                break;
            case 2:
                l.Add(Volumen("Volumen general", "Controla el volumen de todo el sonido del parque.", () => AjustesJuego.VolGeneral, v => AjustesJuego.VolGeneral = v));
                l.Add(Volumen("Efectos", "Comer, beber, tomar y soltar objetos, golpes, páginas de los libros.", () => AjustesJuego.VolEfectos, v => AjustesJuego.VolEfectos = v));
                l.Add(Volumen("Pisadas", "El sonido de tus pasos sobre piso duro o tierra.", () => AjustesJuego.VolPasos, v => AjustesJuego.VolPasos = v));
                break;
            case 3:
                l.Add(new Fila { nombre = "Sensibilidad del ratón", desc = "Qué tan rápido gira la cámara al mover el ratón.",
                    valor = () => Mathf.RoundToInt(AjustesJuego.Sensibilidad * 100).ToString(), fraccion = () => (AjustesJuego.Sensibilidad - 0.02f) / 0.38f,
                    cambiar = d => AjustesJuego.Sensibilidad = Paso(AjustesJuego.Sensibilidad, d, 0.01f, 0.02f, 0.4f), fijar = f => AjustesJuego.Sensibilidad = Mathf.Round((0.02f + f * 0.38f) * 100) / 100f });
                l.Add(new Fila { nombre = "Invertir eje Y", desc = "Mover el ratón hacia arriba mira hacia abajo (como en los simuladores de vuelo).",
                    valor = () => SiNo(AjustesJuego.InvertirY), cambiar = d => AjustesJuego.InvertirY = !AjustesJuego.InvertirY });
                l.Add(new Fila { nombre = "Correr", desc = "<b>Mantener</b>: corres mientras mantienes Shift.\n<b>Alternar</b>: presiona Shift una vez para correr y otra vez (o detente) para caminar.",
                    valor = () => AjustesJuego.CorrerAlternado ? "Alternar" : "Mantener", cambiar = d => AjustesJuego.CorrerAlternado = !AjustesJuego.CorrerAlternado });
                l.Add(new Fila { nombre = "Ver todos los controles", desc = "Lista completa de teclas: moverse, interactuar, sostener objetos, gestos, mapa y más.",
                    accion = () => { Cerrar(); UIParque.I?.AbrirAyuda(); } });
                break;
            case 4:
                l.Add(new Fila { nombre = "Personaje", desc = "Elige tu personaje. También desde el menú (TAB).",
                    valor = () => SkinsJugador.I != null ? SkinsJugador.I.NombreActual : "—",
                    cambiar = d => { var s = SkinsJugador.I; if (s != null && s.skins.Count > 0) s.Seleccionar((s.Actual + d + s.skins.Count) % s.skins.Count, false); } });
                l.Add(new Fila { nombre = "Hora del día", desc = "Automática (día, tarde y noche se alternan) o fija.",
                    valor = () => CicloDiaNoche.ModoActual == CicloDiaNoche.Modo.Automatico ? "Automática" : CicloDiaNoche.ModoActual.ToString(),
                    cambiar = d => CicloDiaNoche.Fijar((CicloDiaNoche.Modo)(((int)CicloDiaNoche.ModoActual + d + 4) % 4)) });
                l.Add(new Fila { nombre = "Desatascar", desc = "Si quedaste atrapado en un mueble o una pared, te devuelve al último lugar seguro donde estuviste.",
                    accion = () => { Cerrar(); FindAnyObjectByType<JugadorFPS>()?.Desatascar(); } });
                l.Add(new Fila { nombre = "Volver a la entrada", desc = "Te lleva al punto de inicio del parque.",
                    accion = () => { Cerrar(); FindAnyObjectByType<JugadorFPS>()?.VolverAlInicio(); } });
                l.Add(new Fila { nombre = "Restablecer opciones", desc = "Vuelve todos los ajustes de audio, controles y pantalla a sus valores por defecto.",
                    accion = () => { AjustesJuego.VolGeneral = AjustesJuego.VolEfectos = AjustesJuego.VolPasos = 1; AjustesJuego.Sensibilidad = 0.12f; AjustesJuego.InvertirY = AjustesJuego.CorrerAlternado = false;
                                     AjustesJuego.MostrarTeclas = AjustesJuego.Halos = true; AjustesJuego.FOV = 70; AjustesJuego.Guardar(); UIParque.I?.Toast("Opciones restablecidas", 1.5f); } });
                break;
        }
        return l;
    }

    static Fila Volumen(string n, string d, Func<float> get, Action<float> set) => new Fila
    {
        nombre = n, desc = d, valor = () => Mathf.RoundToInt(get() * 100).ToString(), fraccion = get,
        cambiar = k => set(Mathf.Clamp01(Mathf.Round((get() + k * 0.05f) * 20) / 20f)), fijar = f => set(Mathf.Round(f * 20) / 20f)
    };

    // ---------------------------------------------------------------- interfaz
    RectTransform R(string n, Transform p, Vector2 a0, Vector2 a1, Vector2 pos, Vector2 tam)
    {
        var rt = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); rt.SetParent(p, false);
        rt.anchorMin = a0; rt.anchorMax = a1; rt.anchoredPosition = pos; rt.sizeDelta = tam; return rt;
    }
    static void Off(RectTransform rt, float l, float r, float t, float b) { rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t); }
    static Image Img(RectTransform rt, Color c) { var i = rt.gameObject.AddComponent<Image>(); i.color = c; return i; }
    Text T(RectTransform rt, string s, int tam, TextAnchor al, Color c, FontStyle fs = FontStyle.Normal)
    {
        var t = rt.gameObject.AddComponent<Text>(); t.font = fuente; t.text = s; t.fontSize = tam; t.alignment = al; t.color = c; t.fontStyle = fs;
        t.supportRichText = true; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
    }
    Button Clic(RectTransform rt, Action a) { var b = rt.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => a()); var n = b.navigation; n.mode = Navigation.Mode.None; b.navigation = n; return b; }

    void Construir()
    {
        if (raiz != null) Destroy(raiz);
        filasGO.Clear();
        filas = CrearFilas();
        sel = Mathf.Clamp(sel, 0, Mathf.Max(0, filas.Count - 1));
        var cgo = new GameObject("CanvasOpciones", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform);
        var cv = cgo.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 40;
        var sc = cgo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
        raiz = cgo;
        var fondo = R("Fondo", cgo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Img(fondo, Tema.Fondo);

        // pestañas
        var barra = R("Pestanas", fondo, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -32), new Vector2(0, 64)); Img(barra, Tema.Barra);
        var tq = R("Q", barra, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-420, 0), new Vector2(30, 28)); Img(tq, Tema.Linea);
        T(R("t", tq, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "Q", 15, TextAnchor.MiddleCenter, Tema.Texto, FontStyle.Bold);
        var te = R("E", barra, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(420, 0), new Vector2(30, 28)); Img(te, Tema.Linea);
        T(R("t", te, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "E", 15, TextAnchor.MiddleCenter, Tema.Texto, FontStyle.Bold);
        for (int i = 0; i < Pestanas.Length; i++)
        {
            int ii = i;
            var p = R("Pestana", barra, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-300 + i * 150, 0), new Vector2(140, 50));
            Img(p, new Color(0, 0, 0, 0));
            T(R("t", p, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Pestanas[i], 17, TextAnchor.MiddleCenter, i == pestana ? Tema.Texto : Tema.TextoSec, i == pestana ? FontStyle.Bold : FontStyle.Normal);
            if (i == pestana) Img(R("Linea", p, new Vector2(.15f, 0), new Vector2(.85f, 0), new Vector2(0, 3), new Vector2(0, 3)), Tema.Acento);
            Clic(p, () => { pestana = ii; sel = 0; Construir(); });
        }

        // columna izquierda: opciones
        var izq = R("Izquierda", fondo, Vector2.zero, new Vector2(0.58f, 1), Vector2.zero, Vector2.zero); Off(izq, 40, 20, 90, 60);
        var tt = R("Titulo", izq, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -14), new Vector2(0, 28));
        T(tt, "Opciones de " + Pestanas[pestana].ToLowerInvariant(), 18, TextAnchor.MiddleLeft, Tema.Texto, FontStyle.Bold);
        Img(R("Linea", izq, new Vector2(0.34f, 1), new Vector2(1, 1), new Vector2(0, -14), new Vector2(0, 2)), Tema.Linea);
        for (int i = 0; i < filas.Count; i++) CrearFila(izq, i);

        // columna derecha: explicación
        var der = R("Derecha", fondo, new Vector2(0.58f, 0), Vector2.one, Vector2.zero, Vector2.zero); Off(der, 20, 40, 90, 60);
        Img(R("Separador", der, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(2, 0)), Tema.Linea);
        var dt = R("DetTitulo", der, new Vector2(0, 1), new Vector2(1, 1), new Vector2(10, -20), new Vector2(-40, 40));
        tDetTitulo = T(dt, "", 26, TextAnchor.MiddleLeft, Tema.Texto, FontStyle.Bold);
        var dc = R("DetCuerpo", der, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Off(dc, 30, 20, 60, 20);
        tDetCuerpo = T(dc, "", 18, TextAnchor.UpperLeft, Tema.TextoSec); tDetCuerpo.lineSpacing = 1.15f;

        // pie con atajos y botón cerrar
        var pie = R("Pie", fondo, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 26), new Vector2(0, 52)); Img(pie, Tema.Barra);
        var ph = R("Atajos", pie, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Off(ph, 30, 220, 0, 0);
        T(ph, "<b>↑ ↓</b> elegir    <b>← →</b> cambiar    <b>Q / E</b> pestañas    <b>T</b> tema " + (AjustesJuego.TemaClaro ? "oscuro" : "claro") + "    <b>Esc</b> cerrar", 16, TextAnchor.MiddleLeft, Tema.TextoSec);
        var bc = R("Cerrar", pie, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-110, 0), new Vector2(180, 38)); Img(bc, Tema.Acento);
        T(R("t", bc, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "Cerrar (Esc)", 17, TextAnchor.MiddleCenter, Tema.AcentoTexto, FontStyle.Bold);
        Clic(bc, Cerrar);

        Seleccionar(sel);
    }

    void CrearFila(RectTransform padre, int i)
    {
        var f = filas[i];
        var row = R("Fila", padre, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -60 - i * 64), new Vector2(0, 56));
        var img = Img(row, Tema.Panel);
        var barraSel = Img(R("Acento", row, new Vector2(0, 0), new Vector2(0, 1), new Vector2(2, 0), new Vector2(4, 0)), Tema.Acento);
        var bt = row.gameObject.AddComponent<BotonTema>();
        bt.fondo = img; bt.barra = barraSel; bt.normal = Tema.Panel; bt.resaltado = Tema.BotonHover; bt.descripcion = f.desc; bt.Pintar();
        int ii = i; bt.alResaltar = _ => { sel = ii; Detalle(); };
        var lab = R("Nombre", row, Vector2.zero, new Vector2(.45f, 1), Vector2.zero, Vector2.zero); Off(lab, 22, 0, 0, 0);
        T(lab, f.nombre, 18, TextAnchor.MiddleLeft, Tema.Texto);
        if (f.accion != null)
        {
            T(R("Ir", row, new Vector2(.6f, 0), Vector2.one, Vector2.zero, Vector2.zero), "Abrir  ►   ", 17, TextAnchor.MiddleRight, Tema.Acento, FontStyle.Bold);
            Clic(row, () => f.accion());
        }
        else
        {
            var menos = R("Menos", row, new Vector2(.45f, .5f), new Vector2(.45f, .5f), new Vector2(18, 0), new Vector2(34, 40));
            Img(menos, new Color(0, 0, 0, 0)); T(R("t", menos, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "◄", 18, TextAnchor.MiddleCenter, Tema.Texto);
            var mas = R("Mas", row, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-24, 0), new Vector2(34, 40));
            Img(mas, new Color(0, 0, 0, 0)); T(R("t", mas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "►", 18, TextAnchor.MiddleCenter, Tema.Texto);
            Clic(menos, () => Cambiar(ii, -1)); Clic(mas, () => Cambiar(ii, +1));
            if (f.fraccion != null)
            {
                var bar = R("Barra", row, new Vector2(.45f, .5f), new Vector2(1, .5f), Vector2.zero, new Vector2(0, 14)); Off(bar, 44, 110, 0, 0);
                bar.sizeDelta = new Vector2(bar.sizeDelta.x, 14); bar.anchoredPosition = new Vector2(bar.anchoredPosition.x, 0);
                Img(bar, Tema.Linea);
                var lleno = R("Lleno", bar, Vector2.zero, new Vector2(Mathf.Clamp01(f.fraccion()), 1), Vector2.zero, Vector2.zero); Off(lleno, 0, 0, 0, 0);
                Img(lleno, Tema.Texto);
                var val = R("Valor", row, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-72, 0), new Vector2(50, 40));
                T(val, f.valor(), 17, TextAnchor.MiddleRight, Tema.Texto);
                var trig = bar.gameObject.AddComponent<EventTrigger>();
                void Fijar(BaseEventData e)
                {
                    var pe = (PointerEventData)e;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(bar, pe.position, pe.pressEventCamera, out var lp))
                    { float fr = Mathf.Clamp01((lp.x - bar.rect.xMin) / bar.rect.width); f.fijar?.Invoke(fr); AjustesJuego.Aplicar(); Construir(); }
                }
                var e1 = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown }; e1.callback.AddListener(Fijar); trig.triggers.Add(e1);
            }
            else
            {
                var val = R("Valor", row, new Vector2(.45f, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero); Off(val, 44, 50, 0, 0);
                T(val, f.valor(), 18, TextAnchor.MiddleCenter, Tema.Texto, FontStyle.Bold);
            }
            Clic(row, () => Cambiar(ii, +1));
        }
        filasGO.Add(row.gameObject);
    }

    void Cambiar(int i, int d)
    {
        if (i < 0 || i >= filas.Count || filas[i].cambiar == null) return;
        sel = i; filas[i].cambiar(d); AjustesJuego.Aplicar(); Construir();
    }

    void Seleccionar(int i)
    {
        if (filasGO.Count == 0) { Detalle(); return; }
        sel = Mathf.Clamp(i, 0, filasGO.Count - 1);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(filasGO[sel]);
        Detalle();
    }

    void Detalle()
    {
        if (tDetTitulo == null || filas.Count == 0) return;
        var f = filas[Mathf.Clamp(sel, 0, filas.Count - 1)];
        tDetTitulo.text = f.nombre;
        tDetCuerpo.text = f.desc + (f.valor != null ? "\n\n<b>Valor actual:</b> " + f.valor() : "") +
                          (f.fraccion != null ? "\n\n<i>Pista: haz clic en la barra o usa ← → para ajustarla.</i>" : "");
    }

    void Update()
    {
        if (!Abierto) return;
        var kb = Keyboard.current; if (kb == null) return;
        if (Cursor.lockState == CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (kb.escapeKey.wasPressedThisFrame) { Cerrar(); return; }
        if (kb.qKey.wasPressedThisFrame) { pestana = (pestana + Pestanas.Length - 1) % Pestanas.Length; sel = 0; Construir(); }
        else if (kb.eKey.wasPressedThisFrame) { pestana = (pestana + 1) % Pestanas.Length; sel = 0; Construir(); }
        else if (kb.tKey.wasPressedThisFrame) { AjustesJuego.TemaClaro = !AjustesJuego.TemaClaro; AjustesJuego.Guardar(); Construir(); }
        else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Seleccionar((sel + 1) % Mathf.Max(1, filas.Count));
        else if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Seleccionar((sel - 1 + filas.Count) % Mathf.Max(1, filas.Count));
        else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Cambiar(sel, +1);
        else if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Cambiar(sel, -1);
        else if (kb.enterKey.wasPressedThisFrame && sel < filas.Count) { if (filas[sel].accion != null) filas[sel].accion(); else Cambiar(sel, +1); }
    }
}
