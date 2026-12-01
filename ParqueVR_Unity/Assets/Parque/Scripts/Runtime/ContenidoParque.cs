// ============================================================================
//  CONTENIDO DEL PARQUE  —  aquí se editan textos, zonas y puntos de interés.
//  Todas las coordenadas están en METROS DE BLENDER (X, Y, Z) para que el
//  equipo pueda copiarlas directo del panel N de Blender.
//  Si cambian el modelo 3D, NO hace falta tocar esto mientras los nombres
//  de los objetos sigan iguales (la lógica se engancha por nombre).
// ============================================================================
using System.Collections.Generic;
using UnityEngine;

public static class ContenidoParque
{
    public const string NombreParque = "Parque Tecnológico Virtual TECSUP";

    // Blender (Z arriba, glTF) -> Unity (Y arriba). Verificado por el constructor.
    public static Vector3 B2U(float x, float y, float z) => new Vector3(-x, z, -y);
    public static Vector2 U2B(Vector3 u) => new Vector2(-u.x, -u.z);

    // ----------------------------------------------------------------- ZONAS
    public class Zona
    {
        public string id, nombre, descripcion;
        public float xMin, xMax, yMin, yMax;     // rectángulo en planta (Blender)
        public Vector3 tp;                       // punto de teletransporte (Blender)
        public Vector2 mira;                     // hacia dónde mira al llegar (Blender XY)
        public Zona(string id, string n, string d, float x0, float x1, float y0, float y1, Vector3 tp, Vector2 mira)
        { this.id = id; nombre = n; descripcion = d; xMin = x0; xMax = x1; yMin = y0; yMax = y1; this.tp = tp; this.mira = mira; }
        public bool Contiene(Vector2 b) => b.x >= xMin && b.x <= xMax && b.y >= yMin && b.y <= yMax;
    }

    // El orden importa: la primera zona que contiene al jugador gana.
    public static readonly Zona[] Zonas =
    {
        new Zona("J", "Cafetería", "Dos pisos, barra y recepción. Saluda a la recepcionista.",
                 -12f, 21f, -36f, -9f, new Vector3(4.6f, -4f, 0.1f), new Vector2(4.6f, -22f)),
        new Zona("F", "Sala de Procesos Creativos", "Auditorio, mesas de ideación e IDEA-bot.",
                 -158f, -99.5f, -18.5f, 18.5f, new Vector3(-95f, 0f, 0.1f), new Vector2(-130f, 0f)),
        new Zona("E", "Edificio de Salas", "Salas de reuniones y de redes.",
                 -152f, -107f, 37f, 62f, new Vector3(-110.75f, 33f, 0.1f), new Vector2(-110.75f, 50f)),
        new Zona("G", "Feria Tecnológica", "Seis stands de proyectos. ¡Vota por tu favorito!",
                 -90.5f, -30.5f, -30f, 30f, new Vector3(-33f, 0f, 0.1f), new Vector2(-60.5f, 0f)),
        new Zona("H", "Centro de Innovación", "Lab de redes, podcast, prototipado, exhibición, sala de espera y asesoría.",
                 -90f, -24f, 34f, 91f, new Vector3(-60.5f, 31f, 0.1f), new Vector2(-60.5f, 60f)),
        new Zona("I", "Sala de Pitch", "Estaciones para practicar tu pitch de 3 minutos.",
                 -127f, -75f, -108f, -41f, new Vector3(-68f, -86.5f, 0.1f), new Vector2(-100f, -86.5f)),
        new Zona("AD", "Campus TECSUP", "Plaza principal y acceso a todas las secciones.",
                 -26f, 85f, -48f, 37f, new Vector3(-15f, 0f, 0.1f), new Vector2(30f, 0f)),
    };

    // Punto de inicio del jugador (Blender) y dirección de la vista
    public static readonly Vector3 Inicio = new Vector3(-28f, 0f, 0.1f);
    public static readonly Vector2 InicioMira = new Vector2(-60f, 0f);

