using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Toda la interfaz se crea por código (no depende de prefabs ni de TextMeshPro).
public class UIParque : MonoBehaviour
{
    public static UIParque I;

    public bool PanelAbierto => (panel.activeSelf && !panelCerrando) || panelChat.activeSelf;
    public bool Bloqueado => PanelAbierto || intro.activeSelf || pausa.activeSelf || SimuladorPitch.EnCurso || Cinematica.Activa || LibroUI.Abierto || MenuOpciones.Abierto || MenuRapido.Abierto || GuiaStandUI.Abierto;

    Font fuente;
    Canvas canvas;
    GameObject panel, panelChat, intro, pausa, saludoGO, avisoGO, toastGO;
    Text fpsTxt, relojTxt; float fpsAcum; int fpsFrames; float desdeCierre;
    Text panelTitulo, panelCuerpo, avisoTxt, zonaTxt, toastTxt, saludoTxt;
    RectTransform panelBotones;
    float toastHasta;
    Action saludoAccion; string saludoClave; bool saludoPedido;
    // Prompt de interacción ([E] Interactuar) con fundido
    GameObject promptGO; CanvasGroup promptCG; RectTransform promptRT; Text promptTecla, promptAccion, promptTecla2, promptAccion2; GameObject[] promptSec;
    bool pPedido; string pAccion, pSec;
    public bool AvisoVisible => pPedido;
    // Fundido de paneles
    CanvasGroup panelCG, chatCG; bool panelCerrando; RectTransform panelRT;

    // Chat
    public Text chatLog; public InputField chatInput; public Text chatTitulo;
    public Action<string> alEnviarChat;

    static readonly Color cFondo = new Color(0.05f, 0.06f, 0.09f, 0.97f);
    static readonly Color cAcento = new Color(0.96f, 0.62f, 0.18f, 1f);   // naranja TECSUP
    static readonly Color cBoton = new Color(0.18f, 0.22f, 0.30f, 1f);

    void Awake()
    {
        I = this;
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(es);
        }
        var cgo = new GameObject("CanvasParque", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
        var sc = cgo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
        Construir();
    }

