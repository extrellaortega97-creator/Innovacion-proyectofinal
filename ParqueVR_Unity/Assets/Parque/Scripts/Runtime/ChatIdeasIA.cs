using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

// IDEA-bot: asistente de la Sala de Procesos Creativos.
// Conversa (saludo, ayuda, proyectos, zonas, controles...) y recoge ideas con un flujo guiado:
//   elegir proyecto → escribir idea → confirmar → guardar.
// Nunca toma una pregunta como nombre de proyecto ni como idea (CerebroBot detecta la intención).
public class ChatIdeasIA : MonoBehaviour
{
    public static ChatIdeasIA I;
    readonly List<string> lineas = new List<string>();
    enum Estado { Libre, EligiendoProyecto, ConfirmandoNuevo, EscribiendoIdea, ConfirmandoIdea }
    Estado estado = Estado.Libre;
    string proyecto = "", ideaPendiente = "", nuevoPendiente = "";
    bool esperandoIA;

    void Awake() { I = this; }

    public void Abrir()
    {
        var ui = UIParque.I;
        ui.alEnviarChat = Recibir;
        ui.AbrirChat("IDEA-bot · Asistente de ideas");
        if (lineas.Count == 0)
        {
            Bot("¡Hola! Soy <b>IDEA-bot</b>, el asistente de la Sala de Procesos Creativos.");
            Bot("Puedo contarte qué <b>proyectos</b> hay en el parque, mostrarte las <b>zonas</b> y guardar tus <b>ideas</b> para mejorarlos. ¿Por dónde empezamos?");
            Sugerencias("¿Qué proyectos hay?", "Quiero dejar una idea", "Proyectos destacados");
        }
        Pintar();
    }

    void Bot(string s) => lineas.Add("<color=#66D9FF><b>IDEA-bot:</b></color> " + s);
    void Yo(string s) => lineas.Add("<color=#F59E2E><b>Tú:</b></color> " + s.Replace("<", "‹"));
    void Sugerencias(params string[] s) => lineas.Add("   <color=#9AA4B2><i>Prueba: " + string.Join(" · ", s) + "</i></color>");
    void Varias(List<string> l) { if (l == null) return; Bot(l[0]); for (int i = 1; i < l.Count; i++) lineas.Add(l[i]); }

    void Pintar()
    {
        if (UIParque.I == null || UIParque.I.chatLog == null) return;
        int desde = Mathf.Max(0, lineas.Count - 16);
        UIParque.I.chatLog.text = string.Join("\n", lineas.GetRange(desde, lineas.Count - desde));
    }

    // Usado también por la prueba automática
    public string UltimasLineas(int n) { int d = Mathf.Max(0, lineas.Count - n); return string.Join("\n", lineas.GetRange(d, lineas.Count - d)); }

    void Recibir(string s)
    {
        if (esperandoIA || string.IsNullOrWhiteSpace(s)) return;
        Yo(s);
        Procesar(CerebroBot.Analizar(s));
        Pintar();
    }