    // ---------------------------------------------------- PUNTOS DE INTERÉS
    // Se aplican a todo objeto cuyo nombre EMPIEZA con 'prefijo'.
    // tipos: info | stand | sentarse | pitch | comprar | mesa_trabajo | npc_chat_ia
    // Salas con interruptor de luz (rectángulos en coordenadas de Blender: x0, y0, x1, y1)
    public static readonly (string id, string titulo, float x0, float y0, float x1, float y1)[] SalasLuz =
    {
        ("Lab_Redes",   "Lab de Redes",            -85.4f, 71.15f, -63.15f, 85.03f),
        ("Podcast",     "Sala de Podcast",         -62.85f, 71.15f, -42.15f, 85.03f),
        ("Prototipado", "Sala de Prototipado",     -41.85f, 63.15f, -29.0f, 85.03f),
        ("Oficina",     "Oficina de Asesoramiento", -41.85f, 50.3f, -29.0f, 62.85f),
        ("Exhibicion",  "Exhibición de Prototipos", -85.4f, 50.3f, -72.15f, 70.85f),
        ("Espera",      "Sala de Espera",          -71.85f, 50.3f, -42.15f, 70.85f),
    };

    public class Punto
    {
        public string prefijo, tipo, titulo, texto;
        public Punto(string p, string t, string ti, string tx) { prefijo = p; tipo = t; titulo = ti; texto = tx; }
    }

