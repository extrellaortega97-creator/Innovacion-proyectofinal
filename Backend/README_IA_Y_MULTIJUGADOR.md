# Chatbots con IA, base de datos y multijugador — plan para el Parque Tecnológico Virtual

## 1. Cómo funcionan hoy los chatbots (ya implementado, sin internet)
`CerebroBot.cs` es un "cerebro" de reglas con comprensión básica de lenguaje:
1. **Normaliza** el texto (minúsculas, sin tildes, sin signos).
2. Detecta la **intención** con puntaje (saludo, ayuda, listar proyectos, destacados, zonas, dónde está…, qué es…, dejar idea, ver ideas, controles, sí/no, cancelar).
3. Reconoce **entidades** del parque (proyectos, proyectos destacados, zonas, puntos de interés) con coincidencia aproximada: tolera errores de tipeo ("tarpui", "sala de pich").
4. Responde con la **base de conocimiento** de `ContenidoParque.cs` (lo que el equipo ya documentó).
5. Maneja **estados de conversación** (elegir proyecto → escribir idea → confirmar). Una pregunta nunca se toma como nombre de proyecto ni como idea, y nada se guarda sin confirmar.

Para que los bots sepan más, basta con **agregar contenido** a `ContenidoParque.cs` (proyectos, zonas, textos de puntos de interés).

## 2. Siguiente nivel: modelo de lenguaje (IA generativa) — opcional
Cómo lo hacen las empresas (RAG = *retrieval-augmented generation*): **no se entrena un modelo**; se le da al modelo, en cada pregunta, la información relevante sacada de una base de datos propia, y se le pide que responda solo con eso.

Arquitectura propuesta (gratis para un prototipo):
```
Juego WebGL (itch.io)  →  Cloudflare Worker (Backend/worker_ia.js)  →  Workers AI (Llama 3.1 8B)
                                    ↘  D1 (base SQL: ideas, episodios, logros)
```
- La **clave de la API nunca va dentro del juego** (cualquiera la podría copiar del WebGL); queda en el servidor.
- El juego ya está preparado: si `CerebroBot.UrlBackendIA` tiene la URL del Worker, lo que el bot local no entiende se envía allí con el contexto del parque; si no hay internet o falla, responde localmente.
- Cloudflare Workers AI: plan gratuito de 10 000 "neuronas" por día (cientos de respuestas cortas).
- Alternativas gratuitas: Google Gemini API, Groq, OpenRouter (modelos ":free").

Pasos para activarlo (30–45 min, necesita una cuenta de Cloudflare del equipo):
1. `npm create cloudflare@latest parque-ia` → copiar `worker_ia.js` como `src/index.js`.
2. En `wrangler.toml`: `[ai] binding = "AI"` y la base D1 `parque` (`npx wrangler d1 create parque` + crear la tabla del comentario del archivo).
3. `npx wrangler deploy` → copiar la URL `https://parque-ia.<cuenta>.workers.dev`.
4. En Unity: `CerebroBot.UrlBackendIA = ".../chat"` y `ContenidoParque.UrlBackendIdeas = ".../ideas"` → build.

## 3. Base de datos y persistencia
Hoy las ideas, logros, episodios y opciones se guardan **en el navegador** de cada jugador (PlayerPrefs → IndexedDB en WebGL): no se comparten entre personas.
Con la base D1 del mismo Worker (o Supabase: Postgres gratis con 500 MB, pausa tras 7 días sin uso):
- Ideas de IDEA-bot visibles para **todos** (la pantalla de la Sala de Procesos las mostraría en vivo).
- Episodios de PODBOT, ranking del simulador de pitch, votos de la Feria.
- La misma base sirve de "memoria" para la IA (RAG): proyectos y fichas se leen de ahí en vez de estar fijos en el código.

## 4. Multijugador simple (verse unos a otros, cada uno con su propia simulación)
Lo que se necesita es solo **presencia**: posición, rotación, personaje y nombre de cada visitante (≈10 mensajes/s). Las actividades (pitch, chatbots, quiz) siguen siendo locales para cada uno.

| Opción | Pros | Contras |
|---|---|---|
| **Unity Netcode for GameObjects + Unity Relay** (Unity Gaming Services) | Oficial de Unity, funciona en WebGL vía WebSockets seguros (WSS), plan gratuito | Necesita cuenta UGS y algo más de configuración |
| **Photon Fusion / PUN (modo compartido)** | Muy usado en juegos WebGL de navegador, hay ejemplos oficiales para itch.io | Plan gratuito con tope de usuarios simultáneos (revisar el límite actual en su web) |
| Servidor propio WebSocket (Colyseus, Node) | Control total | Hay que alojarlo y mantenerlo |

Recomendación: **Unity Relay + Netcode** o **Photon** con un "salón" único: cada jugador ve a los demás como su personaje (skin) con nombre encima, y un chat de texto global opcional. Importante en itch.io: la página es https, así que solo sirven conexiones **wss://**.

## 5. Orden sugerido
1. (Hecho) Chatbots locales con intención, entidades y confirmación.
2. Worker + D1: ideas compartidas y IA para preguntas libres.
3. Presencia multijugador (posición + skin + nombre).
4. Ranking del pitch y votos de la Feria en la base de datos.
