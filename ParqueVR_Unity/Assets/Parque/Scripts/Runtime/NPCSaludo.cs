using System;
using System.Collections.Generic;
using UnityEngine;

// Saludo por proximidad (NPC de la cafetería, IDEA-bot)
public class NPCSaludo : MonoBehaviour
{
    public float radio = 2.5f;   // límite del trigger del saludo
    public string textoBoton = "Bienvenido a la cafetería";
    Transform jugador;
    bool mostrando;

    void Update()
    {
        if (jugador == null) { var j = GameObject.FindWithTag("Player"); if (j) jugador = j.transform; else return; }
        var ui = UIParque.I;
        if (ui == null) return;
        Vector3 d = jugador.position - transform.position; d.y = 0;
        bool cerca = d.magnitude <= (mostrando ? radio + 0.5f : radio);   // margen para que no parpadee
        if (cerca && !mostrando) { mostrando = true; ui.MostrarSaludo(textoBoton, Activar); }
        else if (!cerca && mostrando) { mostrando = false; ui.OcultarSaludo(textoBoton); }
    }

    public void Activar()
    {
        var it = GetComponentInParent<Interactuable>();
        if (it != null && GestorInteraccion.I != null) GestorInteraccion.I.Interactuar(it);
    }
}