    public static readonly Punto[] Puntos =
    {
        // --- G Feria: stands
        new Punto("G_Feria-Stand_IA", "stand", "Stand · Inteligencia Artificial",
            "Proyectos de IA aplicada: chatbots de atención, visión por computadora para control de calidad y mantenimiento predictivo con sensores."),
        new Punto("G_Feria-Stand_IoT", "stand", "Stand · Internet de las Cosas",
            "Sensores conectados para agricultura, monitoreo de energía y domótica, con tableros en tiempo real."),
        new Punto("G_Feria-Stand_REDES", "stand", "Stand · Redes y Telecomunicaciones",
            "Diseño de topologías, laboratorio de switching/routing y monitoreo de red asistido por IA."),
        new Punto("G_Feria-Stand_ROBOTICA", "stand", "Stand · Robótica",
            "Brazos robóticos, robots móviles autónomos y automatización industrial con PLC."),
        new Punto("G_Feria-Stand_SEGURIDAD", "stand", "Stand · Ciberseguridad",
            "Hacking ético, análisis de vulnerabilidades y buenas prácticas para proteger tus datos."),
        new Punto("G_Feria-Stand_VR_LAB", "stand", "Stand · Realidad Virtual",
            "Laboratorios virtuales, recorridos 3D (¡como este parque!) y simuladores de entrenamiento."),

        // --- H Centro de Innovación
        new Punto("H_Innovacion-EZPANEL_Directorio", "info", "Directorio del Centro de Innovación",
            "Fondo izquierda: Lab de Redes · Fondo centro: Sala de Podcast y teleconferencias · Fondo derecha: Sala de Prototipado · Izquierda: Exhibición de Prototipos · Centro: Sala de Espera y café · Derecha: Oficina de Asesoramiento (Mentoría)."),
        new Punto("H_Innovacion-EZPANEL_Mapa_zonas", "info", "Mapa de zonas",
            "Usa la tecla M en cualquier momento para abrir el mapa del parque y teletransportarte."),
        new Punto("H_Innovacion-EZPANEL_Escenario", "info", "Escenario de Eventos",
            "Charlas, demo days y presentaciones de proyectos. Sube al escenario y practica frente al público."),
        new Punto("H_Innovacion-EZPANEL_Estudio_Invitados", "teleconferencia", "Sala de teleconferencias",
            "Podcast y streaming: entrevistas a emprendedores, docentes e invitados de la industria."),
        new Punto("H_Innovacion-EZPANEL_LabRemoto", "info", "Labs Remotos",
            "Accede a equipos reales de laboratorio desde cualquier lugar mediante acceso remoto."),
        new Punto("H_Innovacion-EZPANEL_Redes_Topologias", "lab_redes", "Lab de Redes · Topologías",
            "Topologías estrella, malla y jerárquica. Configura switches y routers y prueba la conectividad."),
        new Punto("H_Innovacion-EZPANEL_Vitrina", "vitrina", "Vitrina de Proyectos",
            "Proyectos destacados de estudiantes TECSUP: prototipos, maquetas y gemelos digitales."),
        new Punto("H_Innovacion-Plataforma_VR", "vr_demo", "Demo de Realidad Virtual",
            "Plataforma para probar experiencias VR. Próximamente: modo VR con visor en este mismo parque."),
        new Punto("H_Innovacion-Gemelo", "info", "Gemelo Digital",
            "Réplica virtual de un sistema real que permite simular y optimizar antes de construir."),
        new Punto("H_Innovacion-Impresora3D", "prototipado", "Impresora 3D",
            "Prototipado rápido: de un modelo CAD a una pieza física en horas."),
        new Punto("H_Innovacion-Laser", "prototipado", "Cortadora láser", "Corte y grabado de madera, acrílico y cartón para prototipos."),
        new Punto("H_Innovacion-CNC", "prototipado", "Fresadora CNC", "Mecanizado de precisión controlado por computadora."),
        new Punto("H_Innovacion-Datacenter_Racks", "lab_redes", "Datacenter", "Racks con switches, routers y servidores del laboratorio de redes."),
        new Punto("H_Innovacion-Mesa_teleconferencia", "teleconferencia", "Mesa de teleconferencias", ""),
        new Punto("H_Innovacion-Gabinete_Pared", "info", "Gabinete de equipos", "Gabinete con el equipo de videoconferencia y el router de la sala."),
        new Punto("H_Innovacion-Afiche", "info", "Afiche", "Espacio para afiches de proyectos y eventos (imagen genérica por ahora)."),
        new Punto("H_Innovacion-Atril", "pitch", "Atril del escenario", ""),
        new Punto("H_Innovacion-Cuadro_proyecto", "enlace", "Portafolio de proyectos",
            "Cada cuadro representa un proyecto del portafolio del Centro de Innovación."),
        new Punto("H_Innovacion-Silla_asiento", "sentarse", "Silla", ""),
        new Punto("H_Innovacion-Banqueta_asiento", "sentarse", "Banqueta", ""),
        new Punto("H_Innovacion-Banco_asiento", "sentarse", "Banco", ""),
        new Punto("H_Innovacion-Sofa_base", "sentarse", "Sofá", ""),
        new Punto("H_Innovacion-Sillon_base", "sentarse", "Sillón", ""),
        new Punto("H_Innovacion-Sillon_respaldo", "sentarse", "Sillón", ""),
        new Punto("H_Innovacion-Sofa_respaldo", "sentarse", "Sofá", ""),
        new Punto("H_Innovacion-Sofa_brazo", "sentarse", "Sofá", ""),
        new Punto("H_Innovacion-Bancas_Plaza", "sentarse", "Banca", ""),
        new Punto("AD_Campus-Bancas_Jardinera", "sentarse", "Banca", ""),
        new Punto("AD_Campus-Pergola_banca", "sentarse", "Banca", ""),

        new Punto("H_Innovacion-Sala_Audiovisual_Equipos", "podcast", "Sala audiovisual", ""),
        new Punto("H_Innovacion-Consola_mezcla", "podcast", "Consola de mezcla", ""),
        new Punto("H_Innovacion-Mesa_redes", "taller_cable", "Mesa de mantenimiento de red", ""),
        new Punto("H_Innovacion-Panel_parcheo", "lab_redes", "Patch panel", ""),
        new Punto("H_Innovacion-Pizarra", "pizarra", "Pizarra de ideación", ""),
        new Punto("H_Innovacion-Oficina_escritorio_tablero", "mentor", "Oficina de Mentoría y Proyectos", ""),
        new Punto("H_Innovacion-Texto_OFICINA_MENTORIA", "mentor", "Oficina de Mentoría y Proyectos", ""),
        new Punto("H_Innovacion-Mostrador", "info", "Bienvenida · Centro de Innovación", "¡Bienvenido! Estás en la Sala de Espera (sillones y café). Al fondo, detrás de los ventanales: Lab de Redes (izquierda) y Sala de Podcast (centro). A la derecha: Sala de Prototipado y Oficina de Asesoramiento. A la izquierda: Exhibición de Prototipos con escenario."),
        new Punto("H_Innovacion-Cartel_Mentoria", "mentor", "Oficina de Mentoría y Asesoría", ""),
        new Punto("H_Innovacion-Cartel_Podcast", "podcast", "Sala de podcast", ""),
        new Punto("H_Innovacion-Texto_Cartel_Podcast", "podcast", "Sala de podcast", ""),
        new Punto("H_Innovacion-Cartel_Lab_Redes", "lab_redes", "Lab de Redes", ""),
        new Punto("H_Innovacion-Texto_Cartel_Lab_Redes", "lab_redes", "Lab de Redes", ""),
        new Punto("H_Innovacion-Texto_Cartel_Mentoria", "mentor", "Oficina de Mentoría y Asesoría", ""),
        new Punto("H_Innovacion-Barra_cafe", "comprar", "Café de la sala de espera", ""),
        new Punto("H_Innovacion-Cafetera", "comprar", "Cafetera", ""),
        new Punto("H_Innovacion-Prototipado_mesa", "prototipado", "Mesa de prototipado", ""),
        new Punto("H_Innovacion-Chatbot_Podcast", "npc_chat_podcast", "PODBOT · Asistente de podcast", "Planifica tu episodio: tema, títulos, estructura, preguntas y consejos de grabación."),
        new Punto("H_Innovacion-Texto_CENTRO_Relieve", "info", "Centro de Innovación", "Centro de Innovación de TECSUP Arequipa: lab de redes, podcast, prototipado, exhibición y asesoría."),
        new Punto("AD_Campus-Pergola", "info", "Pérgola solar · zona de estudio", "Techo de paneles solares que genera energía para la estación de carga y la iluminación de la plaza. Mesas de estudio al aire libre y bicicletero."),
        new Punto("H_Innovacion-PC_monitor", "info", "Computadora de diseño CAD", "Estación para modelar piezas en 3D y preparar los archivos de impresión y corte láser."),
        new Punto("H_Innovacion-PC_escritorio", "info", "Computadora de diseño CAD", "Estación para modelar piezas en 3D y preparar los archivos de impresión y corte láser."),
        new Punto("H_Innovacion-Mesa_fabricacion", "prototipado", "Mesa de fabricación", ""),
        new Punto("H_Innovacion-Panel_herramientas", "info", "Panel de herramientas", "Alicates, destornilladores, martillo, llaves y sierra. ¡Devuelve cada herramienta a su silueta!"),
        new Punto("H_Innovacion-Estante_herramientas", "info", "Estante de herramientas", "Cajas de herramientas, multímetros, taladro, organizadores de tornillos, bobinas de cable y estación de soldadura."),
        new Punto("H_Innovacion-Locker", "info", "Lockers", "Guarda tus cosas antes de entrar al taller. Usa siempre lentes de seguridad."),
        new Punto("H_Innovacion-Fab_estacion_soldadura", "prototipado", "Estación de soldadura", ""),
        new Punto("H_Innovacion-Banco_impresion_2", "prototipado", "Granja de impresoras 3D", ""),
        new Punto("H_Innovacion-Prototipo_Dron", "info", "Prototipo · Dron agrícola", "Cuadricóptero con cámara multiespectral para monitorear cultivos y detectar plagas en el valle de Arequipa."),
        new Punto("H_Innovacion-Prototipo_Brazo_Robotico", "info", "Prototipo · Brazo robótico", "Brazo de 4 ejes impreso en 3D con servomotores y Arduino; clasifica piezas por color en una línea de producción a escala."),
        new Punto("H_Innovacion-Prototipo_Rover", "info", "Prototipo · Rover de inspección", "Robot de 6 ruedas con panel solar y cámara para inspeccionar ductos y zonas de difícil acceso en minería."),
        new Punto("H_Innovacion-Prototipo_Maceta_IoT", "info", "Prototipo · Maceta inteligente IoT", "Sensor de humedad + ESP32: avisa por el celular cuándo regar y registra los datos en la nube."),
        new Punto("H_Innovacion-Prototipo_Seguidor_Solar", "info", "Prototipo · Seguidor solar", "Panel que sigue al sol con dos fotoresistencias y un servo; genera hasta 30 % más energía que uno fijo."),
        new Punto("H_Innovacion-Prototipo_Estacion_Meteorologica", "info", "Prototipo · Estación meteorológica", "Anemómetro, veleta y sensores de temperatura y humedad; publica los datos en un tablero web abierto."),
        new Punto("H_Innovacion-Prototipo_Mano_Protesica", "info", "Prototipo · Mano protésica", "Prótesis de bajo costo impresa en 3D, accionada por sensores musculares (EMG)."),
        new Punto("H_Innovacion-Prototipo_Lentes_VR", "info", "Prototipo · Lentes VR educativos", "Visor de realidad virtual para recorrer laboratorios y este mismo parque tecnológico."),
        new Punto("H_Innovacion-Pedestal_Proto", "vitrina", "Exhibición de Prototipos", ""),
        new Punto("H_Innovacion-Cartel_Prototipado", "prototipado", "Sala de Prototipado", ""),
        new Punto("H_Innovacion-Texto_Cartel_Prototipado", "prototipado", "Sala de Prototipado", ""),
        new Punto("H_Innovacion-Cartel_Exhibicion", "vitrina", "Exhibición de Prototipos", ""),
        new Punto("H_Innovacion-Texto_Cartel_Exhibicion", "vitrina", "Exhibición de Prototipos", ""),
        new Punto("H_Innovacion-Cartel_Asesoria_Puerta", "mentor", "Oficina de Asesoramiento", ""),
        new Punto("H_Innovacion-Texto_Cartel_Asesoria_Puerta", "mentor", "Oficina de Asesoramiento", ""),
        new Punto("H_Innovacion-Cartel_Espera", "info", "Sala de Espera · Café", "Mesas, sillones y cafetera. Toma un café en la barra mientras esperas tu asesoría."),
        new Punto("H_Innovacion-Texto_Cartel_Espera", "info", "Sala de Espera · Café", "Mesas, sillones y cafetera. Toma un café en la barra mientras esperas tu asesoría."),
        new Punto("F_Procesos-Pantalla", "info", "Pantalla de proyectos en proceso", "Aquí se proyectan los proyectos que están en proceso y las últimas ideas que dejaron en IDEA-bot."),
        new Punto("I_Pitch-Pantalla_Video", "info", "Pantalla principal", "Video de la Sala de Pitch y Proyectos."),
        // --- I Sala de Pitch
        new Punto("I_Pitch-Desk_Station", "estacion_pitch", "Estación del simulador de pitch", ""),
        new Punto("I_Pitch-Viewer_WallScreen", "vitrina", "Pantalla de proyectos",
            "Aquí se proyectan los pitches de los equipos. Practica en una estación y presenta tu proyecto."),
        new Punto("I_Pitch-Viewer_Sofa", "sentarse", "Sofá", ""),
        new Punto("Pitch_ExecChair", "sentarse", "Silla ejecutiva", ""),

        // --- E Edificio de Salas
        new Punto("E_Salas-Placa_CI", "info", "Sala CI", "Sala de reuniones y coordinación de proyectos."),
        new Punto("E_Salas-Texto_CI", "info", "Sala CI", "Sala de reuniones y coordinación de proyectos."),
        new Punto("E_Salas-SR1_Bajada_rack", "info", "Sala de redes 1", "Cableado estructurado y rack de comunicaciones."),
        new Punto("E_Salas-SR2_Bajada_rack", "info", "Sala de redes 2", "Cableado estructurado y rack de comunicaciones."),
    };

