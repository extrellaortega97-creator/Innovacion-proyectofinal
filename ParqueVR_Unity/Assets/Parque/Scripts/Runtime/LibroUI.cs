using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Libros de la Sala de Pitch: al leer uno se abre como un libro (dibujo a la izquierda, texto a la derecha).
// ← / → o A / D pasan la página · Esc o F cierran.
public class LibroUI : MonoBehaviour
{
    public static LibroUI I;
    public static int CerradoFrame = -1;
    public static bool Abierto => I != null && I.raiz != null && I.raiz.activeSelf;

    public static readonly string[] Titulos = { "¿Qué es un pitch?", "La estructura de un buen pitch", "Cómo presentar tu pitch" };

    // { imagen, título, texto }
    static readonly string[][][] Paginas =
    {
        new[]
        {
            new[] { "jurado", "Un pitch es…", "Una presentación corta y convincente de tu idea o emprendimiento ante personas que pueden ayudarte a hacerla realidad: un jurado, inversionistas, profesores o posibles clientes.\n\nSu objetivo no es contarlo todo, sino despertar interés y conseguir una siguiente conversación." },
            new[] { "reloj", "Poco tiempo, mucho impacto", "Un pitch suele durar entre 1 y 5 minutos. En concursos como los de TECSUP es común tener 3 minutos.\n\nPor eso cada frase cuenta: elimina lo que no ayude a entender el problema, la solución o por qué tu equipo puede lograrlo." },
            new[] { "ascensor", "El «elevator pitch»", "Imagina que subes en un ascensor con alguien importante y solo tienes 30 segundos.\n\n¿Podrías explicar tu idea en ese tiempo? Practicar esta versión ultracorta te obliga a encontrar el mensaje central de tu proyecto." },
            new[] { "checklist", "Lo que el jurado busca", "• Un problema real y bien entendido.\n• Una solución clara y diferente.\n• Un mercado o público que la necesite.\n• Un equipo capaz de ejecutarla.\n• Un siguiente paso concreto (prototipo, piloto, inversión)." },
            new[] { "errores", "Errores comunes", "• Empezar hablando de ti y no del problema.\n• Llenar las diapositivas de texto.\n• Usar demasiados términos técnicos.\n• Pasarse del tiempo.\n• No decir qué necesitas del público.\n• Leer en lugar de hablar." },
            new[] { "trofeo", "Un buen pitch abre puertas", "Con un buen pitch puedes ganar un concurso, conseguir un mentor, financiamiento o tus primeros usuarios.\n\nEn las siguientes estaciones de esta sala puedes practicar con cronómetro y recibir retroalimentación." },
        },
        new[]
        {
            new[] { "gancho", "1. El gancho", "Los primeros 15–20 segundos deciden si te escuchan.\n\nEmpieza con un dato sorprendente, una pregunta o una historia breve: «¿Sabías que 4 de cada 10 estudiantes…?»." },
            new[] { "problema", "2. El problema", "Describe a quién le duele y cuánto. Usa datos, ejemplos o testimonios.\n\nSi el jurado no siente que el problema es importante, la mejor solución del mundo no le interesará." },
            new[] { "foco", "3. La solución", "Explica qué hace tu propuesta y cómo resuelve el problema, en palabras simples.\n\nSi tienes un prototipo, muéstralo: una imagen o una demo vale más que muchas palabras." },
            new[] { "barras", "4. Mercado y modelo", "¿Cuántas personas o empresas tienen ese problema? ¿Cómo vas a generar ingresos o sostener el proyecto?\n\nMenciona a tu competencia y qué te hace diferente." },
            new[] { "equipo", "5. El equipo", "Los jurados invierten en personas. Presenta brevemente a tu equipo y por qué es el indicado: habilidades técnicas, experiencia, motivación.\n\nSi te falta algún perfil, dilo y cuenta cómo lo cubrirás." },
            new[] { "pedido", "6. El pedido", "Cierra diciendo exactamente qué necesitas: financiamiento, mentoría, un espacio para hacer un piloto…\n\nTermina con una frase memorable que resuma tu propuesta." },
        },
        new[]
        {
            new[] { "voz", "Tu voz", "Habla claro, a un ritmo tranquilo y con volumen suficiente.\n\nHaz pausas después de las ideas importantes: el silencio también comunica. Varía el tono para no sonar monótono." },
            new[] { "cuerpo", "Tu cuerpo", "Párate derecho, mira al jurado y usa las manos para acompañar lo que dices.\n\nEvita darle la espalda al público para leer las diapositivas y no te escondas detrás de la mesa." },
            new[] { "diapositiva", "Tus diapositivas", "Una idea por diapositiva, pocas palabras y letra grande. Usa imágenes, gráficos y el color con intención.\n\nLas diapositivas apoyan tu discurso; no lo reemplazan." },
            new[] { "preguntas", "Las preguntas", "Después del pitch suele haber preguntas. Prepárate para las más probables: costos, competencia, próximos pasos.\n\nSi no sabes algo, dilo con honestidad y explica cómo lo averiguarías." },
            new[] { "ensayo", "Ensaya", "Practica en voz alta varias veces, con cronómetro y frente a otras personas.\n\nGrábate y revisa: ¿se entiende? ¿respetas el tiempo? Cada ensayo te dará más seguridad." },
            new[] { "listo", "¡Estás listo!", "Recuerda: gancho, problema, solución, mercado, equipo y pedido.\n\nAhora siéntate en una estación de la Sala de Pitch y practica tu presentación. ¡Mucho éxito!" },
        },
    };

