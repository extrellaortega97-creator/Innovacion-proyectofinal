// Construye la escena jugable desde cero a partir de los GLB exportados de Blender.
// Es IDEMPOTENTE: cada vez que cambie el modelo, re-exportar desde Blender y
// ejecutar  Parque ▸ 1. Construir escena  (o la orden "setup" del automatizador).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ParqueConstructor
{
    const string CarpetaModelos = "Assets/Parque/Modelos";
    const string RutaEscena = "Assets/Scenes/Parque.unity";
    static string Raiz => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    static string CarpetaBuild => Path.GetFullPath(Path.Combine(Raiz, "..", "Builds", "WebGL"));

    [Serializable] class Obj { public string nombre, seccion, interact_id, tipo_interaccion, texto_boton, dialogo, descripcion; public float radio_interaccion_m; }
    [Serializable] class Archivo { public string version_modelo; public List<Obj> objetos_interactivos; }

    static readonly string[] SinColision = { "PASTO_BAJO", "Luz_techo", "PostIt", "Lampara", "Laser_haz", "Foco", "_led", "Texto", "Haz", "Pileta-Agua", "Palmeras_Hojas", "Cadenas", "-NK_" };

    static void Log(string s) { Debug.Log("[Parque] " + s); try { File.AppendAllText(Path.Combine(Raiz, "Automation", "log.txt"), DateTime.Now.ToString("HH:mm:ss") + "  " + s + Environment.NewLine); } catch { } }

    [MenuItem("Parque/1. Construir escena")]
    public static string Setup()
    {
        AssetDatabase.Refresh();
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // --- Luz y cielo
        var sol = new GameObject("Sol").AddComponent<Light>();
        sol.type = LightType.Directional; sol.intensity = 1.25f; sol.color = new Color(1f, 0.96f, 0.88f);
        sol.shadows = LightShadows.Soft; sol.shadowStrength = 0.75f;
        sol.transform.rotation = Quaternion.Euler(52f, -38f, 0f);
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "Parque"));
        var cielo = CrearCielo();
        RenderSettings.skybox = cielo; RenderSettings.sun = sol;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.78f, 0.83f, 0.92f);
        RenderSettings.ambientEquatorColor = new Color(0.62f, 0.62f, 0.60f);
        RenderSettings.ambientGroundColor = new Color(0.38f, 0.36f, 0.33f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 180; RenderSettings.fogEndDistance = 650; RenderSettings.fogColor = new Color(0.78f, 0.85f, 0.94f);
        CrearPostProceso();

        // --- Modelos
        var modelo = new GameObject("Modelo").transform;
        var glbs = Directory.GetFiles(Path.Combine(Raiz, CarpetaModelos), "*.glb").OrderBy(x => x).ToArray();
        int okModelos = 0;
        foreach (var f in glbs)
        {
            string ruta = CarpetaModelos + "/" + Path.GetFileName(f);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (asset == null) { Log("ERROR: no se pudo importar " + ruta + " (¿glTFast instalado?)"); continue; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, modelo);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = Path.GetFileNameWithoutExtension(f);
            okModelos++;
        }

        // --- Extras: pantalla de video, chorros de la pileta
        CrearPantallaVideo(modelo);
        CrearChorrosPileta(modelo);

        // --- Colisiones
        int col = 0;
        foreach (var mf in modelo.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var raizGlb = mf.transform; while (raizGlb.parent != modelo) raizGlb = raizGlb.parent;
            if (raizGlb.name.Contains("Vegetacion")) continue;
            string n = mf.gameObject.name;
            if (SinColision.Any(n.Contains)) continue;
            if (EsAgarrable(n)) { mf.gameObject.AddComponent<BoxCollider>(); col++; continue; }   // agarrables: caja simple
            var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; col++;
        }
        // --- Naturaleza (Stylized Nature MegaKit): capa propia con distancia de dibujo; los árboles fuera del bosque solo chocan con el tronco
        int nNat = 0;
        foreach (var t in modelo.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.Contains("-NK_")) continue;
            foreach (var h in t.GetComponentsInChildren<Transform>(true)) h.gameObject.layer = 8; nNat++;
            var raizN = t; while (raizN.parent != modelo && raizN.parent != null) raizN = raizN.parent;
            if (t.name.Contains("NK_Arbol") && !raizN.name.Contains("Vegetacion") && t.GetComponent<MeshFilter>() != null && t.GetComponent<Collider>() == null)
            {
                var capN = t.gameObject.AddComponent<CapsuleCollider>(); var escN = t.lossyScale.y > 0.001f ? t.lossyScale.y : 1f;
                capN.radius = 0.28f / escN; capN.height = 3f / escN; capN.center = new Vector3(0, 1.5f / escN, 0);
            }
        }
        Log("Naturaleza MegaKit: " + nNat + " nodos en la capa 8 (Vegetacion)");

        // --- Optimización: objetos estáticos (static batching + oclusión)
        int estaticos = 0;
        foreach (var rend in modelo.GetComponentsInChildren<Renderer>(true))
        {
            if (rend is ParticleSystemRenderer) continue;
            string n = rend.gameObject.name;
            if (n.Contains("Pileta-Agua") || n.Contains("Pantalla_Video")) continue;
            if (EsAgarrable(n)) continue;   // se toman, se ocultan y se copian: no pueden ser estáticos
            var raizG = rend.transform; while (raizG.parent != modelo && raizG.parent != null) raizG = raizG.parent;
            bool chico = raizG.name.Contains("Vegetacion") || n.Contains("-NK_") || n.Contains("vidrio") || n.Contains("Vidrio") || n.Contains("Glass") || rend.bounds.size.magnitude < 1.2f;
            var f = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
            if (!chico) f |= StaticEditorFlags.OccluderStatic;
            GameObjectUtility.SetStaticEditorFlags(rend.gameObject, f);
            rend.shadowCastingMode = chico && !(n.Contains("-NK_Arbol") && !raizG.name.Contains("Vegetacion")) ? ShadowCastingMode.Off : ShadowCastingMode.On;
            estaticos++;
        }

        // --- Suelo de seguridad bajo todo el terreno (evita caer del mundo)
        var suelo = new GameObject("Suelo_Seguridad").AddComponent<BoxCollider>();
        suelo.transform.SetParent(modelo); suelo.center = new Vector3(25f, -0.9f, 17f); suelo.size = new Vector3(330f, 0.2f, 250f);

        // --- Índice de nombres
        var porNombre = new Dictionary<string, Transform>();
        foreach (var t in modelo.GetComponentsInChildren<Transform>(true)) if (!porNombre.ContainsKey(t.name)) porNombre[t.name] = t;

        // --- Interacciones desde Blender (interacciones.json)
        int inter = 0, faltan = 0;
        var rutaJson = Path.Combine(Raiz, CarpetaModelos, "interacciones.json");
        if (File.Exists(rutaJson))
        {
            var arch = JsonUtility.FromJson<Archivo>(File.ReadAllText(rutaJson));
            foreach (var o in arch.objetos_interactivos)
            {
                if (string.IsNullOrEmpty(o.tipo_interaccion) || o.tipo_interaccion == "ancla_npc") continue;
                if (!porNombre.TryGetValue(o.nombre, out var t)) { faltan++; continue; }
                ContenidoParque.TextosPorId.TryGetValue(o.interact_id, out var tx);
                var it = Agregar(t.gameObject, o.interact_id, o.tipo_interaccion,
                    tx != null ? tx[0] : Bonito(o.nombre), tx != null ? tx[1] : (o.dialogo ?? o.descripcion ?? ""), o.seccion);
                if (o.tipo_interaccion == "npc_dialogo")
                {
                    var s = t.gameObject.AddComponent<NPCSaludo>();
                    s.radio = 2.2f;
                    s.textoBoton = string.IsNullOrEmpty(o.texto_boton) ? "Hablar" : o.texto_boton;
                }
                if (o.tipo_interaccion == "npc_chat_ia")
                {
                    var s = t.gameObject.AddComponent<NPCSaludo>(); s.radio = 2.2f; s.textoBoton = "Hablar con IDEA-bot y dejar una idea";
                }
                inter++;
            }
        }
        else Log("AVISO: no hay interacciones.json en " + CarpetaModelos);

        // --- Puntos de interés por prefijo (ContenidoParque)
        // Saludo por proximidad para PODBOT, luces Spot de los reflectores de letreros y luces nocturnas de postes/farolas
        var reflectoresLuz = new List<Light>(); var lucesNoche = new List<Light>();
        foreach (var t in porNombre.Values)
        {
            if (t.name == "H_Innovacion-Chatbot_Podcast" && t.GetComponent<NPCSaludo>() == null)
            { var s = t.gameObject.AddComponent<NPCSaludo>(); s.radio = 2.5f; s.textoBoton = "Hablar con PODBOT"; }
            if (t.name.Contains("Reflector_luz_") && t.GetComponentInChildren<Light>() == null)
            {
                // nombre: <Zona>-Reflector_luz_<N|S|E|O>_z<altura x10>_<n>  (dirección en Blender hacia donde apunta)
                var partes = t.name.Substring(t.name.IndexOf("Reflector_luz_") + 14).Split('_');
                Vector3 dirB = Vector3.up; float zt = 4.3f;
                if (partes.Length >= 2)
                {
                    dirB = partes[0] == "N" ? new Vector3(0, 1, 0) : partes[0] == "S" ? new Vector3(0, -1, 0) : partes[0] == "E" ? new Vector3(1, 0, 0) : new Vector3(-1, 0, 0);
                    if (partes[1].StartsWith("z") && float.TryParse(partes[1].Substring(1), out var zz)) zt = zz / 10f;
                }
                var rf = t.GetComponent<Renderer>(); var c = rf != null ? rf.bounds.center : t.position;
                var lg = new GameObject("Luz_" + t.name); lg.transform.position = c + Vector3.up * 0.1f;
                var l = lg.AddComponent<Light>(); l.type = LightType.Spot; l.color = new Color(1f, 0.9f, 0.72f);
                l.intensity = 6f; l.range = zt + 5f; l.spotAngle = 58f; l.shadows = LightShadows.None;
                var desplaz = ContenidoParque.B2U(dirB.x * 1.2f, dirB.y * 1.2f, 0) - ContenidoParque.B2U(0, 0, 0);
                lg.transform.LookAt(new Vector3(c.x, zt, c.z) + desplaz);
                reflectoresLuz.Add(l);
            }
            if ((t.name.Contains("Poste_Luz") || t.name.Contains("Farola")) && t.GetComponent<Renderer>() != null && t.Find("LuzNocturna") == null)
            {
                var b = t.GetComponent<Renderer>().bounds;
                if (b.size.y > 2.5f)
                {
                    var lg = new GameObject("LuzNocturna"); lg.transform.SetParent(t, true); lg.transform.position = new Vector3(b.center.x, b.max.y - 0.35f, b.center.z);
                    var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 11f; l.intensity = 2.2f; l.color = new Color(1f, 0.82f, 0.58f);
                    l.shadows = LightShadows.None; l.enabled = false; lucesNoche.Add(l);
                }
            }
        }
        int pts = 0;
        foreach (var t in porNombre.Values)
        {
            if (t.GetComponent<Interactuable>() != null) continue;
            var p = ContenidoParque.Puntos.FirstOrDefault(x => t.name.StartsWith(x.prefijo));
            if (p == null) continue;
            // si un padre ya es interactuable con el mismo prefijo, no duplicar
            if (t.parent != null && t.parent.GetComponentInParent<Interactuable>() != null) continue;
            Agregar(t.gameObject, p.prefijo + "#" + t.name, p.tipo, p.titulo, p.texto, "");
            pts++;
        }

        // --- Sillas frente a las estaciones de pitch: entran a la simulación
        int sillasEst = 0;
        foreach (var anc in porNombre.Values.Where(x => x.name.Contains("Anchor_Seat")).ToList())
            foreach (var it in modelo.GetComponentsInChildren<Interactuable>(true))
                if (it.name.StartsWith("Pitch_ExecChair") && Vector2.Distance(new Vector2(it.transform.position.x, it.transform.position.z), new Vector2(anc.position.x, anc.position.z)) < 1.6f)
                { it.tipo = "estacion_pitch"; it.titulo = "Estación del simulador de pitch"; sillasEst++; }
        foreach (var ag in porNombre.Values.Where(x => x.name.StartsWith("G_Feria-Pileta-Agua"))) ag.gameObject.AddComponent<AguaAnimada>();

        // --- Jugador
        var jug = new GameObject("Jugador"); jug.tag = "Player"; jug.layer = 2;   // Ignore Raycast: la cámara en 3.ª persona no se choca con el jugador
        var cc = jug.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.32f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.42f; cc.slopeLimit = 50; cc.skinWidth = 0.04f;
        // --- Iluminación interior por sala + interruptores (Centro de Innovación)
        int nLuces = 0;
        var panelesTecho = modelo.GetComponentsInChildren<Renderer>(true).Where(r => r.name.Contains("Luz_techo")).ToList();
        foreach (var sala in ContenidoParque.SalasLuz)
        {
            var raizL = new GameObject("Luces_" + sala.id);
            var grupo = raizL.AddComponent<GrupoLuces>();
            float w = sala.x1 - sala.x0, h = sala.y1 - sala.y0;
            int nx = Mathf.Max(1, Mathf.RoundToInt(w / 11f)), ny = Mathf.Max(1, Mathf.RoundToInt(h / 11f));
            for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++)
            {
                var lg = new GameObject("Luz_" + sala.id + "_" + i + j); lg.transform.SetParent(raizL.transform);
                lg.transform.position = ContenidoParque.B2U(sala.x0 + w * (i + 0.5f) / nx, sala.y0 + h * (j + 0.5f) / ny, 5.6f);
                var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 12f; l.intensity = 1.6f;
                l.color = new Color(1f, 0.95f, 0.86f); l.shadows = LightShadows.None; l.renderMode = LightRenderMode.Auto;
                grupo.luces.Add(l); nLuces++;
            }
            foreach (var pr in panelesTecho)
            {
                var c = pr.bounds.center; float bx = -c.x, by = -c.z;
                if (bx > sala.x0 && bx < sala.x1 && by > sala.y0 && by < sala.y1) grupo.paneles.Add(pr);
            }
            if (porNombre.TryGetValue("H_Innovacion-Interruptor_" + sala.id, out var sw))
            {
                var it = Agregar(sw.gameObject, "interruptor#" + sala.id, "interruptor", sala.titulo, "", "H");
                var g2 = sw.gameObject.AddComponent<GrupoLuces>(); g2.luces = grupo.luces; g2.paneles = grupo.paneles;
            }
        }
        Log("Luces interiores: " + nLuces + " en " + ContenidoParque.SalasLuz.Length + " salas con interruptor");

        var camGO = new GameObject("Camara"); camGO.tag = "MainCamera";
        camGO.transform.SetParent(jug.transform, false); camGO.transform.localPosition = new Vector3(0, 1.62f, 0);
        var cam = camGO.AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 900f; cam.fieldOfView = 70; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camGO.AddComponent<AudioListener>();
        var fps = jug.AddComponent<JugadorFPS>(); fps.camara = camGO.transform;
        // --- Personajes (skins): todos los modelos de Assets/Parque/Avatar/Skins (.glb, .gltf, .fbx, .prefab)
        var cp = jug.AddComponent<CamaraPersona>();
        var selector = jug.AddComponent<SkinsJugador>();
        var rutasSkins = new List<string>();
        var carpetaSkins = Path.Combine(Raiz, "Assets/Parque/Avatar/Skins");
        if (Directory.Exists(carpetaSkins))
            foreach (var f in Directory.GetFiles(carpetaSkins).OrderBy(x => x))
            {
                var ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext == ".glb" || ext == ".gltf" || ext == ".fbx" || ext == ".prefab") rutasSkins.Add("Assets/Parque/Avatar/Skins/" + Path.GetFileName(f));
            }
        rutasSkins = rutasSkins.OrderBy(x => x.Contains("Estudiante_Casual") ? 0 : x.Contains("Estudiante_") ? 1 : 2).ThenBy(x => x).ToList();   // estudiantes primero; Estudiante Casual por defecto
        if (rutasSkins.Count == 0) rutasSkins.Add("Assets/Parque/Avatar/Avatar_Estudiante.glb");
        foreach (var ruta in rutasSkins)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (asset == null) { Log("AVISO: no se pudo cargar el personaje " + ruta); continue; }
            var av = (GameObject)UnityEngine.Object.Instantiate(asset, jug.transform);
            string nom = Path.GetFileNameWithoutExtension(ruta).Replace("_", " ");
            av.name = "Skin_" + nom;
            av.transform.localPosition = Vector3.zero; av.transform.localRotation = Quaternion.identity;
            // normaliza la altura a 1.75 m y apoya los pies en el suelo (modelos descargados vienen en otras escalas)
            var rs = av.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds; foreach (var r2 in rs) b.Encapsulate(r2.bounds);
                if (b.size.y > 0.01f && Mathf.Abs(b.size.y - 1.75f) > 0.1f) av.transform.localScale *= 1.75f / b.size.y;
                b = rs[0].bounds; foreach (var r2 in rs) b.Encapsulate(r2.bounds);
                av.transform.position += Vector3.up * (jug.transform.position.y - b.min.y);
            }
            foreach (var t2 in av.GetComponentsInChildren<Transform>(true)) t2.gameObject.layer = 2;
            foreach (var c2 in av.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c2);
            av.SetActive(selector.skins.Count == 0);
            selector.skins.Add(av); selector.nombres.Add(nom);
            var ar = av.GetComponentInChildren<Animator>();
            string infoAnim = "sin esqueleto (animación por piezas)";
            if (ar != null)
            {
                var ctrl = CrearControladorPersonaje(ruta, nom, out infoAnim);
                if (ctrl != null) { ar.runtimeAnimatorController = ctrl; ar.applyRootMotion = false; ar.cullingMode = AnimatorCullingMode.CullUpdateTransforms; }
            }
            Log("  personaje " + nom + ": " + rs.Length + " mallas · " + infoAnim);
        }
        if (selector.skins.Count > 0) cp.avatar = selector.skins[0].transform;
        jug.AddComponent<EmotesJugador>();

        // --- Objetos que se pueden sostener: comida/bebidas de la cafetería y libros de la Sala de Pitch
        var mano = jug.AddComponent<ManoJugador>();
        var propsAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Parque/Props/Objetos_Agarrables.glb");
        if (propsAsset != null)
        {
            var props = (GameObject)UnityEngine.Object.Instantiate(propsAsset); props.name = "Objetos_Agarrables (modelos base)";
            props.transform.position = new Vector3(0, -200, 0);
            foreach (var t in props.GetComponentsInChildren<Transform>(true))
                if ((t.name.StartsWith("Comida_") || t.name.StartsWith("Libro_Pitch")) && (t.parent == null || !(t.parent.name.StartsWith("Comida_") || t.parent.name.StartsWith("Libro_Pitch"))))
                    mano.modelos.Add(t.gameObject);
            foreach (var c in props.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            props.SetActive(false);
            Log("Objetos agarrables: " + string.Join(", ", mano.modelos.Select(m => m.name)));
        }
        else Log("AVISO: falta Assets/Parque/Props/Objetos_Agarrables.glb");
        int nLibros = 0;
        foreach (var bk in modelo.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("Pitch_Station_0") && x.name.Contains("_Books") && x.GetComponent<Renderer>() != null).ToList())
        {
            int est = 1; int.TryParse(bk.name.Substring("Pitch_Station_0".Length - 1, 2), out est);
            int idLibro = ((est - 1) % 3 + 3) % 3;
            if (bk.GetComponent<Collider>() == null) bk.gameObject.AddComponent<BoxCollider>();
            var itL = bk.gameObject.GetComponent<Interactuable>() ?? bk.gameObject.AddComponent<Interactuable>();
            itL.tipo = "tomar_libro"; itL.interactId = "libro#" + bk.name; itL.seccion = idLibro.ToString();
            itL.titulo = LibroUI.Titulos[idLibro]; itL.texto = "";
            var agL = bk.gameObject.GetComponent<Agarrable>() ?? bk.gameObject.AddComponent<Agarrable>();
            agL.tipo = "libro"; agL.nombre = LibroUI.Titulos[idLibro]; agL.libroId = idLibro; agL.conservarOriginal = true;
            nLibros++;
        }
        Log("Libros de la Sala de Pitch que se pueden tomar y leer: " + nLibros);
        // halo de los agarrables
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "Parque/Shaders"));
        var shHalo = Shader.Find("Parque/Halo");
        if (shHalo != null)
        {
            AssetDatabase.DeleteAsset("Assets/Parque/Mat_Halo.mat");
            var mh = new Material(shHalo); mh.SetColor("_Color", new Color(1f, 0.82f, 0.35f)); mh.SetFloat("_Grosor", 0.012f); mh.SetFloat("_Alfa", 0.6f);
            AssetDatabase.CreateAsset(mh, "Assets/Parque/Mat_Halo.mat"); mano.matHalo = mh;
        }
        else Log("AVISO: no se encontró el shader Parque/Halo");
        // objetos agarrables modelados en Blender (H_Innovacion-AG_*)
        int nAg = 0;
        foreach (var t in modelo.GetComponentsInChildren<Transform>(true).Where(x => x.name.Contains("-AG_")).ToList())
        {
            string clave = t.name.Substring(t.name.IndexOf("-AG_") + 4);
            ContenidoParque.Agarrables.TryGetValue(clave, out var info);
            var ag = t.gameObject.AddComponent<Agarrable>();
            ag.nombre = info != null ? info[0] : clave.Replace("_", " "); ag.descripcion = info != null ? info[1] : ""; ag.tipo = "objeto"; ag.enMundo = true; ag.reaparecer = 60f;
            var itA = t.gameObject.GetComponent<Interactuable>() ?? t.gameObject.AddComponent<Interactuable>();
            itA.tipo = "agarrar"; itA.interactId = "agarrar#" + clave; itA.titulo = ag.nombre; itA.texto = ag.descripcion;
            if (t.GetComponent<Collider>() == null) t.gameObject.AddComponent<BoxCollider>();
            nAg++;
        }
        Log("Objetos agarrables en el escenario: " + nAg);
        // --- Guías (NPC) de los stands de la feria: detrás de la mesa, mirando hacia la plaza
        int nGuias = 0;
        var plazaU = ContenidoParque.B2U(-60.5f, 0f, 0f);
        var padreGuias = new GameObject("Guias_Feria").transform;
        Physics.SyncTransforms();
        foreach (var gd in ContenidoFeria.Guias)
        {
            porNombre.TryGetValue("G_Feria-Stand_" + gd.stand + "-PantallaLaptop", out var lap);
            if (lap == null) { Log("AVISO: no se encontró la mesa del stand " + gd.stand); continue; }
            var rl = lap.GetComponent<Renderer>(); Vector3 L = rl != null ? rl.bounds.center : lap.position;
            Vector3 d = L - plazaU; d.y = 0; d.Normalize();
            Vector3 p = L + d * 0.9f; p.y = L.y - 0.91f;
            if (Physics.Raycast(new Vector3(p.x, L.y + 1.5f, p.z), Vector3.down, out var hs, 4f) && Mathf.Abs(hs.point.y - p.y) < 0.4f) p.y = hs.point.y;
            string rutaSkin = "Assets/Parque/Avatar/Skins/" + gd.skin + ".glb";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(rutaSkin);
            if (asset == null) { Log("AVISO: falta el personaje " + rutaSkin + " para el guía " + gd.npc); continue; }
            var raizG = new GameObject("Guia_" + gd.stand + "_" + gd.npc); raizG.transform.SetParent(padreGuias);
            raizG.transform.SetPositionAndRotation(p, Quaternion.LookRotation(-d, Vector3.up));
            var av = (GameObject)UnityEngine.Object.Instantiate(asset, raizG.transform); av.name = "Modelo";
            av.transform.localPosition = Vector3.zero; av.transform.localRotation = Quaternion.identity;
            var rs = av.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds; foreach (var r2 in rs) b.Encapsulate(r2.bounds);
                if (b.size.y > 0.01f && Mathf.Abs(b.size.y - 1.72f) > 0.1f) av.transform.localScale *= 1.72f / b.size.y;
                b = rs[0].bounds; foreach (var r2 in rs) b.Encapsulate(r2.bounds);
                av.transform.position += Vector3.up * (p.y - b.min.y);
            }
            foreach (var c2 in av.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c2);
            var cap = raizG.AddComponent<CapsuleCollider>(); cap.center = new Vector3(0, 0.9f, 0); cap.height = 1.8f; cap.radius = 0.3f;
            var ar = av.GetComponentInChildren<Animator>();
            if (ar != null)
            {
                var ctrlG = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Parque/Avatar/Controladores/" + gd.skin + ".controller");
                if (ctrlG != null) ar.runtimeAnimatorController = ctrlG;
                ar.applyRootMotion = false; ar.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            }
            var itG = Agregar(raizG, "guia#" + gd.stand, "npc_stand", "Hablar con " + gd.npc, "", gd.stand);
            var sal = raizG.AddComponent<NPCSaludo>(); sal.radio = 3.2f; sal.textoBoton = "Hablar con " + gd.npc + " · " + gd.titulo;
            var npc = raizG.AddComponent<NPCGuiaStand>(); npc.indice = ContenidoFeria.Indice(gd.stand); npc.animador = ar; npc.cuerpo = raizG.transform;
            nGuias++;
        }
        Log("Guías en los stands de la feria: " + nGuias);
        Log("Personajes disponibles: " + string.Join(", ", selector.nombres));
        var ini = ContenidoParque.Inicio;
        jug.transform.position = ContenidoParque.B2U(ini.x, ini.y, ini.z);
        var dir = ContenidoParque.B2U(ContenidoParque.InicioMira.x, ContenidoParque.InicioMira.y, 0) - jug.transform.position; dir.y = 0;
        jug.transform.rotation = Quaternion.LookRotation(dir);

        // --- Sistemas
        var sis = new GameObject("Sistemas");
        sis.AddComponent<UIParque>(); sis.AddComponent<GestorInteraccion>(); sis.AddComponent<ZonasParque>();
        sis.AddComponent<ChatIdeasIA>(); sis.AddComponent<ChatPodcastIA>(); sis.AddComponent<PitchPractica>();
        sis.AddComponent<SimuladorPitch>(); sis.AddComponent<ActividadesInnovacion>(); sis.AddComponent<MentorIA>();
        sis.AddComponent<Cinematica>(); sis.AddComponent<DiapositivasPantalla>(); sis.AddComponent<LibroUI>(); sis.AddComponent<MenuRapido>();
        var ciclo = sis.AddComponent<CicloDiaNoche>(); ciclo.sol = sol; ciclo.cielo = RenderSettings.skybox;
        ciclo.lucesNocturnas = lucesNoche; ciclo.reflectores = reflectoresLuz;
        Log("Ciclo día/noche: " + lucesNoche.Count + " luces de postes/farolas, " + reflectoresLuz.Count + " reflectores de letreros");

        Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
        EditorSceneManager.SaveScene(escena, RutaEscena);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };

        // Verificación del eje Blender->Unity
        string verif = "";
        if (porNombre.TryGetValue("G_Feria-Stand_IA", out var st))
            verif = " | Stand_IA unity=" + st.position + " esperado=" + ContenidoParque.B2U(-44.94f, 15.56f, 0.045f);

        var r = "Escena lista: modelos " + okModelos + "/" + glbs.Length + ", colisionadores " + col + ", interacciones Blender " + inter +
                " (no encontradas " + faltan + "), puntos de interés " + pts + ", sillas de estación " + sillasEst + ", estáticos " + estaticos + verif;
        Log(r);
        return r;
    }

    static void CrearPantallaVideo(Transform padre)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "I_Pitch-Pantalla_Video"; q.transform.SetParent(padre);
        q.transform.position = ContenidoParque.B2U(-124.98f, -88.2f, 6.51f);   // delante de Pitch_Screen_Main
        q.transform.rotation = Quaternion.Euler(0, 90, 0);
        q.transform.localScale = new Vector3(14.2f, 8.0f, 1f);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetColor("_BaseColor", Color.white);
        AssetDatabase.CreateAsset(mat, "Assets/Parque/Mat_Video.mat");
        q.GetComponent<Renderer>().sharedMaterial = mat;
        var vp = q.AddComponent<UnityEngine.Video.VideoPlayer>(); vp.playOnAwake = false;
        q.AddComponent<PantallaVideo>();
    }

    static void CrearChorrosPileta(Transform padre)
    {
        var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
        { float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f; tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d * d))); }
        tex.Apply(); AssetDatabase.CreateAsset(tex, "Assets/Parque/Gota.asset");
        var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", new Color(0.85f, 0.95f, 1f, 0.75f));
        mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 0);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.renderQueue = 3000;
        AssetDatabase.CreateAsset(mat, "Assets/Parque/Mat_Gotas.mat");
        void Emisor(string n, Vector3 posB, float vel, float tam, float tasa, ParticleSystemShapeType forma, float radio, float angulo, Vector3 rot)
        {
            var go = new GameObject(n); go.transform.SetParent(padre);
            go.transform.position = ContenidoParque.B2U(posB.x, posB.y, posB.z); go.transform.rotation = Quaternion.Euler(rot);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 1.3f; main.startSpeed = vel; main.startSize = tam; main.gravityModifier = 1f;
            main.maxParticles = 260; main.cullingMode = ParticleSystemCullingMode.PauseAndCatchup; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startColor = new Color(0.85f, 0.95f, 1f, 0.8f);
            var em = ps.emission; em.rateOverTime = tasa;
            var sh = ps.shape; sh.shapeType = forma; sh.radius = radio; sh.angle = angulo;
            var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = mat;
            pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false; pr.sortMode = ParticleSystemSortMode.None; pr.maxParticleSize = 0.25f;
            go.AddComponent<ParticulasOptimizadas>();
        }
        Emisor("G_Feria-Pileta_Chorro", new Vector3(-60.5f, 0f, 3.62f), 4.0f, 0.13f, 130, ParticleSystemShapeType.Cone, 0.05f, 16, new Vector3(-90, 0, 0));
        Emisor("G_Feria-Pileta_Cortina1", new Vector3(-60.5f, 0f, 1.74f), 0.7f, 0.10f, 190, ParticleSystemShapeType.Circle, 1.98f, 0, new Vector3(90, 0, 0));
        Emisor("G_Feria-Pileta_Cortina2", new Vector3(-60.5f, 0f, 2.8f), 0.5f, 0.09f, 110, ParticleSystemShapeType.Circle, 1.1f, 0, new Vector3(90, 0, 0));
    }

    static Interactuable Agregar(GameObject go, string id, string tipo, string titulo, string texto, string seccion)
    {
        var it = go.GetComponent<Interactuable>() ?? go.AddComponent<Interactuable>();
        if (it == null) it = go.AddComponent<Interactuable>();
        it.interactId = id; it.tipo = tipo; it.titulo = titulo; it.texto = texto; it.seccion = seccion;
        if (go.GetComponentInChildren<Collider>() == null)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var bc = go.AddComponent<BoxCollider>();
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                bc.center = go.transform.InverseTransformPoint(b.center);
                var s = go.transform.lossyScale;
                bc.size = new Vector3(b.size.x / Mathf.Max(1e-4f, Mathf.Abs(s.x)), b.size.y / Mathf.Max(1e-4f, Mathf.Abs(s.y)), b.size.z / Mathf.Max(1e-4f, Mathf.Abs(s.z)));
            }
            bc.isTrigger = true;
        }
        return it;
    }

    static string Bonito(string n)
    {
        var i = n.LastIndexOf('-'); var s = i >= 0 ? n.Substring(i + 1) : n;
        return s.Replace('_', ' ');
    }

    // ------------------------------------------------------------ capturas
    [MenuItem("Parque/2. Capturas de verificación")]
    public static string Capturas()
    {
        if (EditorSceneManager.GetActiveScene().path != RutaEscena) EditorSceneManager.OpenScene(RutaEscena);
        var carpeta = Path.Combine(Raiz, "Automation", "capturas");
        Directory.CreateDirectory(carpeta);
        var vistas = new List<(string, Vector3, Vector3)>();
        var ini = ContenidoParque.Inicio;
        vistas.Add(("00_inicio", ContenidoParque.B2U(ini.x, ini.y, 1.7f), ContenidoParque.B2U(ContenidoParque.InicioMira.x, ContenidoParque.InicioMira.y, 1.5f)));
        foreach (var z in ContenidoParque.Zonas)
            vistas.Add(("zona_" + z.id, ContenidoParque.B2U(z.tp.x, z.tp.y, 1.7f), ContenidoParque.B2U(z.mira.x, z.mira.y, 1.5f)));
        vistas.Add(("aerea", ContenidoParque.B2U(-20, 60, 120), ContenidoParque.B2U(-60, -20, 0)));
        vistas.Add(("int_cafeteria", ContenidoParque.B2U(4.6f, -13, 2.6f), ContenidoParque.B2U(-3.3f, -16, 1.8f)));
        vistas.Add(("int_procesos", ContenidoParque.B2U(-110, 1.5f, 2.2f), ContenidoParque.B2U(-150, 1.5f, 1.5f)));
        vistas.Add(("int_innovacion", ContenidoParque.B2U(-60.5f, 51.5f, 2.0f), ContenidoParque.B2U(-60.5f, 80, 1.8f)));
        vistas.Add(("int_innov_exhibicion", ContenidoParque.B2U(-73f, 52f, 2.0f), ContenidoParque.B2U(-82f, 66f, 1.2f)));
        vistas.Add(("int_innov_prototipado", ContenidoParque.B2U(-41f, 64.5f, 2.0f), ContenidoParque.B2U(-33f, 80f, 1.2f)));
        vistas.Add(("int_innov_lab", ContenidoParque.B2U(-64f, 72f, 2.0f), ContenidoParque.B2U(-75f, 82f, 1.2f)));
        vistas.Add(("val_tecsup", ContenidoParque.B2U(-40.5f, 33f, 3.0f), ContenidoParque.B2U(-40.5f, 49.7f, 4.2f)));
        vistas.Add(("val_podbot", ContenidoParque.B2U(-56.4f, 76.6f, 1.6f), ContenidoParque.B2U(-57.6f, 73.2f, 1.0f)));
        vistas.Add(("val_ideabot", ContenidoParque.B2U(-104.4f, -5.6f, 1.7f), ContenidoParque.B2U(-107.6f, -4.9f, 1.0f)));
        vistas.Add(("val_pergola", ContenidoParque.B2U(16f, 8f, 2.2f), ContenidoParque.B2U(16f, 22f, 1.5f)));
        vistas.Add(("val_camino", ContenidoParque.B2U(-36f, -2f, 4.5f), ContenidoParque.B2U(0f, -2f, 1f)));
        vistas.Add(("val_prototipado", ContenidoParque.B2U(-40.6f, 64.2f, 2.6f), ContenidoParque.B2U(-33f, 80f, 0.8f)));
        vistas.Add(("val_espera", ContenidoParque.B2U(-62f, 54f, 2.4f), ContenidoParque.B2U(-47f, 63f, 0.5f)));
        vistas.Add(("pitch_estacion", ContenidoParque.B2U(-112.3f, -92.2f, 1.7f), ContenidoParque.B2U(-117.1f, -92.2f, 2.4f)));
        vistas.Add(("pitch_video", ContenidoParque.B2U(-90f, -88.2f, 4f), ContenidoParque.B2U(-125f, -88.2f, 7f)));
        vistas.Add(("feria_pileta", ContenidoParque.B2U(-60.5f, -18f, 2.2f), ContenidoParque.B2U(-60.5f, 0f, 2f)));
        vistas.Add(("procesos_pantalla", ContenidoParque.B2U(-130f, 1.5f, 3f), ContenidoParque.B2U(-152f, 1.5f, 4f)));
        vistas.Add(("int_pitch", ContenidoParque.B2U(-79, -86.5f, 2.0f), ContenidoParque.B2U(-110, -80, 1.5f)));

        var go = new GameObject("CamCaptura"); var cam = go.AddComponent<Camera>(); cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        cam.fieldOfView = 70; cam.nearClipPlane = 0.05f; cam.farClipPlane = 900;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        foreach (var (n, p, m) in vistas)
        {
            go.transform.position = p; go.transform.LookAt(m);
            cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(carpeta, n + ".png"), tex.EncodeToPNG());
        }
        cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(go); rt.Release();
        return vistas.Count + " capturas en Automation/capturas";
    }

    // ------------------------------------------------------------ oclusión
    [MenuItem("Parque/2b. Calcular oclusión (optimización)")]
    public static string Oclusion()
    {
        if (EditorSceneManager.GetActiveScene().path != RutaEscena) EditorSceneManager.OpenScene(RutaEscena);
        StaticOcclusionCulling.smallestOccluder = 2.5f; StaticOcclusionCulling.smallestHole = 0.3f; StaticOcclusionCulling.backfaceThreshold = 100;
        var t = Time.realtimeSinceStartup;
        bool ok = StaticOcclusionCulling.Compute();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "Oclusión " + (ok ? "calculada" : "FALLÓ") + " en " + (Time.realtimeSinceStartup - t).ToString("0") + " s";
    }

    static void OptimizarURP()
    {
        var lista = new List<RenderPipelineAsset> { GraphicsSettings.defaultRenderPipeline };
        for (int i = 0; i < QualitySettings.count; i++) lista.Add(QualitySettings.GetRenderPipelineAssetAt(i));
        foreach (var rp in lista)
            if (rp is UniversalRenderPipelineAsset u)
            {
                u.shadowDistance = 60f; u.shadowCascadeCount = 1; u.msaaSampleCount = 1; u.supportsHDR = false;
                EditorUtility.SetDirty(u);
            }
        AssetDatabase.SaveAssets();
    }

    // ---------------------------------------------------------------- build
    [MenuItem("Parque/3. Build WebGL (itch.io)")]
    public static string Build()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            return "FALTA el módulo WebGL: Unity Hub > Installs > 6000.6.2f1 > Add modules > Web Build Support";
        if (!File.Exists(Path.Combine(Raiz, RutaEscena))) Setup();
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        PlayerSettings.companyName = "TECSUP Arequipa";
        PlayerSettings.productName = ContenidoParque.NombreParque;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;   // itch.io no envía cabeceras gzip
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.defaultWebScreenWidth = 1280; PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.runInBackground = true;
        OptimizarURP();
        Directory.CreateDirectory(CarpetaBuild);
        var rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { RutaEscena }, locationPathName = CarpetaBuild, target = BuildTarget.WebGL, options = BuildOptions.None
        });
        var s = rep.summary;
        var r = "Build " + s.result + " en " + CarpetaBuild + " | " + (s.totalSize / 1048576f).ToString("0.0") + " MB | " + s.totalTime + " | errores " + s.totalErrors;
        Log(r);
        return r;
    }

    // Clip de una sola pose: el instante t de otro clip (para «sostener» a partir de la animación de comer)
    static AnimationClip PoseDe(AnimationClip src, float t, string nombre, string carpeta)
    {
        var c = new AnimationClip { name = nombre };
        foreach (var bd in AnimationUtility.GetCurveBindings(src))
        {
            float v = AnimationUtility.GetEditorCurve(src, bd).Evaluate(t);
            AnimationUtility.SetEditorCurve(c, bd, new AnimationCurve(new Keyframe(0, v), new Keyframe(0.5f, v)));
        }
        var st = AnimationUtility.GetAnimationClipSettings(c); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(c, st);
        string r = carpeta + "/" + nombre + "_pose.anim"; AssetDatabase.DeleteAsset(r); AssetDatabase.CreateAsset(c, r);
        return c;
    }

    static bool EsAgarrable(string n) => n.Contains("-AG_") || (n.StartsWith("Pitch_Station_0") && n.Contains("_Books"));

    // Clip de salto con piernas: toma la pose de las piernas de «Sit» (muslos al frente, rodillas dobladas) y la mezcla
    // con la pose de reposo a lo largo del salto (impulso → piernas recogidas en el aire → aterrizaje).
    static string SaltoConPiernas(AnimationClip salto, AnimationClip sentado, AnimationClip quieto, string rutaModelo)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(rutaModelo);
        if (asset == null || salto == null) return "sin datos";
        var go = (GameObject)UnityEngine.Object.Instantiate(asset);
        try
        {
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var an = go.GetComponentInChildren<Animator>(); var baseT = an != null ? an.transform : go.transform;
            if (quieto != null) quieto.SampleAnimation(baseT.gameObject, 0f);
            Vector3 fwd = go.transform.forward, right = go.transform.right;
            Transform Hueso(string n) => baseT.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n);
            // gira un hueso alrededor del eje lateral del personaje (bisagra de cadera y rodilla)
            Quaternion Girar(Transform t, float g) => Quaternion.Inverse(t.parent.rotation) * (Quaternion.AngleAxis(g, right) * t.rotation);
            int Signo(Transform t, Transform hijo, bool adelante)
            {
                var o = t.localRotation;
                t.localRotation = Girar(t, 30); float d1 = Vector3.Dot(hijo.position - t.position, fwd);
                t.localRotation = o; t.localRotation = Girar(t, -30); float d2 = Vector3.Dot(hijo.position - t.position, fwd);
                t.localRotation = o;
                return (d1 > d2) == adelante ? 1 : -1;
            }
            float L = salto.length > 0.2f ? salto.length : 0.8f;
            float[] tt = { 0f, 0.12f, 0.32f, 0.58f, 0.82f, 1f }; float[] ww = { 0.15f, 0.35f, 1f, 0.95f, 0.35f, 0.1f };
            int hechas = 0; string[] ps = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
            foreach (var lado in new[] { "L", "R" })
            {
                var muslo = Hueso("UpperLeg." + lado); var pierna = Hueso("LowerLeg." + lado); var pie = Hueso("Foot." + lado);
                if (muslo == null || pierna == null || pie == null) continue;
                Quaternion m0 = muslo.localRotation, p0 = pierna.localRotation, f0 = pie.localRotation;
                int s1 = Signo(muslo, pierna, true), s2 = Signo(pierna, pie, false);
                float ladoK = lado == "L" ? 1f : 0.85f;   // una pierna un poco más recogida que la otra (más natural)
                var curvas = new Dictionary<Transform, AnimationCurve[]>();
                foreach (var h in new[] { muslo, pierna, pie }) curvas[h] = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                for (int k = 0; k < tt.Length; k++)
                {
                    muslo.localRotation = m0; pierna.localRotation = p0; pie.localRotation = f0;
                    muslo.localRotation = Girar(muslo, s1 * 62f * ww[k] * ladoK);
                    pierna.localRotation = Girar(pierna, s2 * 95f * ww[k] * ladoK);
                    pie.localRotation = Girar(pie, -s2 * 25f * ww[k]);
                    foreach (var h in new[] { muslo, pierna, pie })
                    { var q = h.localRotation; var c = curvas[h]; c[0].AddKey(tt[k] * L, q.x); c[1].AddKey(tt[k] * L, q.y); c[2].AddKey(tt[k] * L, q.z); c[3].AddKey(tt[k] * L, q.w); }
                }
                muslo.localRotation = m0; pierna.localRotation = p0; pie.localRotation = f0;
                foreach (var kv in curvas)
                {
                    string ruta = AnimationUtility.CalculateTransformPath(kv.Key, baseT);
                    foreach (var b in AnimationUtility.GetCurveBindings(salto))
                        if (b.type == typeof(Transform) && b.path == ruta && (b.propertyName.Contains("Rotation") || b.propertyName.Contains("Euler")))
                            AnimationUtility.SetEditorCurve(salto, b, null);
                    for (int c = 0; c < 4; c++) AnimationUtility.SetEditorCurve(salto, EditorCurveBinding.FloatCurve(ruta, typeof(Transform), ps[c]), kv.Value[c]);
                }
                hechas++;
            }
            salto.EnsureQuaternionContinuity();
            EditorUtility.SetDirty(salto);
            return "piernas recogidas en " + hechas + " lados";
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    // Controlador Animator para personajes con esqueleto (Quaternius, Kenney, Mixamo...):
    // estados Quieto / Caminar / Correr / Sentado según los parámetros Vel (m/s) y Sentado.
    static RuntimeAnimatorController CrearControladorPersonaje(string rutaModelo, string nombre, out string info)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(rutaModelo).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToList();
        AnimationClip Buscar(params string[] claves)
        {
            foreach (var k in claves) { var c = clips.FirstOrDefault(x => x.name.Equals(k, StringComparison.OrdinalIgnoreCase)); if (c != null) return c; }
            foreach (var k in claves) { var c = clips.FirstOrDefault(x => x.name.ToLowerInvariant().Contains(k.ToLowerInvariant())); if (c != null) return c; }
            return null;
        }
        // animaciones del Universal Animation Library (Quaternius, adaptadas al esqueleto de los personajes) si están; si no, las originales
        var cQuieto = Buscar("UAL_Idle", "Idle_Neutral", "Idle"); var cCaminar = Buscar("UAL_Jog", "Walk"); var cCorrer = Buscar("UAL_Run", "Run"); var cSentado = Buscar("UAL_Sit", "Sit", "Sitting");
        info = "animaciones: " + clips.Count + " (quieto " + (cQuieto ? cQuieto.name : "-") + ", caminar " + (cCaminar ? cCaminar.name : "-") + ", correr " + (cCorrer ? cCorrer.name : "-") + ", sentado " + (cSentado ? cSentado.name : "-") + ")";
        if (cQuieto == null && cCaminar == null) return null;
        string carpeta = "Assets/Parque/Avatar/Controladores";
        if (!AssetDatabase.IsValidFolder(carpeta)) AssetDatabase.CreateFolder("Assets/Parque/Avatar", "Controladores");
        AnimationClip Copia(AnimationClip c, string sufijo, bool bucle = true)
        {
            if (c == null) return null;
            string r = carpeta + "/" + nombre.Replace(" ", "_") + "_" + sufijo + ".anim";
            AssetDatabase.DeleteAsset(r);
            var n = UnityEngine.Object.Instantiate(c); n.name = nombre + " " + sufijo;
            var s = AnimationUtility.GetAnimationClipSettings(n); s.loopTime = bucle; AnimationUtility.SetAnimationClipSettings(n, s);
            AssetDatabase.CreateAsset(n, r); return n;
        }
        var aQ = Copia(cQuieto ?? cCaminar, "Quieto"); var aC = Copia(cCaminar ?? cQuieto, "Caminar");
        var aR = Copia(cCorrer ?? cCaminar ?? cQuieto, "Correr"); var aS = Copia(cSentado ?? cQuieto, "Sentado");
        string rc = carpeta + "/" + nombre.Replace(" ", "_") + ".controller";
        AssetDatabase.DeleteAsset(rc);
        var ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(rc);
        ctrl.AddParameter("Vel", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Sentado", AnimatorControllerParameterType.Bool);
        var sm = ctrl.layers[0].stateMachine;
        var sQ = sm.AddState("Quieto"); sQ.motion = aQ;
        var sC = sm.AddState("Caminar"); sC.motion = aC;
        var sR = sm.AddState("Correr"); sR.motion = aR;
        var sS = sm.AddState("Sentado"); sS.motion = aS;
        sm.defaultState = sQ;
        void T(UnityEditor.Animations.AnimatorState a, UnityEditor.Animations.AnimatorState b, string p, UnityEditor.Animations.AnimatorConditionMode m, float v)
        {
            var t = a.AddTransition(b); t.hasExitTime = false; t.duration = 0.18f; t.AddCondition(m, v, p);
        }
        T(sQ, sC, "Vel", UnityEditor.Animations.AnimatorConditionMode.Greater, 0.4f);
        T(sC, sQ, "Vel", UnityEditor.Animations.AnimatorConditionMode.Less, 0.3f);
        T(sC, sR, "Vel", UnityEditor.Animations.AnimatorConditionMode.Greater, 6.0f);
        T(sR, sC, "Vel", UnityEditor.Animations.AnimatorConditionMode.Less, 5.5f);
        // a «Sentado» desde cualquier estado (también si estaba saltando o haciendo un gesto)
        var tsAny = sm.AddAnyStateTransition(sS); tsAny.hasExitTime = false; tsAny.duration = 0.15f; tsAny.canTransitionToSelf = false;
        tsAny.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Sentado");
        T(sS, sQ, "Sentado", UnityEditor.Animations.AnimatorConditionMode.IfNot, 0);

        // --- Salto y gestos (emotes) en la capa base
        var cSalto = Buscar("UAL_Jump", "Jump"); var cSaludo = Buscar("Wave"); var cBaile = Buscar("UAL_Dance", "Dance"); var cAplauso = Buscar("Clap"); var cGesto = Buscar("UAL_Talk", "Interact");
        bool ual = cSalto != null && cSalto.name.StartsWith("UAL_");
        var cSostener = Buscar("UAL_HoldR", "UAL_Hold", "Hold"); var cComer = Buscar("UAL_EatR", "UAL_Eat", "Eat"); var cTomar = Buscar("UAL_PickUp"); var cLanzar = Buscar("UAL_Throw");
        ctrl.AddParameter("Aire", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Emote", AnimatorControllerParameterType.Int);
        ctrl.AddParameter("Sosteniendo", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Comer", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Tomar", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Lanzar", AnimatorControllerParameterType.Trigger);
        if (cSalto != null)
        {
            var aJ = Copia(cSalto, "Saltar", ual); if (!ual) info += " · salto: " + SaltoConPiernas(aJ, cSentado, cQuieto, rutaModelo);
            var sJ = sm.AddState("Saltar"); sJ.motion = aJ;
            var tj = sm.AddAnyStateTransition(sJ); tj.hasExitTime = false; tj.duration = 0.1f; tj.canTransitionToSelf = false;
            tj.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Aire");
            tj.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Sentado");
            T(sJ, sQ, "Aire", UnityEditor.Animations.AnimatorConditionMode.IfNot, 0);
        }
        var emotes = new[] { ("Saludar", cSaludo, 1), ("Bailar", cBaile, 2), ("Aplaudir", cAplauso, 3), ("Hablar", cGesto, 4),
                             ("Punetazo", Buscar("UAL_Punch_Jab"), 5), ("Gancho", Buscar("UAL_Punch_Cross"), 6), ("Espadazo", Buscar("UAL_Sword"), 7),
                             ("Hechizo", Buscar("UAL_Spell"), 8), ("Voltereta", Buscar("UAL_Roll"), 9), ("Desmayo", Buscar("UAL_Death"), 10),
                             ("Asentir", Buscar("UAL_Yes"), 11), ("Negar", Buscar("UAL_No"), 12), ("BrazosCruzados", Buscar("UAL_FoldArms"), 13),
                             ("Telefono", Buscar("UAL_Phone"), 14), ("Zombi", Buscar("UAL_Zombie"), 15), ("ComboEspada", Buscar("UAL_SwordCombo"), 16) };
        // lanzar un objeto: cuerpo completo
        if (cLanzar != null)
        {
            var sL = sm.AddState("Lanzar"); sL.motion = Copia(cLanzar, "Lanzar", false);
            var tl = sm.AddAnyStateTransition(sL); tl.hasExitTime = false; tl.duration = 0.08f; tl.canTransitionToSelf = false;
            tl.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Lanzar");
            tl.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Sentado");
            var tl2 = sL.AddTransition(sQ); tl2.hasExitTime = true; tl2.exitTime = 0.9f; tl2.duration = 0.2f;
        }
        int nEm = 0;
        foreach (var (en, ec, ei) in emotes)
        {
            if (ec == null) continue; nEm++;
            var se = sm.AddState(en); se.motion = Copia(ec, en, ei <= 4 || (ei >= 11 && ei <= 15));
            var te = sm.AddAnyStateTransition(se); te.hasExitTime = false; te.duration = 0.2f; te.canTransitionToSelf = false;
            te.AddCondition(UnityEditor.Animations.AnimatorConditionMode.Equals, ei, "Emote");
            T(se, sQ, "Emote", UnityEditor.Animations.AnimatorConditionMode.NotEqual, ei);
        }

        // --- Capa "Brazo": sostener un objeto y llevarlo a la boca (solo el brazo derecho, encima de caminar/correr)
        if (cSostener != null)
        {
            var mask = new AvatarMask(); mask.name = nombre + " Brazo";
            var raizModelo = AssetDatabase.LoadAssetAtPath<GameObject>(rutaModelo);
            var anRaiz = raizModelo != null ? raizModelo.GetComponentInChildren<Animator>(true) : null;
            var baseT = anRaiz != null ? anRaiz.transform : raizModelo != null ? raizModelo.transform : null;
            var rutas = new List<string>();
            if (baseT != null)
                foreach (var t in baseT.GetComponentsInChildren<Transform>(true))
                {
                    bool brazo = false;
                    for (var p = t; p != null && p != baseT; p = p.parent)
                        if (p.name.StartsWith("Shoulder.R") || p.name.StartsWith("ShoulderR") || p.name.StartsWith("Shoulder_R")) { brazo = true; break; }
                    if (brazo) rutas.Add(AnimationUtility.CalculateTransformPath(t, baseT));
                }
            mask.transformCount = rutas.Count;
            for (int i = 0; i < rutas.Count; i++) { mask.SetTransformPath(i, rutas[i]); mask.SetTransformActive(i, true); }
            string rm = carpeta + "/" + nombre.Replace(" ", "_") + "_Brazo.mask";
            AssetDatabase.DeleteAsset(rm); AssetDatabase.CreateAsset(mask, rm);
            ctrl.AddLayer("Brazo");
            var capas = ctrl.layers; var capa = capas[capas.Length - 1];
            capa.avatarMask = mask; capa.defaultWeight = 0f; capa.blendingMode = UnityEditor.Animations.AnimatorLayerBlendingMode.Override;
            var smB = capa.stateMachine;
            var bV = smB.AddState("Vacio"); bV.writeDefaultValues = false;
            var aSost = Copia(cSostener, "Sostener", true);
            if (cComer != null && cComer.name == "UAL_EatR") aSost = PoseDe(cComer, 0.21f, nombre.Replace(" ", "_") + "_Sostener", carpeta);   // mano frente al pecho
            var bS = smB.AddState("Sostener"); bS.motion = aSost; bS.writeDefaultValues = false;
            smB.defaultState = bV;
            var t1 = bV.AddTransition(bS); t1.hasExitTime = false; t1.duration = 0.2f; t1.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Sosteniendo");
            var t2 = bS.AddTransition(bV); t2.hasExitTime = false; t2.duration = 0.25f; t2.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Sosteniendo");
            if (cTomar != null)
            {
                var bT = smB.AddState("Tomar"); bT.motion = Copia(cTomar, "Tomar", false); bT.writeDefaultValues = false;
                foreach (var desde in new[] { bV, bS }) { var tt = desde.AddTransition(bT); tt.hasExitTime = false; tt.duration = 0.08f; tt.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Tomar"); }
                var tt2 = bT.AddTransition(bS); tt2.hasExitTime = true; tt2.exitTime = 0.85f; tt2.duration = 0.15f;
            }
            if (cComer != null)
            {
                var bC = smB.AddState("Comer"); bC.motion = Copia(cComer, "Comer", false); bC.writeDefaultValues = false;
                var t3 = bS.AddTransition(bC); t3.hasExitTime = false; t3.duration = 0.12f; t3.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Comer");
                var t4 = bC.AddTransition(bS); t4.hasExitTime = true; t4.exitTime = 0.95f; t4.duration = 0.15f;
                var t5 = bC.AddTransition(bV); t5.hasExitTime = false; t5.duration = 0.2f; t5.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Sosteniendo");
            }
            ctrl.layers = capas;
            info += " · brazo " + rutas.Count + " huesos";
        }
        info += " · salto " + (cSalto ? "sí" : "-") + " · gestos " + nEm;
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    // Cielo panorámico de Arequipa (Misti, Chachani y Pichu Pichu en el horizonte), generado en Assets/Parque/Cielo
    static Material CrearCielo()
    {
        const string ruta = "Assets/Parque/Cielo/Cielo_Arequipa.png";
        var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp != null)
        {
            imp.textureShape = TextureImporterShape.Texture2D; imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Repeat;
            imp.maxTextureSize = 4096; imp.textureCompression = TextureImporterCompression.Compressed; imp.sRGBTexture = true;
            imp.SaveAndReimport();
        }
        const string rutaN = "Assets/Parque/Cielo/Cielo_Noche.png";
        var impN = AssetImporter.GetAtPath(rutaN) as TextureImporter;
        if (impN != null)
        {
            impN.mipmapEnabled = false; impN.wrapMode = TextureWrapMode.Repeat; impN.maxTextureSize = 4096;
            impN.textureCompression = TextureImporterCompression.Compressed; impN.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        var texN = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaN);
        var shDN = Shader.Find("Parque/CieloDiaNoche");
        Material m;
        if (tex != null && shDN != null)
        {
            m = new Material(shDN); m.SetTexture("_TexDia", tex); if (texN != null) m.SetTexture("_TexNoche", texN);
            m.SetFloat("_Mezcla", 0f); m.SetFloat("_Exposicion", 1.05f);
        }
        else if (tex != null)
        {
            m = new Material(Shader.Find("Skybox/Panoramic"));
            m.SetTexture("_MainTex", tex); m.SetFloat("_Exposure", 1.05f); m.SetFloat("_Mapping", 1f); m.SetFloat("_ImageType", 0f);
        }
        else
        {
            m = new Material(Shader.Find("Skybox/Procedural"));
            m.SetFloat("_AtmosphereThickness", 0.9f); m.SetFloat("_Exposure", 1.2f);
        }
        AssetDatabase.DeleteAsset("Assets/Parque/Cielo.mat");
        AssetDatabase.CreateAsset(m, "Assets/Parque/Cielo.mat");
        return m;
    }

    // Corrección de color global (URP Volume): ACES, contraste, saturación, bloom suave y viñeta ligera
    static void CrearPostProceso()
    {
        const string ruta = "Assets/Parque/PostProceso.asset";
        AssetDatabase.DeleteAsset(ruta);
        var perfil = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
        var tm = perfil.Add<UnityEngine.Rendering.Universal.Tonemapping>(true); tm.mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.ACES);
        var ca = perfil.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
        ca.postExposure.Override(0.35f); ca.contrast.Override(14f); ca.saturation.Override(18f);
        var wb = perfil.Add<UnityEngine.Rendering.Universal.WhiteBalance>(true); wb.temperature.Override(6f); wb.tint.Override(2f);
        var bl = perfil.Add<UnityEngine.Rendering.Universal.Bloom>(true); bl.intensity.Override(0.35f); bl.threshold.Override(1.05f); bl.scatter.Override(0.6f);
        var vg = perfil.Add<UnityEngine.Rendering.Universal.Vignette>(true); vg.intensity.Override(0.18f); vg.smoothness.Override(0.45f);
        var sm = perfil.Add<UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights>(true);
        sm.shadows.Override(new Vector4(0.97f, 0.99f, 1.06f, 0f)); sm.highlights.Override(new Vector4(1.04f, 1.01f, 0.96f, 0f));
        AssetDatabase.CreateAsset(perfil, ruta);
        foreach (var c in perfil.components) AssetDatabase.AddObjectToAsset(c, perfil);
        AssetDatabase.SaveAssets();
        var go = new GameObject("PostProceso_Global");
        var vol = go.AddComponent<UnityEngine.Rendering.Volume>(); vol.isGlobal = true; vol.priority = 1; vol.sharedProfile = perfil;
    }
}