    // Textos para objetos que vienen marcados desde Blender (interacciones.json)
    public static readonly Dictionary<string, string[]> TextosPorId = new Dictionary<string, string[]>
    {
        { "J_CAFE_NPC_RECEPCION", new[] { "Recepcionista de la cafetería",
            "¡Bienvenido a la cafetería del parque! Atendemos de 7:00 a 20:00.\nLa barra está al fondo a la derecha y en el segundo piso hay más mesas con vista a la plaza.\n¿Quieres ver el menú?" } },
        { "J_CAFE_RECEPCION", new[] { "Recepción", "Pregunta a la recepcionista por el menú del día o busca una mesa libre." } },
        { "J_CAFE_BAR", new[] { "Barra de la cafetería", "" } },
        { "F_BIENVENIDA", new[] { "Bienvenida · Sala de Procesos Creativos",
            "Aquí nacen las ideas: auditorio para charlas, mesas redondas de ideación y IDEA-bot, el asistente que recoge tus ideas sobre los proyectos actuales." } },
        { "F_NPC_IA_IDEAS", new[] { "IDEA-bot", "" } },
    };

    // --------------------------------------------------------- CAFETERÍA
    // Objetos agarrables modelados en Blender (nombre "H_Innovacion-AG_<clave>"): nombre visible y descripción para «Examinar» (F)
    public static readonly System.Collections.Generic.Dictionary<string, string[]> Agarrables = new System.Collections.Generic.Dictionary<string, string[]>
    {
        { "Cable_Ethernet_Azul", new[] { "Cable Ethernet (UTP Cat 6)", "Cable de par trenzado para redes de datos. Se arma con conectores RJ45 siguiendo la norma T568B: blanco-naranja, naranja, blanco-verde, azul, blanco-azul, verde, blanco-marrón, marrón." } },
        { "Cable_Ethernet_Verde", new[] { "Cable Ethernet verde", "Los colores ayudan a identificar cada red: por ejemplo verde para estudiantes, rojo para servidores y azul para administración." } },
        { "Cable_Ethernet_Rojo", new[] { "Cable Ethernet rojo", "Cable de red de color rojo, usado a menudo para enlaces críticos o de servidores." } },
        { "Cable_Fibra_Optica", new[] { "Cable de fibra óptica", "Transmite datos con luz a través de un hilo de vidrio. Alcanza mayores distancias y velocidades que el cobre y no le afecta la interferencia eléctrica." } },
        { "Cable_Fibra_Colgado", new[] { "Patch cord de fibra (naranja)", "La cubierta naranja suele indicar fibra multimodo (distancias cortas, dentro de un edificio)." } },
        { "Pelacable", new[] { "Pelacable", "Retira la cubierta del cable sin dañar los pares internos. Se gira una vez alrededor del cable y se jala." } },
        { "Crimpadora", new[] { "Crimpadora RJ45", "Presiona el conector RJ45 para que sus contactos dorados atraviesen el aislante de cada hilo. Paso final al armar un cable de red." } },
        { "Tijera", new[] { "Tijera de electricista", "Corta los hilos al mismo largo antes de insertarlos en el conector." } },
        { "Cutter", new[] { "Cutter", "Cuchilla retráctil para cortar cinta, bridas y cubiertas. Úsala siempre hacia afuera de tu cuerpo." } },
        { "Tester_de_Red", new[] { "Tester de cable de red", "Comprueba que los 8 hilos del cable estén bien conectados y en orden: las luces se encienden de la 1 a la 8 en ambos extremos." } },
        { "Caja_Conectores_RJ45", new[] { "Caja de conectores RJ45", "Conectores de 8 contactos para cables Ethernet." } },
        { "Cinta_Aislante", new[] { "Cinta aislante", "Aísla y protege empalmes eléctricos." } },
        { "Etiquetadora", new[] { "Etiquetadora", "Imprime etiquetas para identificar cada cable y puerto del patch panel. Una red bien etiquetada es mucho más fácil de mantener." } },
        { "Patch_Cord", new[] { "Patch cord", "Cable corto que une el patch panel con el switch." } },
        { "Destornillador", new[] { "Destornillador", "Para armar y desarmar prototipos y carcasas." } },
        { "Arduino", new[] { "Placa Arduino", "Microcontrolador para prototipos: lee sensores, controla motores y luces. Se programa desde la computadora por USB." } },
        { "Pieza_Impresa_3D", new[] { "Pieza impresa en 3D", "Engranaje fabricado capa por capa en una de las impresoras 3D de la Sala de Prototipado." } },
        { "Multimetro", new[] { "Multímetro", "Mide voltaje, corriente y resistencia. Imprescindible para revisar circuitos." } },
        { "Cautin", new[] { "Cautín", "Herramienta para soldar componentes electrónicos con estaño. ¡La punta alcanza unos 350 °C!" } },
        { "Calibrador", new[] { "Calibrador (pie de rey)", "Mide longitudes, diámetros y profundidades con precisión de décimas de milímetro." } },
        { "Llave_Inglesa", new[] { "Llave inglesa", "Llave ajustable para tuercas y pernos de distintos tamaños." } },
        { "Lentes_de_Seguridad", new[] { "Lentes de seguridad", "Protegen los ojos al cortar, taladrar o usar la cortadora láser." } },
        { "Tablet", new[] { "Tablet", "Para revisar presentaciones y prototipos digitales." } },
        { "Libreta_de_Ideas", new[] { "Libreta de ideas", "Anota tus ideas antes de que se te olviden. Luego regístralas con IDEA-bot en la entrada." } },
        { "Libreta_Reunion", new[] { "Libreta de reunión", "Notas de la última teleconferencia del equipo." } },
        { "Marcador", new[] { "Marcador", "Para la pizarra de ideación." } },
        { "Control_Remoto", new[] { "Control remoto", "Control de la pantalla de teleconferencia." } },
        { "Switch_1", new[] { "Switch de red (24 puertos)", "Conecta varios equipos dentro de una misma red local (LAN). Las luces verdes indican los puertos con enlace activo." } },
        { "Switch_2", new[] { "Switch de red", "Un switch reenvía cada paquete solo al puerto donde está el destino, usando las direcciones MAC." } },
        { "Switch_3", new[] { "Switch administrable", "Permite crear VLAN para separar redes (por ejemplo estudiantes, docentes y servidores) sobre el mismo cableado." } },
        { "Router_WiFi", new[] { "Router Wi-Fi", "Une tu red local con internet y reparte direcciones IP (DHCP). Sus antenas emiten la red inalámbrica en 2,4 y 5 GHz." } },
        { "Router", new[] { "Router", "Decide por dónde enviar los paquetes entre redes distintas usando tablas de rutas." } },
        { "Access_Point", new[] { "Punto de acceso (AP)", "Extiende la red Wi-Fi a otra zona; se conecta al switch con un cable Ethernet." } },
        { "Router_Borde", new[] { "Router de borde", "Equipo que conecta la red del campus con el proveedor de internet. Suele incluir firewall." } },
    };