    // ------------------------------------------------------------ helpers
    RectTransform Rect(string n, Transform p, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 tam)
    {
        var go = new GameObject(n, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>(); rt.SetParent(p, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = tam; return rt;
    }
    Image Img(RectTransform rt, Color c) { var i = rt.gameObject.AddComponent<Image>(); i.color = c; return i; }
    Text Txt(Transform p, string s, int tam, TextAnchor al, Color? col = null)
    {
        var rt = Rect("Texto", p, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = fuente; t.text = s; t.fontSize = tam; t.alignment = al; t.color = col ?? Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.supportRichText = true;
        return t;
    }
    void Estirar(RectTransform rt, float l, float r, float t, float b) { rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t); }
    Button Boton(Transform p, string s, Action a, float w = 220, float h = 46)
    {
        var rt = Rect("Btn", p, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(w, h));
        var img = Img(rt, cBoton);
        var b = rt.gameObject.AddComponent<Button>();
        var cb = b.colors; cb.highlightedColor = new Color(1f, .85f, .6f); cb.pressedColor = cAcento; b.colors = cb;
        b.targetGraphic = img;
        var le = rt.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = h;
        var t = Txt(rt, s, 19, TextAnchor.MiddleCenter);
        b.onClick.AddListener(() => a?.Invoke());
        return b;
    }

    // ---------------------------------------------------------- construcción
    void Construir()
    {
        var raiz = canvas.transform;

        // Mira (punto central)
        var mira = Rect("Mira", raiz, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(8, 8));
        Img(mira, new Color(1, 1, 1, .85f));

        // Zona + pasaporte (arriba izquierda)
        var zr = Rect("Zona", raiz, new Vector2(0, 1), new Vector2(0, 1), new Vector2(170, -30), new Vector2(310, 42));
        Img(zr, new Color(0.05f, 0.06f, 0.08f, .55f));
        Img(Rect("Acento", zr, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1.5f, 0), new Vector2(3, 0)), new Color(0.35f, 0.75f, 0.95f, 1f));
        zonaTxt = Txt(zr, "", 15, TextAnchor.MiddleLeft); Estirar(zonaTxt.rectTransform, 12, 8, 3, 3);
        zonaCG = zr.gameObject.AddComponent<CanvasGroup>(); zonaCG.blocksRaycasts = false; zonaCG.alpha = 0;

        // Ayuda (abajo izquierda)
        var ar = Rect("Ayuda", raiz, new Vector2(0, 0), new Vector2(0, 0), new Vector2(370, 22), new Vector2(720, 30));
        var at = Txt(ar, "TAB menú · E interactuar / tomar · F usar · G soltar · Clic lanzar · 1-0 gestos", 15, TextAnchor.MiddleLeft, new Color(1, 1, 1, .8f));
        ayudaGO = ar.gameObject;
        at.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .7f);

        // Aviso de interacción minimalista: [E] Interactuar   [F] Info   (con fundido rápido)
        var av = Rect("Prompt", raiz, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -58), new Vector2(10, 34));
        var hl = av.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 7; hl.childAlignment = TextAnchor.MiddleCenter;
        hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
        hl.padding = new RectOffset(6, 12, 3, 3);
        av.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        Img(av, new Color(0, 0, 0, .32f));
        Text Insignia(string letra)
        {
            var kbx = Rect("Tecla", av, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(26, 26));
            Img(kbx, new Color(1, 1, 1, .95f));
            var le = kbx.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 26; le.preferredHeight = 26;
            var t = Txt(kbx, letra, 16, TextAnchor.MiddleCenter, new Color(.08f, .08f, .1f)); t.fontStyle = FontStyle.Bold; return t;
        }
        Text Etiqueta(string s0)
        {
            var t = Txt(av, s0, 16, TextAnchor.MiddleLeft); t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var le = t.gameObject.AddComponent<LayoutElement>(); le.minWidth = 20; return t;
        }
        promptTecla = Insignia("E"); promptAccion = Etiqueta("Interactuar");
        var sep = Rect("Sep", av, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(10, 10));
        var les = sep.gameObject.AddComponent<LayoutElement>(); les.preferredWidth = 10;
        promptTecla2 = Insignia("F"); promptAccion2 = Etiqueta("Info");
        promptSec = new[] { sep.gameObject, promptTecla2.transform.parent.gameObject, promptAccion2.gameObject };
        promptCG = av.gameObject.AddComponent<CanvasGroup>(); promptCG.alpha = 0; promptCG.blocksRaycasts = false; promptCG.interactable = false;
        promptRT = av; promptGO = av.gameObject; promptGO.SetActive(false);
        avisoGO = promptGO; avisoTxt = promptAccion;

        // Botón de saludo (NPC)
        var sb = Boton(raiz, "", () => ActivarSaludo(), 460, 56);
        var sr = (RectTransform)sb.transform; sr.anchorMin = sr.anchorMax = new Vector2(.5f, 0); sr.anchoredPosition = new Vector2(0, 100);
        sb.GetComponent<Image>().color = cAcento;
        saludoTxt = sb.GetComponentInChildren<Text>(); saludoTxt.color = Color.black; saludoTxt.fontSize = 22; saludoTxt.fontStyle = FontStyle.Bold;
        saludoGO = sb.gameObject; saludoGO.SetActive(false);