    // ----------------------------------------------------------------- lógica principal
    void Procesar(CerebroBot.Analisis a)
    {
        var it = a.intencion;
        if (it == CerebroBot.Intencion.Cancelar && estado != Estado.Libre)
        {
            estado = Estado.Libre; Bot("Listo, lo dejamos. ¿Te ayudo con algo más?"); return;
        }

        switch (estado)
        {
            case Estado.ConfirmandoIdea:
                if (it == CerebroBot.Intencion.Si) { GuardarIdea(); return; }
                if (it == CerebroBot.Intencion.No) { estado = Estado.EscribiendoIdea; Bot("Ok, escríbela de nuevo como prefieras (o escribe <i>cancelar</i>)."); return; }
                break;   // si escribe otra cosa, se interpreta normalmente

            case Estado.ConfirmandoNuevo:
                if (it == CerebroBot.Intencion.Si) { proyecto = nuevoPendiente; estado = Estado.EscribiendoIdea; Bot("Perfecto, proyecto nuevo <b>" + proyecto + "</b>. Cuéntame tu idea en una o dos frases."); return; }
                if (it == CerebroBot.Intencion.No) { estado = Estado.EligiendoProyecto; Varias(CerebroBot.ListaProyectos()); Bot("Escribe el <b>número</b> o el nombre de uno de estos proyectos."); return; }
                break;

            case Estado.EligiendoProyecto:
                if (a.numero > 0 && a.numero <= ContenidoParque.ProyectosEnProceso.Length && !a.esPregunta) { ElegirProyecto(a.numero - 1); return; }
                if (a.proyecto >= 0 && (it == CerebroBot.Intencion.Ninguna || it == CerebroBot.Intencion.InfoEntidad && !a.esPregunta)) { ElegirProyecto(a.proyecto); return; }
                if (it == CerebroBot.Intencion.Ninguna && !a.esPregunta && a.tokens.Length >= 1 && a.tokens.Length <= 7)
                {
                    nuevoPendiente = Recortar(a.original, 60); estado = Estado.ConfirmandoNuevo;
                    Bot("No encuentro <b>" + nuevoPendiente + "</b> entre los proyectos del parque. ¿Quieres registrarlo como un <b>proyecto nuevo</b>? (sí / no)");
                    return;
                }
                break;

            case Estado.EscribiendoIdea:
                if (it == CerebroBot.Intencion.Ninguna || it == CerebroBot.Intencion.DejarIdea && !a.esPregunta || it == CerebroBot.Intencion.Podcast)
                {
                    if (a.tokens.Length < 3) { Bot("Cuéntame un poco más: ¿qué agregarías o cambiarías en <b>" + proyecto + "</b>?"); return; }
                    ideaPendiente = Recortar(a.original, 280); estado = Estado.ConfirmandoIdea;
                    Bot("¿Guardo esta idea para <b>" + proyecto + "</b>?\n   «" + ideaPendiente.Replace("<", "‹") + "»\n   (sí / no)");
                    return;
                }
                break;
        }

        // ---- intenciones generales (sirven en cualquier estado)
        switch (it)
        {
            case CerebroBot.Intencion.Saludo:
                Bot("¡Hola! Pregúntame por los <b>proyectos</b> del parque, las <b>zonas</b>, o dime que quieres <b>dejar una idea</b>.");
                Recordatorio(); return;
            case CerebroBot.Intencion.Gracias: Bot("¡De nada! Aquí estaré en la entrada de la sala."); Recordatorio(); return;
            case CerebroBot.Intencion.Despedida: Bot("¡Hasta pronto! Recorre la Feria y el Centro de Innovación, seguro te inspiran más ideas."); estado = Estado.Libre; return;
            case CerebroBot.Intencion.Ayuda:
                Bot("Esto es lo que puedo hacer:");
                lineas.Add("   • Mostrarte los <b>proyectos en proceso</b> y los <b>proyectos destacados</b> del parque.");
                lineas.Add("   • Contarte de qué trata un proyecto o una zona y cómo llegar.");
                lineas.Add("   • Guardar tu <b>idea</b> para un proyecto (y ver las <i>últimas ideas</i>).");
                Sugerencias("¿Qué es TARPUY?", "¿Dónde está la Sala de Pitch?", "Quiero aportar una idea");
                return;
            case CerebroBot.Intencion.DejarIdea:
                if (a.proyecto >= 0) { ElegirProyecto(a.proyecto); return; }
                if (a.numero > 0 && a.numero <= ContenidoParque.ProyectosEnProceso.Length) { ElegirProyecto(a.numero - 1); return; }
                estado = Estado.EligiendoProyecto;
                Varias(CerebroBot.ListaProyectos());
                Bot("¿Para cuál es tu idea? Escribe el <b>número</b> o el nombre (si es un proyecto nuevo, escribe su nombre).");
                return;
            case CerebroBot.Intencion.VerIdeas:
                var ideas = Persistencia.Ideas();
                if (ideas.Count == 0) Bot("Aún no hay ideas guardadas en este navegador. ¡Sé el primero!");
                else
                {
                    Bot("Últimas ideas guardadas (" + ideas.Count + " en total):");
                    for (int i = Mathf.Max(0, ideas.Count - 5); i < ideas.Count; i++) lineas.Add("   • <b>" + ideas[i].proyecto + "</b>: " + ideas[i].idea);
                }
                Recordatorio(); return;
            case CerebroBot.Intencion.ListarProyectos:
                if (estado == Estado.EligiendoProyecto) { Varias(CerebroBot.ListaProyectos()); Bot("¿Para cuál es tu idea? Escribe su <b>número</b>."); return; }
                Varias(CerebroBot.RespuestaGeneral(a));
                Sugerencias("Quiero dejar una idea para el 2", "¿Qué es el Módulo virtual de pitch?");
                return;
        }

        var general = CerebroBot.RespuestaGeneral(a);
        if (general != null) { Varias(general); Recordatorio(); return; }

        // ---- no entendido: intentar con la IA del servidor (si está configurada); si no, respuesta guiada
        if (!string.IsNullOrEmpty(CerebroBot.UrlBackendIA)) { StartCoroutine(PreguntarServidor(a.original)); return; }
        NoEntendido(a);
    }