    public static readonly string[][] MenuCafe =
    {
        new[] { "Café americano", "4.00" }, new[] { "Cappuccino", "6.50" },
        new[] { "Chocolate caliente", "5.00" }, new[] { "Jugo de fruta", "6.00" },
        new[] { "Sándwich de pollo", "8.50" }, new[] { "Empanada", "4.50" },
    };

    // ------------------------------------------------------------- PITCH
    public static readonly string[][] BloquesPitch =
    {
        new[] { "Gancho", "20", "Empieza con un dato o una pregunta que atrape al jurado." },
        new[] { "Problema", "30", "¿Qué problema real existe? ¿A quién le duele y cuánto?" },
        new[] { "Solución", "35", "Tu propuesta en una frase. ¿Qué la hace diferente?" },
        new[] { "Mercado", "25", "¿Cuántos clientes potenciales hay? ¿Quién es tu cliente ideal?" },
        new[] { "Modelo de negocio", "30", "¿Cómo genera ingresos? Precio, canales, costos clave." },
        new[] { "Equipo y pedido", "40", "¿Por qué ustedes? ¿Qué necesitan (inversión, mentoría, aliados)?" },
    };

    public static readonly string[] PreguntasJurado =
    {
        "¿Quién es su competencia directa y por qué los elegirían a ustedes?",
        "¿Cómo validaron que el problema existe?",
        "¿Cuánto cuesta producir una unidad o atender a un cliente?",
        "¿Qué harían con la inversión durante los primeros 6 meses?",
        "¿Cuál es el mayor riesgo del proyecto y cómo lo mitigan?",
        "¿Cómo van a conseguir sus primeros 100 clientes?",
        "¿Qué métrica muestra que el proyecto avanza?",
    };

