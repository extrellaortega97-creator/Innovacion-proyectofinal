using System;
using System.Collections.Generic;
using UnityEngine;

// Guardado local (en WebGL se guarda en el navegador / IndexedDB)
public static class Persistencia
{
    public static HashSet<string> ZonasVisitadas()
    {
        var s = PlayerPrefs.GetString("zonas", "");
        return new HashSet<string>(s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
    }
    public static bool MarcarZona(string id)
    {
        var z = ZonasVisitadas();
        if (!z.Add(id)) return false;
        PlayerPrefs.SetString("zonas", string.Join(",", z));
        PlayerPrefs.Save();
        return true;
    }
    public static List<string> Logros()
    {
        var s = PlayerPrefs.GetString("logros", "");
        return new List<string>(s.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));
    }
    public static void MarcarLogro(string n)
    {
        var l = Logros(); if (l.Contains(n)) return;
        l.Add(n); PlayerPrefs.SetString("logros", string.Join("|", l)); PlayerPrefs.Save();
        if (UIParque.I != null) UIParque.I.Toast("Logro desbloqueado: " + n);
    }
    public static int Entero(string k) => PlayerPrefs.GetInt(k, 0);
    public static void SumarEntero(string k, int d = 1) { PlayerPrefs.SetInt(k, PlayerPrefs.GetInt(k, 0) + d); PlayerPrefs.Save(); }
    public static float Flotante(string k, float def) => PlayerPrefs.GetFloat(k, def);
    public static void Guardar(string k, float v) { PlayerPrefs.SetFloat(k, v); PlayerPrefs.Save(); }

    [Serializable] public class Idea { public string proyecto, idea, fecha; }
    [Serializable] class ListaIdeas { public List<Idea> ideas = new List<Idea>(); }

    public static List<Idea> Ideas()
    {
        var j = PlayerPrefs.GetString("ideas", "");
        if (string.IsNullOrEmpty(j)) return new List<Idea>();
        try { return JsonUtility.FromJson<ListaIdeas>(j).ideas; } catch { return new List<Idea>(); }
    }
    public static int AgregarIdea(string proyecto, string idea)
    {
        var l = new ListaIdeas { ideas = Ideas() };
        l.ideas.Add(new Idea { proyecto = proyecto, idea = idea, fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm") });
        PlayerPrefs.SetString("ideas", JsonUtility.ToJson(l));
        PlayerPrefs.Save();
        return l.ideas.Count;
    }
}

