// Actividades simples del Centro de Innovación (y vitrina de proyectos).
// Un centro de innovación suele ofrecer: ideación, prototipado (makerspace), laboratorios,
// mentoría/incubación, eventos y difusión (estudio), y vitrina de proyectos.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ActividadesInnovacion : MonoBehaviour
{
    public static ActividadesInnovacion I;
    void Awake() { I = this; }
    UIParque UI => UIParque.I;

    // ------------------------------------------------ Prototipado (impresora 3D, láser, CNC)
    static readonly string[][] Piezas =
    {
        new[] { "Carcasa para sensor de humedad", "PLA · 45 min reales", "Protege la electrónica del agua y el polvo." },
        new[] { "Engranaje de prueba", "PETG · 30 min reales", "Para validar medidas antes de mecanizar en metal." },
        new[] { "Soporte de celular para cabina", "PLA · 60 min reales", "Prototipo de ergonomía para operadores." },
    };

    public void Prototipado(string maquina)
    {
        var bs = Piezas.Select(p => (p[0], (System.Action)(() => StartCoroutine(Fabricar(maquina, p))))).ToList();
        bs.Add(("Cerrar", () => UI.CerrarPanel()));
        UI.AbrirPanel(maquina + " · Prototipado rápido",
            "Prototipar es construir una versión simple para aprender rápido y barato.\nElige qué pieza fabricar:", bs.ToArray());
    }

    IEnumerator Fabricar(string maquina, string[] p)
    {
        UI.AbrirPanel("Fabricando: " + p[0], "", ("Cancelar", () => { StopAllCoroutines(); UI.CerrarPanel(); }));
        for (int i = 0; i <= 20; i++)
        {
            UI.ActualizarCuerpo(maquina + " trabajando...\n\n[" + new string('■', i) + new string('□', 20 - i) + "] " + (i * 5) + " %\n\n" + p[1]);
            yield return new WaitForSecondsRealtime(0.18f);
        }
        Persistencia.SumarEntero("piezas");
        Persistencia.MarcarLogro("Maker");
        UI.AbrirPanel("¡Pieza lista!", "<b>" + p[0] + "</b>\n" + p[2] + "\n\nPiezas fabricadas: " + Persistencia.Entero("piezas") +
            "\n\nSiguiente paso: prueba la pieza con un usuario real y anota qué cambiarías.",
            ("Fabricar otra", () => Prototipado(maquina)), ("Cerrar", () => UI.CerrarPanel()));
    }

    // ------------------------------------------------ Lab de redes (mini quiz)
    static readonly (string p, string[] ops, int ok, string exp)[] PreguntasRedes =
    {
        ("¿Qué topología conecta todos los equipos a un switch central?", new[] { "Estrella", "Bus", "Anillo" }, 0, "En estrella, si falla un cable solo cae ese equipo."),
        ("¿Qué dispositivo une dos redes distintas?", new[] { "Switch", "Router", "Hub" }, 1, "El router enruta entre redes; el switch conecta equipos de la misma red."),
        ("Una máscara 255.255.255.0 equivale a…", new[] { "/16", "/24", "/30" }, 1, "/24 son 24 bits en 1: 256 direcciones, 254 utilizables."),
        ("¿Qué protocolo asigna IP automáticamente?", new[] { "DNS", "DHCP", "ARP" }, 1, "DHCP entrega IP, máscara, puerta de enlace y DNS."),
        ("En una red en malla completa…", new[] { "Cada equipo se conecta con todos", "Hay un solo cable", "No hay redundancia" }, 0, "Es muy redundante, pero cara de cablear."),
    };
    int qIdx, qOk; List<int> qOrden;

    public void LabRedes()
    {
        qOrden = Enumerable.Range(0, PreguntasRedes.Length).OrderBy(_ => Random.value).Take(3).ToList();
        qIdx = 0; qOk = 0; Pregunta();
    }

    void Pregunta()
    {
        if (qIdx >= qOrden.Count)
        {
            if (qOk == 3) Persistencia.MarcarLogro("Redes");
            UI.AbrirPanel("Lab de Redes · resultado", "Acertaste <b>" + qOk + " de 3</b>.\n\n" + (qOk == 3 ? "¡Excelente! Logro desbloqueado: Redes." : "Repasa las topologías en el panel del laboratorio e inténtalo de nuevo."),
                ("Otra ronda", LabRedes), ("Cerrar", () => UI.CerrarPanel()));
            return;
        }
        var q = PreguntasRedes[qOrden[qIdx]];
        var bs = new List<(string, System.Action)>();
        for (int i = 0; i < q.ops.Length; i++)
        {
            int ii = i;
            bs.Add((q.ops[i], () =>
            {
                bool bien = ii == q.ok; if (bien) qOk++;
                UI.AbrirPanel(bien ? "¡Correcto!" : "No exactamente", q.exp, ("Siguiente", () => { qIdx++; Pregunta(); }));
            }));
        }
        UI.AbrirPanel("Lab de Redes · pregunta " + (qIdx + 1) + "/3", q.p, bs.ToArray());
    }

    // ------------------------------------------------ Estudio de contenido (podcast)
    static readonly string[] Temas = { "Emprender siendo estudiante", "IA en la industria de Arequipa", "Cómo validar una idea en una semana" };
    static readonly string[][] Guion =
    {
        new[] { "¿Qué problema te motivó a emprender?", "¿Cómo equilibras estudios y proyecto?", "¿Qué consejo darías a un compañero que empieza?" },
        new[] { "¿Qué tareas de la industria local puede automatizar la IA?", "¿Qué datos se necesitan para empezar?", "¿Qué riesgos éticos debemos cuidar?" },
        new[] { "¿A cuántas personas entrevistaste?", "¿Qué te sorprendió de sus respuestas?", "¿Qué cambiaste de tu idea después?" },
    };
    public void Podcast()
    {
        var bs = new List<(string, System.Action)>();
        for (int i = 0; i < Temas.Length; i++) { int ii = i; bs.Add((Temas[i], () => StartCoroutine(Grabar(ii)))); }
        bs.Add(("Cerrar", () => UI.CerrarPanel()));
        UI.AbrirPanel("Estudio de contenido · podcast", "Difundir los proyectos es parte de innovar. Elige el tema del episodio:", bs.ToArray());
    }
    IEnumerator Grabar(int t)
    {
        UI.AbrirPanel("● EN VIVO · " + Temas[t], "", ("Terminar", () => { StopAllCoroutines(); UI.CerrarPanel(); }));
        for (int i = 0; i < 3; i++)
        {
            UI.ActualizarCuerpo("<color=#FF5050>● Grabando</color>\n\nPregunta " + (i + 1) + "/3:\n<size=26><b>" + Guion[t][i] + "</b></size>\n\n(Respóndela en voz alta, como en un podcast real)");
            yield return new WaitForSecondsRealtime(5f);
        }
        Persistencia.MarcarLogro("Comunicador");
        UI.AbrirPanel("Episodio grabado", "¡Listo! Grabaste un episodio sobre «" + Temas[t] + "».\nLogro: Comunicador.", ("Cerrar", () => UI.CerrarPanel()));
    }

    // ------------------------------------------------ Pizarra de ideación
    public void Pizarra()
    {
        UI.AbrirPanel("Pizarra · Design Thinking",
            "1. <b>Empatizar:</b> entrevista a 5 usuarios reales.\n2. <b>Definir:</b> escribe el problema en una frase.\n3. <b>Idear:</b> 20 ideas en 10 minutos, sin juzgar.\n" +
            "4. <b>Prototipar:</b> construye lo mínimo para probar (Prototipado).\n5. <b>Testear:</b> mide y vuelve a empezar.\n\nCuando tengas tu pitch, practícalo en la Sala de Pitch.",
            ("Cerrar", () => UI.CerrarPanel()));
    }

    // ------------------------------------------------ Vitrina de proyectos TECSUP (carrusel)
    int slide;
    public void Vitrina(int i = 0)
    {
        var ps = ContenidoParque.ProyectosVitrina; slide = (i + ps.Length) % ps.Length; var p = ps[slide];
        UI.AbrirPanel("Proyectos TECSUP · " + (slide + 1) + "/" + ps.Length,
            "<size=30><b>" + p[0] + "</b></size>\n<color=#F59E2E>" + p[1] + "</color>\n\n" + p[2] + "\n\n<b>Dato:</b> " + p[3] + "\n\n<size=15>Fuente: " + p[4] + "</size>",
            ("◄ Anterior", () => Vitrina(slide - 1)), ("Siguiente ►", () => Vitrina(slide + 1)), ("Cerrar", () => UI.CerrarPanel()));
    }

    // ------------------------------------------------ Taller: armar un cable de red (datacenter)
    static readonly string[] T568B = { "Blanco-naranja", "Naranja", "Blanco-verde", "Azul", "Blanco-azul", "Verde", "Blanco-marrón", "Marrón" };
    int tallerPuntos; List<string> ordenCable = new List<string>(); List<string> coloresBarajados;

    public void TallerCable()
    {
        tallerPuntos = 0;
        UI.AbrirPanel("Taller · cable de red RJ45 (norma T568B)",
            "En la mesa de mantenimiento vas a armar un cable de red paso a paso: elegir herramienta, pelar, ordenar los 8 hilos, ponchar y probar.",
            ("Empezar", PasoHerramienta), ("Cerrar", () => UI.CerrarPanel()));
    }

    void Paso(string titulo, string texto, string[] ops, int correcta, string expOk, string expMal, System.Action siguiente)
    {
        var bs = new List<(string, System.Action)>();
        for (int i = 0; i < ops.Length; i++)
        {
            int ii = i;
            bs.Add((ops[i], () =>
            {
                bool ok = ii == correcta; if (ok) tallerPuntos++;
                UI.AbrirPanel(ok ? "¡Bien!" : "Ojo", ok ? expOk : expMal, ("Siguiente", siguiente));
            }));
        }
        UI.AbrirPanel(titulo, texto, bs.ToArray());
    }

    void PasoHerramienta() => Paso("Paso 1/5 · Herramienta", "¿Con qué retiras la cubierta exterior del cable UTP?",
        new[] { "Pelacables", "Destornillador", "Alicate de corte" }, 0,
        "El pelacables corta solo la cubierta sin dañar los pares.", "Lo correcto es el pelacables: evita cortar los hilos.", PasoPelar);

    void PasoPelar() => Paso("Paso 2/5 · Pelar", "¿Cuánta cubierta retiras?",
        new[] { "Unos 2 a 3 cm", "10 cm", "Medio centímetro" }, 0,
        "Con 2–3 cm puedes destrenzar y ordenar los hilos con comodidad.", "Lo recomendado son 2–3 cm: ni muy poco ni demasiado.", PasoOrdenIniciar);

    void PasoOrdenIniciar()
    {
        ordenCable.Clear();
        coloresBarajados = T568B.OrderBy(_ => Random.value).ToList();
        PasoOrden();
    }

    void PasoOrden()
    {
        var bs = new List<(string, System.Action)>();
        foreach (var c in coloresBarajados)
        {
            if (ordenCable.Contains(c)) continue;
            var cc = c;
            bs.Add((cc, () => { ordenCable.Add(cc); if (ordenCable.Count == 8) EvaluarOrden(); else PasoOrden(); }));
        }
        bs.Add(("Reiniciar orden", () => { ordenCable.Clear(); PasoOrden(); }));
        UI.AbrirPanel("Paso 3/5 · Ordenar los hilos (T568B)",
            "Haz clic en los colores del pin 1 al pin 8 (con la pestaña del conector hacia abajo).\n\nTu orden: " + (ordenCable.Count == 0 ? "—" : string.Join(" · ", ordenCable)),
            bs.ToArray());
    }

    void EvaluarOrden()
    {
        int ok = 0; var malos = new List<int>();
        for (int i = 0; i < 8; i++) { if (ordenCable[i] == T568B[i]) ok++; else malos.Add(i + 1); }
        if (ok == 8) tallerPuntos += 2;
        UI.AbrirPanel(ok == 8 ? "¡Orden perfecto!" : "Orden con errores",
            (ok == 8 ? "Todos los pines están en su lugar." : "Pines incorrectos: " + string.Join(", ", malos) + ".\nOrden correcto T568B: " + string.Join(" · ", T568B)),
            ("Siguiente", PasoPonchar));
    }

    void PasoPonchar() => Paso("Paso 4/5 · Cortar e insertar", "Antes de ponchar, ¿cómo dejas los hilos?",
        new[] { "Cortados parejos, que lleguen al fondo del conector", "Dejar cada hilo de distinto largo", "Sin destrenzar" }, 0,
        "Los 8 hilos deben llegar al fondo para que los contactos los perforen.", "Deben quedar parejos y llegar al fondo del RJ45.", () => StartCoroutine(Ponchar()));

    IEnumerator Ponchar()
    {
        UI.AbrirPanel("Paso 5/5 · Ponchar y probar", "");
        for (int i = 0; i <= 10; i++) { UI.ActualizarCuerpo("Ponchando con la crimpadora...\n\n[" + new string('■', i) + new string('□', 10 - i) + "]"); yield return new WaitForSecondsRealtime(0.12f); }
        bool ordenOk = ordenCable.Count == 8 && ordenCable.SequenceEqual(T568B);
        string tester = "";
        for (int i = 0; i < 8; i++) tester += (ordenOk || ordenCable[i] == T568B[i] ? "<color=#7CFC8A>■</color>" : "<color=#FF5050>■</color>") + " ";
        int total = tallerPuntos; // máx 5
        if (total >= 5) Persistencia.MarcarLogro("Técnico de redes");
        UI.AbrirPanel("Resultado del tester",
            "Pines 1 a 8:  " + tester + "\n\n" + (ordenOk ? "El cable funciona: ¡conexión establecida!" : "Hay pines cruzados: el cable fallaría. Revisa el orden T568B.") +
            "\n\nPuntaje del taller: " + total + "/5",
            ("Armar otro cable", TallerCable), ("Cerrar", () => UI.CerrarPanel()));
    }

    // ------------------------------------------------ Enlaces del portafolio (cuadros de proyectos)
    public void Enlace(Interactuable it)
    {
        int n = 1;
        var m = System.Text.RegularExpressions.Regex.Match(it.name, @"Cuadro_proyecto_(\d+)");
        if (m.Success) n = int.Parse(m.Groups[1].Value);
        var e = ContenidoParque.EnlacesProyectos[Mathf.Clamp(n - 1, 0, ContenidoParque.EnlacesProyectos.Length - 1)];
        if (string.IsNullOrEmpty(e[1]))
            UI.AbrirPanel(e[0], "Este cuadro mostrará un proyecto con enlace a su página web.\n\n<i>Enlace pendiente: agréguenlo en ContenidoParque.EnlacesProyectos.</i>", ("Cerrar", () => UI.CerrarPanel()));
        else
            UI.AbrirPanel(e[0], "Abrir la página del proyecto en una pestaña nueva:\n" + e[1], ("Abrir página", () => { Application.OpenURL(e[1]); UI.CerrarPanel(); }), ("Cerrar", () => UI.CerrarPanel()));
    }

    // ------------------------------------------------ Teleconferencia
    public void Teleconferencia()
    {
        UI.AbrirPanel("Sala de teleconferencias",
            "Reunión simulada con un aliado externo.\n\n1. Comparte pantalla con tu avance (proyector y pantalla grande).\n2. Presenta en 3 minutos: problema, solución y qué necesitas.\n3. Anota los compromisos y la fecha de la siguiente reunión.\n\nConsejo: practica antes tu pitch en la Sala de Pitch.",
            ("Unirse a la reunión", () => StartCoroutine(Reunion())), ("Cerrar", () => UI.CerrarPanel()));
    }
    IEnumerator Reunion()
    {
        string[] lineas = { "Conectando con el aliado...", "Aliado: «Hola, cuéntennos su proyecto en pocas palabras.»", "Aliado: «¿Qué resultado tienen hasta ahora?»", "Aliado: «¿Qué necesitan de nosotros?»", "Reunión terminada. Compromiso: enviar el avance por correo." };
        UI.AbrirPanel("● Teleconferencia en curso", "", ("Colgar", () => { StopAllCoroutines(); UI.CerrarPanel(); }));
        string acc = "";
        foreach (var l in lineas) { acc += l + "\n\n"; UI.ActualizarCuerpo(acc); yield return new WaitForSecondsRealtime(3f); }
        Persistencia.MarcarLogro("Videoconferencia");
    }
}