    // ------------------------------------------------ MESAS DE IDEACIÓN
    public static readonly string[] RetosIdeacion =
    {
        "Reto: en 5 minutos propongan 3 formas de usar IA para mejorar la vida en el campus.",
        "Reto: diseñen un producto IoT que cueste menos de S/ 50 y ayude a ahorrar agua.",
        "Reto: piensen una app que conecte estudiantes con empresas de Arequipa.",
        "Reto: mejoren la experiencia de la cafetería usando tecnología.",
        "Reto: propongan una solución de ciberseguridad para pequeñas empresas.",
        "Técnica SCAMPER: tomen un proyecto existente y Sustituyan, Combinen, Adapten, Modifiquen, Pongan otro uso, Eliminen o Reordenen.",
    };

    // -------------------------------------------- PROYECTOS EN PROCESO (IDEA-bot y pantalla de F)
    // nombre, estado, descripción breve. Edítenlo con los proyectos reales del equipo.
    public static readonly string[][] ProyectosEnProceso =
    {
        new[] { "Parque Tecnológico Virtual TECSUP", "En desarrollo (prototipo jugable)", "Recorrido 3D en el navegador con secciones interactivas, NPCs y simulador de pitch." },
        new[] { "Módulo virtual de pitch (IDEATEC)", "En diseño y pruebas", "Simulador para preparar pitches de emprendimiento con jurado virtual y rúbrica." },
        new[] { "Sala de Procesos Creativos", "En construcción", "Espacio de ideación con mesas de trabajo y un asistente que recoge ideas." },
        new[] { "Feria tecnológica virtual", "Activo", "Stands de IA, IoT, Redes, Robótica, Ciberseguridad y Realidad Virtual." },
        new[] { "Centro de Innovación", "Activo", "Prototipado, laboratorio de redes, estudio de contenido, mentoría y vitrina." },
    };

