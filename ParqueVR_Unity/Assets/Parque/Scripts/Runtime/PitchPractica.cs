using UnityEngine;

// Práctica de pitch de 3 minutos con bloques guiados, cronómetro y preguntas del jurado.
public class PitchPractica : MonoBehaviour
{
    public static PitchPractica I;
    const float Objetivo = 180f;
    bool activo; int bloque; float inicio, inicioBloque; string pregunta = "";
    float proxRefresco;

    void Awake() { I = this; }

    public void Abrir()
    {
        activo = false;
        var mejor = Persistencia.Flotante("pitch_mejor", 0);
        string guia = "";
        foreach (var b in ContenidoParque.BloquesPitch) guia += "• <b>" + b[0] + "</b> (" + b[1] + " s): " + b[2] + "\n";
        UIParque.I.AbrirPanel("Práctica de pitch · 3 minutos",
            "Presenta tu proyecto en voz alta siguiendo 6 bloques. El cronómetro te guía.\n\n" + guia +
            "\nMejor tiempo registrado: " + (mejor > 0 ? UIParque.FormatoTiempo(mejor) : "—"),
            ("Comenzar", Comenzar), ("Cerrar", () => UIParque.I.CerrarPanel()));
    }

    void Comenzar()
    {
        activo = true; bloque = 0; pregunta = "";
        inicio = inicioBloque = Time.unscaledTime;
        MostrarBloque();
    }

    void MostrarBloque()
    {
        UIParque.I.AbrirPanel("Pitch · bloque " + (bloque + 1) + "/" + ContenidoParque.BloquesPitch.Length, Cuerpo(),
            (bloque < ContenidoParque.BloquesPitch.Length - 1 ? "Siguiente bloque" : "Terminar", Siguiente),
            ("Pregunta del jurado", () => { pregunta = ContenidoParque.PreguntasJurado[Random.Range(0, ContenidoParque.PreguntasJurado.Length)]; }),
            ("Cancelar", () => UIParque.I.CerrarPanel()));
    }

    string Cuerpo()
    {
        var b = ContenidoParque.BloquesPitch[bloque];
        float total = Time.unscaledTime - inicio, enBloque = Time.unscaledTime - inicioBloque;
        float sug = float.Parse(b[1]);
        string colorB = enBloque > sug ? "#FF6B6B" : "#7CFC8A";
        string colorT = total > Objetivo ? "#FF6B6B" : "#FFFFFF";
        return "<size=34><b>" + b[0] + "</b></size>\n" + b[2] + "\n\n" +
               "Tiempo del bloque: <color=" + colorB + ">" + UIParque.FormatoTiempo(enBloque) + "</color> / sugerido " + UIParque.FormatoTiempo(sug) + "\n" +
               "Tiempo total: <color=" + colorT + "><b>" + UIParque.FormatoTiempo(total) + "</b></color> / 3:00" +
               (pregunta != "" ? "\n\n<color=#F59E2E>Jurado:</color> " + pregunta : "");
    }

    void Siguiente()
    {
        if (bloque < ContenidoParque.BloquesPitch.Length - 1) { bloque++; inicioBloque = Time.unscaledTime; pregunta = ""; MostrarBloque(); return; }
        activo = false;
        float total = Time.unscaledTime - inicio;
        string fb = total < 150 ? "Fuiste muy rápido: desarrolla más el problema y la solución."
                  : total > 210 ? "Te pasaste del tiempo: recorta detalles y ve al grano."
                  : "¡Excelente! Estás dentro del rango ideal de 3 minutos.";
        float mejor = Persistencia.Flotante("pitch_mejor", 0);
        if (Mathf.Abs(total - Objetivo) < Mathf.Abs(mejor - Objetivo) || mejor <= 0) Persistencia.Guardar("pitch_mejor", total);
        Persistencia.SumarEntero("pitches");
        UIParque.I.AbrirPanel("Pitch terminado", "Tiempo total: <b>" + UIParque.FormatoTiempo(total) + "</b>\n\n" + fb +
            "\n\nPitches practicados: " + Persistencia.Entero("pitches"),
            ("Practicar otra vez", Comenzar), ("Cerrar", () => UIParque.I.CerrarPanel()));
    }

    public void AlCerrar() { activo = false; }

    void Update()
    {
        if (!activo || Time.unscaledTime < proxRefresco) return;
        proxRefresco = Time.unscaledTime + 0.25f;
        UIParque.I.ActualizarCuerpo(Cuerpo());
    }
}
