using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// "Cerebro" compartido de los chatbots (IDEA-bot y PODBOT).
// 1) Normaliza el texto (minúsculas, sin tildes) y detecta la INTENCIÓN de la frase por palabras clave con puntaje.
// 2) Busca ENTIDADES del parque (proyectos, zonas, puntos de interés) con coincidencia aproximada (tolera errores de tipeo).
// 3) Responde con la base de conocimiento de ContenidoParque (proyectos en proceso, proyectos destacados, zonas...).
// 4) Opcional: si UrlBackendIA tiene una URL (p. ej. un Cloudflare Worker con un modelo de lenguaje),
//    las preguntas que no entiende se envían allí junto con la base de conocimiento; si falla, responde localmente.
public static class CerebroBot
{
    // Dejar vacío para usar solo la lógica local (funciona sin internet). Ver Backend/README_IA.md
    public static string UrlBackendIA = "";

    public enum Intencion
    {
        Ninguna, Saludo, Gracias, Despedida, Ayuda, ListarProyectos, ListarDestacados, ListarZonas,
        DondeEsta, InfoEntidad, DejarIdea, VerIdeas, Controles, Si, No, Cancelar, QueEsParque, Podcast
    }

    public class Analisis
    {
        public string original, norm;
        public string[] tokens;
        public Intencion intencion;
        public float puntaje;
        public bool esPregunta;
        public int proyecto = -1;      // índice en ProyectosEnProceso
        public int destacado = -1;     // índice en ProyectosVitrina
        public ContenidoParque.Zona zona;
        public ContenidoParque.Punto punto;
        public int numero = -1;        // "1", "el segundo", ...
    }

    // ------------------------------------------------------------------ texto
    public static string Normalizar(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var d = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var c in d)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(c);
            if (cat == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }
        return string.Join(" ", sb.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
    }

    static readonly HashSet<string> Vacias = new HashSet<string> {
        "el","la","los","las","un","una","unos","unas","de","del","al","y","o","a","en","que","se","es","por","para","con","mi","tu","su",
        "me","te","lo","le","les","hay","son","esta","este","estos","sobre","como","cual","cuales","quiero","puedes","tienen","tiene",
        "parque","virtual","tecsup","sala","proyecto","proyectos","osea","no","si","pues","bueno","ya" };

