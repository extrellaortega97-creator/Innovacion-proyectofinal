using System;
using System.Collections.Generic;
using UnityEngine;

// Objeto con el que el jugador puede interactuar (lo agrega el constructor de escena)
public class Interactuable : MonoBehaviour
{
    public string interactId;
    public string tipo = "info";
    public string titulo;
    [TextArea] public string texto;
    public string seccion;

    [HideInInspector] public bool encendido = true;   // para interruptores

    // Palabra corta para la tecla E
    public string Verbo()
    {
        switch (tipo)
        {
            case "sentarse": return "Sentarse";
            case "tomar_libro": return "Tomar libro";
            case "agarrar": return "Tomar";
            case "estacion_pitch": return name.StartsWith("Pitch_ExecChair") ? "Sentarse" : "Usar estación";
            case "recoger": return "Recoger";
            case "npc_chat_ia": case "npc_chat_podcast": case "npc_dialogo": case "mentor": case "npc_stand": return "Hablar";
            case "interruptor": return encendido ? "Apagar" : "Encender";
            case "info": return "Ver";
            default: return "Interactuar";
        }
    }
    // Palabra para la tecla F (interacción secundaria) o null si no tiene
    public string Secundaria()
    {
        if (tipo == "npc_stand" || tipo == "info" || tipo == "sentarse" || tipo == "interruptor" || tipo == "tomar_libro" || tipo == "recoger" || tipo == "agarrar" || tipo == "estacion_pitch") return null;
        return string.IsNullOrEmpty(texto) ? null : "Info";
    }

    public string Aviso()
    {
        switch (tipo)
        {
            case "sentarse": return "Sentarse";
            case "comprar": return "Ver el menú de la barra";
            case "pitch": return "Practicar pitch (cronómetro)";
            case "estacion_pitch": return "Entrar a la simulación de pitch";
            case "prototipado": return "Fabricar un prototipo · " + titulo;
            case "lab_redes": return "Reto del Lab de Redes";
            case "podcast": return "Grabar un episodio de podcast";
            case "pizarra": return "Ver la pizarra de ideación";
            case "vitrina": return "Ver proyectos";
            case "mentor": return "Hablar con el mentor";
            case "taller_cable": return "Taller: armar un cable de red RJ45";
            case "enlace": return "Ver proyecto · " + titulo;
            case "teleconferencia": return "Iniciar una teleconferencia";
            case "vr_demo": return "Probar la demo VR (recorrido aéreo)";
            case "mesa_trabajo": return "Mesa de ideación";
            case "npc_chat_ia": return "Hablar con IDEA-bot";
            case "npc_chat_podcast": return "Hablar con PODBOT";
            case "npc_dialogo": return "Hablar";
            case "npc_stand": return titulo;
            case "stand": return "Ver stand · " + titulo.Replace("Stand · ", "");
            default: return "Ver: " + titulo;
        }
    }
}