    // Diapositivas extra de la pantalla de la Sala de Procesos Creativos (título, texto)
    public static readonly string[][] Diapositivas =
    {
        new[] { "Sala de Procesos Creativos", "Ideamos, prototipamos y compartimos.\nAcércate a IDEA-bot (a la entrada) para dejar tu idea." },
        new[] { "¿Cómo dejar una buena idea?", "1. ¿Qué problema resuelve?\n2. ¿Para quién?\n3. ¿Cómo sabrías que funcionó?" },
        new[] { "Técnicas que usamos", "Lluvia de ideas · SCAMPER · Design Thinking · Prototipado rápido" },
    };

    // Vitrina de proyectos de TECSUP (fuentes públicas citadas en el informe de diseño del simulador)
    public static readonly string[][] ProyectosVitrina =
    {
        new[] { "Generación Innovadora", "Feria de TECSUP Arequipa con Pitch Competition", "Los mejores proyectos se presentan en 3 minutos ante un jurado.", "3 minutos para convencer", "El Búo, 2025" },
        new[] { "TARPUY", "1.er lugar, NASA Space Apps Challenge Arequipa 2023", "App que indica a los agricultores qué sembrar y dónde, con datos de plagas y clima.", "Más de 700 participantes", "El Búo" },
        new[] { "NanoSpira", "2.º lugar, VI concurso Energízate Perú", "Monitorea la calidad del agua de riego y activa un filtro cuando detecta riesgo.", "Sensores en tiempo real", "Revista Economía, 2026" },
        new[] { "Lost in the Space", "Mención honrosa de la NASA (top 100, Space Apps 2023)", "Equipo de Gestión y Mantenimiento de Maquinaria Pesada.", "Top 100 mundial", "El Búo, 2024" },
        new[] { "Innovation Challenge Tecsup 2022", "Primeros puestos de la comunidad estudiantil", "Fertilizante de estiércol equino, componentes automotrices ecológicos y localizador de emergencia para buses.", "3 carreras, 3 soluciones", "Gadgerss, 2022" },
        new[] { "Reto de Automatización INTERCON 2022", "2.º puesto, estudiantes de Mecatrónica Industrial (IEEE RAS Perú)", "Analizaron un proceso industrial y le añadieron mecanismos de seguridad.", "Eficiencia y seguridad", "ProActivo" },
    };

    // Enlaces de los 6 cuadros del portafolio (sala de teleconferencias). Pongan aquí las páginas web.
    public static readonly string[][] EnlacesProyectos =
    {
        new[] { "Proyecto 01", "" }, new[] { "Proyecto 02", "" }, new[] { "Proyecto 03", "" },
        new[] { "Proyecto 04", "" }, new[] { "Proyecto 05", "" }, new[] { "Proyecto 06", "" },
    };

    // URL opcional para enviar las ideas de IDEA-bot a un servidor (vacío = solo guardado local)
    public const string UrlBackendIdeas = "";
}
