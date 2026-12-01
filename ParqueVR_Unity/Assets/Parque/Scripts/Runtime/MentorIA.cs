// Agente "Mentor" del Centro de Innovación (Oficina de Mentoría y Proyectos).
// Razonamiento por reglas limitado a su contexto: hace 4 preguntas de diagnóstico,
// detecta riesgos y prioriza próximos pasos, recomendando a qué sala del parque ir.
// Es determinista y funciona sin internet (más adelante puede apoyarse en un LLM vía backend).
using System.Collections.Generic;
using UnityEngine;

public class MentorIA : MonoBehaviour
{
    public static MentorIA I;
    void Awake() { I = this; }
    UIParque UI => UIParque.I;

    int etapa, clientes, equipo, necesidad;   // respuestas
    static readonly string[] Etapas = { "Solo es una idea", "Estoy validando con clientes", "Tengo un prototipo", "Ya tengo ventas o usuarios" };
    static readonly string[] Equipos = { "Cubre lo técnico y lo comercial", "Solo lo técnico", "Solo lo comercial" };
    static readonly string[] Necesidades = { "Financiamiento", "Mentoría técnica", "Conseguir clientes", "Presentar mejor mi proyecto" };

    public void Iniciar()
    {
        UI.AbrirPanel("Mentor del Centro de Innovación",
            "Hola, soy el mentor virtual. Te haré 4 preguntas rápidas sobre tu proyecto y te diré qué hacer primero y a qué sala del parque ir.",
            ("Empezar diagnóstico", P1), ("Ahora no", () => UI.CerrarPanel()));
    }

    void P1() => Preguntar("1/4 · ¿En qué etapa está tu proyecto?", Etapas, i => { etapa = i; P2(); });
    void P2() => Preguntar("2/4 · ¿Conversaste con al menos 10 posibles clientes?", new[] { "Sí, con 10 o más", "Con menos de 10", "Todavía con ninguno" }, i => { clientes = i; P3(); });
    void P3() => Preguntar("3/4 · ¿Qué cubre tu equipo?", Equipos, i => { equipo = i; P4(); });
    void P4() => Preguntar("4/4 · ¿Qué necesitas más ahora?", Necesidades, i => { necesidad = i; Diagnostico(); });

    void Preguntar(string t, string[] ops, System.Action<int> alElegir)
    {
        var bs = new List<(string, System.Action)>();
        for (int i = 0; i < ops.Length; i++) { int ii = i; bs.Add((ops[i], () => alElegir(ii))); }
        UI.AbrirPanel("Mentor · diagnóstico", t, bs.ToArray());
    }

    void Diagnostico()
    {
        var riesgos = new List<string>(); var pasos = new List<string>();
        int prep = 2 + etapa * 2 + (clientes == 0 ? 2 : clientes == 1 ? 1 : 0) + (equipo == 0 ? 2 : 0);
        prep = Mathf.Clamp(prep, 1, 10);

        // Reglas: contradicciones entre etapa, validación y necesidad
        if (etapa >= 2 && clientes > 0) riesgos.Add("Construiste antes de validar: podrías estar resolviendo un problema que nadie paga.");
        if (necesidad == 0 && clientes > 0) riesgos.Add("Los fondos (por ejemplo StartUp Perú) piden evidencia; sin entrevistas tu postulación será débil.");
        if (equipo == 1) riesgos.Add("Tu equipo no cubre lo comercial: nadie está pensando en ventas y precio.");
        if (equipo == 2) riesgos.Add("Tu equipo no cubre lo técnico: depender de terceros encarece el prototipo.");
        if (etapa == 3 && necesidad == 3) riesgos.Add("Ya tienes tracción: que tu pitch muestre números reales, no solo la idea.");

        if (clientes > 0) pasos.Add("Entrevista a 10 clientes esta semana con 3 preguntas sobre el problema (no sobre tu solución).");
        if (etapa <= 1) pasos.Add("Define el problema en una frase en la <b>Sala de Procesos Creativos</b> (mesas de ideación) y deja tu idea a IDEA-bot.");
        if (etapa >= 1 && etapa <= 2) pasos.Add("Construye un prototipo mínimo en <b>Prototipado</b> (impresora 3D) y pruébalo con 3 usuarios.");
        if (equipo != 0) pasos.Add(equipo == 1 ? "Suma a alguien de negocios o marketing; visita los stands de la <b>Feria</b> para hacer contactos." : "Busca un aliado técnico en los stands de la <b>Feria</b> (IA, IoT, Redes, Robótica).");
        if (necesidad == 0) pasos.Add(clientes == 0 ? "Prepara tu postulación con datos de validación y un pedido concreto (monto, uso, plazo)." : "Primero valida; luego postula a fondos con esa evidencia.");
        if (necesidad == 2) pasos.Add("Haz una lista de 20 clientes potenciales y contacta a 5 por día.");
        if (necesidad == 3 || etapa >= 2) pasos.Add("Practica tu pitch en la <b>Sala de Pitch</b> con el jurado Exigente hasta llegar a 70 puntos.");
        if (necesidad == 1) pasos.Add("Agenda una sesión en el <b>Lab de Redes</b> o con los docentes del área técnica de tu proyecto.");
        while (pasos.Count > 4) pasos.RemoveAt(pasos.Count - 1);

        Persistencia.MarcarLogro("Mentoría");
        UI.AbrirPanel("Diagnóstico del mentor · preparación " + prep + "/10",
            "<b>Etapa:</b> " + Etapas[etapa] + " · <b>Necesidad:</b> " + Necesidades[necesidad] + "\n\n" +
            "<color=#FF8A8A><b>Riesgos detectados</b></color>\n" + (riesgos.Count == 0 ? "— Ninguno importante. ¡Buen trabajo!\n" : "• " + string.Join("\n• ", riesgos) + "\n") +
            "\n<color=#7CFC8A><b>Próximos pasos (en orden)</b></color>\n" + string.Join("\n", pasos.ConvertAll(p => (pasos.IndexOf(p) + 1) + ". " + p)),
            ("Repetir diagnóstico", P1), ("Cerrar", () => UI.CerrarPanel()));
    }
}
