// Contenido y rúbrica del simulador de pitch (Sala de Pitch y Proyectos).
// Los casos, bloques y objeciones viven en Assets/Resources/Content/pitch_casos.json
// (editable sin programar). La rúbrica y los textos de feedback están aquí.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Parque.Pitch
{
    [Serializable] public class Evidencia { public string id, titulo, texto; }
    [Serializable] public class Version { public string id, calidad, texto, puntos, nota; }
    [Serializable] public class Bloque { public string id, titulo, pista; public int tiempo; public Version[] versiones; }
    [Serializable] public class Respuesta { public string id, texto, evidencia, puntos; public bool debil; }
    [Serializable] public class Repregunta { public string texto; public int tiempo; public Respuesta[] respuestas; }
    [Serializable] public class Objecion { public string id, nivel, texto, penal; public int tiempo; public Respuesta[] respuestas; public Repregunta repregunta; }
    [Serializable] public class Caso
    {
        public string id, titulo, resumen, cliente; public bool ficticio;
        public Evidencia[] evidencias; public string[] ordenIdeal, ordenAlt; public Bloque[] bloques; public Objecion[] objeciones;
        public Evidencia Ev(string eid) { foreach (var e in evidencias) if (e.id == eid) return e; return null; }
        public Bloque Bl(string bid) { foreach (var b in bloques) if (b.id == bid) return b; return null; }
    }
    [Serializable] public class ArchivoCasos { public int version; public Caso[] casos; }

    public class Criterio
    {
        public string id, nombre, dimension; public float peso; public string fortaleza, accion, recurso;
        public Criterio(string id, string n, string d, float p, string f, string a, string r) { this.id = id; nombre = n; dimension = d; peso = p; fortaleza = f; accion = a; recurso = r; }
    }

    public enum Jurado { Amable, Exigente, Esceptico }

    public static class ContenidoPitch
    {
        static ArchivoCasos cache;
        public static Caso[] Casos
        {
            get
            {
                if (cache == null)
                {
                    var ta = Resources.Load<TextAsset>("Content/pitch_casos");
                    cache = ta != null ? JsonUtility.FromJson<ArchivoCasos>(ta.text) : new ArchivoCasos { casos = new Caso[0] };
                    if (ta == null) Debug.LogError("[Pitch] Falta Resources/Content/pitch_casos.json");
                }
                return cache.casos;
            }
        }

        // 8 criterios agrupados en Claridad (35), Coherencia (35) y Persuasión (30)
        public static readonly Criterio[] Criterios =
        {
            new Criterio("C1","Problema y cliente","Claridad",15,"Nombraste a tu cliente y lo que pierde.","Di quién sufre el problema y cuánto le cuesta, con un dato de tu carpeta.","Revisa la carta de Validación antes de presentar."),
            new Criterio("C2","Solución y propuesta de valor","Claridad",12,"Explicaste qué hace tu solución y su beneficio.","Explica qué hace la solución en una frase y qué gana el cliente, sin jerga.","Practica decir tu solución en menos de 20 palabras."),
            new Criterio("C3","Estructura y tiempo","Claridad",8,"Ordenaste bien el pitch y terminaste a tiempo.","Sigue el orden gancho, problema, solución, mercado, modelo, equipo, pedido, y vigila el reloj.","Repite el armado de bloques hasta hacerlo sin errores."),
            new Criterio("C4","Mercado y modelo de negocio","Coherencia",12,"Tu mercado y tu modelo de negocio son coherentes.","Usa la cifra de mercado de tu carpeta y di quién paga y cuánto.","Calcula tu mercado inicial, no el del país entero."),
            new Criterio("C5","Evidencia y validación","Coherencia",13,"Respaldaste lo que afirmaste con datos.","Muestra la carta de evidencia que corresponde a cada afirmación; no inventes datos.","Antes de responder, busca la carta que prueba lo que dices."),
            new Criterio("C6","Equipo y pedido","Coherencia",10,"Mostraste por qué tu equipo puede hacerlo y pediste algo concreto.","Di qué sabe hacer tu equipo y pide un monto exacto con su uso.","Escribe tu pedido con monto, uso y plazo."),
            new Criterio("C7","Manejo de preguntas","Persuasión",18,"Respondiste las objeciones de frente y con evidencia.","Ante cada objeción, responde en una frase y muestra la carta que lo prueba.","Practica con el jurado exigente y escéptico."),
            new Criterio("C8","Gancho y cierre","Persuasión",12,"Abriste con un dato y cerraste con un pedido claro.","Abre con un dato o una historia de tu cliente, no con un saludo.","Escribe 3 ganchos distintos y quédate con el que tenga un número."),
        };

        public static readonly float[] UmbralesNivel = { 0.40f, 0.60f, 0.85f };
        public static readonly string[] NombresNivel = { "Inicial", "En proceso", "Logrado", "Destacado" };

        public class Banda { public string nombre; public int minimo; public Color color; public Banda(string n, int m, Color c) { nombre = n; minimo = m; color = c; } }
        public static readonly Banda[] Bandas =
        {
            new Banda("Listo para presentar", 85, new Color(0.18f, 0.49f, 0.20f)),
            new Banda("Buen avance", 70, new Color(0.08f, 0.40f, 0.75f)),
            new Banda("Necesita trabajo", 50, new Color(0.98f, 0.66f, 0.15f)),
            new Banda("Vuelve a preparar", 0, new Color(0.78f, 0.16f, 0.16f)),
        };

        public static Banda BandaDe(float p) { foreach (var b in Bandas) if (p >= b.minimo) return b; return Bandas[Bandas.Length - 1]; }
        public static int Nivel(float r) { int n = 1; foreach (var u in UmbralesNivel) if (r >= u) n++; return n; }

        public static Dictionary<string, int> Puntos(string s)
        {
            var d = new Dictionary<string, int>();
            if (string.IsNullOrEmpty(s)) return d;
            foreach (var par in s.Split(','))
            {
                var kv = par.Split(':'); if (kv.Length != 2) continue;
                if (int.TryParse(kv[1].Trim(), out var v)) d[kv[0].Trim()] = v;
            }
            return d;
        }

        public static string NombreJurado(Jurado j) => j == Jurado.Amable ? "Amable" : j == Jurado.Exigente ? "Exigente" : "Escéptico";
        public static float TiempoPitch(Jurado j) => j == Jurado.Amable ? 210 : j == Jurado.Exigente ? 180 : 150;
        public static int NumObjeciones(Jurado j) => j == Jurado.Amable ? 2 : j == Jurado.Exigente ? 3 : 4;
        public static int NivelNum(string n) => n == "amable" ? 0 : n == "exigente" ? 1 : 2;
    }
}