        // Toast (arriba centro)
        // Aviso breve (arriba a la izquierda, pequeño, se desvanece solo)
        var tr = Rect("Toast", raiz, new Vector2(0, 1), new Vector2(0, 1), new Vector2(200, -82), new Vector2(370, 34));
        Img(tr, new Color(0.07f, 0.08f, 0.11f, .80f));
        Img(Rect("Acento", tr, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1.5f, 0), new Vector2(3, 0)), new Color(0.96f, 0.62f, 0.18f, 1f));
        toastTxt = Txt(tr, "", 15, TextAnchor.MiddleLeft, new Color(0.95f, 0.96f, 0.97f)); Estirar(toastTxt.rectTransform, 12, 8, 2, 2);
        toastTxt.resizeTextForBestFit = true; toastTxt.resizeTextMinSize = 11; toastTxt.resizeTextMaxSize = 15;
        toastCG = tr.gameObject.AddComponent<CanvasGroup>(); toastCG.blocksRaycasts = false;
        toastGO = tr.gameObject; toastGO.SetActive(false);

        // Panel modal genérico
        var pr = Rect("Panel", raiz, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(640, 440));
        Img(pr, cFondo);
        var barra = Rect("Barra", pr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -3), new Vector2(0, 6)); Img(barra, cAcento);
        panelTitulo = Txt(pr, "", 24, TextAnchor.UpperLeft, cAcento); panelTitulo.fontStyle = FontStyle.Bold;
        Estirar(panelTitulo.rectTransform, 26, 60, 20, 370);
        panelCuerpo = Txt(pr, "", 18, TextAnchor.UpperLeft); Estirar(panelCuerpo.rectTransform, 28, 28, 76, 150);
        var cerrar = Boton(pr, "X", () => CerrarPanel(), 40, 40);
        var cr = (RectTransform)cerrar.transform; cr.anchorMin = cr.anchorMax = new Vector2(1, 1); cr.anchoredPosition = new Vector2(-30, -30);
        panelBotones = Rect("Botones", pr, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 75), new Vector2(-40, 130));
        panel = pr.gameObject; panelRT = pr; panelCG = panel.AddComponent<CanvasGroup>(); panel.SetActive(false);

        // Panel de chat (IDEA-bot)
        var ch = Rect("Chat", raiz, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(760, 560));
        Img(ch, cFondo);
        var b2 = Rect("Barra", ch, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -3), new Vector2(0, 6)); Img(b2, new Color(.3f, .8f, 1f));
        chatTitulo = Txt(ch, "IDEA-bot · Asistente de ideas", 26, TextAnchor.UpperLeft, new Color(.4f, .85f, 1f)); chatTitulo.fontStyle = FontStyle.Bold;
        Estirar(chatTitulo.rectTransform, 24, 60, 20, 500);
        var logBg = Rect("LogFondo", ch, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Estirar(logBg, 20, 20, 64, 90);
        Img(logBg, new Color(0, 0, 0, .35f));
        chatLog = Txt(logBg, "", 18, TextAnchor.LowerLeft); Estirar(chatLog.rectTransform, 12, 12, 8, 8);
        var inR = Rect("Entrada", ch, new Vector2(0, 0), new Vector2(1, 0), new Vector2(-70, 45), new Vector2(-180, 50));
        Img(inR, Color.white);
        chatInput = inR.gameObject.AddComponent<InputField>();
        var inTxt = Txt(inR, "", 19, TextAnchor.MiddleLeft, Color.black); Estirar(inTxt.rectTransform, 12, 12, 4, 4);
        inTxt.supportRichText = false;
        var ph = Txt(inR, "Escribe aquí y presiona Enter...", 19, TextAnchor.MiddleLeft, new Color(0, 0, 0, .45f)); Estirar(ph.rectTransform, 12, 12, 4, 4);
        ph.fontStyle = FontStyle.Italic;
        chatInput.textComponent = inTxt; chatInput.placeholder = ph; chatInput.lineType = InputField.LineType.SingleLine;
        chatInput.onSubmit.AddListener(_ => EnviarChat());
        var env = Boton(ch, "Enviar", () => EnviarChat(), 130, 50);
        var er = (RectTransform)env.transform; er.anchorMin = er.anchorMax = new Vector2(1, 0); er.anchoredPosition = new Vector2(-90, 45);
        env.GetComponent<Image>().color = new Color(.2f, .55f, .8f);
        var cc = Boton(ch, "X", () => CerrarPanel(), 40, 40);
        var ccr = (RectTransform)cc.transform; ccr.anchorMin = ccr.anchorMax = new Vector2(1, 1); ccr.anchoredPosition = new Vector2(-30, -30);
        panelChat = ch.gameObject; panelChat.SetActive(false); chatCG = panelChat.AddComponent<CanvasGroup>();

        // Pantalla de inicio
        var ir = Rect("Intro", raiz, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Img(ir, new Color(0.03f, 0.04f, 0.07f, .82f));
        var it = Txt(ir, "", 22, TextAnchor.MiddleCenter);
        it.text = "<size=46><b><color=#F59E2E>" + ContenidoParque.NombreParque + "</color></b></size>\n\n" +
                  "Recorre el campus, la Feria, el Centro de Innovación, la Sala de Pitch,\nla Sala de Procesos Creativos y la Cafetería.\n\n" +
                  "<b>WASD</b> mover · <b>Ratón</b> mirar · <b>Shift</b> correr · <b>Espacio</b> saltar\n" +
                  "<b>E</b> interactuar · <b>M</b> mapa · <b>P</b> pasaporte · <b>O</b> opciones de calidad · <b>Esc</b> menú\n\n" +
                  "<size=30><b>Haz clic para comenzar</b></size>";
        intro = ir.gameObject;

        // Menú de pausa (aparece al soltar el ratón con Esc)
        var pz = Rect("Pausa", raiz, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Img(pz, new Color(0.02f, 0.03f, 0.06f, .55f));
        var pt = Txt(pz, "<b>MENÚ</b>\n<size=18>Haz clic fuera de los botones para continuar</size>", 40, TextAnchor.UpperCenter);
        Estirar(pt.rectTransform, 0, 0, 120, 0);
        var pc = Rect("Botones", pz, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -40), new Vector2(320, 330));
        var pv = pc.gameObject.AddComponent<VerticalLayoutGroup>(); pv.spacing = 10; pv.childAlignment = TextAnchor.MiddleCenter; pv.childControlWidth = false; pv.childControlHeight = false;
        Boton(pc, "Continuar", () => Continuar(), 300, 50).GetComponent<Image>().color = cAcento;
        Boton(pc, "Mapa y teletransporte (M)", () => { pausa.SetActive(false); AbrirMapa(); }, 300, 46);
        Boton(pc, "Pasaporte (P)", () => { pausa.SetActive(false); AbrirPasaporte(); }, 300, 46);
        Boton(pc, "Opciones (O)", () => { pausa.SetActive(false); AbrirOpciones(); }, 300, 46);
        Boton(pc, "Controles (H)", () => { pausa.SetActive(false); AbrirAyuda(); }, 300, 46);
        pz.gameObject.AddComponent<Button>().onClick.AddListener(Continuar);
        pausa = pz.gameObject; pausa.SetActive(false);

        // Contador de FPS (opcional)
        var fr = Rect("FPS", raiz, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-70, -20), new Vector2(130, 30));
        fpsTxt = Txt(fr, "", 16, TextAnchor.MiddleRight, new Color(0.6f, 1f, 0.6f)); fpsTxt.gameObject.AddComponent<Outline>();
        var rr = Rect("Reloj", raiz, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-110, -48), new Vector2(210, 26));
        relojTxt = Txt(rr, "", 15, TextAnchor.MiddleRight, new Color(1, 1, 1, .9f)); relojTxt.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .7f);
        intro.AddComponent<Button>().onClick.AddListener(() =>
        {
            OcultarIntro();
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        });
    }

    void Start() { OpcionesCalidad.Cargar(); }

    void Continuar()
    {
        pausa.SetActive(false); OcultarIntro();
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    public void Reloj(string s) { if (relojTxt != null && relojTxt.text != s) relojTxt.text = s; }

    public void AbrirOpciones() { if (pausa != null) pausa.SetActive(false); MenuOpciones.Abrir(); }

    // ---------------------------------------------------------------- API
    void Update()
    {
        // FPS
        fpsAcum += Time.unscaledDeltaTime; fpsFrames++;
        if (fpsAcum >= 0.5f) { fpsTxt.text = OpcionesCalidad.MostrarFPS ? Mathf.RoundToInt(fpsFrames / fpsAcum) + " FPS" : ""; fpsAcum = 0; fpsFrames = 0; }
        // menú de pausa al soltar el ratón
        if (ayudaGO != null && ayudaGO.activeSelf != AjustesJuego.MostrarTeclas) ayudaGO.SetActive(AjustesJuego.MostrarTeclas);
        if (PanelAbierto || intro.activeSelf || SimuladorPitch.EnCurso || Cinematica.Activa || LibroUI.Abierto || MenuOpciones.Abierto || MenuRapido.Abierto || Time.frameCount - MenuRapido.CerradoFrame < 3 || Time.frameCount - MenuOpciones.CerradoFrame < 3 || Time.frameCount - LibroUI.CerradoFrame < 3 || GuiaStandUI.Abierto || Time.frameCount - GuiaStandUI.CerradoFrame < 3) { desdeCierre = 0; if (pausa.activeSelf) pausa.SetActive(false); }
        else
        {
            desdeCierre += Time.unscaledDeltaTime;
            if (!pausa.activeSelf && Cursor.lockState != CursorLockMode.Locked && desdeCierre > 0.4f) pausa.SetActive(true);
        }
        if (toastGO.activeSelf)
        {
            float resta = toastHasta - Time.unscaledTime;
            toastCG.alpha = Mathf.Clamp01(Mathf.Min(resta / 0.4f, (Time.unscaledTime - toastDesde) / 0.15f));
            if (resta <= 0) toastGO.SetActive(false);
        }
        if (zonaCG != null) { float rz = zonaHasta - Time.unscaledTime; zonaCG.alpha = Mathf.MoveTowards(zonaCG.alpha, rz > 0 ? 1f : 0f, Time.unscaledDeltaTime / 0.5f); }
        if (saludoGO.activeSelf) saludoGO.SetActive(false);
        ActualizarPrompt();
        ActualizarFundidos();
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame && PanelAbierto) CerrarPanel();
        else if (kb != null && kb.escapeKey.wasPressedThisFrame && !Bloqueado && Time.frameCount != LibroUI.CerradoFrame && Time.frameCount != MenuOpciones.CerradoFrame && Time.frameCount != MenuRapido.CerradoFrame && Time.frameCount != GuiaStandUI.CerradoFrame && Cursor.lockState == CursorLockMode.Locked)
        { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (PanelAbierto && Cursor.lockState == CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (!Bloqueado && Cursor.lockState != CursorLockMode.Locked) Cursor.visible = true;
    }

    public bool PausaVisible => pausa != null && pausa.activeSelf;
    public void CerrarPausa() { if (pausa != null) pausa.SetActive(false); }
    public void OcultarIntro() { if (intro.activeSelf) intro.SetActive(false); }

    // Compatibilidad: Aviso(texto) muestra [E] Interactuar
    public void Aviso(string s)
    {
        if (string.IsNullOrEmpty(s)) { pPedido = false; return; }
        Prompt("Interactuar", null);
    }
    // accion: una palabra para E (Interactuar, Sentarse, Hablar, Encender, Apagar...). secundaria: palabra para F o null
    public void Prompt(string accion, string secundaria)
    {
        pPedido = !string.IsNullOrEmpty(accion); pAccion = accion; pSec = secundaria;
    }
    void ActualizarPrompt()
    {
        string a = null, b = null;
        if (pPedido && !Bloqueado) { a = pAccion; b = pSec; }
        else if (saludoPedido && !Bloqueado) { a = "Hablar"; }
        bool on = a != null;
        if (on)
        {
            if (!promptGO.activeSelf) promptGO.SetActive(true);
            if (promptAccion.text != a) promptAccion.text = a;
            bool sec = !string.IsNullOrEmpty(b);
            if (sec && promptAccion2.text != b) promptAccion2.text = b;
            if (promptSec[0].activeSelf != sec) foreach (var g in promptSec) g.SetActive(sec);
        }
        promptCG.alpha = Mathf.MoveTowards(promptCG.alpha, on ? 1f : 0f, Time.unscaledDeltaTime / 0.12f);
        float k = 0.94f + 0.06f * promptCG.alpha; promptRT.localScale = new Vector3(k, k, 1);
        if (!on && promptCG.alpha <= 0.001f && promptGO.activeSelf) promptGO.SetActive(false);
    }
    void ActualizarFundidos()
    {
        float dt = Time.unscaledDeltaTime / 0.15f;
        if (panel.activeSelf)
        {
            panelCG.alpha = Mathf.MoveTowards(panelCG.alpha, panelCerrando ? 0f : 1f, dt);
            float k = 0.96f + 0.04f * panelCG.alpha; panelRT.localScale = new Vector3(k, k, 1);
            if (panelCerrando && panelCG.alpha <= 0.001f) { panel.SetActive(false); panelCerrando = false; }
        }
        if (panelChat.activeSelf && chatCG != null) chatCG.alpha = Mathf.MoveTowards(chatCG.alpha, 1f, dt);
    }

    // Indicación fija abajo al centro mientras se sostiene algo: "[E] Comer · [G] Soltar"
    Text manoTxt; GameObject manoGO, ayudaGO;
    public void Mano(string s)
    {
        if (manoGO == null)
        {
            if (string.IsNullOrEmpty(s)) return;
            var rt = Rect("Mano", canvas.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 52), new Vector2(560, 32));
            Img(rt, new Color(0.05f, 0.06f, 0.09f, 0.72f));
            manoTxt = Txt(rt, "", 19, TextAnchor.MiddleCenter, Color.white); manoTxt.supportRichText = true;
            manoGO = rt.gameObject;
        }
        bool on = !string.IsNullOrEmpty(s) && !Bloqueado;
        if (manoGO.activeSelf != on) manoGO.SetActive(on);
        if (on && manoTxt.text != s) manoTxt.text = s;
    }

    CanvasGroup toastCG, zonaCG; float toastDesde, zonaHasta;
    public void Toast(string s, float seg = 3f) { toastTxt.text = s; if (!toastGO.activeSelf) toastDesde = Time.unscaledTime; toastGO.SetActive(true); toastHasta = Time.unscaledTime + Mathf.Min(seg, 3.5f); }

    public void Zona(string nombre, int visitadas, int total)
    {
        zonaTxt.text = "<b>" + nombre + "</b>   <color=#9FB3C8><size=13>Pasaporte " + visitadas + "/" + total + "</size></color>";
        zonaHasta = Time.unscaledTime + 4f;
    }

    public void MostrarSaludo(string texto, Action accion)
    {
        saludoClave = texto; saludoAccion = accion;
        saludoTxt.text = "E — " + texto; saludoPedido = true;
    }
    public void OcultarSaludo(string texto) { if (saludoClave == texto) { saludoPedido = false; saludoAccion = null; } }
    public bool AvisoSaludo => saludoPedido;
    public void ActivarSaludo() { if (saludoPedido && !Bloqueado && !pPedido) saludoAccion?.Invoke(); }

    public void AbrirPanel(string titulo, string cuerpo, params (string, Action)[] botones)
    {
        panelChat.SetActive(false);
        panelTitulo.text = titulo; panelCuerpo.text = cuerpo;
        foreach (Transform c in panelBotones) Destroy(c.gameObject);
        var vieja = panelBotones.GetComponent<LayoutGroup>(); if (vieja) DestroyImmediate(vieja);
        bool muchos = botones.Length > 3;
        if (muchos)
        {
            var g = panelBotones.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(320, 40); g.spacing = new Vector2(12, 8); g.childAlignment = TextAnchor.LowerCenter;
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 2;
            panelBotones.sizeDelta = new Vector2(-40, 200); panelBotones.anchoredPosition = new Vector2(0, 115);
            Estirar(panelCuerpo.rectTransform, 28, 28, 76, 230);
        }
        else
        {
            var h = panelBotones.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 16; h.childAlignment = TextAnchor.MiddleCenter; h.childControlWidth = false; h.childControlHeight = false;
            h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            panelBotones.sizeDelta = new Vector2(-40, 60); panelBotones.anchoredPosition = new Vector2(0, 50);
            Estirar(panelCuerpo.rectTransform, 28, 28, 76, 100);
        }
        foreach (var (txt, acc) in botones) Boton(panelBotones, txt, acc, muchos ? 300 : 200, muchos ? 38 : 42);
        panelRT.sizeDelta = muchos ? new Vector2(720, 520) : new Vector2(640, 440);
        Estirar(panelTitulo.rectTransform, 26, 60, 20, panelRT.sizeDelta.y - 70);
        bool yaVisible = panel.activeSelf && !panelCerrando;
        panelCerrando = false; panel.SetActive(true);
        if (!yaVisible) panelCG.alpha = 0f;
        panelCG.interactable = true; panelCG.blocksRaycasts = true;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }

    public void ActualizarCuerpo(string cuerpo) { panelCuerpo.text = cuerpo; }

    public void AbrirChat(string titulo)
    {
        panel.SetActive(false); panelCerrando = false;
        chatTitulo.text = titulo;
        if (!panelChat.activeSelf && chatCG != null) chatCG.alpha = 0f;
        panelChat.SetActive(true);
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        chatInput.text = ""; chatInput.ActivateInputField();
    }

    void EnviarChat()
    {
        var s = chatInput.text.Trim();
        if (s.Length == 0) return;
        chatInput.text = "";
        alEnviarChat?.Invoke(s);
        chatInput.ActivateInputField();
    }

    public void CerrarPanel()
    {
        if (panel.activeSelf) { panelCerrando = true; panelCG.interactable = false; panelCG.blocksRaycasts = false; }
        panelChat.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        if (PitchPractica.I != null) PitchPractica.I.AlCerrar();
    }

    public void AbrirMapa()
    {
        var bs = new List<(string, Action)>();
        var j = FindAnyObjectByType<JugadorFPS>();
        foreach (var z in ContenidoParque.Zonas)
        {
            var zz = z;
            bs.Add((zz.nombre, () =>
            {
                Vector3 p = ContenidoParque.B2U(zz.tp.x, zz.tp.y, zz.tp.z);
                Vector3 m = ContenidoParque.B2U(zz.mira.x, zz.mira.y, 0) - p; m.y = 0;
                j.Teletransportar(p, Quaternion.LookRotation(m).eulerAngles.y);
                CerrarPanel();
                Toast("Teletransportado a: " + zz.nombre);
            }));
        }
        bs.Add(("Cerrar", () => CerrarPanel()));
        AbrirPanel("Mapa del parque", "Elige una zona para teletransportarte:", bs.ToArray());
    }

    public void AbrirPasaporte()
    {
        var v = Persistencia.ZonasVisitadas();
        var s = "Visita todas las zonas para completar tu pasaporte:\n\n";
        foreach (var z in ContenidoParque.Zonas)
            s += (v.Contains(z.id) ? "<color=#7CFC8A>[OK]</color> " : "<color=#888888>[--]</color> ") + "<b>" + z.nombre + "</b> — " + z.descripcion + "\n";
        s += "\nIdeas enviadas a IDEA-bot: " + Persistencia.Ideas().Count + " · Pedidos en cafetería: " + Persistencia.Entero("pedidos") +
             " · Mejor pitch: " + (Persistencia.Flotante("pitch_mejor", 0) > 0 ? FormatoTiempo(Persistencia.Flotante("pitch_mejor", 0)) : "—");
        var lg = Persistencia.Logros();
        s += "\nLogros: " + (lg.Count == 0 ? "—" : string.Join(", ", lg));
        AbrirPanel("Pasaporte del parque  (" + v.Count + "/" + ContenidoParque.Zonas.Length + ")", s, ("Cerrar", () => CerrarPanel()));
    }

    public void AbrirAyuda()
    {
        AbrirPanel("Controles",
            "<b>Moverse</b>: WASD / flechas · Ratón mirar · Shift correr · Espacio saltar\n" +
            "<b>E</b>: interactuar o tomar lo que apuntas (sentarse, hablar, comprar, libros, herramientas)\n" +
            "<b>Con algo en la mano</b>: F usar (leer, comer, beber, examinar) · G soltar · clic izquierdo lanzar\n" +
            "<b>Gestos</b>: 1 saludar · 2 bailar · 3 aplaudir · 4 hablar · 5 puñetazo · 6 gancho · 7 espadazo · 8 hechizo · 9 voltereta · 0 desmayo\n" +
            "<b>Menú</b>: TAB o C (o el botón ≡ arriba a la derecha) · <b>Vista</b>: V primera/tercera persona\n" +
            "<b>M</b> mapa y teletransporte · <b>P</b> pasaporte · <b>O</b> opciones (audio, controles, pantalla) · <b>Esc</b> menú\n\n" +
            "¿Atascado? Opciones → Juego → Desatascar.",
            ("Opciones", () => { CerrarPanel(); AbrirOpciones(); }), ("Cerrar", () => CerrarPanel()));
    }

    public static string FormatoTiempo(float s) => ((int)s / 60) + ":" + ((int)s % 60).ToString("00");
}
