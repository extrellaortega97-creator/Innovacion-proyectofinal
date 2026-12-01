// Simulador de pitch en las estaciones de la Sala de Pitch y Proyectos.
// Flujo: Menú → Elegir caso y jurado → Briefing (90 s) → Armado (60 s) → Presentación (3:00)
//        → Ronda de objeciones → Deliberación → Resultados → Feedback.
// Evaluación local y determinista con 8 criterios (ver ContenidoPitch). Sin IA.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Parque.Pitch;
using Version = Parque.Pitch.Version;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SimuladorPitch : MonoBehaviour
{
    public static SimuladorPitch I;
    public static bool EnCurso => I != null && I.activo;

    enum Fase { Ninguna, Menu, ElegirCaso, Briefing, Armado, Presentacion, Preguntas, Deliberacion, Resultados, Feedback, Historial }
    Fase fase = Fase.Ninguna;
    bool activo, pausado, transicion;

    // --- estación y cámara
    class Estacion { public Transform raiz, pantalla; public Vector3 centro, normal; public Text texto; public string nombre; }
    readonly List<Estacion> estaciones = new List<Estacion>();
    Estacion estActual;
    JugadorFPS jugador; Camera cam; Vector3 camLocalPos; Quaternion camLocalRot; float camFov;

    // --- partida
    Caso caso; Jurado jurado = Jurado.Exigente; int semilla; System.Random rnd;
    List<string> orden = new List<string>(); List<string> bloquesBarajados = new List<string>();
    int idxBloque; float tFase, tPitch, tLimitePitch; List<Objecion> objs = new List<Objecion>(); int idxObj; bool enRepregunta;
    string cartaElegida = ""; string ganchoEscrito = "";
    Version[] versionesMostradas; Respuesta[] respuestasMostradas;

    class Evento { public string c, motivo, momento; public float g, p; }
    readonly List<Evento> eventos = new List<Evento>();
    float puntajeFinal; Dictionary<string, float> rPorCriterio = new Dictionary<string, float>();

    // --- UI
    Font fuente; Canvas canvas; GameObject raizUI, panelPausa, banner, notaGO;
    Text titulo, reloj, cuerpo, notaTxt, bannerTxt, pasosTxt, detTitulo, detTexto; RectTransform opciones, cartas, pie, barras;
    InputField entrada; float notaHasta, bannerHasta;
    static Color cFondo => Tema.Fondo; static Color cAcento => Tema.Acento; static Color cBoton => Tema.Boton;
    static Color cCarta => Tema.Claro ? new Color(0.80f, 0.89f, 0.97f) : new Color(0.12f, 0.33f, 0.45f);

    void Awake() { I = this; fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); AjustesJuego.Cargar(); ConstruirUI(); }

    public Vector3 CentroEstacion(Transform t) { var e = EstacionDe(t); return e != null ? e.centro : t.position + t.forward; }

    void Start()
    {
        jugador = FindAnyObjectByType<JugadorFPS>();
        cam = jugador.GetComponentInChildren<Camera>();
        BuscarEstaciones();
#if UNITY_EDITOR
        var flag = System.IO.Path.Combine(Application.dataPath, "..", "Automation", "prueba.flag");
        if (System.IO.File.Exists(flag)) { string modo = System.IO.File.ReadAllText(flag); System.IO.File.Delete(flag); StartCoroutine(modo.Contains("v26") ? PruebaFeria() : Prueba()); }
#endif
    }

