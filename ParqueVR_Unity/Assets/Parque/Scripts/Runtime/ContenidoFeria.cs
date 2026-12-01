using UnityEngine;

// Contenido de los guías (NPC) de los seis stands de la Feria Tecnológica.
// Textos cortos y claros; los gráficos se dibujan con formas simples en GuiaStandUI.
public static class ContenidoFeria
{
    public class Guia
    {
        public string stand;        // sufijo del objeto en Blender: G_Feria-Stand_<stand>
        public string titulo, icono, npc, rol, skin;
        public Color color;
        public string saludo, queEs;
        public string[] claves;     // 3 palabras clave
        public string[] flujo;      // 4 pasos del diagrama
        public string comoFunciona;
        public string[] usos;       // 3 aplicaciones
        public string[] usosDesc;
        public string[] datosNombre; public int[] datosValor;   // 3 barras (0-100)
        public string datosTexto;
        public string curioso;
        public string pregunta; public string[] respuestas; public int correcta; public string explicacion;
    }

    static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

    public static readonly Guia[] Guias =
    {
        new Guia {
            stand = "IA", titulo = "Inteligencia Artificial", icono = "IA", npc = "Valeria", rol = "Ingeniera de IA", skin = "Terno_Ejecutivo", color = C("#8B5CF6"),
            saludo = "¡Hola! Soy Valeria. Aquí mostramos cómo la Inteligencia Artificial ayuda a una fábrica a trabajar mejor. ¿Qué quieres saber?",
            queEs = "Es un sistema de <b>visión por computadora</b>: una cámara mira cada pieza de la línea de producción y la IA decide en menos de un segundo si está bien o tiene una falla.",
            claves = new[] { "Visión", "Aprendizaje", "Datos" },
            flujo = new[] { "Cámara", "Modelo IA", "Decisión", "Alerta" },
            comoFunciona = "1) La cámara fotografía la pieza. 2) El modelo, entrenado con miles de ejemplos, la clasifica. 3) Si tiene una falla, se aparta. 4) El operario recibe una alerta.",
            usos = new[] { "Control de calidad", "Chatbots de atención", "Mantenimiento predictivo" },
            usosDesc = new[] { "Detecta piezas falladas", "Responde dudas 24/7", "Avisa antes de que una máquina falle" },
            datosNombre = new[] { "Precisión", "Menos errores", "Tiempo ahorrado" }, datosValor = new[] { 96, 70, 60 },
            datosTexto = "En las pruebas del prototipo acertó 96 de cada 100 piezas y redujo mucho los errores de la revisión manual.",
            curioso = "Una IA no «piensa»: encuentra patrones en los datos. Por eso tener buenos ejemplos importa más que tener el algoritmo más complejo.",
            pregunta = "¿Qué necesita la IA para aprender a detectar fallas?",
            respuestas = new[] { "Muchos ejemplos de piezas buenas y falladas", "Solo un procesador más rápido", "Que un operario la mire siempre" }, correcta = 0,
            explicacion = "La IA aprende de ejemplos. Con más y mejores datos, sus decisiones son más confiables." },

        new Guia {
            stand = "IoT", titulo = "Internet de las Cosas", icono = "IoT", npc = "Diego", rol = "Técnico en IoT", skin = "Granjero", color = C("#22C55E"),
            saludo = "¡Qué tal! Soy Diego. Nuestro proyecto conecta sensores a internet para regar un cultivo solo cuando hace falta.",
            queEs = "Es una red de <b>sensores conectados</b> que mide la humedad del suelo y la temperatura, y activa el riego de forma automática.",
            claves = new[] { "Sensores", "Conectividad", "Tablero" },
            flujo = new[] { "Sensor", "Microcontrolador", "Nube", "App / Riego" },
            comoFunciona = "1) El sensor mide la humedad. 2) Un microcontrolador lee el dato. 3) Lo envía a la nube por Wi-Fi. 4) La app lo muestra y, si el suelo está seco, abre la válvula.",
            usos = new[] { "Riego inteligente", "Monitoreo de energía", "Domótica" },
            usosDesc = new[] { "Agua solo cuando se necesita", "Mide el consumo en tiempo real", "Luces y equipos desde el celular" },
            datosNombre = new[] { "Ahorro de agua", "Datos en tiempo real", "Costo vs. industrial" }, datosValor = new[] { 40, 100, 25 },
            datosTexto = "El prototipo ahorró cerca del 40 % de agua y cuesta una fracción de un sistema industrial.",
            curioso = "Un sensor IoT puede funcionar meses con una pila: mide, envía un dato corto y vuelve a «dormir».",
            pregunta = "¿Qué hace el microcontrolador en un sistema IoT?",
            respuestas = new[] { "Guarda fotos del cultivo", "Lee los sensores y envía los datos", "Reemplaza a internet" }, correcta = 1,
            explicacion = "El microcontrolador es el pequeño cerebro: lee los sensores y manda la información a la nube." },

        new Guia {
            stand = "REDES", titulo = "Redes y Telecomunicaciones", icono = "NET", npc = "Lucía", rol = "Especialista en Redes", skin = "Estudiante_Hoodie", color = C("#3B82F6"),
            saludo = "¡Hola! Soy Lucía. Diseñamos la red de un campus y la vigilamos con ayuda de IA para que nunca se caiga.",
            queEs = "Es una <b>red de campus</b> organizada con VLANs y un sistema de monitoreo que detecta caídas o tráfico extraño antes de que lo noten los usuarios.",
            claves = new[] { "Switching", "Routing", "Monitoreo" },
            flujo = new[] { "PC", "Switch", "Router", "Internet" },
            comoFunciona = "1) Cada PC se conecta a un switch. 2) El switch separa los grupos en VLANs. 3) El router une las VLANs y sale a internet. 4) El monitor revisa todo y alerta si algo falla.",
            usos = new[] { "Redes de campus", "Monitoreo SNMP", "Wi-Fi para eventos" },
            usosDesc = new[] { "Aulas, laboratorios y oficinas", "Ve el estado de cada equipo", "Cientos de usuarios a la vez" },
            datosNombre = new[] { "Disponibilidad", "Detección más rápida", "Tráfico segmentado" }, datosValor = new[] { 99, 80, 65 },
            datosTexto = "Con el monitoreo, las fallas se detectan mucho antes y la red estuvo disponible el 99 % del tiempo en las pruebas.",
            curioso = "Un switch envía cada mensaje solo al puerto correcto gracias a su tabla de direcciones MAC.",
            pregunta = "¿Para qué sirve una VLAN?",
            respuestas = new[] { "Para aumentar la velocidad de internet", "Para cargar los dispositivos", "Para separar grupos de equipos en el mismo switch" }, correcta = 2,
            explicacion = "Una VLAN divide una red física en varias redes lógicas: más orden y más seguridad." },

        new Guia {
            stand = "ROBOTICA", titulo = "Robótica", icono = "BOT", npc = "Andrés", rol = "Ingeniero en Robótica", skin = "Tecnico_Taller", color = C("#F97316"),
            saludo = "¡Bienvenido! Soy Andrés. Te presento un brazo robótico que clasifica piezas por color.",
            queEs = "Es un <b>brazo robótico</b> controlado por un PLC: un sensor reconoce el color de cada pieza y el brazo la coloca en su caja.",
            claves = new[] { "Mecánica", "Control", "Programación" },
            flujo = new[] { "Sensor", "PLC", "Motores", "Brazo" },
            comoFunciona = "1) El sensor óptico detecta el color. 2) El PLC decide a qué caja va. 3) Envía la orden a los motores. 4) El brazo toma la pieza y la deja en su lugar.",
            usos = new[] { "Clasificación de piezas", "Robots móviles", "Soldadura automática" },
            usosDesc = new[] { "Ordena productos sin parar", "Transportan carga en almacenes", "Uniones precisas y repetibles" },
            datosNombre = new[] { "Repetibilidad", "Más piezas por hora", "Menos riesgos" }, datosValor = new[] { 98, 75, 60 },
            datosTexto = "El brazo repite el mismo movimiento con gran precisión y libera a las personas de tareas peligrosas.",
            curioso = "Muchos robots industriales repiten un movimiento con un error menor a 0,1 mm, ¡más fino que un cabello!",
            pregunta = "¿Qué equipo controla la lógica en la automatización industrial?",
            respuestas = new[] { "Un PLC", "Un router", "Una impresora 3D" }, correcta = 0,
            explicacion = "El PLC es una computadora industrial resistente que lee sensores y controla motores." },

        new Guia {
            stand = "SEGURIDAD", titulo = "Ciberseguridad", icono = "SEC", npc = "Camila", rol = "Analista de Ciberseguridad", skin = "SWAT", color = C("#EF4444"),
            saludo = "Hola, soy Camila. En este stand aprendes a encontrar fallas de seguridad antes que un atacante.",
            queEs = "Es un <b>laboratorio de hacking ético</b>: se revisa una red de prueba para encontrar vulnerabilidades y corregirlas.",
            claves = new[] { "Análisis", "Defensa", "Concienciación" },
            flujo = new[] { "Escaneo", "Vulnerabilidad", "Parche", "Verificación" },
            comoFunciona = "1) Se escanea la red. 2) Se identifican las vulnerabilidades. 3) Se aplica el parche o la corrección. 4) Se verifica que el problema ya no exista.",
            usos = new[] { "Auditorías de red", "Detección de phishing", "Contraseñas seguras" },
            usosDesc = new[] { "Revisa equipos y servicios", "Reconoce correos falsos", "Frases largas y doble factor" },
            datosNombre = new[] { "Fallas corregidas", "Usuarios capacitados", "Equipos actualizados" }, datosValor = new[] { 85, 70, 90 },
            datosTexto = "En la red de prueba se corrigió la mayoría de las fallas encontradas y se capacitó a los usuarios.",
            curioso = "Una frase larga como contraseña suele ser más difícil de adivinar que una palabra corta con símbolos.",
            pregunta = "¿Qué es el phishing?",
            respuestas = new[] { "Un antivirus gratuito", "Un engaño para robar datos haciéndose pasar por alguien confiable", "Un tipo de cable de red" }, correcta = 1,
            explicacion = "El phishing usa correos o mensajes falsos. Revisa siempre el remitente y no abras enlaces sospechosos." },

        new Guia {
            stand = "VR_LAB", titulo = "Realidad Virtual", icono = "VR", npc = "Mateo", rol = "Desarrollador XR", skin = "Astronauta", color = C("#06B6D4"),
            saludo = "¡Hola! Soy Mateo. Creamos laboratorios y recorridos en 3D… ¡como este parque en el que estás ahora!",
            queEs = "Son <b>entornos virtuales en 3D</b> para practicar y aprender sin riesgos ni gastar materiales, desde el navegador o con un visor.",
            claves = new[] { "3D", "Simulación", "Interacción" },
            flujo = new[] { "Modelado 3D", "Motor (Unity)", "Interacción", "Navegador / Visor" },
            comoFunciona = "1) Se modela el espacio en 3D (Blender). 2) Se arma en un motor de juegos (Unity). 3) Se programan las interacciones. 4) Se publica para el navegador o un visor VR.",
            usos = new[] { "Simuladores de entrenamiento", "Recorridos virtuales", "Práctica de pitch" },
            usosDesc = new[] { "Practicar procesos sin peligro", "Conocer un lugar a distancia", "Ensayar tu presentación" },
            datosNombre = new[] { "Retención del aprendizaje", "Ahorro en materiales", "Acceso desde la web" }, datosValor = new[] { 75, 60, 100 },
            datosTexto = "Practicar en un simulador ayuda a recordar mejor y ahorra materiales; este parque funciona en cualquier navegador.",
            curioso = "Este parque fue modelado en Blender y funciona en tu navegador gracias a Unity WebGL.",
            pregunta = "¿Qué ventaja tiene practicar en un simulador virtual?",
            respuestas = new[] { "No necesita computadora", "Siempre es gratis", "Se puede repetir sin riesgo ni gastar materiales" }, correcta = 2,
            explicacion = "Puedes equivocarte y repetir cuantas veces quieras, sin peligro y sin costo de materiales." },
    };

    public static int Indice(string stand) { for (int i = 0; i < Guias.Length; i++) if (Guias[i].stand == stand) return i; return -1; }
}