    void ElegirProyecto(int i)
    {
        proyecto = ContenidoParque.ProyectosEnProceso[i][0]; estado = Estado.EscribiendoIdea;
        Bot(CerebroBot.InfoProyecto(i));
        Bot("¿Cuál es tu idea para este proyecto? Escríbela en una o dos frases (o <i>cancelar</i>).");
    }

    void GuardarIdea()
    {
        int n = Persistencia.AgregarIdea(proyecto, ideaPendiente);
        Bot("¡Listo! Idea <b>#" + n + "</b> guardada para <b>" + proyecto + "</b>. " + Comentario(CerebroBot.Normalizar(ideaPendiente)));
        Bot("Para pulirla piensa: ¿qué problema resuelve?, ¿para quién? y ¿cómo medirías el éxito?");
        Sugerencias("Otra idea", "Ver ideas", "¿Qué zonas hay?");
        if (!string.IsNullOrEmpty(ContenidoParque.UrlBackendIdeas)) StartCoroutine(Enviar(proyecto, ideaPendiente));
        estado = Estado.Libre; ideaPendiente = "";
    }

    void Recordatorio()
    {
        if (estado == Estado.EscribiendoIdea) Bot("(Sigo esperando tu idea para <b>" + proyecto + "</b>, o escribe <i>cancelar</i>.)");
        else if (estado == Estado.EligiendoProyecto) Bot("(¿Para qué proyecto es tu idea? Escribe su número, o <i>cancelar</i>.)");
        else if (estado == Estado.ConfirmandoIdea) Bot("(¿Guardo la idea anterior? sí / no)");
    }

    void NoEntendido(CerebroBot.Analisis a)
    {
        if (estado == Estado.EligiendoProyecto) { Bot("No te entendí. Escribe el <b>número</b> del proyecto (1 a " + ContenidoParque.ProyectosEnProceso.Length + "), su nombre, o <i>cancelar</i>."); return; }
        if (a.esPregunta) Bot("Esa no la sé todavía. Puedo responderte sobre los <b>proyectos</b>, las <b>zonas</b> del parque, los controles, o guardar tu <b>idea</b>.");
        else Bot("No estoy seguro de qué necesitas. ¿Quieres <b>ver los proyectos</b>, conocer las <b>zonas</b> o <b>dejar una idea</b>?");
        Sugerencias("¿Qué proyectos hay?", "Ayuda");
    }

    IEnumerator PreguntarServidor(string msg)
    {
        esperandoIA = true; Bot("<i>pensando…</i>"); Pintar();
        string r = null;
        yield return CerebroBot.PreguntarIA("IDEA-bot", msg, x => r = x);
        lineas.RemoveAt(lineas.Count - 1);
        esperandoIA = false;
        if (r != null) Bot(r); else NoEntendido(CerebroBot.Analizar(msg));
        Pintar();
    }

    static string Recortar(string s, int n) { s = s.Trim(); return s.Length > n ? s.Substring(0, n) : s; }

    static string Comentario(string m)
    {
        if (m.Contains(" ia ") || m.StartsWith("ia ") || m.Contains("inteligencia")) return "Usar IA suma mucho; define bien qué datos necesitarías.";
        if (m.Contains("app") || m.Contains("aplicacion")) return "Una app es accesible para todos; piensa en el primer prototipo simple.";
        if (m.Contains("sensor") || m.Contains("iot")) return "IoT encaja con el stand de la Feria; podrías buscar mentoría ahí.";
        if (m.Contains("ahorr") || m.Contains("energ") || m.Contains("agua") || m.Contains("sosten")) return "Las ideas sostenibles tienen gran impacto y apoyo de fondos.";
        if (m.Contains(" vr ") || m.Contains("realidad virtual") || m.Contains(" 3d")) return "La realidad virtual es justo lo que muestra este parque. ¡Buena línea!";
        return "Me gusta. Compártela también en la Sala de Pitch cuando esté madura.";
    }

    IEnumerator Enviar(string p, string idea)
    {
        var json = JsonUtility.ToJson(new Persistencia.Idea { proyecto = p, idea = idea, fecha = System.DateTime.Now.ToString("s") });
        using (var req = new UnityWebRequest(ContenidoParque.UrlBackendIdeas, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "text/plain");
            yield return req.SendWebRequest();
        }
    }
}
