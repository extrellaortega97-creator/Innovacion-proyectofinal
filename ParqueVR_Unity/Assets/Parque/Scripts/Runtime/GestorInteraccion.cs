using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Mira al centro de la pantalla; si apuntas a algo interactuable muestra "E — ..." y lo ejecuta.
public class GestorInteraccion : MonoBehaviour
{
    public static GestorInteraccion I;
    public static Interactuable Apuntado;   // lo que el jugador apunta ahora (resalta el halo de los agarrables)
    public float alcance = 2.2f;   // límite del trigger: el aviso solo aparece a 2.2 m o menos
    JugadorFPS jugador;
    Vector3 ultimoPunto;
    Camera cam;

    void Awake() { I = this; }

    void Start()
    {
        jugador = FindAnyObjectByType<JugadorFPS>();
        cam = jugador.GetComponentInChildren<Camera>();
    }

    void Update()
    {
        var ui = UIParque.I; var kb = Keyboard.current;
        if (ui == null || kb == null) return;
        if (ui.Bloqueado) { ui.Aviso(null); Apuntado = null; return; }

        if (jugador.Sentado)
        {
            Apuntado = null;
            var est = jugador.Asiento != null ? jugador.Asiento.GetComponent<Interactuable>() : null;
            if (est != null && est.tipo == "estacion_pitch")
            {
                // silla de una estación: [E] empezar la simulación · [F] levantarse
                ui.Prompt("Empezar simulación", "Levantarse");
                if (kb.eKey.wasPressedThisFrame) SimuladorPitch.I.Entrar(est.transform);
                else if (kb.fKey.wasPressedThisFrame || jugador.QuiereMoverse()) jugador.Levantarse();
            }
            else
            {
                ui.Prompt("Levantarse", null);
                if (kb.eKey.wasPressedThisFrame || jugador.QuiereMoverse()) jugador.Levantarse();
            }
            return;
        }

        Interactuable it = null;
        if (Physics.Raycast(cam.ViewportPointToRay(new Vector3(0.5f, 0.5f)), out var hit, alcance + CamaraPersona.DistanciaActual, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        { it = hit.collider.GetComponentInParent<Interactuable>(); ultimoPunto = hit.point; }

        Apuntado = it;
        bool manoOcupada = ManoJugador.I != null && ManoJugador.I.Ocupada;
        if (it != null)
        {
            ui.Prompt(it.Verbo(), manoOcupada ? null : it.Secundaria());   // con algo en la mano, F es «usar»
            if (kb.eKey.wasPressedThisFrame) Interactuar(it);
            else if (!manoOcupada && kb.fKey.wasPressedThisFrame && it.Secundaria() != null) ui.AbrirPanel(it.titulo, it.texto, ("Cerrar", () => ui.CerrarPanel()));
        }
        else
        {
            ui.Aviso(null);
            if (kb.eKey.wasPressedThisFrame) ui.ActivarSaludo();
        }

        if (kb.mKey.wasPressedThisFrame) ui.AbrirMapa();
        if (kb.pKey.wasPressedThisFrame) ui.AbrirPasaporte();
        if (kb.hKey.wasPressedThisFrame) ui.AbrirAyuda();
        if (kb.oKey.wasPressedThisFrame) ui.AbrirOpciones();
    }

    // Si se mira el respaldo o el brazo de un sillón/sofá, se usa la base más cercana con el mismo prefijo
    GameObject AsientoReal(GameObject go)
    {
        string n = go.name;
        if (!(n.Contains("respaldo") || n.Contains("brazo"))) return go;
        string pref = n.Contains("Sillon") ? "Sillon_base" : n.Contains("Sofa") ? "Sofa_base" : null;
        if (pref == null) return go;
        GameObject mejor = go; float dmin = 2.5f;
        foreach (var it2 in FindObjectsByType<Interactuable>())
        {
            if (!it2.name.Contains(pref)) continue;
            float d = Vector3.Distance(it2.GetComponentInChildren<Renderer>() ? it2.GetComponentInChildren<Renderer>().bounds.center : it2.transform.position, ultimoPunto);
            if (d < dmin) { dmin = d; mejor = it2.gameObject; }
        }
        return mejor;
    }

    public void Interactuar(Interactuable it)
    {
        var ui = UIParque.I;
        switch (it.tipo)
        {
            case "sentarse":
                jugador.Sentarse(AsientoReal(it.gameObject), ultimoPunto);
                break;
            case "interruptor":
                it.encendido = !it.encendido;
                var g = it.GetComponent<GrupoLuces>(); if (g != null) g.Aplicar(it.encendido);
                ui.Toast(it.encendido ? "Luces encendidas · " + it.titulo : "Luces apagadas · " + it.titulo, 1.6f);
                break;
            case "npc_dialogo":
                ui.AbrirPanel(it.titulo, it.texto,
                    ("Ver menú", () => AbrirMenuCafe()),
                    ("Gracias", () => ui.CerrarPanel()));
                break;
            case "npc_chat_ia":
                ChatIdeasIA.I.Abrir();
                break;
            case "npc_stand":
                { var guia = it.GetComponent<NPCGuiaStand>(); if (guia != null) GuiaStandUI.Abrir(guia); }
                break;
            case "npc_chat_podcast":
                ChatPodcastIA.I.Abrir();
                break;
            case "comprar":
                AbrirMenuCafe();
                break;
            case "tomar_libro":
            case "agarrar":
                {
                    var ag = it.GetComponent<Agarrable>();
                    if (ManoJugador.I == null) break;
                    if (ag != null) ManoJugador.I.TomarDelMundo(ag);
                    else { int id = 0; int.TryParse(it.seccion, out id); ManoJugador.I.Tomar("Libro_Pitch", "libro", LibroUI.Titulos[Mathf.Clamp(id, 0, LibroUI.Titulos.Length - 1)], id); }
                    if (Persistencia.Entero("ayuda_mano") < 3)
                    {
                        Persistencia.SumarEntero("ayuda_mano");
                        ui.Toast("Tomaste: " + it.titulo + " · F " + ManoJugador.I.VerboUso.ToLowerInvariant() + " · G soltar · clic lanzar", 3.2f);
                    }
                }
                break;
            case "recoger":
                if (ManoJugador.I != null) ManoJugador.I.Recoger(it);
                break;
            case "pitch":
                PitchPractica.I.Abrir();
                break;
            case "estacion_pitch":
                {
                    // silla de la estación: sentarse y ver las dos opciones; pantalla/escritorio: sentarse solo y empezar
                    var silla = it.name.StartsWith("Pitch_ExecChair") ? it : SillaEstacionCercana(it.transform.position);
                    if (silla == null) { SimuladorPitch.I.Entrar(it.transform); break; }
                    Vector3 mirar = SimuladorPitch.I.CentroEstacion(silla.transform);
                    jugador.Sentarse(silla.gameObject, Vector3.positiveInfinity, mirar);
                    if (silla != it) SimuladorPitch.I.Entrar(silla.transform);
                }
                break;
            case "prototipado": ActividadesInnovacion.I.Prototipado(it.titulo); break;
            case "lab_redes": ActividadesInnovacion.I.LabRedes(); break;
            case "podcast": ActividadesInnovacion.I.Podcast(); break;
            case "pizarra": ActividadesInnovacion.I.Pizarra(); break;
            case "vitrina": ActividadesInnovacion.I.Vitrina(); break;
            case "mentor": MentorIA.I.Iniciar(); break;
            case "vr_demo": Cinematica.I.Recorrido(); break;
            case "taller_cable": ActividadesInnovacion.I.TallerCable(); break;
            case "enlace": ActividadesInnovacion.I.Enlace(it); break;
            case "teleconferencia": ActividadesInnovacion.I.Teleconferencia(); break;
            case "mesa_trabajo":
                ui.AbrirPanel("Mesa de ideación", ContenidoParque.RetosIdeacion[Random.Range(0, ContenidoParque.RetosIdeacion.Length)] +
                    "\n\nCuando tengan una idea, vayan con IDEA-bot a la entrada y déjenla registrada.",
                    ("Otro reto", () => Interactuar(it)),
                    ("Cerrar", () => ui.CerrarPanel()));
                break;
            case "stand":
                string clave = "voto_" + it.interactId;
                int votos = Persistencia.Entero(clave);
                ui.AbrirPanel(it.titulo, it.texto + "\n\nTus votos para este stand: " + votos,
                    ("Votar por este stand", () => { Persistencia.SumarEntero(clave); ui.Toast("¡Voto registrado!"); Interactuar(it); }),
                    ("Cerrar", () => ui.CerrarPanel()));
                break;
            default:
                ui.AbrirPanel(it.titulo, string.IsNullOrEmpty(it.texto) ? "(sin descripción)" : it.texto, ("Cerrar", () => ui.CerrarPanel()));
                break;
        }
    }

    public static string ModeloComida(string producto)
    {
        string p = producto.ToLowerInvariant();
        if (p.Contains("cappuccino")) return "Comida_Cappuccino";
        if (p.Contains("chocolate")) return "Comida_Chocolate";
        if (p.Contains("jugo")) return "Comida_Jugo";
        if (p.Contains("sándwich") || p.Contains("sandwich")) return "Comida_Sandwich";
        if (p.Contains("empanada")) return "Comida_Empanada";
        return "Comida_Cafe";
    }

    Interactuable SillaEstacionCercana(Vector3 p)
    {
        Interactuable mejor = null; float dmin = 6f;
        foreach (var x in FindObjectsByType<Interactuable>())
        {
            if (x.tipo != "estacion_pitch" || !x.name.StartsWith("Pitch_ExecChair")) continue;
            float d = Vector3.Distance(x.transform.position, p);
            var r = x.GetComponentInChildren<Renderer>(); if (r != null) d = Vector3.Distance(r.bounds.center, p);
            if (d < dmin) { dmin = d; mejor = x; }
        }
        return mejor;
    }

    public void AbrirMenuCafe()
    {
        var ui = UIParque.I;
        var botones = new List<(string, System.Action)>();
        foreach (var p in ContenidoParque.MenuCafe)
        {
            var item = p;
            botones.Add((item[0] + "  S/ " + item[1], () =>
            {
                Persistencia.SumarEntero("pedidos");
                Persistencia.SumarEntero("pedido_" + item[0]);
                ui.CerrarPanel();
                string modelo = ModeloComida(item[0]);
                bool bebida = modelo == "Comida_Cafe" || modelo == "Comida_Cappuccino" || modelo == "Comida_Chocolate" || modelo == "Comida_Jugo";
                if (ManoJugador.I != null) ManoJugador.I.Tomar(modelo, bebida ? "bebida" : "comida", item[0]);
                ui.Toast("¡Aquí tienes tu " + item[0] + "! (S/ " + item[1] + ", simulado) · E para " + (bebida ? "beber" : "comer") + " · G para dejarlo", 3.5f);
            }));
        }
        botones.Add(("Cerrar", () => ui.CerrarPanel()));
        ui.AbrirPanel("Menú de la cafetería", "Elige un producto:", botones.ToArray());
    }
}
