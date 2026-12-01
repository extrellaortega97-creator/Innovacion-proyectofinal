using System.Collections.Generic;
using UnityEngine;

// PODBOT: asistente de la Sala de Podcast del Centro de Innovación.
// Ayuda a planificar un episodio: tema, títulos, estructura, preguntas para el invitado y consejos de grabación.
// Prototipo con reglas locales; los episodios planificados se guardan en el navegador (PlayerPrefs).
public class ChatPodcastIA : MonoBehaviour
{
    public static ChatPodcastIA I;
    readonly List<string> lineas = new List<string>();
    string tema = "";
    string invitado = "";
    int paso;   // 0 = esperando tema, 1 = esperando invitado, 2 = libre

    void Awake() { I = this; }

    public void Abrir()
    {
        var ui = UIParque.I;
        ui.alEnviarChat = Recibir;
        ui.AbrirChat("PODBOT · Asistente de la Sala de Podcast");
        if (lineas.Count == 0)
        {
            Bot("¡Hola! Soy <b>PODBOT</b>. Te ayudo a preparar un episodio del podcast del Centro de Innovación.");
            Bot("Dime el <b>tema</b> del episodio (por ejemplo: <i>IA en la agricultura</i>). También puedes escribir <b>ayuda</b>.");
        }
        Pintar();
    }

    void Bot(string s) => lineas.Add("<color=#FF9A3C><b>PODBOT:</b></color> " + s);
    void Yo(string s) => lineas.Add("<color=#66D9FF><b>Tú:</b></color> " + s.Replace("<", "‹"));

    void Pintar()
    {
        int desde = Mathf.Max(0, lineas.Count - 14);
        UIParque.I.chatLog.text = string.Join("\n", lineas.GetRange(desde, lineas.Count - desde));
    }

    public string UltimasLineas(int n) { int d = Mathf.Max(0, lineas.Count - n); return string.Join("\n", lineas.GetRange(d, lineas.Count - d)); }

    void Recibir(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return;
        Yo(s);
        string m = s.ToLowerInvariant().Trim();
        var a = CerebroBot.Analizar(s);
        bool comando = m.StartsWith("tema:") || m.StartsWith("invitado:") || m.StartsWith("titulo") || m.StartsWith("título") || m.StartsWith("estructura") ||
                       m.StartsWith("guion") || m.StartsWith("guión") || m.StartsWith("pregunta") || m.StartsWith("consejo") || m.StartsWith("guardar") || m.StartsWith("episodio");
        if (!comando)
        {
            // intenciones generales: saludo, proyectos, zonas, dónde está..., sin confundirlas con un tema
            if (a.intencion == CerebroBot.Intencion.Saludo) { Bot("¡Hola! Te ayudo a preparar un episodio. ¿Sobre qué <b>tema</b> quieres grabar? (o escribe <b>ayuda</b>)"); Pintar(); return; }
            if (a.intencion == CerebroBot.Intencion.Gracias) { Bot("¡Con gusto! Cuando quieras grabamos otro."); Pintar(); return; }
            if (a.intencion == CerebroBot.Intencion.Cancelar) { tema = ""; invitado = ""; paso = 0; Bot("Listo, empezamos de cero. ¿Cuál será el tema?"); Pintar(); return; }
            if (a.intencion == CerebroBot.Intencion.Ayuda) { Bot("Te ayudo a planificar un episodio: dime el <b>tema</b> y luego el <b>invitado</b>; te doy títulos, estructura por minutos, preguntas y consejos. Comandos: <b>tema: …</b> · <b>invitado: …</b> · <b>titulos</b> · <b>estructura</b> · <b>preguntas</b> · <b>consejos</b> · <b>guardar</b> · <b>episodios</b>. También sé de los proyectos y zonas del parque."); Pintar(); return; }
            var g = CerebroBot.RespuestaGeneral(a);
            if (g != null) { Bot(g[0]); for (int i = 1; i < g.Count; i++) lineas.Add(g[i]); if (paso == 0) Bot("¿Quieres hacer un episodio sobre alguno de ellos? Escribe <b>tema:</b> y el nombre."); Pintar(); return; }
            if (paso == 0 && a.esPregunta) { Bot("Buena pregunta, pero aún no sé responderla. Yo me especializo en <b>podcasts</b>: dime un <b>tema</b> y lo planificamos (o pregúntame por los proyectos y zonas del parque)."); Pintar(); return; }
            if (paso == 1 && (a.intencion == CerebroBot.Intencion.No || a.norm == "nadie")) { invitado = "ninguno"; paso = 2; InvitadoListo(); Pintar(); return; }
        }

        if (m == "ayuda" || m.Contains("qué haces") || m.Contains("que haces"))
            Bot("Comandos: <b>tema: …</b> · <b>invitado: …</b> · <b>titulos</b> · <b>estructura</b> · <b>preguntas</b> · <b>consejos</b> · <b>guardar</b> · <b>episodios</b>.");
        else if (m.StartsWith("tema:")) { tema = Limpio(s.Substring(5)); paso = 1; TemaListo(); }
        else if (m.StartsWith("invitado:")) { invitado = Limpio(s.Substring(9)); paso = 2; InvitadoListo(); }
        else if (m.StartsWith("titulo") || m.StartsWith("título")) Titulos();
        else if (m.StartsWith("estructura") || m.StartsWith("guion") || m.StartsWith("guión")) Estructura();
        else if (m.StartsWith("pregunta")) Preguntas();
        else if (m.StartsWith("consejo") || m.Contains("audio") || m.Contains("micro")) Consejos();
        else if (m.StartsWith("guardar")) Guardar();
        else if (m.StartsWith("episodio")) Episodios();
        else if (m == "hola" || m.StartsWith("hola ")) Bot("¡Hola! ¿Sobre qué tema quieres grabar hoy?");
        else if (paso == 0) { tema = Limpio(s); paso = 1; TemaListo(); }
        else if (paso == 1) { invitado = Limpio(s); paso = 2; InvitadoListo(); }
        else Bot("No te entendí del todo. Escribe <b>ayuda</b> para ver lo que puedo hacer.");
        Pintar();
    }