#if UNITY_EDITOR
    // ---------------- Prueba automática (criterios de aceptación del informe de diseño)
    static void LogPrueba(string s) { System.IO.File.AppendAllText(System.IO.Path.Combine(Application.dataPath, "..", "Automation", "log.txt"), DateTime.Now.ToString("HH:mm:ss") + "  [PRUEBA] " + s + Environment.NewLine); }

    float AutoJugar(Caso c, Jurado j, string estrategia, int? sem = null)
    {
        jurado = j; Comenzar(c);
        if (sem.HasValue) { semilla = sem.Value; rnd = new System.Random(semilla); bloquesBarajados = caso.bloques.Select(b => b.id).OrderBy(_ => rnd.Next()).ToList();
            objs = caso.objeciones.Where(o => ContenidoPitch.NivelNum(o.nivel) <= (int)jurado).OrderBy(_ => rnd.Next()).Take(ContenidoPitch.NumObjeciones(jurado)).ToList(); }
        IniciarArmado();
        if (estrategia == "solida") { orden = caso.ordenIdeal.ToList(); }
        else { orden = bloquesBarajados.ToList(); }
        ConfirmarArmado();
        int guard = 0;
        while (fase == Fase.Presentacion && guard++ < 20)
        {
            var v = estrategia == "solida" ? versionesMostradas.First(x => x.calidad == "solida") : versionesMostradas[0];
            ElegirVersion(v);
        }
        guard = 0;
        while (fase == Fase.Preguntas && guard++ < 20)
        {
            Respuesta r;
            if (estrategia == "solida") { r = respuestasMostradas.First(x => !x.debil); cartaElegida = r.evidencia; }
            else { r = respuestasMostradas[0]; cartaElegida = ""; }
            Responder(r);
        }
        return puntajeFinal;
    }

    // --- v26: guías (NPC) de los stands de la feria y su diálogo con gráficos
    IEnumerator PruebaFeria()
    {
        yield return new WaitForSeconds(2f);
        string carpeta = System.IO.Path.Combine(Application.dataPath, "..", "Automation", "capturas");
        System.IO.Directory.CreateDirectory(carpeta);
        System.Func<string, IEnumerator> foto = nombre => FotoPrueba(System.IO.Path.Combine(carpeta, nombre));
        var guias = FindObjectsByType<NPCGuiaStand>();
        LogPrueba("v26 Guías encontrados: " + guias.Length);
        foreach (var gq in guias)
        {
            var an = gq.animador;
            LogPrueba("v26  " + gq.name + " pos=" + gq.transform.position.ToString("0.00") + " animator=" + (an != null && an.runtimeAnimatorController != null) + " interactuable=" + (gq.GetComponent<Interactuable>() != null));
        }
        System.Array.Sort(guias, (a, b) => a.indice.CompareTo(b.indice));
        int k = 0;
        foreach (var gq in guias)
        {
            Vector3 f = gq.transform.forward; f.y = 0; f.Normalize();
            Vector3 pos = gq.transform.position + f * 2.6f; pos.y = gq.transform.position.y;
            Vector3 dir = gq.transform.position - pos;
            jugador.Teletransportar(pos, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg); yield return null;
            jugador.Mirar(gq.transform.position + Vector3.up * 1.2f);
            yield return new WaitForSeconds(k == 0 ? 1.8f : 1.0f);
            yield return foto("v26_guia_" + gq.Guia.stand + ".png");
            if (k == 0)
            {
                GuiaStandUI.Abrir(gq); yield return new WaitForSeconds(2.6f);
                yield return foto("v26_dialogo_saludo.png");
                string[] nombres = { "queEs", "flujo", "usos", "barras", "curioso", "prueba", "votar" };
                for (int t = 0; t < 7; t++)
                {
                    GuiaStandUI.I.Elegir(t); yield return new WaitForSeconds(t == 1 ? 1.4f : 2.2f);
                    yield return foto("v26_dialogo_" + t + "_" + nombres[t] + ".png");
                }
                GuiaStandUI.I.Elegir(5); yield return new WaitForSeconds(0.5f);
                GuiaStandUI.I.ResponderPrueba(gq.Guia.correcta); yield return new WaitForSeconds(2.4f);
                yield return foto("v26_dialogo_respuesta.png");
                LogPrueba("v26 Diálogo: abierto=" + GuiaStandUI.Abierto + " · bloquea movimiento=" + UIParque.I.Bloqueado + " · emote del guía=" + (gq.animador != null ? gq.animador.GetInteger("Emote") : -1));
                GuiaStandUI.I.Cerrar(); yield return new WaitForSeconds(0.5f);
                LogPrueba("v26 Cerrar: abierto=" + GuiaStandUI.Abierto + " · bloqueado=" + UIParque.I.Bloqueado);
            }
            k++;
        }
        // vista general en tercera persona
        if (CamaraPersona.I != null && !CamaraPersona.TerceraPersona) CamaraPersona.I.Alternar();
        jugador.Teletransportar(ContenidoParque.B2U(-52f, 8f, 0.1f), 0f); yield return null; jugador.Mirar(ContenidoParque.B2U(-44f, 16.5f, 1.2f));
        yield return new WaitForSeconds(1.2f);
        yield return foto("v26_feria_3p.png");
        // naturaleza (Stylized Nature MegaKit)
        if (CamaraPersona.I != null && CamaraPersona.TerceraPersona) CamaraPersona.I.Alternar();
        var arbol = GameObject.Find("AD_Campus-NK_Arbol_Central_001");
        if (arbol != null) { var pa = arbol.transform.position; jugador.Teletransportar(pa + new Vector3(9f, 0.1f, 6f), 0f); yield return null; jugador.Mirar(pa + Vector3.up * 3f); yield return new WaitForSeconds(1f); yield return foto("v26_arbol_central.png"); }
        jugador.Teletransportar(ContenidoParque.B2U(10f, -60f, 0.1f), 0f); yield return null; jugador.Mirar(ContenidoParque.B2U(20f, -85f, 3f)); yield return new WaitForSeconds(1f); yield return foto("v26_bosque_sur.png");
        jugador.Teletransportar(ContenidoParque.B2U(40f, 30f, 0.1f), 0f); yield return null; jugador.Mirar(ContenidoParque.B2U(60f, 50f, 3f)); yield return new WaitForSeconds(1f); yield return foto("v26_bosque_norte.png");
        jugador.Teletransportar(ContenidoParque.B2U(-60.5f, -6f, 0.1f), 0f); yield return null; jugador.Mirar(ContenidoParque.B2U(-60.5f, 8f, 3f)); yield return new WaitForSeconds(1f); yield return foto("v26_feria_arboles.png");
        int nNat = 0; foreach (var r in FindObjectsByType<MeshRenderer>()) if (r.gameObject.layer == 8) nNat++;
        LogPrueba("v26 Naturaleza: renderers en capa 8 = " + nNat + " · distancia de dibujo = " + Camera.main.layerCullDistances[8]);
        LogPrueba("v26 FIN");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    IEnumerator Prueba()
    {
        yield return new WaitForSeconds(1.5f);
        LogPrueba("Estaciones encontradas: " + estaciones.Count + " · casos: " + ContenidoPitch.Casos.Length);
        if (estaciones.Count > 0)
        {
            Entrar(estaciones[0].raiz); yield return new WaitForSeconds(1.6f);
            LogPrueba("Entrar a estación: UI activa=" + raizUI.activeSelf + " fase=" + fase + " camaraExterna=" + jugador.controlExterno);
        }
        foreach (var c in ContenidoPitch.Casos)
            foreach (Jurado j in Enum.GetValues(typeof(Jurado)))
            {
                float a = AutoJugar(c, j, "solida", 1234), b = AutoJugar(c, j, "solida", 1234);
                float lista = 0; for (int k = 0; k < 5; k++) lista += AutoJugar(c, j, "A", 100 + k);
                LogPrueba(c.titulo + " / " + ContenidoPitch.NombreJurado(j) + ": sólida=" + a.ToString("0.0") + " (repetida " + b.ToString("0.0") + ", determinista=" + (Mathf.Abs(a - b) < 0.01f) + ") · siempre A (media 5)=" + (lista / 5).ToString("0.0"));
            }
        MostrarFeedback();
        LogPrueba("Feedback generado (" + cuerpo.text.Length + " caracteres). Bloques sin presentar y pausa no probados aquí.");
        Salir(); yield return new WaitForSeconds(1f);
        LogPrueba("Salir: UI activa=" + raizUI.activeSelf + " control jugador=" + !jugador.controlExterno);
        MentorIA.I.Iniciar(); UIParque.I.CerrarPanel();
        ActividadesInnovacion.I.Vitrina(); UIParque.I.CerrarPanel();
        ActividadesInnovacion.I.LabRedes(); UIParque.I.CerrarPanel();
        ActividadesInnovacion.I.TallerCable(); UIParque.I.CerrarPanel();
        ActividadesInnovacion.I.Teleconferencia(); UIParque.I.CerrarPanel();
        UIParque.I.AbrirOpciones(); OpcionesCalidad.Aplicar(OpcionesCalidad.Nivel.Baja, false); OpcionesCalidad.Aplicar(OpcionesCalidad.Nivel.Media, false); MenuOpciones.I.Cerrar();
        LogPrueba("Mentor, vitrina, lab de redes, taller de cable, teleconferencia y opciones de calidad abren sin errores. Recomendado aquí: " + OpcionesCalidad.Recomendado() + ".");
        // --- v15: PODBOT, interruptores, sentarse en bancas y captura del aviso [E]
        ChatPodcastIA.I.Abrir();
        foreach (var msg in new[] { "tema: IA en la minería", "invitado: Ana, ingeniera de datos", "preguntas", "guardar" }) UIParque.I.alEnviarChat(msg);
        LogPrueba("PODBOT: chat con " + UIParque.I.chatLog.text.Length + " caracteres, episodio guardado=" + UIParque.I.chatLog.text.Contains("guardado"));
        UIParque.I.CerrarPanel(); yield return new WaitForSeconds(0.3f);
        var its = FindObjectsByType<Interactuable>();
        var sws = System.Array.FindAll(its, x => x.tipo == "interruptor");
        int luces = 0; foreach (var g in FindObjectsByType<GrupoLuces>()) luces += g.luces.Count;
        if (sws.Length > 0)
        {
            var gl = sws[0].GetComponent<GrupoLuces>();
            GestorInteraccion.I.Interactuar(sws[0]); bool apagado = gl.luces.TrueForAll(l => !l.enabled);
            GestorInteraccion.I.Interactuar(sws[0]); bool encendido = gl.luces.TrueForAll(l => l.enabled);
            LogPrueba("Interruptores: " + sws.Length + " · luces interiores " + (luces / 2) + " · apagar=" + apagado + " encender=" + encendido + " (" + sws[0].titulo + ", " + gl.paneles.Count + " paneles)");
        }
        else LogPrueba("Interruptores: 0 (ERROR)");
        int asientos = System.Array.FindAll(its, x => x.tipo == "sentarse").Length;
        var banca = System.Array.Find(its, x => x.name.Contains("Pergola_banca"));
        if (banca != null)
        {
            var rb = banca.GetComponent<Renderer>().bounds;
            jugador.Teletransportar(rb.center + new Vector3(0, 0, 1.2f), 180f); yield return null;
            jugador.Sentarse(banca.gameObject, rb.center + new Vector3(0.6f, 0, 0)); yield return null;
            LogPrueba("Asientos interactuables: " + asientos + " · sentarse en banca de la pérgola=" + jugador.Sentado + " altura ojos=" + Camera.main.transform.position.y.ToString("0.00"));
            jugador.Levantarse();
        }
        var carpeta = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "Automation", "capturas");
        UIParque.I.OcultarIntro(); UIParque.I.CerrarPanel(); Cursor.lockState = CursorLockMode.Locked; yield return new WaitForSeconds(0.3f);
        var sw0 = System.Array.Find(sws, x => x.name.Contains("Podcast"));
        if (sw0 != null)
        {
            var c = sw0.GetComponent<Renderer>().bounds.center;
            jugador.Teletransportar(new Vector3(c.x, 0.1f, c.z - 1.3f), 0f); yield return null; jugador.Mirar(c); Cursor.lockState = CursorLockMode.Locked; yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "ui_prompt_interruptor.png"));
            yield return new WaitForSeconds(0.4f);
        }
        var bot = System.Array.Find(its, x => x.name == "H_Innovacion-Chatbot_Podcast");
        if (bot != null)
        {
            var c = bot.GetComponent<Renderer>().bounds.center;
            jugador.Teletransportar(new Vector3(c.x + 0.3f, 0.1f, c.z - 1.6f), 0f); yield return null; jugador.Mirar(c); Cursor.lockState = CursorLockMode.Locked; yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "ui_prompt_podbot.png"));
            yield return new WaitForSeconds(0.4f);
        }
        LogPrueba("Capturas del aviso guardadas.");
        // --- v17: ciclo día/noche y vistas de 1.ª/3.ª persona
        var ciclo = CicloDiaNoche.I; var cpers = CamaraPersona.I;
        System.Func<string, IEnumerator> foto = nombre => FotoPrueba(System.IO.Path.Combine(carpeta, nombre));
        if (ciclo != null)
        {
            CicloDiaNoche.Fijar(CicloDiaNoche.Modo.Noche); ciclo.hora = 22f;
            jugador.Teletransportar(ContenidoParque.B2U(-40.5f, 34.5f, 0.1f), 180f); yield return null; jugador.Mirar(ContenidoParque.B2U(-40.5f, 49.7f, 4.6f));
            yield return foto("dn_noche_centro.png");
            jugador.Teletransportar(ContenidoParque.B2U(-60f, -70f, 0.1f), 90f); yield return null; jugador.Mirar(ContenidoParque.B2U(-75.7f, -70f, 8.0f));
            yield return foto("dn_noche_pitch.png");
            CicloDiaNoche.Fijar(CicloDiaNoche.Modo.Tarde); ciclo.hora = 17.6f;
            jugador.Teletransportar(ContenidoParque.B2U(-40.5f, 34.5f, 0.1f), 180f); yield return null; jugador.Mirar(ContenidoParque.B2U(-40.5f, 49.7f, 4.6f));
            yield return foto("dn_tarde_centro.png");
            CicloDiaNoche.Fijar(CicloDiaNoche.Modo.Dia); ciclo.hora = 10f;
            LogPrueba("Ciclo día/noche: " + ciclo.lucesNocturnas.Count + " luces nocturnas, " + ciclo.reflectores.Count + " reflectores; reloj: " + ciclo.Texto());
        }
        if (cpers != null)
        {
            jugador.Teletransportar(ContenidoParque.B2U(-60.5f, 40f, 0.1f), 180f); yield return null;
            if (!CamaraPersona.TerceraPersona) cpers.Alternar();
            jugador.Mirar(ContenidoParque.B2U(-60.5f, 52f, 1.2f)); yield return new WaitForSeconds(0.8f);
            yield return foto("vista_3p.png");
            cpers.Alternar(); yield return new WaitForSeconds(0.5f);
            jugador.Mirar(jugador.transform.position + jugador.transform.forward * 0.5f + Vector3.up * 0.0f);
            yield return foto("vista_1p_cuerpo.png");
            LogPrueba("Vistas: avatar=" + (cpers.avatar != null) + " · tercera y primera persona capturadas");
        }
        var sel = SkinsJugador.I;
        if (sel != null && cpers != null)
        {
            if (!CamaraPersona.TerceraPersona) cpers.Alternar();
            jugador.Teletransportar(ContenidoParque.B2U(-60.5f, 40f, 0.1f), 180f); yield return null;
            for (int k2 = 0; k2 < sel.skins.Count; k2++)
            {
                sel.Seleccionar(k2, false); jugador.Mirar(ContenidoParque.B2U(-60.5f, 52f, 1.2f));
                yield return foto("skin_" + k2 + ".png");
            }
            LogPrueba("Personajes: " + sel.skins.Count + " (" + string.Join(", ", sel.nombres) + ")");
            int iq = sel.nombres.IndexOf("Estudiante Casual");
            if (iq >= 0)
            {
                sel.Seleccionar(iq, false);
                var ccj = jugador.GetComponent<CharacterController>();
                jugador.Teletransportar(ContenidoParque.B2U(-60.5f, 36f, 0.1f), 180f); yield return null;
                jugador.Mirar(ContenidoParque.B2U(-60.5f, 52f, 1.2f));
                for (float tt = 0; tt < 1.2f; tt += Time.deltaTime) { ccj.Move(jugador.transform.forward * 4.2f * Time.deltaTime + Vector3.down * 0.1f); yield return null; }
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "skin_caminando.png")); yield return new WaitForSeconds(0.3f);
                var silla = System.Array.Find(its, x => x.name.Contains("Sillon_base_05"));
                if (silla != null)
                {
                    var rb2 = silla.GetComponent<Renderer>().bounds;
                    jugador.Teletransportar(rb2.center + new Vector3(0, 0, -2f), 0f); yield return null;
                    jugador.Sentarse(silla.gameObject); yield return null; jugador.Mirar(rb2.center + new Vector3(0, 0.3f, 3f));
                    yield return foto("skin_sentado.png");
                    LogPrueba("Personaje con esqueleto: caminar y sentarse capturados (sentado=" + jugador.Sentado + ")");
                    jugador.Levantarse();
                }
            }
            sel.Seleccionar(0, false); cpers.Alternar();
        }
        // --- v22: sentarse en 3.ª persona, salto, gestos, sostener/comer y libros
        if (cpers != null && ManoJugador.I != null)
        {
            var ccj = jugador.GetComponent<CharacterController>();
            if (!CamaraPersona.TerceraPersona) cpers.Alternar();
            var silla = System.Array.Find(its, x => x.name.Contains("Sillon_base_05"));
            if (silla != null)
            {
                var rb2 = silla.GetComponent<Renderer>().bounds;
                jugador.Teletransportar(rb2.center + new Vector3(0, 0, -2f), 0f); yield return new WaitForSeconds(0.5f);
                jugador.Sentarse(silla.gameObject); yield return null; jugador.Mirar(rb2.center + new Vector3(0, 0.3f, 3f));
                yield return foto("v22_sentado_3p.png");
                LogPrueba("Sentarse en 3.ª persona: sentado=" + jugador.Sentado + " · pies del jugador=" + jugador.transform.position.y.ToString("0.00") + " · base del sillón=" + rb2.min.y.ToString("0.00") + " · tope=" + rb2.max.y.ToString("0.00"));
                jugador.Levantarse(); yield return null;
                LogPrueba("Levantarse: sentado=" + jugador.Sentado);
            }
            jugador.Teletransportar(ContenidoParque.B2U(-60.5f, 40f, 0.1f), 180f); yield return new WaitForSeconds(0.6f);
            jugador.Mirar(ContenidoParque.B2U(-60.5f, 52f, 1.2f));
            jugador.Saltar(); yield return new WaitForSeconds(0.22f);
            bool aire = jugador.EnAire; ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v22_salto.png"));
            yield return new WaitForSeconds(1.2f);
            LogPrueba("Salto: en el aire=" + aire + " · aterrizó=" + !jugador.EnAire);
            cpers.Alternar();   // primera persona: los gestos pasan solos a 3.ª persona
            yield return new WaitForSeconds(0.3f);
            EmotesJugador.I.Iniciar(2); yield return new WaitForSeconds(1.0f);
            bool forz = CamaraPersona.VistaTercera; yield return foto("v22_bailar.png");
            EmotesJugador.I.Iniciar(1); yield return new WaitForSeconds(0.8f); yield return foto("v22_saludar.png");
            EmotesJugador.I.Iniciar(3); yield return new WaitForSeconds(0.8f); yield return foto("v22_aplaudir.png");
            EmotesJugador.I.Detener(); yield return new WaitForSeconds(0.3f);
            LogPrueba("Gestos: vista forzada a 3.ª persona=" + forz + " · al terminar vuelve a 1.ª=" + !CamaraPersona.VistaTercera);
            // cafetería: comprar y comer
            var menu = System.Array.Find(its, x => x.tipo == "comprar");
            int consumosAntes = Persistencia.Entero("consumos");
            GestorInteraccion.I.AbrirMenuCafe(); yield return null;
            UIParque.I.CerrarPanel();
            ManoJugador.I.Tomar("Comida_Sandwich", "comida", "Sándwich de pollo"); yield return new WaitForSeconds(0.4f);
            jugador.Mirar(jugador.camara.position + jugador.transform.forward * 3f + Vector3.down * 0.6f);
            yield return foto("v22_1p_sosteniendo.png");
            ManoJugador.I.Usar(); yield return new WaitForSeconds(0.55f); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v22_1p_comiendo.png"));
            yield return new WaitForSeconds(1.0f); ManoJugador.I.Usar(); yield return new WaitForSeconds(1.35f); ManoJugador.I.Usar(); yield return new WaitForSeconds(1.4f);
            LogPrueba("Comer en 1.ª persona: 3 bocados → terminado=" + !ManoJugador.I.Ocupada + " · consumos " + consumosAntes + "→" + Persistencia.Entero("consumos"));
            cpers.Alternar(); jugador.Mirar(ContenidoParque.B2U(-60.5f, 52f, 1.2f));
            ManoJugador.I.Tomar("Comida_Cappuccino", "bebida", "Cappuccino"); yield return new WaitForSeconds(0.5f);
            yield return foto("v22_3p_sosteniendo.png");
            ManoJugador.I.Usar(); yield return new WaitForSeconds(0.5f); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v22_3p_bebiendo.png"));
            yield return new WaitForSeconds(1f);
            ManoJugador.I.Soltar(true); cpers.Alternar();
            LogPrueba("Sostener/beber en 3.ª persona capturado · muñeca encontrada=" + (cpers.Muneca != null) + " · modelos agarrables=" + ManoJugador.I.modelos.Count + " · barra de la cafetería=" + (menu != null));
            // libros de la Sala de Pitch
            var libros = System.Array.FindAll(its, x => x.tipo == "tomar_libro");
            if (libros.Length > 0)
            {
                var lb = libros[0]; var bb = lb.GetComponent<Renderer>().bounds;
                jugador.Teletransportar(bb.center + new Vector3(0, -bb.center.y + bb.min.y - 0.75f, -1.3f), 0f); yield return new WaitForSeconds(0.4f);
                jugador.Mirar(bb.center); yield return foto("v22_libro_mesa.png");
                GestorInteraccion.I.Interactuar(lb); yield return new WaitForSeconds(0.4f);
                jugador.Mirar(jugador.camara.position + jugador.transform.forward * 3f + Vector3.down * 0.8f);
                yield return foto("v22_libro_en_mano.png");
                ManoJugador.I.Usar(); yield return new WaitForSeconds(0.5f);
                bool abierto = LibroUI.Abierto;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v22_libro_pagina1.png")); yield return new WaitForSeconds(0.4f);
                LibroUI.I.Pasar(1); LibroUI.I.Pasar(1); yield return new WaitForSeconds(0.3f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v22_libro_pagina3.png")); yield return new WaitForSeconds(0.4f);
                LibroUI.I.Cerrar(); yield return null;
                ManoJugador.I.Soltar(); yield return null;
                int recoger = FindObjectsByType<Interactuable>().Count(x => x.tipo == "recoger");
                LogPrueba("Libros: " + libros.Length + " tomables · libro abierto=" + abierto + " · páginas ok · soltado y recogible=" + recoger);
            }
            else LogPrueba("AVISO: no hay libros tomables");
        }
        // --- v23: sentarse (cadera en el asiento), salto con piernas, agarrables con halo y física, estación, opciones y temas
        if (cpers != null && ManoJugador.I != null)
        {
            var ccj = jugador.GetComponent<CharacterController>();
            if (!CamaraPersona.TerceraPersona) cpers.Alternar();
            var sillon = System.Array.Find(its, x => x.name.Contains("Sillon_base_05"));
            if (sillon != null)
            {
                var rb2 = sillon.GetComponent<Renderer>().bounds;
                jugador.Teletransportar(rb2.center + new Vector3(0, 0, -2f), 0f); yield return new WaitForSeconds(0.4f);
                GestorInteraccion.I.Interactuar(sillon); yield return new WaitForSeconds(0.6f);
                jugador.Mirar(jugador.camara.position + jugador.transform.forward * 3f);
                yield return foto("v23_sentado_3p.png");
                var cad = jugador.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "Hips" && x.gameObject.activeInHierarchy);
                LogPrueba("v23 Sentarse 3P: asiento y=" + jugador.AsientoY.ToString("0.00") + " · cadera y=" + (cad != null ? cad.position.y.ToString("0.00") : "?") + " · pies=" + jugador.transform.position.y.ToString("0.00"));
                cpers.Alternar(); yield return new WaitForSeconds(0.3f); jugador.Mirar(jugador.camara.position + jugador.transform.forward * 3f + Vector3.down * 1.2f);
                yield return foto("v23_sentado_1p.png");
                LogPrueba("v23 Sentarse 1P: cámara y=" + jugador.camara.position.y.ToString("0.00"));
                jugador.Levantarse(); cpers.Alternar(); yield return null;
            }
            // salto con piernas (captura en el aire)
            jugador.Teletransportar(ContenidoParque.B2U(-60.5f, 40f, 0.1f), 180f); yield return new WaitForSeconds(0.5f);
            jugador.Mirar(ContenidoParque.B2U(-60.5f, 52f, 1.2f));
            jugador.Saltar(); yield return new WaitForSeconds(0.3f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v23_salto.png")); yield return new WaitForSeconds(1.0f);
            // taller de cableado: halo y agarrar herramientas
            var ags = FindObjectsByType<Agarrable>();
            var pelac = System.Array.Find(ags, a => a.name.Contains("AG_Pelacable"));
            LogPrueba("v23 Agarrables en escena: " + ags.Length + " · halo=" + (Agarrable.MatHalo != null));
            if (pelac != null)
            {
                var pb = pelac.GetComponentInChildren<Renderer>().bounds;
                jugador.Teletransportar(new Vector3(pb.center.x - 0.3f, pb.min.y - 0.92f, pb.center.z + 1.6f), 180f); yield return new WaitForSeconds(0.5f);
                if (CamaraPersona.TerceraPersona) cpers.Alternar();
                jugador.Mirar(pb.center); yield return new WaitForSeconds(0.4f);
                yield return foto("v23_taller_halo.png");
                var itP = pelac.GetComponent<Interactuable>();
                GestorInteraccion.I.Interactuar(itP); yield return new WaitForSeconds(0.4f);
                bool oculto = !pelac.gameObject.activeSelf;
                jugador.Mirar(jugador.camara.position + jugador.transform.forward * 3f + Vector3.down * 0.5f);
                yield return foto("v23_1p_herramienta.png");
                ManoJugador.I.Usar(); yield return new WaitForSeconds(0.3f);
                bool examinar = UIParque.I.PanelAbierto; ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v23_examinar.png")); yield return new WaitForSeconds(0.3f);
                UIParque.I.CerrarPanel(); yield return new WaitForSeconds(0.3f);
                ManoJugador.I.Lanzar(); yield return new WaitForSeconds(0.15f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v23_lanzar.png")); yield return new WaitForSeconds(1.5f);
                int sueltos = Agarrable.Sueltos.Count;
                // llenar el límite de objetos sueltos
                var cable = System.Array.Find(ags, a => a.name.Contains("AG_Cable_Ethernet_Azul"));
                for (int k = 0; k < Agarrable.MaxSueltos + 3; k++)
                {
                    if (cable != null) ManoJugador.I.TomarCopiaPrueba(cable.gameObject, "objeto", "Cable de prueba " + k);
                    ManoJugador.I.Soltar(); yield return new WaitForSeconds(0.05f);
                }
                yield return new WaitForSeconds(1.2f);
                Agarrable.Sueltos.RemoveAll(x => x == null);
                yield return foto("v23_sueltos.png");
                LogPrueba("v23 Agarrar: original oculto=" + oculto + " · examinar abre panel=" + examinar + " · lanzado (sueltos=" + sueltos + ") · tras soltar " + (Agarrable.MaxSueltos + 3) + " objetos quedan " + Agarrable.Sueltos.Count + " (máx " + Agarrable.MaxSueltos + ")");
            }
            // libro: F abre y F cierra; E ya no reabre nada
            var libros = System.Array.FindAll(its, x => x.tipo == "tomar_libro");
            if (libros.Length > 0)
            {
                GestorInteraccion.I.Interactuar(libros[0]); yield return null;
                ManoJugador.I.Usar(); yield return new WaitForSeconds(0.3f);
                bool ab = LibroUI.Abierto; LibroUI.I.Cerrar();
                ManoJugador.I.Usar(); yield return null;   // mismo cuadro en que se cerró (el bug de la tecla): no debe reabrir
                bool reabierto = LibroUI.Abierto; yield return new WaitForSeconds(0.6f);
                LogPrueba("v23 Libro: abre=" + ab + " · no se reabre al cerrar=" + !reabierto + " · menú de pausa visible=" + UIParque.I.Bloqueado);
                if (LibroUI.Abierto) LibroUI.I.Cerrar();
                ManoJugador.I.Soltar(true);
            }
            // estación de pitch: tocar la pantalla te sienta y empieza; en la silla aparecen 2 opciones
            if (estaciones.Count > 0)
            {
                var e0 = estaciones[0];
                var itPant = e0.raiz.GetComponentInParent<Interactuable>() ?? e0.raiz.GetComponentInChildren<Interactuable>();
                jugador.Teletransportar(e0.centro + e0.normal * 1.8f + Vector3.down * 1.2f, 0f); yield return new WaitForSeconds(0.3f);
                var silla = System.Array.Find(its, x => x.tipo == "estacion_pitch" && x.name.StartsWith("Pitch_ExecChair") && Vector3.Distance(x.transform.position, e0.raiz.position) < 6f);
                if (silla != null)
                {
                    GestorInteraccion.I.Interactuar(silla); yield return new WaitForSeconds(0.4f);
                    jugador.Mirar(e0.centro); yield return foto("v23_estacion_sentado.png");
                    LogPrueba("v23 Silla de estación: sentado=" + jugador.Sentado + " · simulación activa=" + activo + " (debe ser False hasta presionar E)");
                    jugador.Levantarse(); yield return null;
                }
                var itEst = System.Array.Find(its, x => x.tipo == "estacion_pitch" && !x.name.StartsWith("Pitch_ExecChair") && Vector3.Distance(x.transform.position, e0.raiz.position) < 6f);
                if (itEst != null)
                {
                    GestorInteraccion.I.Interactuar(itEst); yield return new WaitForSeconds(1.6f);
                    LogPrueba("v23 Pantalla de estación: se sentó solo=" + jugador.Sentado + " · simulación activa=" + activo);
                }
                else { Entrar(e0.raiz); yield return new WaitForSeconds(1.6f); }
                AjustesJuego.TemaClaro = false; ConstruirUI(); raizUI.SetActive(true); MostrarMenu(); yield return new WaitForSeconds(0.4f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v23_estacion_oscuro.png")); yield return new WaitForSeconds(0.4f);
                MostrarElegirCaso(); yield return new WaitForSeconds(0.3f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v23_estacion_casos_oscuro.png")); yield return new WaitForSeconds(0.4f);
                fase = Fase.Menu; CambiarTema(); yield return new WaitForSeconds(0.4f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v23_estacion_claro.png")); yield return new WaitForSeconds(0.4f);
                Comenzar(ContenidoPitch.Casos[0]); IniciarArmado(); orden = caso.ordenIdeal.ToList(); ConfirmarArmado(); yield return new WaitForSeconds(0.3f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v23_estacion_presentacion_claro.png")); yield return new WaitForSeconds(0.4f);
                MostrarMenu(); AjustesJuego.TemaClaro = false; AjustesJuego.Guardar(); ConstruirUI(); raizUI.SetActive(true); MostrarMenu();
                Salir(); yield return new WaitForSeconds(1.0f);
                jugador.Levantarse();
                LogPrueba("v23 Estación: GUI oscuro/claro capturada · salir ok=" + !activo);
            }
            // menú de opciones
            MenuOpciones.Abrir(); yield return new WaitForSeconds(0.3f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v23_opciones_graficos.png")); yield return new WaitForSeconds(0.3f);
            MenuOpciones.I.IrPestana(2); yield return new WaitForSeconds(0.3f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v23_opciones_audio.png")); yield return new WaitForSeconds(0.3f);
            AjustesJuego.TemaClaro = true; MenuOpciones.I.IrPestana(3); yield return new WaitForSeconds(0.3f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v23_opciones_controles_claro.png")); yield return new WaitForSeconds(0.3f);
            AjustesJuego.TemaClaro = false; MenuOpciones.I.Cerrar(); yield return new WaitForSeconds(0.3f);
            LogPrueba("v23 Opciones: abiertas y cerradas · bloqueado al cerrar=" + UIParque.I.Bloqueado);
        }
        // --- v24: animaciones del Universal Animation Library, gestos de lucha y mesa de redes trasladada
        if (cpers != null && EmotesJugador.I != null)
        {
            if (!CamaraPersona.TerceraPersona) cpers.Alternar();
            jugador.Teletransportar(ContenidoParque.B2U(-60.5f, 40f, 0.1f), 180f); yield return new WaitForSeconds(0.5f);
            jugador.Mirar(ContenidoParque.B2U(-60.5f, 52f, 1.2f)); yield return foto("v24_idle.png");
            var ccj = jugador.GetComponent<CharacterController>();
            for (float tt = 0; tt < 0.8f; tt += Time.deltaTime) { ccj.Move(jugador.transform.forward * 4.2f * Time.deltaTime + Vector3.down * 0.1f); yield return null; }
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v24_caminar.png")); yield return new WaitForSeconds(0.3f);
            int[] gestos = { 2, 5, 6, 7, 8, 9, 10 };
            foreach (var g in gestos)
            {
                EmotesJugador.I.Iniciar(g); yield return new WaitForSeconds(0.45f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v24_gesto_" + g + ".png")); yield return new WaitForSeconds(0.6f);
                EmotesJugador.I.Detener(); yield return new WaitForSeconds(0.2f);
            }
            var sw = FindObjectsByType<Agarrable>().FirstOrDefault(a => a.name.Contains("AG_Switch_1"));
            if (sw != null)
            {
                var sb = sw.GetComponentInChildren<Renderer>().bounds;
                jugador.Teletransportar(new Vector3(sb.center.x + 2.2f, sb.min.y - 0.85f, sb.center.z + 2.2f), 0f); yield return new WaitForSeconds(0.4f);
                jugador.Mirar(sb.center); yield return foto("v24_mesa_redes.png");
                GestorInteraccion.I.Interactuar(sw.GetComponent<Interactuable>()); yield return new WaitForSeconds(0.3f);
                bool tomado = ManoJugador.I.Ocupada; ManoJugador.I.Lanzar(); yield return new WaitForSeconds(1.2f);
                LogPrueba("v24 Switch: tomado=" + tomado + " · lanzado (sueltos=" + Agarrable.Sueltos.Count + ")");
            }
            if (cpers != null) cpers.Alternar();
            LogPrueba("v24 Gestos y animaciones UAL capturados");
        }
        // --- v25: brazo al sostener/soltar (3.ª persona), lanzar animado, menú ≡ y avisos nuevos
        if (cpers != null && ManoJugador.I != null && MenuRapido.I != null)
        {
            if (!CamaraPersona.TerceraPersona) cpers.Alternar();
            jugador.Teletransportar(ContenidoParque.B2U(-60.5f, 40f, 0.1f), 180f); yield return new WaitForSeconds(0.5f);
            jugador.Mirar(ContenidoParque.B2U(-60.5f, 52f, 1.2f));
            ManoJugador.I.Tomar("Comida_Cappuccino", "bebida", "Cappuccino"); yield return new WaitForSeconds(0.25f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v25_tomar.png")); yield return new WaitForSeconds(0.9f);
            yield return foto("v25_sosteniendo.png");
            {
                var an = cpers.avatar != null ? cpers.avatar.GetComponentInChildren<Animator>() : null;
                if (an != null)
                {
                    var st = an.GetCurrentAnimatorStateInfo(1);
                    var clips = an.GetCurrentAnimatorClipInfo(1);
                    LogPrueba("v25 DEBUG capa1 peso=" + an.GetLayerWeight(1).ToString("0.00") + " Sostener=" + st.IsName("Sostener") + " Tomar=" + st.IsName("Tomar") + " Vacio=" + st.IsName("Vacio") +
                              " clip=" + (clips.Length > 0 ? clips[0].clip.name : "-") + " muñeca=" + (cpers.Muneca != null ? cpers.transform.InverseTransformPoint(cpers.Muneca.position).ToString("F2") : "?") +
                              " objeto=" + (ManoJugador.I.Objeto != null ? ManoJugador.I.Objeto.transform.position.ToString("F2") + " escala " + ManoJugador.I.Objeto.transform.lossyScale.x.ToString("F2") : "-"));
                }
            }
            ManoJugador.I.Usar(); yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v25_bebiendo.png")); yield return new WaitForSeconds(1.0f);
            ManoJugador.I.LanzarAnimado(); yield return new WaitForSeconds(0.3f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v25_lanzar.png")); yield return new WaitForSeconds(1.6f);
            yield return foto("v25_despues_de_lanzar.png");
            var ccj = jugador.GetComponent<CharacterController>();
            for (float tt = 0; tt < 0.7f; tt += Time.deltaTime) { ccj.Move(jugador.transform.forward * 4.2f * Time.deltaTime + Vector3.down * 0.1f); yield return null; }
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v25_caminar_sin_objeto.png")); yield return new WaitForSeconds(0.3f);
            UIParque.I.Toast("Nueva zona: Centro de Innovación", 3f);
            MenuRapido.I.Abrir(); yield return new WaitForSeconds(0.4f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "v25_menu.png")); yield return new WaitForSeconds(0.3f);
            MenuRapido.I.Cerrar(); cpers.Alternar();
            LogPrueba("v25 Brazo/lanzar/menú capturados · capa brazo libre al soltar");
        }
        // --- v21: conversación real con los chatbots
        {
            var dir = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "Automation");
            var sb = new System.Text.StringBuilder();
            PlayerPrefs.DeleteKey("ideas");
            ChatIdeasIA.I.Abrir();
            foreach (var m in new[] { "hola", "cuales hay", "no , osea cuales proyectos hay", "que proyectos disponibles documentados y expuestos hay en el parque",
                                      "que es tarpuy?", "donde esta la sala de pitch", "quiero dejar una idea", "cuales hay", "2",
                                      "que el jurado virtual de feedback por voz y muestre un grafico de mejora", "si", "ver ideas", "como me muevo", "gracias" })
            { sb.AppendLine("Tú: " + m); UIParque.I.alEnviarChat(m); }
            sb.AppendLine("----- IDEA-bot (final) -----"); sb.AppendLine(ChatIdeasIA.I.UltimasLineas(200));
            UIParque.I.CerrarPanel();
            ChatPodcastIA.I.Abrir();
            foreach (var m in new[] { "hola", "que proyectos hay?", "tema: robotica educativa", "no", "preguntas", "guardar" })
                UIParque.I.alEnviarChat(m);
            sb.AppendLine("----- PODBOT (final) -----"); sb.AppendLine(ChatPodcastIA.I.UltimasLineas(200));
            UIParque.I.CerrarPanel();
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "prueba_chatbots.txt"), System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "<.*?>", ""));
            var ideasG = Persistencia.Ideas();
            LogPrueba("Chatbots: conversación guardada en Automation/prueba_chatbots.txt · ideas guardadas=" + ideasG.Count + (ideasG.Count > 0 ? " (proyecto: " + ideasG[0].proyecto + ")" : ""));
            PlayerPrefs.DeleteKey("ideas");
        }
        CicloDiaNoche.Fijar(CicloDiaNoche.Modo.Automatico);
        LogPrueba("FIN");
        UnityEditor.EditorApplication.isPlaying = false;
    }
    IEnumerator FotoPrueba(string ruta)
    {
        UIParque.I.OcultarIntro(); Cursor.lockState = CursorLockMode.Locked;
        yield return new WaitForSeconds(0.7f);
        ScreenCapture.CaptureScreenshot(ruta);
        yield return new WaitForSeconds(0.4f);
    }
#endif

    // ================================================================ ESTACIONES
    void BuscarEstaciones()
    {
        foreach (var t in FindObjectsByType<Transform>())
        {
            if (!t.name.StartsWith("I_Pitch-Desk_Station_") || t.name.Split('-').Length != 2) continue;
            Transform pant = null, anc = null;
            foreach (var c in t.GetComponentsInChildren<Transform>(true))
            {
                if (c.name.StartsWith("Pitch_Screen_")) pant = c;
                if (c.name.Contains("Anchor_Seat")) anc = c;
            }
            if (pant == null) continue;
            var r = pant.GetComponent<Renderer>(); if (r == null) continue;
            var b = r.bounds;
            Vector3 n;
            if (b.size.x <= b.size.z && b.size.x <= b.size.y) n = Vector3.right; else if (b.size.z <= b.size.y) n = Vector3.forward; else n = Vector3.up;
            Vector3 hacia = (anc != null ? anc.position : t.position + n) - b.center; if (Vector3.Dot(hacia, n) < 0) n = -n;
            var e = new Estacion { raiz = t, pantalla = pant, centro = b.center, normal = n, nombre = "Estación " + t.name.Substring(t.name.Length - 2) };
            e.texto = CrearTextoPantalla(b, n);
            e.texto.text = "<b>" + e.nombre + "</b>\nSimulador de pitch\n<size=40>Siéntate en la silla y presiona E</size>";
            estaciones.Add(e);
        }
        RefrescarPantallas();
    }

    Text CrearTextoPantalla(Bounds b, Vector3 n)
    {
        var go = new GameObject("PantallaEstacion", typeof(Canvas), typeof(CanvasScaler));
        var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace;
        var rt = (RectTransform)go.transform;
        float ancho = Mathf.Max(b.size.x, b.size.z), alto = b.size.y;
        rt.sizeDelta = new Vector2(ancho * 100f * 0.92f, alto * 100f * 0.88f);
        rt.position = b.center + n * 0.03f;
        rt.rotation = Quaternion.LookRotation(-n, Vector3.up);
        rt.localScale = Vector3.one * 0.01f;
        var bg = new GameObject("Fondo", typeof(RectTransform), typeof(Image)); bg.transform.SetParent(go.transform, false);
        var br = (RectTransform)bg.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.03f, 0.08f, 0.16f, 1f);
        var tg = new GameObject("Texto", typeof(RectTransform), typeof(Text)); tg.transform.SetParent(go.transform, false);
        var tr = (RectTransform)tg.transform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(10, 10); tr.offsetMax = new Vector2(-10, -10);
        var t = tg.GetComponent<Text>(); t.font = fuente; t.fontSize = 30; t.alignment = TextAnchor.MiddleCenter; t.color = Color.white; t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    void RefrescarPantallas()
    {
        var g = Cargar();
        int mejor = g.historial.Where(h => h.completo).Select(h => h.puntaje).DefaultIfEmpty(0).Max();
        foreach (var e in estaciones)
        {
            var ult = g.historial.LastOrDefault(h => h.completo && h.estacion == e.nombre);
            e.texto.text = "<b><color=#F59E2E>" + e.nombre + "</color></b>\nSimulador de pitch\n" +
                (ult != null ? "<size=34>Último: <b>" + ult.puntaje + "/100</b> · " + ContenidoPitch.BandaDe(ult.puntaje).nombre + "</size>\n" : "") +
                (mejor > 0 ? "<size=26>Mejor puntaje del navegador: " + mejor + "</size>\n" : "") + "<size=26>Siéntate en la silla y presiona E</size>";
        }
    }

    Estacion EstacionDe(Transform t)
    {
        Estacion mejor = null; float d = float.MaxValue;
        foreach (var e in estaciones)
        {
            if (t == e.raiz || t.IsChildOf(e.raiz)) return e;
            float dd = Vector3.Distance(t.position, e.raiz.position); if (dd < d) { d = dd; mejor = e; }
        }
        return mejor;
    }

    // ================================================================ ENTRAR / SALIR
    public void Entrar(Transform objetivo)
    {
        if (activo || transicion) return;
        estActual = EstacionDe(objetivo);
        if (estActual == null) { UIParque.I.Toast("Estación no encontrada"); return; }
        StartCoroutine(CoEntrar());
    }

    IEnumerator CoEntrar()
    {
        transicion = true; activo = true;
        jugador.controlExterno = true;
        camLocalPos = cam.transform.localPosition; camLocalRot = cam.transform.localRotation; camFov = cam.fieldOfView;
        Vector3 p0 = cam.transform.position; Quaternion q0 = cam.transform.rotation;
        float dist = Mathf.Max(1.6f, estActual.pantalla.GetComponent<Renderer>().bounds.size.y * 1.25f);
        Vector3 p1 = estActual.centro + estActual.normal * dist;
        Quaternion q1 = Quaternion.LookRotation(-estActual.normal, Vector3.up);
        for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 1.0f)
        {
            float k = Mathf.SmoothStep(0, 1, t);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(p0, p1, k), Quaternion.Slerp(q0, q1, k));
            cam.fieldOfView = Mathf.Lerp(camFov, 50f, k);
            yield return null;
        }
        cam.transform.SetPositionAndRotation(p1, q1);
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        raizUI.SetActive(true);
        transicion = false;
        MostrarMenu();
    }

    public void Salir()
    {
        if (!activo || transicion) return;
        StartCoroutine(CoSalir());
    }

    IEnumerator CoSalir()
    {
        transicion = true; fase = Fase.Ninguna; pausado = false;
        raizUI.SetActive(false); panelPausa.SetActive(false);
        Vector3 p0 = cam.transform.position; Quaternion q0 = cam.transform.rotation;
        var padre = cam.transform.parent;
        for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.7f)
        {
            float k = Mathf.SmoothStep(0, 1, t);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(p0, padre.TransformPoint(camLocalPos), k), Quaternion.Slerp(q0, padre.rotation * camLocalRot, k));
            cam.fieldOfView = Mathf.Lerp(50f, camFov, k);
            yield return null;
        }
        cam.transform.localPosition = camLocalPos; cam.transform.localRotation = camLocalRot; cam.fieldOfView = camFov;
        jugador.controlExterno = false;
        activo = false; transicion = false;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        RefrescarPantallas();
    }

    // ================================================================ UI BASE
    RectTransform R(string n, Transform p, Vector2 a0, Vector2 a1, Vector2 pos, Vector2 tam)
    {
        var go = new GameObject(n, typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.SetParent(p, false);
        rt.anchorMin = a0; rt.anchorMax = a1; rt.anchoredPosition = pos; rt.sizeDelta = tam; return rt;
    }
    void Stretch(RectTransform rt, float l, float r, float t, float b) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t); }
    Text T(Transform p, string s, int size, TextAnchor al, Color? c = null)
    {
        var rt = R("Txt", p, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var t = rt.gameObject.AddComponent<Text>(); t.font = fuente; t.text = s; t.fontSize = size; t.alignment = al; t.color = c ?? Tema.Texto;
        t.supportRichText = true; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; return t;
    }
    Button B(Transform p, string s, Action a, float w, float h, Color? col = null, int size = 19, TextAnchor al = TextAnchor.MiddleCenter, string desc = null)
    {
        var rt = R("Btn", p, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(w, h));
        Color fondo = col ?? cBoton; fondo.a = 1f;
        var img = rt.gameObject.AddComponent<Image>(); img.color = fondo;
        var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = img; b.transition = Selectable.Transition.None;
        var acento = Img(R("Acento", rt, new Vector2(0, 0), new Vector2(0, 1), new Vector2(2.5f, 0), new Vector2(5, 0)), cAcento);
        var bt = rt.gameObject.AddComponent<BotonTema>();
        bt.fondo = img; bt.barra = acento; bt.normal = fondo; bt.resaltado = Color.Lerp(fondo, cAcento, 0.28f); bt.descripcion = desc; bt.Pintar();
        if (!string.IsNullOrEmpty(desc)) { string tt = System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", ""); bt.alResaltar = d => Detalle(tt.Length > 40 ? tt.Substring(0, 40) + "…" : tt, d); }
        var le = rt.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = h; le.minHeight = h;
        var t = T(rt, s, size, al, TextoSobre(fondo)); Stretch(t.rectTransform, 16, 14, 4, 4);
        b.onClick.AddListener(() => { if (!pausado) a?.Invoke(); });
        return b;
    }
    void Limpiar(RectTransform c) { foreach (Transform x in c) Destroy(x.gameObject); }

    void ConstruirUI()
    {
        if (canvas != null) Destroy(canvas.gameObject);
        var cg = new GameObject("CanvasSimuladorPitch", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = cg.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
        var sc = cg.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
        // fondo sólido a pantalla completa (tema claro u oscuro)
        var raiz = R("Monitor", cg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Stretch(raiz, 0, 0, 0, 0);
        raiz.gameObject.AddComponent<Image>().color = cFondo; raizUI = raiz.gameObject;
        // pasos del simulador (arriba), estilo pestañas
        var pasosR = R("Pasos", raiz, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -20), new Vector2(0, 40));
        pasosR.gameObject.AddComponent<Image>().color = Tema.Barra;
        pasosTxt = T(pasosR, "", 15, TextAnchor.MiddleCenter, Tema.TextoSec); Stretch(pasosTxt.rectTransform, 20, 20, 0, 0);
        // barra de título
        var barra = R("Barra", raiz, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -70), new Vector2(0, 60));
        barra.gameObject.AddComponent<Image>().color = Tema.Panel;
        Img(R("Linea", barra, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(0, 2)), Tema.Linea);
        titulo = T(barra, "", 24, TextAnchor.MiddleLeft, cAcento); titulo.fontStyle = FontStyle.Bold; Stretch(titulo.rectTransform, 24, 470, 0, 0);
        reloj = T(barra, "", 30, TextAnchor.MiddleRight, Tema.Texto); reloj.fontStyle = FontStyle.Bold; Stretch(reloj.rectTransform, 600, 300, 0, 0);
        var tb = B(barra, AjustesJuego.TemaClaro ? "Tema oscuro (T)" : "Tema claro (T)", CambiarTema, 160, 40, null, 16, TextAnchor.MiddleCenter, "Cambia los colores de esta pantalla entre fondo oscuro y fondo claro. Se recuerda para la próxima vez.");
        var tr2 = (RectTransform)tb.transform; tr2.anchorMin = tr2.anchorMax = new Vector2(1, .5f); tr2.anchoredPosition = new Vector2(-220, 0);
        var pb = B(barra, "|| Pausa (Esc)", () => Pausar(true), 130, 40, null, 16, TextAnchor.MiddleCenter, "Detiene el reloj. Desde la pausa puedes reanudar, reiniciar el caso o salir.");
        var pr = (RectTransform)pb.transform; pr.anchorMin = pr.anchorMax = new Vector2(1, .5f); pr.anchoredPosition = new Vector2(-75, 0);
        // panel derecho: explicación de lo que estás mirando
        var det = R("Detalle", raiz, new Vector2(1, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
        det.pivot = new Vector2(1, .5f); det.offsetMin = new Vector2(-360, 36); det.offsetMax = new Vector2(0, -100);
        det.gameObject.AddComponent<Image>().color = Tema.Panel;
        Img(R("Sep", det, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(2, 0)), Tema.Linea);
        detTitulo = T(det, "", 21, TextAnchor.UpperLeft, Tema.Texto); detTitulo.fontStyle = FontStyle.Bold; Stretch(detTitulo.rectTransform, 24, 20, 20, 0);
        detTitulo.rectTransform.anchorMin = new Vector2(0, 1); detTitulo.rectTransform.offsetMin = new Vector2(24, -60);
        detTexto = T(det, "", 17, TextAnchor.UpperLeft, Tema.TextoSec); Stretch(detTexto.rectTransform, 24, 20, 64, 16); detTexto.lineSpacing = 1.12f;
        // barra inferior con atajos
        var at = R("Atajos", raiz, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 18), new Vector2(0, 36));
        at.gameObject.AddComponent<Image>().color = Tema.Barra;
        var att = T(at, "<b>Clic</b> o <b>↑ ↓ + Enter</b>: elegir    <b>1 · 2 · 3</b>: opción A, B, C    <b>Esc</b>: pausa / volver    <b>T</b>: tema claro u oscuro", 15, TextAnchor.MiddleLeft, Tema.TextoSec);
        Stretch(att.rectTransform, 24, 20, 0, 0);
        // contenido principal (a la izquierda del panel de detalle)
        var cont = R("Contenido", raiz, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Stretch(cont, 0, 360, 40, 36);
        cuerpo = T(cont, "", 21, TextAnchor.UpperLeft); Stretch(cuerpo.rectTransform, 30, 30, 76, 330);
        opciones = R("Opciones", cont, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Stretch(opciones, 30, 30, 300, 150);
        var vl = opciones.gameObject.AddComponent<VerticalLayoutGroup>(); vl.spacing = 8; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childForceExpandWidth = true; vl.childAlignment = TextAnchor.UpperCenter;
        cartas = R("Cartas", cont, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 110), new Vector2(-60, 70));
        var hl = cartas.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 8; hl.childControlWidth = true; hl.childControlHeight = false; hl.childForceExpandWidth = true; hl.childAlignment = TextAnchor.MiddleCenter;
        pie = R("Pie", cont, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 40), new Vector2(-60, 56));
        var hp = pie.gameObject.AddComponent<HorizontalLayoutGroup>(); hp.spacing = 14; hp.childControlWidth = false; hp.childControlHeight = false; hp.childForceExpandWidth = false; hp.childAlignment = TextAnchor.MiddleCenter;
        barras = R("Barras", cont, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Stretch(barras, 470, 30, 90, 120);
        var vb = barras.gameObject.AddComponent<VerticalLayoutGroup>(); vb.spacing = 6; vb.childControlHeight = false; vb.childControlWidth = true; vb.childForceExpandHeight = false;
        // entrada de texto (gancho escrito)
        var inR = R("Entrada", cont, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 185), new Vector2(-60, 46));
        inR.gameObject.AddComponent<Image>().color = Tema.Claro ? new Color(0.97f, 0.97f, 0.98f) : Color.white;
        Img(R("Borde", inR, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(0, 2)), cAcento);
        entrada = inR.gameObject.AddComponent<InputField>();
        var it = T(inR, "", 18, TextAnchor.MiddleLeft, Color.black); Stretch(it.rectTransform, 10, 10, 2, 2); it.supportRichText = false;
        var ph = T(inR, "Opcional: escribe tu propia frase gancho (máx. 140 caracteres) y elige una versión", 17, TextAnchor.MiddleLeft, new Color(0, 0, 0, .45f)); Stretch(ph.rectTransform, 10, 10, 2, 2); ph.fontStyle = FontStyle.Italic;
        entrada.textComponent = it; entrada.placeholder = ph; entrada.characterLimit = 140;
        // nota del jurado
        var nr = R("Nota", cont, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -100), new Vector2(760, 50));
        nr.gameObject.AddComponent<Image>().color = new Color(0.98f, 0.93f, 0.6f, 1f);
        notaTxt = T(nr, "", 20, TextAnchor.MiddleCenter, Color.black); notaTxt.fontStyle = FontStyle.Italic; notaGO = nr.gameObject; notaGO.SetActive(false);
        // banner objeción
        var bn = R("Banner", cont, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 120), new Vector2(620, 110));
        bn.gameObject.AddComponent<Image>().color = new Color(0.8f, 0.1f, 0.1f, 0.95f);
        bannerTxt = T(bn, "¡OBJECIÓN!", 64, TextAnchor.MiddleCenter, Color.white); bannerTxt.fontStyle = FontStyle.BoldAndItalic; banner = bn.gameObject; banner.SetActive(false);
        // pausa
        var pz = R("Pausa", raiz, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Stretch(pz, 0, 0, 0, 0);
        pz.gameObject.AddComponent<Image>().color = Tema.Claro ? new Color(1, 1, 1, 0.9f) : new Color(0, 0, 0, 0.85f);
        var pt = T(pz, "<b>PAUSA</b>\n<size=20>El reloj está detenido</size>", 44, TextAnchor.UpperCenter, Tema.Texto); Stretch(pt.rectTransform, 0, 0, 140, 0);
        var pc = R("Botones", pz, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -30), new Vector2(320, 200));
        var pv = pc.gameObject.AddComponent<VerticalLayoutGroup>(); pv.spacing = 12; pv.childControlHeight = false; pv.childControlWidth = false; pv.childAlignment = TextAnchor.MiddleCenter;
        BotonPausa(pc, "Reanudar", () => Pausar(false));
        BotonPausa(pc, "Reiniciar caso", () => { Pausar(false); GuardarIntento(false); MostrarElegirCaso(); });
        BotonPausa(pc, "Salir de la simulación", () => { Pausar(false); if (fase >= Fase.Briefing && fase <= Fase.Preguntas) GuardarIntento(false); MostrarMenu(); });
        panelPausa = pz.gameObject; panelPausa.SetActive(false);
        raizUI.SetActive(false);
    }

    Image Img(RectTransform rt, Color c) { var i = rt.gameObject.AddComponent<Image>(); i.color = c; return i; }
    static Color TextoSobre(Color fondo) => (0.299f * fondo.r + 0.587f * fondo.g + 0.114f * fondo.b) > 0.55f ? new Color(0.07f, 0.08f, 0.1f) : new Color(0.95f, 0.96f, 0.97f);

    void CambiarTema()
    {
        if (fase >= Fase.Briefing && fase <= Fase.Deliberacion) { Nota("Cambia el tema desde el menú de la estación (el reloj está corriendo).", 2.2f); return; }
        AjustesJuego.TemaClaro = !AjustesJuego.TemaClaro; AjustesJuego.Guardar();
        bool activoUI = raizUI != null && raizUI.activeSelf;
        ConstruirUI();
        raizUI.SetActive(activoUI);
        switch (fase)
        {
            case Fase.ElegirCaso: MostrarElegirCaso(); break;
            case Fase.Historial: MostrarHistorial(); break;
            case Fase.Resultados: MostrarResultados(); break;
            case Fase.Feedback: MostrarFeedback(); break;
            default: MostrarMenu(); break;
        }
    }

    void Detalle(string tit, string txt) { if (detTitulo == null) return; detTitulo.text = tit; detTexto.text = txt; }

    void AyudaFase()
    {
        string[] nombres = { "Menú", "Caso", "Briefing", "Armado", "Presentación", "Preguntas", "Resultados" };
        int actual = fase <= Fase.Menu || fase == Fase.Historial ? 0 : fase == Fase.ElegirCaso ? 1 : fase == Fase.Briefing ? 2 : fase == Fase.Armado ? 3 :
                     fase == Fase.Presentacion ? 4 : fase == Fase.Preguntas ? 5 : 6;
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < nombres.Length; i++)
        {
            if (i > 0) sb.Append("     ›     ");
            if (i == actual) sb.Append("<b><color=" + Tema.HexAcento + ">" + nombres[i].ToUpper() + "</color></b>");
            else if (i < actual) sb.Append("<color=" + (Tema.Claro ? "#374151" : "#C9CED6") + ">" + nombres[i] + "</color>");
            else sb.Append(nombres[i]);
        }
        if (pasosTxt != null) pasosTxt.text = sb.ToString();
        switch (fase)
        {
            case Fase.Menu: Detalle("Cómo se usa", "Este es el menú de la estación.\n\n• <b>Simulación completa</b>: eliges un caso y un jurado y presentas de principio a fin.\n• <b>Mis resultados</b>: tus intentos guardados en este navegador.\n• <b>Levantarse</b>: vuelves al parque.\n\nPasa el ratón sobre una opción para ver qué hace."); break;
            case Fase.ElegirCaso: Detalle("Elige caso y jurado", "Primero elige el <b>jurado</b> abajo (cambia el tiempo y la dificultad), luego haz clic en un <b>caso</b> para empezar.\n\nAmable: más tiempo y pistas.\nExigente: 3 objeciones.\nEscéptico: menos tiempo, 4 objeciones y repreguntas."); break;
            case Fase.Briefing: Detalle("Briefing", "Lee el caso y tu <b>carpeta de evidencias</b>. Las usarás para responder al jurado.\n\nCuando estés listo pulsa <b>Empezar armado</b> o espera a que termine el tiempo."); break;
            case Fase.Armado: Detalle("Armado", "Haz clic en los bloques en el orden en que los presentarías.\n\nConsejo: el <b>gancho</b> va primero y el <b>pedido</b> al final."); break;
            case Fase.Presentacion: Detalle("Presentación", "Para cada bloque elige la mejor de las tres versiones (clic o teclas <b>1 · 2 · 3</b>).\n\nMira el reloj: si se acaba, los bloques que falten cuentan como no presentados."); break;
            case Fase.Preguntas: Detalle("Objeciones del jurado", "1. Si tu respuesta se apoya en un dato, selecciona primero la <b>carta de evidencia</b> de abajo.\n2. Luego elige tu respuesta (clic o 1 · 2 · 3)."); break;
            case Fase.Resultados: case Fase.Feedback: Detalle("Tus resultados", "Puntaje de 0 a 100 en 8 criterios.\n\n• <b>Ver qué mejorar</b>: fortalezas, errores concretos y 3 acciones priorizadas.\n• <b>Reintentar</b>: el mismo caso otra vez."); break;
            case Fase.Historial: Detalle("Mis resultados", "Tus últimos intentos en este navegador y tu primer intento por caso, para medir tu avance."); break;
            default: Detalle("", ""); break;
        }
    }

    void BotonPausa(Transform p, string s, Action a)
    {
        var rt = R("Btn", p, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 52));
        var img = rt.gameObject.AddComponent<Image>(); img.color = cBoton; var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = img;
        var t = T(rt, s, 21, TextAnchor.MiddleCenter, TextoSobre(cBoton)); b.onClick.AddListener(() => a());
    }

    void Pantalla(string tit, string body, bool conBarras = false)
    {
        titulo.text = tit; cuerpo.text = body; reloj.text = "";
        Limpiar(opciones); Limpiar(cartas); Limpiar(pie); Limpiar(barras);
        entrada.gameObject.SetActive(false); banner.SetActive(false);
        Stretch(cuerpo.rectTransform, 30, conBarras ? 470 : 30, 76, 330);
        AyudaFase();
        Stretch(opciones, 30, 30, 300, 190);
    }

    void Nota(string s, float seg = 2.2f) { if (string.IsNullOrEmpty(s)) return; notaTxt.text = "Nota del jurado: " + s; notaGO.SetActive(true); notaHasta = Time.unscaledTime + seg; }

    void Pausar(bool p)
    {
        if (fase < Fase.Briefing || fase > Fase.Preguntas) { if (p) MostrarMenu(); return; }
        pausado = p; panelPausa.SetActive(p);
    }

    // ================================================================ PANTALLAS
    void MostrarMenu()
    {
        fase = Fase.Menu; pausado = false; panelPausa.SetActive(false);
        var g = Cargar();
        int mejor = g.historial.Where(h => h.completo).Select(h => h.puntaje).DefaultIfEmpty(0).Max();
        Pantalla(estActual.nombre + " · Simulador de pitch",
            "Presenta un proyecto ante un <b>jurado virtual</b> y defiéndelo con evidencias.\n\n" +
            "1. <b>Briefing:</b> lee el caso y tu carpeta de evidencias.\n2. <b>Armado:</b> ordena los 7 bloques del pitch.\n" +
            "3. <b>Presentación:</b> elige la mejor versión de cada bloque contra reloj.\n4. <b>Objeciones:</b> responde al jurado mostrando la carta correcta.\n" +
            "5. <b>Resultados:</b> puntaje de 0 a 100 en 8 criterios y qué mejorar.\n\n" +
            (mejor > 0 ? "Tu mejor puntaje: <b>" + mejor + "</b>   ·   " : "") + "Intentos: " + g.historial.Count +
            (g.insignias.Count > 0 ? "\nInsignias: " + string.Join(", ", g.insignias) : ""));
        B(opciones, "Simulación completa  (6–8 min)", MostrarElegirCaso, 500, 58, cAcento, 22, TextAnchor.MiddleCenter, "Eliges un caso y un jurado, lees el briefing, armas el pitch, lo presentas contra reloj y respondes las objeciones. Al final recibes un puntaje y qué mejorar.");
        B(opciones, "Mis resultados", MostrarHistorial, 500, 52, null, 19, TextAnchor.MiddleCenter, "Tus intentos anteriores guardados en este navegador, con puntaje, caso y jurado.");
        B(opciones, "Levantarse", Salir, 500, 52, null, 19, TextAnchor.MiddleCenter, "Sales de la estación y vuelves a caminar por el parque.");
    }

    void MostrarHistorial()
    {
        fase = Fase.Historial;
        var g = Cargar();
        string s = g.historial.Count == 0 ? "Aún no tienes intentos." : "";
        foreach (var h in g.historial.AsEnumerable().Reverse().Take(12))
            s += h.fecha + " · " + h.caso + " · jurado " + h.jurado + " · " + (h.completo ? "<b>" + h.puntaje + "/100</b> " + ContenidoPitch.BandaDe(h.puntaje).nombre : "<color=" + Tema.HexSec + ">incompleto</color>") + "\n";
        if (g.primerIntento.Count > 0) s += "\n<b>Primer intento por caso</b> (para medir tu avance): " + string.Join(" · ", g.primerIntento);
        Pantalla("Mis resultados", s);
        B(pie, "Volver", MostrarMenu, 220, 50);
    }

    void MostrarElegirCaso()
    {
        fase = Fase.ElegirCaso;
        Pantalla("Elige un caso y un jurado", "Los casos y sus datos son <b>ficticios</b>, creados para practicar.\n\nJurado seleccionado: <b>" + ContenidoPitch.NombreJurado(jurado) + "</b>  " +
            "(Amable: 3:30, pistas, 2 objeciones · Exigente: 3:00, 3 objeciones · Escéptico: 2:30, 4 objeciones y repreguntas)");
        foreach (var c in ContenidoPitch.Casos)
        {
            var cc = c;
            B(opciones, "<b>" + c.titulo + "</b>  —  " + c.resumen + "  <i>(" + c.cliente + ")</i>", () => Comenzar(cc), 900, 62, null, 19, TextAnchor.MiddleLeft, "<b>Cliente:</b> " + c.cliente + "\n\n" + c.resumen + "\n\nHaz clic para empezar con el jurado " + ContenidoPitch.NombreJurado(jurado) + ".");
        }
        foreach (Jurado j in Enum.GetValues(typeof(Jurado)))
        {
            var jj = j;
            B(pie, "Jurado " + ContenidoPitch.NombreJurado(j), () => { jurado = jj; MostrarElegirCaso(); }, 220, 48, j == jurado ? cAcento : (Color?)null, 19, TextAnchor.MiddleCenter, j == Jurado.Amable ? "3:30 de presentación, pistas en cada bloque y 2 objeciones. Ideal para empezar." : j == Jurado.Exigente ? "3:00 de presentación y 3 objeciones." : "2:30 de presentación, 4 objeciones y repreguntas si respondes débil.");
        }
        B(pie, "Volver", MostrarMenu, 140, 48);
    }

    void Comenzar(Caso c)
    {
        caso = c; semilla = Environment.TickCount & 0x7FFFFFFF; rnd = new System.Random(semilla);
        eventos.Clear(); orden.Clear(); ganchoEscrito = ""; idxBloque = 0; idxObj = 0; enRepregunta = false;
        bloquesBarajados = caso.bloques.Select(b => b.id).OrderBy(_ => rnd.Next()).ToList();
        int nivelJ = (int)jurado;
        objs = caso.objeciones.Where(o => ContenidoPitch.NivelNum(o.nivel) <= nivelJ).OrderBy(_ => rnd.Next()).Take(ContenidoPitch.NumObjeciones(jurado)).ToList();
        fase = Fase.Briefing; tFase = 90f;
        string ev = "";
        foreach (var e in caso.evidencias) ev += "• <b>" + e.titulo + ":</b> " + e.texto + "\n";
        Pantalla("Briefing · " + caso.titulo + " (caso ficticio)",
            "<b>Cliente:</b> " + caso.cliente + "\n<b>Idea:</b> " + caso.resumen + "\n\n<b>Tu carpeta de evidencias</b> (la usarás para responder al jurado):\n" + ev);
        Stretch(cuerpo.rectTransform, 30, 30, 76, 120);
        B(pie, "Empezar armado ►", IniciarArmado, 260, 50, cAcento);
    }

    void IniciarArmado()
    {
        fase = Fase.Armado; tFase = 60f; orden.Clear();
        PintarArmado();
    }

    void PintarArmado()
    {
        Pantalla("Armado · ordena los 7 bloques del pitch",
            "Haz clic en los bloques en el orden en que los presentarías.\n\nTu orden: " + (orden.Count == 0 ? "—" : string.Join("  →  ", orden.Select(id => caso.Bl(id).titulo))));
        Stretch(cuerpo.rectTransform, 30, 30, 76, 480);
        Stretch(opciones, 30, 30, 175, 150);
        foreach (var id in bloquesBarajados)
        {
            if (orden.Contains(id)) continue;
            var bid = id;
            B(opciones, caso.Bl(id).titulo, () => { orden.Add(bid); if (orden.Count == caso.bloques.Length) ConfirmarArmado(); else PintarArmado(); }, 400, 36, null, 18);
        }
        B(pie, "Reiniciar orden", () => { orden.Clear(); PintarArmado(); }, 220, 48);
    }

    void ConfirmarArmado()
    {
        foreach (var id in bloquesBarajados) if (!orden.Contains(id)) orden.Add(id);
        bool ok = orden.SequenceEqual(caso.ordenIdeal) || (caso.ordenAlt != null && caso.ordenAlt.Length > 0 && orden.SequenceEqual(caso.ordenAlt));
        int aciertos = 0; for (int i = 0; i < orden.Count; i++) if (orden[i] == caso.ordenIdeal[i]) aciertos++;
        float g = ok ? 3 : 3f * aciertos / orden.Count;
        Sumar("C3", g, 3, ok ? null : "Orden de bloques: " + aciertos + " de 7 en su lugar (el gancho va primero y el pedido al final).", "Armado");
        // la presentación sigue el orden correcto para que el pitch tenga sentido
        orden = caso.ordenIdeal.ToList();
        IniciarPresentacion();
    }

    void IniciarPresentacion()
    {
        fase = Fase.Presentacion; idxBloque = 0; tPitch = 0; tLimitePitch = ContenidoPitch.TiempoPitch(jurado);
        PintarBloque();
    }

    void PintarBloque()
    {
        var b = caso.Bl(orden[idxBloque]);
        versionesMostradas = b.versiones.OrderBy(_ => rnd.Next()).ToArray();
        string prog = ""; for (int i = 0; i < orden.Count; i++) prog += i < idxBloque ? "■" : (i == idxBloque ? "►" : "□");
        Pantalla("Presentación · bloque " + (idxBloque + 1) + "/7: " + b.titulo.ToUpper(),
            "Jurado " + ContenidoPitch.NombreJurado(jurado) + "   " + prog + "\nElige la mejor versión de este bloque (tiempo sugerido: " + b.tiempo + " s)." +
            (jurado == Jurado.Amable ? "\n<color=" + Tema.HexAzul + ">Pista: " + b.pista + "</color>" : ""));
        Stretch(cuerpo.rectTransform, 30, 30, 76, 470);
        Stretch(opciones, 30, 30, 165, b.id == "gancho" ? 245 : 150);
        string[] letras = { "A", "B", "C" };
        for (int i = 0; i < versionesMostradas.Length; i++)
        {
            var v = versionesMostradas[i];
            B(opciones, "<b>" + letras[i] + ")</b>  " + v.texto, () => ElegirVersion(v), 1000, 66, null, 18, TextAnchor.MiddleLeft);
        }
        if (b.id == "gancho") { entrada.gameObject.SetActive(true); entrada.text = ganchoEscrito; }
    }

    void ElegirVersion(Version v)
    {
        var b = caso.Bl(orden[idxBloque]);
        if (b.id == "gancho") { ganchoEscrito = entrada.text.Trim(); EvaluarGanchoEscrito(); }
        PuntuarOpcion(b.versiones.Select(x => x.puntos).ToArray(), v.puntos, v.calidad != "solida" ? (string.IsNullOrEmpty(v.nota) ? "Elegiste una versión débil." : v.nota) : null, Momento(), b.titulo);
        if (v.calidad != "solida") Nota(v.nota); else Nota("Bien. (" + b.titulo + ")", 1.0f);
        idxBloque++;
        if (idxBloque >= orden.Count) { Sumar("C3", 3, 3, null, Momento()); IniciarPreguntas(); }
        else PintarBloque();
    }

    void EvaluarGanchoEscrito()
    {
        if (string.IsNullOrEmpty(ganchoEscrito)) return;
        var palabras = ganchoEscrito.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (palabras.Length < 4) { Sumar("C8", 0, 3, "Tu gancho escrito era muy corto (menos de 4 palabras).", "Gancho"); return; }
        int pts = 0; var faltan = new List<string>();
        if (ganchoEscrito.Any(char.IsDigit)) pts++; else faltan.Add("un número");
        var cl = caso.cliente.ToLowerInvariant().Split(' ').Where(w => w.Length > 4).Concat(new[] { "cliente", "negocio", "mype", "agricultor", "operador", "contratista" });
        if (cl.Any(w => ganchoEscrito.ToLowerInvariant().Contains(w))) pts++; else faltan.Add("a tu cliente");
        if (palabras.Length <= 25) pts++; else faltan.Add("menos palabras (máx. 25)");
        Sumar("C8", pts, 3, pts < 3 ? "Tu gancho escrito no incluyó " + string.Join(", ", faltan) + "." : null, "Gancho");
    }

    void TiempoPitchAgotado()
    {
        int faltan = orden.Count - idxBloque;
        for (int i = idxBloque; i < orden.Count; i++)
        {
            var b = caso.Bl(orden[i]);
            PuntuarOpcion(b.versiones.Select(x => x.puntos).ToArray(), "", "Bloque «" + b.titulo + "» sin presentar: se acabó el reloj.", "3:00", b.titulo);
        }
        Sumar("C3", 3f * idxBloque / orden.Count, 3, "Quedaron " + faltan + " bloques sin presentar cuando se acabó el reloj.", Momento());
        Nota("¡Tiempo! Pasamos a las preguntas.");
        IniciarPreguntas();
    }

    void IniciarPreguntas()
    {
        fase = Fase.Preguntas; idxObj = 0; enRepregunta = false;
        if (objs.Count == 0) { Deliberar(); return; }
        PintarObjecion();
    }

    void PintarObjecion()
    {
        var o = objs[idxObj];
        string texto = enRepregunta ? o.repregunta.texto : o.texto;
        var resp = enRepregunta ? o.repregunta.respuestas : o.respuestas;
        tFase = enRepregunta ? Mathf.Max(10, o.repregunta.tiempo) : Mathf.Max(10, o.tiempo);
        respuestasMostradas = resp.OrderBy(_ => rnd.Next()).ToArray();
        cartaElegida = "";
        Pantalla("Ronda de preguntas · objeción " + (idxObj + 1) + "/" + objs.Count + (enRepregunta ? " (repregunta, un solo intento)" : ""),
            "<size=28><b>«" + texto + "»</b></size>\n\nElige tu respuesta. Si se apoya en un dato, <b>selecciona antes la carta de evidencia</b> que lo prueba.");
        Stretch(cuerpo.rectTransform, 30, 30, 76, 470);
        Stretch(opciones, 30, 30, 200, 190);
        string[] letras = { "A", "B", "C" };
        for (int i = 0; i < respuestasMostradas.Length; i++)
        {
            var r = respuestasMostradas[i];
            B(opciones, "<b>" + letras[i] + ")</b>  " + r.texto, () => Responder(r), 1000, 62, null, 19, TextAnchor.MiddleLeft);
        }
        PintarCartas();
        banner.SetActive(true); bannerHasta = Time.unscaledTime + 1.0f;
    }

    void PintarCartas()
    {
        Limpiar(cartas);
        foreach (var e in caso.evidencias)
        {
            var ee = e;
            B(cartas, (cartaElegida == e.id ? "> " : "") + e.titulo, () => { cartaElegida = cartaElegida == ee.id ? "" : ee.id; PintarCartas(); }, 160, 56, cartaElegida == e.id ? cAcento : cCarta, 17);
        }
    }

    void Responder(Respuesta r)
    {
        var o = objs[idxObj];
        var todas = (enRepregunta ? o.repregunta.respuestas : o.respuestas).Select(x => x.puntos).ToArray();
        string momento = "Objeción " + (idxObj + 1) + (enRepregunta ? " (repregunta)" : "");
        string puntos = r.puntos; string motivo = r.debil ? "Respuesta débil: «" + r.texto + "»" : null;
        bool requiere = !string.IsNullOrEmpty(r.evidencia);
        if (requiere && cartaElegida != r.evidencia)
        {
            var d = ContenidoPitch.Puntos(puntos);
            if (d.ContainsKey("C5")) d["C5"] = 0;
            if (d.ContainsKey("C7")) d["C7"] = Mathf.Max(0, d["C7"] - 1);
            puntos = string.Join(",", d.Select(kv => kv.Key + ":" + kv.Value));
            var cart = caso.Ev(cartaElegida);
            motivo = cart == null ? "Respondiste bien pero no mostraste la carta que lo prueba (" + caso.Ev(r.evidencia)?.titulo + ")."
                                  : "Mostraste la carta «" + cart.titulo + "», pero la pregunta pedía «" + caso.Ev(r.evidencia)?.titulo + "».";
            if (cart != null) Sumar("C5", -1, 0, null, momento);
            Nota(cart == null ? "¿Y la evidencia?" : "Esa carta no responde a mi pregunta.");
        }
        else if (!requiere && !string.IsNullOrEmpty(cartaElegida))
        {
            Sumar("C5", -1, 0, "Mostraste una carta que no respalda lo que dijiste.", momento);
        }
        else if (requiere) Nota("Buena respuesta, con evidencia.", 1.2f);
        else Nota("Mmm... no me convence.");
        PuntuarOpcion(todas, puntos, motivo, momento, "Objeción");
        SiguienteObjecion(r.debil);
    }

    void ObjecionSinTiempo()
    {
        var o = objs[idxObj];
        var todas = (enRepregunta ? o.repregunta.respuestas : o.respuestas).Select(x => x.puntos).ToArray();
        PuntuarOpcion(todas, "", "Se acabó el tiempo en la objeción " + (idxObj + 1) + ": cuenta como la respuesta más débil.", "Objeción " + (idxObj + 1), "Objeción");
        Nota("Se acabó el tiempo.");
        SiguienteObjecion(true);
    }

    void SiguienteObjecion(bool debil)
    {
        var o = objs[idxObj];
        if (!enRepregunta && debil && jurado == Jurado.Esceptico && o.repregunta != null && !string.IsNullOrEmpty(o.repregunta.texto))
        { enRepregunta = true; PintarObjecion(); return; }
        enRepregunta = false; idxObj++;
        if (idxObj >= objs.Count) Deliberar(); else PintarObjecion();
    }

    void Deliberar()
    {
        fase = Fase.Deliberacion; tFase = 3f;
        Pantalla("Deliberación", "<size=30>El jurado conversa y anota...</size>");
        Calcular();
        GuardarIntento(true);
    }

    // ================================================================ EVALUACIÓN
    void Sumar(string c, float g, float p, string motivo, string momento) => eventos.Add(new Evento { c = c, g = g, p = p, motivo = motivo, momento = momento });

    void PuntuarOpcion(string[] todas, string elegida, string motivo, string momento, string contexto)
    {
        var maxs = new Dictionary<string, int>();
        foreach (var s in todas) foreach (var kv in ContenidoPitch.Puntos(s)) maxs[kv.Key] = Mathf.Max(maxs.ContainsKey(kv.Key) ? maxs[kv.Key] : 0, kv.Value);
        var el = ContenidoPitch.Puntos(elegida);
        bool primero = true;
        foreach (var kv in maxs)
        {
            float g = el.ContainsKey(kv.Key) ? el[kv.Key] : 0;
            Sumar(kv.Key, g, kv.Value, (primero && g < kv.Value) ? motivo : null, momento);
            if (g < kv.Value) primero = false;
        }
    }

    void Calcular()
    {
        rPorCriterio.Clear();
        float sumW = 0, total = 0;
        foreach (var c in ContenidoPitch.Criterios)
        {
            float g = eventos.Where(e => e.c == c.id).Sum(e => e.g), p = eventos.Where(e => e.c == c.id).Sum(e => e.p);
            if (p <= 0) continue;
            float r = Mathf.Clamp01(g / p);
            rPorCriterio[c.id] = r; sumW += c.peso; total += c.peso * r;
        }
        puntajeFinal = sumW > 0 ? total / sumW * 100f : 0;
    }

    void MostrarResultados()
    {
        fase = Fase.Resultados;
        var banda = ContenidoPitch.BandaDe(puntajeFinal);
        Pantalla("Resultados · " + caso.titulo + " · jurado " + ContenidoPitch.NombreJurado(jurado), "", true);
        StartCoroutine(CoContar(banda));
        foreach (var c in ContenidoPitch.Criterios)
        {
            if (!rPorCriterio.TryGetValue(c.id, out var r)) continue;
            var fila = R("Fila", barras, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, 46));
            var le = fila.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = 46;
            var lab = T(fila, "<b>" + c.id + "</b> " + c.nombre + " <size=14>(" + c.peso + " %)</size>", 16, TextAnchor.UpperLeft); Stretch(lab.rectTransform, 0, 0, 0, 22);
            var bg = R("Bg", fila, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 10), new Vector2(0, 18)); bg.gameObject.AddComponent<Image>().color = Tema.Linea;
            var fg = R("Fg", bg, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero); fg.pivot = new Vector2(0, .5f); fg.offsetMin = fg.offsetMax = Vector2.zero;
            fg.anchorMax = new Vector2(r, 1);
            int nivel = ContenidoPitch.Nivel(r);
            fg.gameObject.AddComponent<Image>().color = nivel >= 4 ? new Color(.3f, .8f, .4f) : nivel == 3 ? new Color(.3f, .6f, .95f) : nivel == 2 ? new Color(.98f, .7f, .2f) : new Color(.9f, .3f, .3f);
            var nv = T(bg, ContenidoPitch.NombresNivel[nivel - 1] + " " + Mathf.RoundToInt(r * 100) + "%", 13, TextAnchor.MiddleRight); Stretch(nv.rectTransform, 0, 6, 0, 0);
        }
        B(pie, "Ver qué mejorar", MostrarFeedback, 240, 50, cAcento);
        B(pie, "Reintentar", () => Comenzar(caso), 180, 50);
        B(pie, "Menú de la estación", MostrarMenu, 220, 50);
    }

    IEnumerator CoContar(ContenidoPitch.Banda banda)
    {
        for (float t = 0; t < 1.5f; t += Time.unscaledDeltaTime)
        {
            if (fase != Fase.Resultados) yield break;
            cuerpo.text = Encabezado(Mathf.Lerp(0, puntajeFinal, t / 1.5f), null);
            yield return null;
        }
        cuerpo.text = Encabezado(puntajeFinal, banda);
    }

    string Encabezado(float p, ContenidoPitch.Banda banda)
    {
        string s = "<size=96><b>" + Mathf.RoundToInt(p) + "</b></size><size=36>/100</size>\n";
        if (banda != null)
        {
            s += "<size=34><b><color=#" + ColorUtility.ToHtmlStringRGB(banda.color) + ">[ " + banda.nombre.ToUpper() + " ]</color></b></size>\n\n";
            var dims = new[] { "Claridad", "Coherencia", "Persuasión" };
            foreach (var d in dims)
            {
                var cs = ContenidoPitch.Criterios.Where(c => c.dimension == d && rPorCriterio.ContainsKey(c.id)).ToArray();
                if (cs.Length == 0) continue;
                float v = cs.Sum(c => c.peso * rPorCriterio[c.id]) / cs.Sum(c => c.peso) * 100;
                s += d + ": <b>" + Mathf.RoundToInt(v) + "%</b>\n";
            }
            if (puntajeFinal < 50) s += "\n<color=" + Tema.HexRojo + ">Sugerencia: practica con el jurado Amable y usa las pistas.</color>";
        }
        return s;
    }

    void MostrarFeedback()
    {
        fase = Fase.Feedback;
        var banda = ContenidoPitch.BandaDe(puntajeFinal);
        string s = "<b>RESULTADO: " + Mathf.RoundToInt(puntajeFinal) + "/100 · " + banda.nombre + " · Jurado " + ContenidoPitch.NombreJurado(jurado) + " · Caso " + caso.titulo + "</b>\n\n";
        var fort = ContenidoPitch.Criterios.Where(c => rPorCriterio.ContainsKey(c.id) && ContenidoPitch.Nivel(rPorCriterio[c.id]) == 4).Take(3).ToList();
        s += "<color=" + Tema.HexVerde + "><b>FORTALEZAS</b></color>\n" + (fort.Count == 0 ? "— Aún ningún criterio en nivel Destacado.\n" : string.Join("\n", fort.Select((c, i) => (i + 1) + ". " + c.nombre + ": " + c.fortaleza)) + "\n");
        var errs = eventos.Where(e => !string.IsNullOrEmpty(e.motivo)).Take(5).ToList();
        s += "\n<color=" + Tema.HexRojo + "><b>ERRORES CONCRETOS</b></color>\n" + (errs.Count == 0 ? "— Ninguno. ¡Excelente!\n" : string.Join("\n", errs.Select(e => "• " + e.momento + " · " + Nombre(e.c) + ": " + e.motivo)) + "\n");
        var acc = ContenidoPitch.Criterios.Where(c => rPorCriterio.ContainsKey(c.id)).OrderByDescending(c => c.peso * (1 - rPorCriterio[c.id])).Take(3).ToList();
        s += "\n<color=" + Tema.HexAcento + "><b>3 ACCIONES PRIORIZADAS</b></color> (las que más suben tu nota)\n" +
             string.Join("\n", acc.Select((c, i) => (i + 1) + ". " + c.accion + "  (+" + Mathf.RoundToInt(c.peso * (1 - rPorCriterio[c.id])) + " posibles)")) + "\n";
        if (acc.Count > 0) s += "\n<b>RECURSO RECOMENDADO:</b> " + acc[0].recurso;
        Pantalla("Feedback del jurado", s);
        Stretch(cuerpo.rectTransform, 30, 30, 76, 110);
        B(pie, "Reintentar", () => Comenzar(caso), 180, 50, cAcento);
        B(pie, "Ver puntaje", MostrarResultados, 180, 50);
        B(pie, "Menú de la estación", MostrarMenu, 220, 50);
    }

    static string Nombre(string id) => ContenidoPitch.Criterios.First(c => c.id == id).nombre;
    string Momento() { float t = tPitch; return ((int)t / 60) + ":" + ((int)t % 60).ToString("00"); }

    // ================================================================ GUARDADO
    [Serializable] public class Intento { public string fecha, caso, jurado, estacion; public int puntaje, semilla; public bool completo; }
    [Serializable] public class Guardado { public List<Intento> historial = new List<Intento>(); public List<string> primerIntento = new List<string>(); public List<string> insignias = new List<string>(); }
    const string Clave = "pitch.save.v1";
    static Guardado Cargar()
    {
        var j = PlayerPrefs.GetString(Clave, "");
        if (string.IsNullOrEmpty(j)) return new Guardado();
        try { return JsonUtility.FromJson<Guardado>(j) ?? new Guardado(); } catch { return new Guardado(); }
    }
    void GuardarIntento(bool completo)
    {
        if (caso == null) return;
        var g = Cargar();
        int p = Mathf.RoundToInt(puntajeFinal);
        g.historial.Add(new Intento { fecha = DateTime.Now.ToString("dd/MM HH:mm"), caso = caso.titulo, jurado = ContenidoPitch.NombreJurado(jurado), estacion = estActual != null ? estActual.nombre : "", puntaje = completo ? p : 0, semilla = semilla, completo = completo });
        while (g.historial.Count > 20) g.historial.RemoveAt(0);
        if (completo)
        {
            if (!g.primerIntento.Any(x => x.StartsWith(caso.titulo + ":"))) g.primerIntento.Add(caso.titulo + ": " + p);
            void Ins(string n) { if (!g.insignias.Contains(n)) { g.insignias.Add(n); UIParque.I?.Toast("Insignia: " + n); } }
            Ins("Primer pitch");
            if (p >= 85) Ins("Listo para presentar");
            if (jurado == Jurado.Esceptico && p >= 70) Ins("Venciste al escéptico");
        }
        PlayerPrefs.SetString(Clave, JsonUtility.ToJson(g)); PlayerPrefs.Save();
    }

    // ================================================================ BUCLE
    void Update()
    {
        if (!activo || transicion) return;
        if (notaGO.activeSelf && Time.unscaledTime > notaHasta) notaGO.SetActive(false);
        if (banner.activeSelf && Time.unscaledTime > bannerHasta) banner.SetActive(false);
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (fase >= Fase.Briefing && fase <= Fase.Preguntas) Pausar(!pausado);
            else if (fase == Fase.Menu) Salir();
            else MostrarMenu();
        }
        if (Cursor.lockState == CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (kb != null && kb.tKey.wasPressedThisFrame && !(entrada != null && entrada.isFocused)) CambiarTema();
        // teclado: 1·2·3 eligen la opción A·B·C; si no hay nada seleccionado se selecciona la primera opción
        if (kb != null && !pausado && !(entrada != null && entrada.isFocused))
        {
            int n = kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame ? 0 : kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame ? 1 :
                    kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame ? 2 : -1;
            if (n >= 0 && n < opciones.childCount && (fase == Fase.Presentacion || fase == Fase.Preguntas || fase == Fase.Menu))
            { var bb = opciones.GetChild(n).GetComponent<Button>(); if (bb != null) { bb.onClick.Invoke(); return; } }
        }
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null && !pausado && (es.currentSelectedGameObject == null || !es.currentSelectedGameObject.activeInHierarchy) && (kb != null && (kb.downArrowKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)))
        {
            Transform primero = opciones.childCount > 0 ? opciones.GetChild(0) : pie.childCount > 0 ? pie.GetChild(0) : null;
            if (primero != null) es.SetSelectedGameObject(primero.gameObject);
        }
        if (pausado) return;
        float dt = Time.unscaledDeltaTime;
        switch (fase)
        {
            case Fase.Briefing:
                tFase -= dt; reloj.text = Fmt(tFase); if (tFase <= 0) IniciarArmado(); break;
            case Fase.Armado:
                tFase -= dt; reloj.text = Fmt(tFase); if (tFase <= 0) ConfirmarArmado(); break;
            case Fase.Presentacion:
                tPitch += dt; float rest = tLimitePitch - tPitch;
                reloj.text = (rest <= 30 ? "<color=" + Tema.HexAlerta + ">" : "") + Fmt(rest) + (rest <= 30 ? "</color>" : "");
                if (rest <= 30) reloj.transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6)));
                else reloj.transform.localScale = Vector3.one;
                if (rest <= 0) { reloj.transform.localScale = Vector3.one; TiempoPitchAgotado(); }
                break;
            case Fase.Preguntas:
                tFase -= dt; reloj.text = (tFase <= 5 ? "<color=" + Tema.HexAlerta + ">" : "") + Fmt(tFase) + (tFase <= 5 ? "</color>" : "");
                if (tFase <= 0) ObjecionSinTiempo(); break;
            case Fase.Deliberacion:
                tFase -= dt; if (tFase <= 0) MostrarResultados(); break;
        }
    }

    static string Fmt(float s) { s = Mathf.Max(0, s); return ((int)s / 60) + ":" + ((int)s % 60).ToString("00"); }
}
