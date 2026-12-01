// Puente de automatización: permite que Claude controle este proyecto Unity
// escribiendo órdenes en <proyecto>/Automation/comando.txt (una por línea).
// Resultados en Automation/log.txt. Ensamblado independiente: sigue funcionando
// aunque el resto de scripts tenga errores de compilación (y los reporta).
//
// Órdenes: info | refresh | setup | capturas | build | play | stop | ping
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

[InitializeOnLoad]
public static class ParqueAutomatizador
{
    static readonly string Raiz = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Automation"));
    static string ArchivoComando => Path.Combine(Raiz, "comando.txt");
    static string ArchivoLog => Path.Combine(Raiz, "log.txt");
    static string ArchivoEstado => Path.Combine(Raiz, "estado.txt");
    static double proximo, proximoEstado;
    static int erroresCompilacion;

    static ParqueAutomatizador()
    {
        Directory.CreateDirectory(Raiz);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        CompilationPipeline.assemblyCompilationFinished -= AlCompilar;
        CompilationPipeline.assemblyCompilationFinished += AlCompilar;
        CompilationPipeline.compilationStarted -= AlIniciarCompilacion;
        CompilationPipeline.compilationStarted += AlIniciarCompilacion;
        Application.logMessageReceived -= AlLog;
        Application.logMessageReceived += AlLog;
        Log("Automatizador cargado (" + Application.unityVersion + ")");
    }

    public static void Log(string msg)
    {
        try { File.AppendAllText(ArchivoLog, DateTime.Now.ToString("HH:mm:ss") + "  " + msg + Environment.NewLine); }
        catch { }
    }

    static void AlIniciarCompilacion(object o) { erroresCompilacion = 0; Log("Compilando scripts..."); }

    static void AlCompilar(string asm, CompilerMessage[] msgs)
    {
        var errs = msgs.Where(m => m.type == CompilerMessageType.Error).ToArray();
        erroresCompilacion += errs.Length;
        Log("Compilado " + Path.GetFileName(asm) + ": " + errs.Length + " errores");
        foreach (var e in errs.Take(40)) Log("  ERROR " + e.file + "(" + e.line + "): " + e.message);
    }

    static void AlLog(string cond, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            if (cond.Contains("Automation")) return;
            Log("[" + type + "] " + cond + (type == LogType.Exception ? "\n" + stack : ""));
        }
    }

    static void Tick()
    {
        double t = EditorApplication.timeSinceStartup;
        if (t > proximoEstado)
        {
            proximoEstado = t + 10;
            try
            {
                File.WriteAllText(ArchivoEstado, DateTime.Now.ToString("s") + " vivo | compilando=" + EditorApplication.isCompiling +
                    " | jugando=" + EditorApplication.isPlaying + " | target=" + EditorUserBuildSettings.activeBuildTarget);
            }
            catch { }
        }
        if (t < proximo) return;
        proximo = t + 1.0;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!File.Exists(ArchivoComando)) return;
        string[] lineas;
        try { lineas = File.ReadAllLines(ArchivoComando); File.Delete(ArchivoComando); }
        catch { return; }
        foreach (var l in lineas)
        {
            var cmd = l.Trim();
            if (cmd.Length == 0) continue;
            Log(">> " + cmd);
            try { Ejecutar(cmd); }
            catch (Exception ex) { Log("FALLO " + cmd + ": " + ex); }
        }
    }

    static void Ejecutar(string cmd)
    {
        switch (cmd.Split(' ')[0].ToLowerInvariant())
        {
            case "ping": Log("pong"); break;
            case "refresh": AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate); Log("Refresh hecho"); break;
            case "info":
                Log("Unity " + Application.unityVersion + " | target " + EditorUserBuildSettings.activeBuildTarget +
                    " | WebGL instalado=" + BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL) +
                    " | escena " + UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path);
                break;
            case "play": EditorApplication.isPlaying = true; break;
            case "stop": EditorApplication.isPlaying = false; break;
            default: Invocar(cmd); break;
        }
    }

    // Llama a ParqueConstructor.<Orden>() del ensamblado de editor del proyecto
    static void Invocar(string cmd)
    {
        var partes = cmd.Split(new[] { ' ' }, 2);
        var tipo = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("ParqueConstructor")).FirstOrDefault(x => x != null);
        if (tipo == null) { Log("ParqueConstructor no está compilado todavía"); return; }
        var nombre = char.ToUpperInvariant(partes[0][0]) + partes[0].Substring(1).ToLowerInvariant();
        var m = tipo.GetMethod(nombre, BindingFlags.Public | BindingFlags.Static);
        if (m == null) { Log("Orden desconocida: " + partes[0]); return; }
        var r = m.GetParameters().Length == 1 ? m.Invoke(null, new object[] { partes.Length > 1 ? partes[1] : "" }) : m.Invoke(null, null);
        Log("OK " + nombre + (r != null ? " -> " + r : ""));
    }
}