    static int Lev(string a, string b)
    {
        if (Math.Abs(a.Length - b.Length) > 2) return 9;
        var p = new int[b.Length + 1]; var c = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) p[j] = j;
        for (int i = 1; i <= a.Length; i++)
        {
            c[0] = i;
            for (int j = 1; j <= b.Length; j++)
                c[j] = Math.Min(Math.Min(c[j - 1] + 1, p[j] + 1), p[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            var t = p; p = c; c = t;
        }
        return p[b.Length];
    }

    static bool Parecida(string palabra, string clave)
    {
        if (palabra == clave) return true;
        if (clave.Length >= 5 && palabra.Length >= 4 && (palabra.StartsWith(clave.Substring(0, clave.Length - 1)) || clave.StartsWith(palabra))) return true;
        return clave.Length >= 5 && Lev(palabra, clave) <= 1;
    }

    static bool Tiene(string[] tokens, params string[] claves)
    {
        foreach (var k in claves)
        {
            if (k.Contains(' ')) { if ((" " + string.Join(" ", tokens) + " ").Contains(" " + k + " ")) return true; continue; }
            foreach (var t in tokens) if (Parecida(t, k)) return true;
        }
        return false;
    }

    // puntaje 0..1 de qué tanto el texto menciona el nombre dado
    static float Coincidencia(string[] tokens, string nombre)
    {
        var claves = Normalizar(nombre).Split(' ').Where(w => w.Length > 2 && !Vacias.Contains(w)).ToArray();
        if (claves.Length == 0) return 0;
        int ok = 0;
        foreach (var k in claves) if (tokens.Any(t => !Vacias.Contains(t) && Parecida(t, k))) ok++;
        return (float)ok / claves.Length;
    }

    // ------------------------------------------------------------------ análisis
    public static Analisis Analizar(string texto)
    {
        var a = new Analisis { original = texto, norm = Normalizar(texto) };
        a.tokens = a.norm.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var t = a.tokens;
        string n = " " + a.norm + " ";
        a.esPregunta = texto.Contains("?") || texto.Contains("¿") || Tiene(t, "que", "cual", "cuales", "donde", "como", "cuando", "quien", "cuantos", "hay", "existen", "puedo", "dime", "muestrame", "explica", "cuentame");

        // números y ordinales
        foreach (var w in t) { if (int.TryParse(w, out var k) && k > 0 && k < 50) { a.numero = k; break; } }
        string[] ord = { "primero", "segundo", "tercero", "cuarto", "quinto", "sexto", "septimo", "octavo" };
        for (int i = 0; i < ord.Length && a.numero < 0; i++) if (t.Contains(ord[i]) || t.Contains(ord[i].TrimEnd('o')) || (i == 0 && t.Contains("primer"))) a.numero = i + 1;

        // entidades
        var pe = ContenidoParque.ProyectosEnProceso; float best = 0;
        for (int i = 0; i < pe.Length; i++) { float s = Coincidencia(t, pe[i][0]); if (s > best && s >= 0.5f) { best = s; a.proyecto = i; } }
        var pv = ContenidoParque.ProyectosVitrina; float bestV = 0;
        for (int i = 0; i < pv.Length; i++) { float s = Math.Max(Coincidencia(t, pv[i][0]), Coincidencia(t, pv[i][1]) * 0.8f); if (s > bestV && s >= 0.5f) { bestV = s; a.destacado = i; } }
        float bestZ = 0;
        foreach (var z in ContenidoParque.Zonas) { float s = Coincidencia(t, z.nombre); if (s > bestZ && s >= 0.5f) { bestZ = s; a.zona = z; } }
        float bestP = 0;
        foreach (var p in ContenidoParque.Puntos)
        {
            if (string.IsNullOrEmpty(p.texto) || p.tipo == "sentarse") continue;
            float s = Coincidencia(t, p.titulo.Replace("·", " "));
            if (s > bestP && s >= 0.6f) { bestP = s; a.punto = p; }
        }

        // intenciones (la de mayor puntaje gana)
        var cand = new List<(Intencion, float)>();
        void C(Intencion i, float s) { if (s > 0) cand.Add((i, s)); }
        bool hablaProyectos = Tiene(t, "proyecto", "proyectos", "iniciativa", "trabajos");
        C(Intencion.Saludo, Tiene(t, "hola", "buenas", "buenos dias", "buenas tardes", "hey", "saludos", "que tal") && t.Length <= 4 ? 0.9f : 0);
        C(Intencion.Gracias, Tiene(t, "gracias", "genial", "perfecto", "excelente") && t.Length <= 5 ? 0.8f : 0);
        C(Intencion.Despedida, Tiene(t, "chau", "adios", "hasta luego", "nos vemos", "bye") ? 0.85f : 0);
        C(Intencion.Ayuda, Tiene(t, "ayuda", "ayudame", "que haces", "que puedes", "para que sirves", "como funciona", "como te uso", "opciones", "comandos", "menu") ? 0.85f : 0);
        C(Intencion.ListarProyectos, hablaProyectos && (a.esPregunta || Tiene(t, "lista", "listar", "ver", "mostrar", "muestrame", "disponibles", "actuales", "proceso", "todos")) ? 0.9f : 0);
        C(Intencion.ListarProyectos, !hablaProyectos && Tiene(t, "cuales hay", "que hay", "cuales son", "que opciones", "cuales tienes") ? 0.7f : 0);
        C(Intencion.ListarDestacados, Tiene(t, "destacados", "premiados", "ganadores", "exhibidos", "expuestos", "documentados", "vitrina", "exitosos", "exposicion") ? 0.92f : 0);
        C(Intencion.ListarZonas, Tiene(t, "zonas", "secciones", "lugares", "areas", "edificios", "que puedo visitar", "que puedo hacer", "recorrer", "mapa") ? 0.85f : 0);
        C(Intencion.DondeEsta, Tiene(t, "donde", "ubicado", "ubicada", "queda", "llegar", "encuentro", "ir a") && (a.zona != null || a.punto != null) ? 0.9f : 0);
        C(Intencion.InfoEntidad, (a.proyecto >= 0 || a.destacado >= 0 || a.zona != null || a.punto != null) && (a.esPregunta || Tiene(t, "info", "informacion", "cuentame", "detalles", "explica", "sobre")) ? 0.8f : 0);
        C(Intencion.DejarIdea, Tiene(t, "idea", "ideas", "aportar", "aporte", "sugerir", "sugerencia", "propuesta", "proponer", "comentar", "opinar") && !Tiene(t, "ver ideas", "mostrar ideas", "que ideas", "cuantas ideas") ? 0.8f : 0);
        C(Intencion.VerIdeas, Tiene(t, "ver ideas", "mostrar ideas", "que ideas", "ideas guardadas", "ultimas ideas", "cuantas ideas") ? 0.9f : 0);
        C(Intencion.Controles, Tiene(t, "controles", "teclas", "como me muevo", "moverme", "caminar", "como juego", "como se juega") ? 0.85f : 0);
        C(Intencion.QueEsParque, Tiene(t, "que es esto", "que es el parque", "de que trata", "que es este lugar", "donde estoy") ? 0.8f : 0);
        C(Intencion.Si, t.Length <= 3 && Tiene(t, "si", "claro", "ok", "dale", "correcto", "exacto", "afirmativo", "guardala", "guarda", "listo") ? 0.95f : 0);
        C(Intencion.No, t.Length <= 4 && Tiene(t, "no", "nop", "negativo", "incorrecto", "mejor no") ? 0.95f : 0);
        C(Intencion.Cancelar, Tiene(t, "cancelar", "cancela", "olvidalo", "salir", "dejalo", "volver") ? 0.9f : 0);
        C(Intencion.Podcast, Tiene(t, "podcast", "episodio", "grabar", "entrevista", "invitado", "microfono") ? 0.6f : 0);
        if (cand.Count > 0) { var m = cand.OrderByDescending(x => x.Item2).First(); a.intencion = m.Item1; a.puntaje = m.Item2; }
        return a;
    }

    // ------------------------------------------------------------------ respuestas de conocimiento general
    public static List<string> ListaProyectos()
    {
        var l = new List<string> { "Proyectos <b>en proceso</b> en el parque (puedes aportar ideas a cualquiera):" };
        var pe = ContenidoParque.ProyectosEnProceso;
        for (int i = 0; i < pe.Length; i++) l.Add("   <b>" + (i + 1) + ".</b> " + pe[i][0] + " <i>— " + pe[i][1] + "</i>");
        return l;
    }

    public static List<string> ListaDestacados()
    {
        var l = new List<string> { "Proyectos <b>destacados y documentados</b> que se exponen en el parque (Vitrina del Centro de Innovación y Sala de Pitch):" };
        var pv = ContenidoParque.ProyectosVitrina;
        for (int i = 0; i < pv.Length; i++) l.Add("   • <b>" + pv[i][0] + "</b> — " + pv[i][1]);
        return l;
    }

    public static List<string> ListaZonas()
    {
        var l = new List<string> { "Zonas del parque (tecla <b>M</b> para ir a cualquiera):" };
        foreach (var z in ContenidoParque.Zonas) l.Add("   • <b>" + z.nombre + "</b>: " + z.descripcion);
        return l;
    }

    public static string InfoProyecto(int i)
    {
        var p = ContenidoParque.ProyectosEnProceso[i];
        return "<b>" + p[0] + "</b> (" + p[1] + "): " + p[2];
    }

    public static string InfoDestacado(int i)
    {
        var p = ContenidoParque.ProyectosVitrina[i];
        return "<b>" + p[0] + "</b> — " + p[1] + ". " + p[2] + (string.IsNullOrEmpty(p[3]) ? "" : " <i>(" + p[3] + ")</i>");
    }

    public static string InfoZona(ContenidoParque.Zona z) => "<b>" + z.nombre + "</b>: " + z.descripcion + " Abre el mapa con <b>M</b> y elige esta zona para ir directo.";

    public static string Controles() =>
        "WASD para caminar, ratón para mirar, Shift para correr y Espacio para saltar. <b>E</b> interactúa, <b>F</b> muestra info, <b>V</b> cambia la vista, <b>C</b> el personaje, <b>M</b> abre el mapa y <b>O</b> las opciones.";

    public static string QueEsParque() =>
        "Estás en el <b>Parque Tecnológico Virtual de TECSUP Arequipa</b>: un campus 3D con Feria Tecnológica, Centro de Innovación, Sala de Pitch, Sala de Procesos Creativos y Cafetería. Puedes recorrerlo, probar actividades y dejar ideas para los proyectos.";

    // Respuesta a intenciones comunes a ambos bots. Devuelve null si no aplica.
    public static List<string> RespuestaGeneral(Analisis a)
    {
        switch (a.intencion)
        {
            case Intencion.ListarProyectos:
                var l = ListaProyectos(); var d = ListaDestacados(); l.Add(d[0]); l.AddRange(d.Skip(1)); return l;
            case Intencion.ListarDestacados:
                var ld = ListaDestacados(); ld.Add("   También hay <b>" + ContenidoParque.ProyectosEnProceso.Length + " proyectos en proceso</b> que reciben ideas: escribe <i>proyectos en proceso</i>."); return ld;
            case Intencion.ListarZonas: return ListaZonas();
            case Intencion.Controles: return new List<string> { Controles() };
            case Intencion.QueEsParque: return new List<string> { QueEsParque() };
            case Intencion.DondeEsta:
                if (a.zona != null) return new List<string> { InfoZona(a.zona) };
                if (a.punto != null) return new List<string> { "<b>" + a.punto.titulo + "</b> está en la zona " + ZonaDePunto(a.punto) + ". " + a.punto.texto };
                break;
            case Intencion.InfoEntidad:
                if (a.destacado >= 0) return new List<string> { InfoDestacado(a.destacado) };
                if (a.proyecto >= 0) return new List<string> { InfoProyecto(a.proyecto) };
                if (a.zona != null) return new List<string> { InfoZona(a.zona) };
                if (a.punto != null) return new List<string> { "<b>" + a.punto.titulo + "</b>: " + a.punto.texto };
                break;
        }
        return null;
    }

    static string ZonaDePunto(ContenidoParque.Punto p)
    {
        string pre = p.prefijo.Split('-')[0];
        foreach (var z in ContenidoParque.Zonas) if (pre.StartsWith(z.id + "_") || pre == z.id) return "<b>" + z.nombre + "</b>";
        return "indicada en el mapa (M)";
    }

    // ------------------------------------------------------------------ backend IA opcional
    [Serializable] class Peticion { public string bot, mensaje, contexto; }
    [Serializable] class Respuesta { public string respuesta; }

    public static string ContextoParque()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Zonas:"); foreach (var z in ContenidoParque.Zonas) sb.AppendLine("- " + z.nombre + ": " + z.descripcion);
        sb.AppendLine("Proyectos en proceso:"); foreach (var p in ContenidoParque.ProyectosEnProceso) sb.AppendLine("- " + p[0] + " (" + p[1] + "): " + p[2]);
        sb.AppendLine("Proyectos destacados:"); foreach (var p in ContenidoParque.ProyectosVitrina) sb.AppendLine("- " + p[0] + ": " + p[1] + ". " + p[2]);
        return sb.ToString();
    }

    // Llama al backend; alResponder(null) si no hay backend o falla
    public static IEnumerator PreguntarIA(string bot, string mensaje, Action<string> alResponder)
    {
        if (string.IsNullOrEmpty(UrlBackendIA)) { alResponder(null); yield break; }
        var json = JsonUtility.ToJson(new Peticion { bot = bot, mensaje = mensaje, contexto = ContextoParque() });
        using (var req = new UnityWebRequest(UrlBackendIA, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "text/plain");   // evita preflight CORS desde itch.io
            req.timeout = 12;
            yield return req.SendWebRequest();
            string r = null;
            if (req.result == UnityWebRequest.Result.Success)
            {
                try { r = JsonUtility.FromJson<Respuesta>(req.downloadHandler.text).respuesta; } catch { r = null; }
            }
            alResponder(string.IsNullOrEmpty(r) ? null : r.Replace("<", "‹"));
        }
    }
}