    static string Limpio(string s) { s = s.Trim(); return s.Length > 60 ? s.Substring(0, 60) : s; }

    void TemaListo()
    {
        Bot("Tema: <b>" + tema + "</b>. ¡Buena elección!");
        Titulos();
        Bot("¿Quién será tu <b>invitado</b>? (nombre y a qué se dedica, o escribe <i>ninguno</i>)");
    }

    void InvitadoListo()
    {
        if (invitado.ToLowerInvariant().StartsWith("ningun")) { invitado = ""; Bot("Perfecto, será un episodio en solitario."); }
        else Bot("Invitado: <b>" + invitado + "</b>.");
        Estructura();
        Bot("Escribe <b>preguntas</b> para la entrevista, <b>consejos</b> para la grabación o <b>guardar</b> para guardar el plan.");
    }

    void Titulos()
    {
        if (tema == "") { Bot("Primero dime el tema."); return; }
        Bot("Ideas de título:");
        lineas.Add("   • <b>" + tema + ":</b> lo que nadie te contó");
        lineas.Add("   • De la idea al prototipo: <b>" + tema + "</b> en Arequipa");
        lineas.Add("   • 3 errores (y 3 aciertos) sobre <b>" + tema + "</b>");
    }

    void Estructura()
    {
        if (tema == "") { Bot("Primero dime el tema."); return; }
        Bot("Estructura sugerida (20 min):");
        lineas.Add("   <b>0:00</b> Intro y gancho: una pregunta o dato sobre " + tema + " (1 min)");
        lineas.Add("   <b>1:00</b> " + (invitado == "" ? "Contexto: por qué importa hoy" : "Presenta a " + invitado + " y su historia") + " (4 min)");
        lineas.Add("   <b>5:00</b> Bloque central: problema → solución → resultados (10 min)");
        lineas.Add("   <b>15:00</b> Consejos prácticos para estudiantes de TECSUP (3 min)");
        lineas.Add("   <b>18:00</b> Cierre: resumen en 3 ideas + llamado a la acción (2 min)");
    }

    void Preguntas()
    {
        if (tema == "") { Bot("Primero dime el tema."); return; }
        string q = invitado == "" ? "" : " (para " + invitado + ")";
        Bot("Preguntas para la entrevista" + q + ":");
        lineas.Add("   1. ¿Cómo llegaste a trabajar en " + tema + "?");
        lineas.Add("   2. ¿Qué problema real resuelve " + tema + " en el Perú?");
        lineas.Add("   3. ¿Cuál fue tu mayor fracaso y qué aprendiste?");
        lineas.Add("   4. ¿Qué herramienta o habilidad recomiendas aprender primero?");
        lineas.Add("   5. Si un estudiante quiere empezar mañana, ¿cuál es el primer paso?");
    }

    void Consejos()
    {
        Bot("Consejos de grabación:");
        lineas.Add("   • Micrófono a un puño de distancia (10–15 cm) y ligeramente de lado.");
        lineas.Add("   • Graba 10 s de silencio al inicio para limpiar el ruido luego.");
        lineas.Add("   • Usa audífonos cerrados y mantén el nivel entre −12 y −6 dB.");
        lineas.Add("   • Activa el letrero de grabación y cierra la puerta de la sala.");
    }

    void Guardar()
    {
        if (tema == "") { Bot("Aún no hay un episodio para guardar. Dime el tema."); return; }
        int n = PlayerPrefs.GetInt("pod_n", 0) + 1;
        PlayerPrefs.SetInt("pod_n", n);
        PlayerPrefs.SetString("pod_" + n, tema + (invitado == "" ? "" : " · con " + invitado));
        PlayerPrefs.Save();
        Bot("¡Episodio #" + n + " guardado! Escribe <b>episodios</b> para verlos o un nuevo <b>tema:</b> para planificar otro.");
        tema = ""; invitado = ""; paso = 0;
    }

    void Episodios()
    {
        int n = PlayerPrefs.GetInt("pod_n", 0);
        if (n == 0) { Bot("Todavía no hay episodios guardados."); return; }
        Bot("Episodios planificados (" + n + "):");
        for (int i = Mathf.Max(1, n - 4); i <= n; i++) lineas.Add("   • #" + i + " " + PlayerPrefs.GetString("pod_" + i, "?"));
    }
}