    GameObject raiz; RawImage dibujo; Text tTitulo, tTexto, tLibro, tPagina; Font fuente;
    int libro, pagina; AudioSource fuenteAudio; AudioClip sPagina;
    float abiertoEn;

    void Awake() { I = this; }

    public static void Abrir(int id)
    {
        if (I == null) I = new GameObject("LibroUI").AddComponent<LibroUI>();
        I.AbrirLibro(Mathf.Clamp(id, 0, Paginas.Length - 1));
    }

    void Construir()
    {
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        sPagina = Resources.Load<AudioClip>("Audio/Efectos/pagina");
        fuenteAudio = gameObject.AddComponent<AudioSource>(); fuenteAudio.playOnAwake = false; fuenteAudio.spatialBlend = 0;
        var cgo = new GameObject("CanvasLibro", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform);
        var cv = cgo.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 20;
        var sc = cgo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
        raiz = cgo;
        var fondo = R("Fondo", cgo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Img(fondo, new Color(0, 0, 0, 0.6f));
        // tapa del libro
        var tapa = R("Tapa", fondo, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 10), new Vector2(1080, 600)); Img(tapa, new Color(0.45f, 0.22f, 0.12f));
        var izq = R("PaginaIzq", tapa, new Vector2(0, 0), new Vector2(.5f, 1), Vector2.zero, Vector2.zero); Off(izq, 18, 4, 18, 18); Img(izq, new Color(0.98f, 0.95f, 0.88f));
        var der = R("PaginaDer", tapa, new Vector2(.5f, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero); Off(der, 4, 18, 18, 18); Img(der, new Color(0.98f, 0.95f, 0.88f));
        var lomo = R("Lomo", tapa, new Vector2(.5f, 0), new Vector2(.5f, 1), Vector2.zero, new Vector2(10, -36)); Img(lomo, new Color(0.8f, 0.75f, 0.66f));
        var di = R("Dibujo", izq, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 10), new Vector2(430, 430));
        dibujo = di.gameObject.AddComponent<RawImage>();
        tLibro = T(R("Libro", izq, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -24), new Vector2(-40, 30)), 16, TextAnchor.MiddleCenter, new Color(0.45f, 0.3f, 0.2f));
        tLibro.fontStyle = FontStyle.Italic;
        tTitulo = T(R("Titulo", der, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -60), new Vector2(-70, 70)), 32, TextAnchor.MiddleLeft, new Color(0.75f, 0.35f, 0.05f));
        tTitulo.fontStyle = FontStyle.Bold;
        var tx = R("Texto", der, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); Off(tx, 36, 36, 110, 70);
        tTexto = T(tx, 21, TextAnchor.UpperLeft, new Color(0.15f, 0.13f, 0.12f)); tTexto.lineSpacing = 1.15f;
        tPagina = T(R("NumPagina", der, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 32), new Vector2(-60, 30)), 16, TextAnchor.MiddleRight, new Color(0.45f, 0.3f, 0.2f));
        // botones
        Boton(fondo, "◀  Anterior", new Vector2(-230, -330), () => Pasar(-1));
        Boton(fondo, "Cerrar (F / Esc)", new Vector2(0, -330), Cerrar);
        Boton(fondo, "Siguiente  ▶", new Vector2(230, -330), () => Pasar(1));
        raiz.SetActive(false);
    }

    RectTransform R(string n, Transform p, Vector2 a0, Vector2 a1, Vector2 pos, Vector2 tam)
    {
        var rt = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); rt.SetParent(p, false);
        rt.anchorMin = a0; rt.anchorMax = a1; rt.anchoredPosition = pos; rt.sizeDelta = tam; return rt;
    }
    static void Off(RectTransform rt, float l, float r, float t, float b) { rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t); }
    static Image Img(RectTransform rt, Color c) { var i = rt.gameObject.AddComponent<Image>(); i.color = c; return i; }
    Text T(RectTransform rt, int tam, TextAnchor al, Color c)
    {
        var t = rt.gameObject.AddComponent<Text>(); t.font = fuente; t.fontSize = tam; t.alignment = al; t.color = c;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
    }
    void Boton(Transform p, string s, Vector2 pos, System.Action a)
    {
        var rt = R("Boton", p, new Vector2(.5f, .5f), new Vector2(.5f, .5f), pos, new Vector2(200, 44));
        Img(rt, new Color(0.18f, 0.22f, 0.30f)); rt.gameObject.AddComponent<Button>().onClick.AddListener(() => a());
        var t = T(R("T", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), 18, TextAnchor.MiddleCenter, Color.white); t.text = s;
    }

    void AbrirLibro(int id)
    {
        if (raiz == null) Construir();
        libro = id; pagina = 0; abiertoEn = Time.unscaledTime;
        raiz.SetActive(true); Mostrar();
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        Sonar();
        Persistencia.MarcarLogro("Lector de la Sala de Pitch");
    }

    public void Cerrar()
    {
        if (raiz == null || !raiz.activeSelf) return;
        raiz.SetActive(false); CerradoFrame = Time.frameCount;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    public void Pasar(int d)
    {
        int n = Mathf.Clamp(pagina + d, 0, Paginas[libro].Length - 1);
        if (n == pagina) return;
        pagina = n; Mostrar(); Sonar();
    }

    void Sonar() { if (sPagina != null) fuenteAudio.PlayOneShot(sPagina, 0.8f); }

    void Mostrar()
    {
        var p = Paginas[libro][pagina];
        dibujo.texture = Resources.Load<Texture2D>("Libros/" + p[0]);
        dibujo.color = dibujo.texture != null ? Color.white : new Color(0, 0, 0, 0);
        tLibro.text = Titulos[libro];
        tTitulo.text = p[1]; tTexto.text = p[2];
        tPagina.text = "Página " + (pagina + 1) + " de " + Paginas[libro].Length;
    }

    public int Pagina => pagina;

    void Update()
    {
        if (!Abierto) return;
        var kb = Keyboard.current; if (kb == null) return;
        if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Pasar(1);
        else if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Pasar(-1);
        else if (kb.escapeKey.wasPressedThisFrame || (kb.fKey.wasPressedThisFrame && Time.unscaledTime - abiertoEn > 0.2f)) Cerrar();
    }
}
