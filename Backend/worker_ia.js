// Cloudflare Worker para los chatbots del Parque Tecnológico Virtual (plantilla lista para desplegar).
// Rutas:
//   POST /chat   {bot, mensaje, contexto}  -> {respuesta}   (modelo de lenguaje de Workers AI, plan gratuito)
//   POST /ideas  {proyecto, idea, fecha}   -> {ok}          (guarda en la base D1 "parque")
//   GET  /ideas                            -> [ultimas 50 ideas]
// wrangler.toml necesita:  [ai] binding = "AI"   y   [[d1_databases]] binding = "DB", database_name = "parque"
// Tabla D1:  CREATE TABLE ideas (id INTEGER PRIMARY KEY AUTOINCREMENT, proyecto TEXT, idea TEXT, fecha TEXT);

const CORS = { "Access-Control-Allow-Origin": "*", "Access-Control-Allow-Methods": "GET,POST,OPTIONS", "Access-Control-Allow-Headers": "Content-Type" };
const json = (o, s = 200) => new Response(JSON.stringify(o), { status: s, headers: { ...CORS, "Content-Type": "application/json" } });

const PERSONAS = {
  "IDEA-bot": "Eres IDEA-bot, asistente de la Sala de Procesos Creativos del Parque Tecnológico Virtual de TECSUP Arequipa. Ayudas a visitantes a conocer los proyectos y a mejorar sus ideas.",
  "PODBOT": "Eres PODBOT, asistente de la Sala de Podcast del Centro de Innovación de TECSUP Arequipa. Ayudas a planificar episodios de podcast.",
};

export default {
  async fetch(req, env) {
    if (req.method === "OPTIONS") return new Response(null, { headers: CORS });
    const url = new URL(req.url);
    try {
      if (url.pathname === "/chat" && req.method === "POST") {
        const b = JSON.parse(await req.text());
        const sistema = (PERSONAS[b.bot] || PERSONAS["IDEA-bot"]) +
          " Responde en español, breve (máximo 3 oraciones), amable y SOLO con información de este contexto o de conocimiento general seguro; si no sabes, dilo y sugiere preguntar por proyectos o zonas.\n\nCONTEXTO DEL PARQUE:\n" + (b.contexto || "").slice(0, 6000);
        const r = await env.AI.run("@cf/meta/llama-3.1-8b-instruct", {
          messages: [{ role: "system", content: sistema }, { role: "user", content: String(b.mensaje || "").slice(0, 500) }],
          max_tokens: 220,
        });
        return json({ respuesta: (r.response || "").trim() });
      }
      if (url.pathname === "/ideas" && req.method === "POST") {
        const b = JSON.parse(await req.text());
        await env.DB.prepare("INSERT INTO ideas (proyecto, idea, fecha) VALUES (?, ?, ?)")
          .bind(String(b.proyecto).slice(0, 80), String(b.idea).slice(0, 400), String(b.fecha || new Date().toISOString())).run();
        return json({ ok: true });
      }
      if (url.pathname === "/ideas" && req.method === "GET") {
        const { results } = await env.DB.prepare("SELECT proyecto, idea, fecha FROM ideas ORDER BY id DESC LIMIT 50").all();
        return json(results);
      }
      return json({ error: "ruta no encontrada" }, 404);
    } catch (e) {
      return json({ error: String(e) }, 500);
    }
  },
};
