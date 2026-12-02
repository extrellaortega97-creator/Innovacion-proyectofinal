# Bitácora del proyecto — Parque Tecnológico Virtual TECSUP

Registro de lo que se hizo, cómo está armado y cómo seguir.
**Para el equipo:** si tienen una idea nueva, anótenla en `PEDIDOS_EQUIPO.md` y pásenle ese archivo a Claude
(o dígansela en el chat). Claude la traslada a Blender/Unity siguiendo este flujo.

---

## Estructura de carpetas (C:\Poryecto-Innovacion)

| Ruta | Qué es |
|---|---|
| `Parque_Maestro.blend` | Modelo maestro en Blender (+ respaldos `*_respaldo_*.blend`) |
| `Exports/Unity/*.glb` + `interacciones.json` | Exportación por sección para Unity |
| `Exports/exportar_unity.py` | Script que re-exporta todo desde Blender |
| `ParqueVR_Unity/` | **Proyecto Unity** (Unity 6000.6.2f1, URP, Input System, glTFast 6.18) |
| `ParqueVR_Unity/Assets/Parque/Modelos/` | Copia de los GLB + JSON que usa Unity |
| `ParqueVR_Unity/Assets/Parque/Scripts/Runtime/` | Lógica del juego (C#) |
| `ParqueVR_Unity/Assets/Parque/Scripts/Editor/ParqueConstructor.cs` | Construye la escena y hace el build |
| `ParqueVR_Unity/Assets/ParqueAutomatizacion/` | Puente para que Claude controle Unity |
| `ParqueVR_Unity/Automation/` | `comando.txt` (órdenes), `log.txt` (resultados), `capturas/` |
| `Builds/WebGL/` | Juego compilado para subir a itch.io |
| `FUNCIONALIDADES_UNITY.md` | Lista de funcionalidades por sección |
| `UnityKit/` | Kit preliminar — **obsoleto**, reemplazado por `ParqueVR_Unity` |

## Flujo cuando cambia el modelo 3D (sin perder nada)

1. Modificar `Parque_Maestro.blend` **manteniendo los nombres** de los objetos que tienen interacción.
2. En Blender: ejecutar `Exports/exportar_unity.py` (o pedírselo a Claude) → regenera los GLB + JSON.
3. Copiar `Exports/Unity/*` a `ParqueVR_Unity/Assets/Parque/Modelos/` (reemplazar).
4. En Unity: menú **Parque ▸ 1. Construir escena** → reconstruye todo (colisiones, interacciones, jugador, UI).
5. Menú **Parque ▸ 3. Build WebGL (itch.io)** → genera `Builds/WebGL`.

La lógica vive en código y se engancha por **nombre de objeto**: re-exportar nunca borra funcionalidades.
Textos, zonas, stands, menú de cafetería, bloques del pitch, retos, etc. se editan en
`Assets/Parque/Scripts/Runtime/ContenidoParque.cs` (coordenadas en metros de Blender).

## Cómo Claude automatiza Unity

No hay plugin oficial Unity↔Claude instalado. Se creó un puente propio (`ParqueAutomatizador.cs`):
Claude escribe órdenes en `ParqueVR_Unity/Automation/comando.txt` y Unity las ejecuta con el editor abierto.
Órdenes: `info`, `refresh`, `setup`, `capturas`, `build`, `play`, `stop`, `ping`.
Errores de compilación y de consola se escriben en `Automation/log.txt`.

---

## Historial

### 22–23 nov 2026 — Blender
- Maestro reconstruido desde GLB; secciones A–J ordenadas y renombradas (`inventario_nombres.csv`).
- Cafetería nueva (J) reemplaza a D: 2 pisos, mesas redondas, barra, recepción, NPC con mandil.
- Sala de Procesos Creativos (F) ampliada: butacas, mesas redondas con sillas de oficina, robot IDEA-bot.
- Edificio E más alto con fachada texturizada; Centro de Innovación (H) más amplio.
- Explanada de la Feria (G) unificada; senderos de adoquín blanco alineados a las entradas; 38 postes de luz.
- Exportación por sección a Unity + `interacciones.json` (442 objetos, 0 IDs duplicados).

### 23 nov 2026 — Unity (prototipo funcional)
- Proyecto `ParqueVR_Unity` con glTFast; puente de automatización.
- Escena `Assets/Scenes/Parque.unity` generada por código: 10 modelos, ~1745 colisionadores,
  440 interacciones desde Blender + 262 puntos de interés por nombre.
- Jugador en primera persona (WASD, ratón, correr, saltar), mira central, tecla E.
- **Cafetería:** NPC recepcionista con botón "Bienvenido a la cafetería" al acercarse, menú de la barra
  (pedidos simulados), 225 asientos donde sentarse.
- **Sala de Procesos Creativos:** IDEA-bot (chat que guarda ideas por proyecto), 6 mesas de ideación con retos,
  204 butacas, estación de bienvenida.
- **Feria:** 6 stands con información y votación.
- **Centro de Innovación:** paneles informativos (directorio, labs, vitrina, escenario, estudio), equipos (3D, láser, CNC, rack, VR), asientos.
- **Sala de Pitch:** 6 estaciones + atril de H con práctica de pitch de 3 min (6 bloques, cronómetro, preguntas del jurado, mejor tiempo).
- **Edificio de Salas:** rótulos informativos.
- Mapa (M) con teletransporte a las 7 zonas, pasaporte de zonas (P), aviso de zona y logros.
- Guardado local en el navegador (zonas, ideas, votos, pedidos, mejor pitch).
- Build WebGL con Gzip + decompression fallback (compatible con itch.io).

### 23 nov 2026 (madrugada) — v9: simulador de pitch, Feria circular y arreglos
**Arreglos**
- Caída del mundo: el terreno de pasto no tenía colisión (se excluía por el nombre "pasto"). Ahora tiene colisión y hay un suelo de seguridad invisible debajo de todo.
- Parpadeo en el piso de la cafetería: el zócalo blanco estaba exactamente a la misma altura que el piso de madera; se bajó 1,2 cm.
- Avisos: alcance de interacción reducido a 2,6 m; el saludo de los NPC aparece a 2,2 m y desaparece a 2,7 m; nunca se muestran dos avisos a la vez.

**Modelo (Blender)** — respaldo: `Parque_Maestro_respaldo_antes_v9_feria.blend`
- Feria rediseñada como **plaza circular** (radio 30 m, centro en X −60,5 / Y −7,5) inspirada en la Plaza de Armas de Arequipa:
  pileta de sillar con 3 tazas de bronce y agua animada, jardines en anillo con 4 pasos, bolardos con cadenas y 4 palmeras.
- 6 stands en círculo mirando al centro; 12 postes nuevos alrededor; senderos reconectados (Campus, Procesos, Salas, Innovación y Pitch).
- La pileta antigua del campus se archivó; en su lugar hay una jardinera circular de sillar con árbol y 4 bancas.
- Plaza del campus frente a la cafetería con la textura de adoquín blanco.
- Centro de Innovación con terreno propio (`H_piso_tecnico`, losas oscuras con acentos azul y naranja).
- Texturas nuevas en `texturas/`: `G_sillar`, `G_agua`, `H_piso_tecnico`.

**Unity**
- **Simulador de pitch** en las 6 estaciones (según el informe de diseño): sentarse y cámara a la pantalla, menú, 3 casos ficticios
  (AguaTic, TurnoSeguro, RedPyme), 3 jurados, briefing con carpeta de evidencias, armado de bloques, presentación contra reloj,
  ronda de objeciones con cartas, deliberación, resultados (0–100, 4 bandas, 8 barras) y feedback (fortalezas, errores con momento,
  3 acciones y recurso). Pausa, salida, historial, primer intento, insignias y resultado visible en la pantalla de la estación.
  - Contenido editable: `Assets/Resources/Content/pitch_casos.json`. Rúbrica y textos: `Scripts/Runtime/Pitch/ContenidoPitch.cs`.
  - Prueba automática: respuestas sólidas = 100, mismas decisiones = mismo puntaje, elegir siempre "A" ≈ 40–44 (cumple 40–65).
- **Video** en la pantalla grande de la Sala de Pitch (`StreamingAssets/video_pitch.mp4`, en bucle; el sonido baja con la distancia).
- **Diapositivas** en la pantalla de la Sala de Procesos Creativos: proyectos en proceso + últimas ideas de IDEA-bot (cada 8 s).
- **IDEA-bot** ahora conoce los proyectos en proceso (escribir "proyectos" y luego el número).
- **Centro de Innovación**: prototipado (impresora 3D, láser, CNC), reto del Lab de Redes, estudio de podcast, pizarra de Design Thinking,
  vitrina de proyectos TECSUP, **mentor** (agente de diagnóstico) y demo VR (recorrido aéreo). Logros en el pasaporte.

### 23 nov 2026 (03:30) — v10: correcciones de distribución
Respaldo: `Parque_Maestro_respaldo_antes_v10.blend`
- Feria movida para quedar en el eje del Campus y de Procesos: **nuevo centro X −60,5 / Y 0** (radio 30 m).
- Stands repartidos de forma simétrica sobre las líneas hacia el centro: 45°, 90°, 135°, 225°, 270° y 315° (E y O libres para los accesos principales).
- Sala de Procesos Creativos movida 1,5 m para quedar centrada en el eje de la plaza.
- Centro de Innovación completo movido (X −9,2 / Y −12): su entrada queda alineada con el centro de la plaza. Se eliminó el piso mal ubicado
  y se creó `H_Innovacion-Explanada_Propia` (z 0,00, debajo de caminos 0,02–0,03 y de la base 0,04: sin parpadeo).
- Senderos rehechos y alineados; pavimento amplio entre la plaza y la Sala de Pitch (X −75 a −45, Y −108 a −24).
- Sala de Pitch: hueco de la escalera ampliado en la losa del 2.º piso (X −125,6 a −122,9, Y −62 a −54,6).
- Video: ahora se ve delante de la pantalla principal (`Pitch_Screen_Main`), 14,2 × 8 m, **sin sonido**.
- FrameVR: navmesh regenerado (3 535 triángulos, incluye 2.º pisos y escaleras) y exportados
  `Parque_Tecnologico_FrameVR.glb` (25 MB) y `Parque_Tecnologico_FrameVR__nm.glb` (184 KB).

### 23 nov 2026 (mañana) — v11: Centro de Innovación y optimización
Respaldo: `Parque_Maestro_respaldo_antes_v11_H.blend`
**Centro de Innovación**
- Piso de la base unificada con la textura `H_piso_tecnico` (interior y vereda); textos del piso subidos 1,2 cm (evita parpadeo).
- Letrero de la fachada 1,6× más grande; 4 bancas de plaza junto al camino de acceso.
- Marcos oscuros en las puertas interiores (lab/datacenter, salas, oficina de mentoría y entrada principal).
- Bienvenida: mostrador azul y directorio a la derecha de la entrada.
- Sala de espera con café junto al escenario de eventos: barra, cafetera, banquetas, sofás, mesa baja y maceteros.
- Prototipado ampliado: segunda mesa de electrónica, banco de impresoras 3D, armario de herramientas, panel perforado y tabique.
- Oficina de Mentoría: se retiraron la mesa y sillas que tapaban la puerta; cartel "MENTORÍA Y ASESORÍA".
- Datacenter: 14 racks en dos filas (pasillo frío), bandejas de cable, aire acondicionado, cajas de red con cables en la pared,
  carretes de fibra; mesa de mantenimiento más pequeña con switches, router y herramientas (**taller interactivo de cable RJ45 T568B**).
- Sala de teleconferencias: mesa larga para 8, pantalla 2× más grande, proyector en la mesa, gabinete en la pared y
  6 cuadros con imágenes genéricas (enlaces web en `ContenidoParque.EnlacesProyectos`).
- Sala audiovisual: pantalla grande + 2 laterales, setup de 3 monitores, parlantes con pedestal, subwoofers, rack de audio y 4 afiches genéricos.

**Optimización** (para laptops sencillas)
- Geometría: 378 k → 252 k caras (pasto a la mitad, textos simplificados ~86 %, estante de libros −50 %).
- Unity: objetos estáticos (static batching), oclusión precalculada, sombras de objetos pequeños desactivadas,
  URP sin MSAA ni HDR, sombras a 60 m y 1 cascada.
- Menú **Opciones (tecla O)**: calidad Baja / Media / Alta (resolución interna, sombras, pasto, distancia, 30 FPS en Baja),
  contador de FPS, y recomendación automática según la tarjeta gráfica.
- **Menú de pausa** al presionar Esc: continuar, mapa, pasaporte, opciones y controles.

### 23 nov 2026 (09:45) — v12
Respaldo: `Parque_Maestro_respaldo_antes_v12.blend`
- Eliminada la mesa colaborativa y sus 6 sillas del hall.
- Piso de la base unificada en gris negro liso (`H_Piso_Gris_Negro`); se retiraron los 8 textos pintados en el piso.
- Carteles sobre las puertas: "SALA DE PODCAST" y "LAB DE REDES".
- Mesa del Lab de Redes de nuevo grande (3,9 × 1,6 m) con 6 sillas y equipos ordenados: torre de 3 switches con patch cords,
  router, laptop, bandeja de herramientas (crimpadora, pelacables, destornillador), tester, carrete de cable, caja de conectores RJ45,
  empalmadora de fibra y carpeta de documentación.

### Agentes del parque (lógica vs. "inteligencia")
| Agente | Dónde | Tipo de inteligencia |
|---|---|---|
| Recepcionista | Cafetería | Lógica básica: saludo por proximidad y menú |
| IDEA-bot | Procesos Creativos | Conversacional por intenciones + base de proyectos + memoria de ideas (local) |
| Mentor | Centro de Innovación | Razonamiento por reglas: 4 preguntas → riesgos y próximos pasos priorizados |
| Jurado | Sala de Pitch | Evaluador determinista con rúbrica de 8 criterios (sin IA; fase 2: IA opcional vía Cloudflare Worker) |
Todos funcionan sin internet. Para IA real (fase 2) la clave va en un backend intermediario, nunca dentro del build.

## Pendientes / ideas registradas
- Multijugador y base de datos en línea (ver sección siguiente).
- IA real para IDEA-bot (backend con API; hoy responde con reglas locales).
- Avatares/animación del NPC (Mixamo), audio ambiente, ciclo día/noche con postes encendidos.
- Simulador fase 1.5: 5 minijuegos de práctica guiada, "Mi propio proyecto", pantallas del Showcase con carrusel animado.
- Mejorar interiores de secciones no trabajadas (I Pitch, E).
- FrameVR: regenerar navmesh y exportar los 2 GLB; regenerar mapa del campus.

## Multijugador y persistencia — opciones
| Necesidad | Opción recomendada | Costo | Esfuerzo |
|---|---|---|---|
| Guardar progreso de cada jugador | Ya hecho: PlayerPrefs (navegador) | Gratis | — |
| Guardar ideas/votos de todos en un solo lugar | Supabase (Postgres + REST) o Unity Cloud Save | Plan gratis | 2–4 h |
| Ver a otros jugadores en tiempo real | Photon Fusion/PUN (WebGL por WebSockets) o Netcode + Unity Relay | Gratis hasta ~20 usuarios simultáneos (Photon) | 1–2 días |
| IA real en IDEA-bot | Backend pequeño (Supabase Edge Function / Cloudflare Worker) que llame a una API de IA; la clave NUNCA va dentro del juego | Pago por uso | 3–5 h |
itch.io solo aloja archivos estáticos (no ejecuta servidores); los servicios anteriores son externos y funcionan desde el juego en itch.io.

## v13 — Remodelación del Centro de Innovación (H) según el plano del usuario (23-11-2026)
- Respaldos: `Parque_Maestro_respaldo_antes_v13_H.blend`, `Parque_Maestro_respaldo_v13_pasoB.blend`.
- Edificio 30 % más profundo hacia el norte (interior y 50.3 → 85.0). Muros, techo, piso, zócalos, ladrillo y luces escalados; explanada extendida a y 90.5 (137 matas de pasto retiradas).
- Muros interiores nuevos `Muro_W1..W5` (+ `_marcos` oscuros y `_vidrio` con material `H_Vidrio_Interior` translúcido): ventanales entre todas las salas y puertas grandes de 3.2 m (W5 de 4 m).
- Distribución (Blender): fondo izquierda **Lab de Redes** (datacenter, mesa de mantenimiento, 4 puestos, gabinete); fondo centro **Sala de Podcast** (consola, pantallas, paneles acústicos, mesa y pantalla de teleconferencia); derecha arriba **Sala de Prototipado** (impresoras 3D, láser, CNC, mesa, estante, pizarra); abajo izquierda **Exhibición de Prototipos** (escenario + 15 butacas, portafolio en la pared, 8 pedestales con prototipos nuevos: dron, brazo robótico, rover, maceta IoT, seguidor solar, estación meteorológica, mano protésica, lentes VR); centro **Sala de Espera** (mostrador, barra de café, 3 mesas redondas con 6 sillas, sofás, VR); abajo derecha **Oficina de Asesoramiento**.
- Archivado en `Archive_v13_H`: Muro_18–22, Dinteles, Oficina_muro_*, zócalos de oficina, Marcos_Puertas, Prototipado_Zona2 (la "mesa que estorbaba"), paneles acústicos antiguos, pedestales y maquetas viejos, navmesh v12.
- Carteles: LAB DE REDES, SALA DE ESPERA · CAFÉ, SALA DE PODCAST (+EN VIVO), SALA DE PROTOTIPADO, MENTORÍA Y ASESORÍA / OFICINA DE ASESORAMIENTO, EXHIBICIÓN DE PROTOTIPOS.
- Unity: `ContenidoParque` → zona H hasta y 91, textos de Directorio y Mostrador nuevos, puntos `Prototipo_*`, `Pedestal_Proto`, carteles nuevos. Capturas nuevas `int_innov_*`. Setup OK (440 interacciones, 0 no encontradas), oclusión, prueba automática OK, build WebGL 37.1 MB → `Builds/ParqueVR_itchio.zip` (38.4 MB).
- FrameVR: navmesh regenerado (4 525 triángulos; todas las salas de H alcanzables) y exportados `Parque_Tecnologico_FrameVR.glb` (21.2 MB) y `__nm.glb` (210 KB).

## v13b — Ajustes de la Sala de Espera (23-11-2026)
- Respaldo: `Parque_Maestro_respaldo_antes_v13b.blend`.
- Archivado en `Archive_v13b_H`: letrero EN VIVO, cartel "SALA DE ESPERA · CAFÉ", plataforma VR + gemelo digital (la "fuente" del centro), 3 mesas de café y sus 6 sillas.
- Nuevo: sala de estar con 4 sillones (`Sillon_base_01..04` + `Sillon_respaldo_*`) en 2 pares enfrentados, mesa de centro baja (`Mesa_estar_*`) y alfombra (`Alfombra_estar`). Los sillones son interactuables (sentarse).
- Unity: setup OK, oclusión, prueba automática OK, build 37.0 MB → `Builds/ParqueVR_itchio.zip`. FrameVR: navmesh (4 548 tris) y los 2 GLB re-exportados.

## v14 — Fachada, prototipado equipado, sala de espera, cielo, color, pisadas y popups (23-11-2026)
- Respaldo: `Parque_Maestro_respaldo_antes_v14.blend`.
- Fachada: letrero CENTRO DE INNOVACIÓN movido al costado derecho (x −48.5…−32.5); `Texto_TECSUP` archivado en `Archive_v14_H`.
- Piso de H: UV del `Base_unificada` recalculado en coordenadas de mundo (estaba estirado al alargar el edificio).
- Blender: desactivadas las "líneas de relación" del visor (las rayas punteadas negras no eran geometría).
- Sala de Prototipado: 3 lockers, 3 computadoras CAD con torre/teclado/silla, mesa de fabricación grande (4.2 m) con estación de soldadura, multímetro, Arduino, protoboard, prensa, caja de herramientas, lámpara y 5 banquetas; segunda mesa de trabajo con laptops, dron armado y caja de componentes; segunda granja de impresoras (3 impresoras más + 5 bobinas de filamento); segunda cortadora láser; panel de herramientas con alicates, destornilladores, martillo, llaves, tijera y sierra (objetos individuales); 2 estantes de herramientas con cajas, taladro, multímetro, organizadores, bobinas y estación de soldadura.
- Sala de Espera: segundo grupo de 4 sillones + mesa de estar + alfombra (`Sillon_*_05..08`, `Mesa_estar_2_*`, `Alfombra_estar_2`).
- Unity (código, sin build):
  - Cielo panorámico `Assets/Parque/Cielo/Cielo_Arequipa.png` (Misti, Chachani, Pichu Pichu y nubes; generado por código porque la red bloquea Poly Haven) → `Skybox/Panoramic` en `ParqueConstructor.CrearCielo()`.
  - Corrección de color: `PostProceso.asset` + Volume global (ACES, contraste, saturación, balance cálido, bloom suave, viñeta). Activo en Media/Alta, apagado en Baja (`OpcionesCalidad`).
  - Pisadas: `Assets/Resources/Audio/Pasos/duro_*.wav` y `tierra_*.wav`; `JugadorFPS.Pisadas()` elige el set según el suelo.
  - Popups: nuevo aviso pequeño [E] Interactuar (+ nombre en letra chica) con fundido de 0.12 s; paneles más chicos (640×440) con fundido de entrada/salida; límite del trigger 2.2 m (objetos) y 2.5 m (NPC).
  - Nuevos puntos de interés: computadoras, mesa de fabricación, panel/estantes de herramientas, lockers, soldadura, granja de impresoras.
- Pendiente: refrescar Unity + setup para compilar y probar (no se hizo build por pedido del usuario).

## v15 — Campus, letrero TECSUP, chatbots y sala de espera (23-11-2026)
- Respaldos: `Parque_Maestro_respaldo_antes_v15.blend`, `Parque_Maestro_respaldo_v15_antes_campus.blend`.
- Sala de Espera: el grupo de sillones del centro se movió al costado este, debajo del segundo grupo (deja libre el tránsito hacia el lab y el podcast).
- `Base_unificada`: el camino de entrada al Centro de Innovación ahora llega hasta el círculo de la Feria (y 29.6).
- Letrero TECSUP: letras 3D en relieve (Bahnschrift, azul, 9.3 m × 1.8 m) en la pared bajo "CENTRO DE INNOVACIÓN", línea celeste y 3 reflectores en el piso (en Unity se crean luces Spot reales en el Setup).
- Chatbots: IDEA-bot (Sala de Procesos Creativos) con modelo nuevo; PODBOT nuevo en la Sala de Podcast (`H_Innovacion-Chatbot_Podcast`, audífonos y micrófono). Modelos hechos en Blender: la red del equipo bloquea repositorios externos (GitHub raw, Poly Haven). Script nuevo `ChatPodcastIA.cs` (tema, títulos, estructura, preguntas, consejos, guardar episodios).
- Campus (plaza del árbol): el camino desde la Feria y la plaza quedan alineados en ambos lados y con el mismo ancho (y −12.25 a 8.15). El edificio en L (`AD_Campus-Edificio_L`) se movió 6 m a la derecha, con techo verde, paneles solares, claraboyas y equipos de aire. El espacio libre se pavimentó (`AD_Campus-Pavimento_extension_norte`). El bloque blanco del este se archivó (`Archive_v15`) y en su lugar hay una **Pérgola solar · zona de estudio** (techo de paneles, 4 mesas, jardineras, estación de carga y bicicletero). La farola que quedaba dentro del edificio se movió a la plaza.
- Pendiente: recargar Unity + setup para compilar y probar; FrameVR y build cuando el usuario lo pida.
- v15b: losa gris `AD_Campus-Pavimento_extension_norte` archivada; el adoquín del sendero ahora cubre todo el acceso (nuevo `P_Perimetro-Senderos_Adoquin_ext`, incluye la zona gris de la plaza x −18.7…−7.4). Postes de luz 17–20 movidos a los bordes del camino (y −12.8 / 8.7); farolas de globo de la plaza en los bordes (y −11.7 / 7.6) y 2 farolas nuevas al inicio de la plaza.

## v16 — Validación en Unity, avisos, interruptores, asientos y partículas (23-11-2026, noche)
- Unity reabierto y validado: los 10 GLB y `interacciones.json` de `Parque/Modelos` son idénticos a `Exports/Unity` (md5). Setup OK (440 interacciones, 0 faltantes, 322 puntos), oclusión, 27 capturas (`Automation/capturas/val_*`).
- Avisos: `[E] <una palabra>` (Interactuar, Sentarse, Hablar, Encender/Apagar, Ver) + `[F] Info` como interacción secundaria cuando el objeto tiene descripción. Fundido 0.12 s. Captura real en juego: `capturas/ui_prompt_*.png`.
- Interruptores de luz (Blender `H_Innovacion-Interruptor_<Sala>`) en las 6 salas del Centro de Innovación; `GrupoLuces.cs` enciende/apaga 15 luces puntuales y la emisión de los paneles del techo. Salas definidas en `ContenidoParque.SalasLuz`.
- Sentarse: 551 asientos interactuables (sillas, sillones, sofás —también respaldo/brazo—, bancas de la plaza, de la jardinera y de la pérgola, butacas, taburetes). En bancas largas se sienta en el punto mirado.
- Partículas de la pileta: emisión reducida ~55 %, máx. 260 por emisor, sin sombras, culling PauseAndCatchup, `ParticulasOptimizadas.cs` (se detienen a >70 m y emiten menos en calidad Baja).
- Cielo panorámico de Arequipa y corrección de color validados en las capturas; reflectores del letrero TECSUP con luces Spot reales.
- Prueba automática ampliada: PODBOT (episodio guardado), interruptores (apagar/encender), sentarse en banca, capturas del aviso. Todo OK.
- Pendiente (cuando el usuario lo pida): build WebGL + zip para itch.io; re-exportar FrameVR (GLB + navmesh).

## v17 — Letrero, reflectores, día/noche y vista 1.ª/3.ª persona (23-11-2026, noche)
- Respaldo: `Parque_Maestro_respaldo_antes_v17.blend`.
- Fachada H: archivado el letrero del techo (`Letrero_base`, `Texto_CENTRO_DE_INNOVACION`) y las letras TECSUP; nuevas letras en relieve "CENTRO DE / INNOVACIÓN" (`Texto_CENTRO_Relieve`, 6.4 × 2.2 m) en la pared, con línea celeste y 3 reflectores.
- Reflectores también bajo los letreros de la Sala de Pitch y de la Sala de Proyectos (8 en `I_Pitch-Reflector_*`). Convención de nombre: `<Zona>-Reflector_luz_<N|S|E|O>_z<altura×10>_<n>`; el Setup crea una luz Spot por cada uno (11 en total).
- Ciclo día/tarde/noche (`CicloDiaNoche.cs`): 1 h real de cada tramo = 6 min de juego (ciclo de 18 min). Día 06:00–14:00, tarde 14:00–19:00 (atardecer), noche 19:00–06:00. Mueve el sol/luna, cambia luz ambiente, niebla y cielo (shader `Parque/CieloDiaNoche` que mezcla `Cielo_Arequipa.png` y `Cielo_Noche.png` con estrellas, luna y volcanes). De noche se encienden 28 luces en postes y farolas y los reflectores suben de intensidad. Reloj arriba a la derecha; en Opciones (O) se puede fijar Día/Tarde/Noche o dejarlo automático.
- Avatar del estudiante (`Assets/Parque/Avatar/Avatar_Estudiante.glb`, hecho en Blender, colección `Z - Avatar (no exportar)`) con animación de caminar y pose sentada procedurales (`CamaraPersona.cs`). Tecla V: primera persona (se ven piernas y zapatillas al mirar abajo; el resto solo proyecta sombra) o tercera persona (cámara detrás que no atraviesa paredes). El jugador está en la capa Ignore Raycast.
- Corregido: excepción de `DiapositivasPantalla` (división por cero sin diapositivas).
- Prueba automática: todo OK + capturas `dn_noche_centro`, `dn_tarde_centro`, `dn_noche_pitch`, `vista_3p`, `vista_1p_cuerpo`.

## v18 — Personajes seleccionables (skins) (23-11-2026, noche)
- 4 personajes low poly hechos en Blender con las mismas piezas animables: Estudiante Polo (por defecto), Estudiante Casaca, Estudiante Mujer y Terno Formal → `Assets/Parque/Avatar/Skins/*.glb`.
- `SkinsJugador.cs`: tecla C u Opciones → *Personaje*; se guarda en el navegador. El Setup carga **todo** lo que haya en `Avatar/Skins` (.glb/.gltf/.fbx/.prefab), lo escala a 1.75 m y lo apoya en el piso.
- `CamaraPersona.cs`: se re-vincula al cambiar de skin; soporta modelos con esqueleto y animaciones legacy (Idle/Walk/Run/Sit por nombre).
- Investigación de fuentes gratuitas y pasos para agregar modelos: `GUIA_PERSONAJES.md` (Quaternius, Kenney, Polygonal Mind 100 Avatars — CC0; Asset Store gratis; Mixamo). La red del equipo bloquea las descargas desde Claude: hay que descargarlos manualmente y copiarlos a la carpeta.
- Prueba automática OK: 4 personajes capturados (`capturas/skin_0..3.png`).

## v19 — Personajes de Quaternius integrados (24-11-2026)
- Packs descargados por el usuario movidos fuera de `Assets` a `Recursos_Personajes/` (evita que Unity importe ~390 MB de fuentes/blends). Los .zip quedaron en `Avatar/Skins` porque Windows los tenía bloqueados (Unity los ignora y no entran en la build; se pueden mover después).
- *Universal Base Characters [Standard]* solo trae cuerpos base "Superhero" sin ropa → no se usó.
- *Ultimate Modular Men* (CC0): convertidos 4 personajes a GLB con 7 animaciones (Idle, Idle_Neutral, Walk, Run, Wave, Interact + **Sit** creada en Blender): `Estudiante_Casual`, `Estudiante_Hoodie`, `Terno_Ejecutivo`, `Tecnico_Taller` (5–8 mil triángulos, ~1 MB c/u).
- Setup: para modelos con esqueleto crea un AnimatorController por personaje (`Assets/Parque/Avatar/Controladores/`) con estados Quieto/Caminar/Correr/Sentado (parámetros Vel y Sentado) y clips con loop. `CamaraPersona` alimenta Vel/Sentado.
- Total: 8 personajes (C para cambiar). Prueba automática OK: capturas `skin_0..7`, `skin_caminando`, `skin_sentado`.

## v20 — Todos los personajes de Quaternius; fuera los generados (24-11-2026)
- Por pedido del usuario se quitaron los 4 personajes hechos en Blender (movidos a `Recursos_Personajes/Generados_por_Claude/`, no borrados).
- Agregados los 7 restantes de *Ultimate Modular Men*: Astronauta, Aventurero (con mochila), Granjero, Playa, Punk, Rey y SWAT (sin la pistola). Todos con quieto/caminar/correr/sentado.
- Total 11 personajes; por defecto **Estudiante Casual** (los estudiantes aparecen primero en la lista).
- 1.ª persona con modelos de Quaternius: se ven piernas y pies (mallas *_Legs/_Feet/_Pants*); cabeza y torso solo proyectan sombra.

## v21 — Chatbots con comprensión de lenguaje + plan de IA/BD/multijugador (24-11-2026)
- Nuevo `CerebroBot.cs` (compartido por IDEA-bot y PODBOT): normalización, detección de intención con puntaje, entidades del parque con coincidencia aproximada, base de conocimiento desde `ContenidoParque` y gancho opcional a un servidor IA (`UrlBackendIA`).
- `ChatIdeasIA.cs` reescrito con estados (Libre → elegir proyecto → idea → confirmar). Corrige el error en que "cuales hay" se tomaba como proyecto y la siguiente frase como idea. Nunca guarda sin confirmación; "cancelar" en cualquier momento.
- `ChatPodcastIA.cs`: responde saludo, ayuda, proyectos, zonas y preguntas sin confundirlas con el tema del episodio.
- Prueba automática con la conversación real del usuario → `Automation/prueba_chatbots.txt` (OK).
- `Backend/worker_ia.js` (Cloudflare Worker: /chat con Workers AI y /ideas con D1) y `Backend/README_IA_Y_MULTIJUGADOR.md` (RAG, persistencia compartida, multijugador por presencia). No desplegado: requiere cuenta de Cloudflare del equipo.

## v22 — 2026-11-24 · Stands orientados, cámara al sentarse, salto, gestos, objetos en la mano, libros y cafetería
Respaldo previo: `Parque_Maestro_respaldo_antes_v22.blend`. Sin build WebGL (regla: solo compilar cuando se pida).
- **Feria:** los 6 stands (IA, IoT, Redes, Robótica, Seguridad, VR Lab) giraron sobre su centro para que su lado abierto mire a la pileta central (-60.5, 0). Re-exportados los 10 GLB a Unity.
- **Cámara en 3.ª persona al sentarse (bug):** `JugadorFPS.Sentarse` usaba la posición local de la cámara, que en 3.ª persona está detrás del jugador → altura errónea. Ahora usa la altura de ojos fija (`AlturaOjos = 1.62`).
- **Animaciones nuevas en los 11 personajes** (Animator generado en Setup): Saltar (parámetro `Aire`), gestos con `Emote` 1–4 (saludar, bailar, aplaudir, gesto) y capa **Brazo** (máscara del brazo derecho) con Sostener y Comer.
- **EmotesJugador.cs:** teclas 1–4; se cancelan al moverse; en 1.ª persona la cámara pasa sola a 3.ª persona mientras dura el gesto.
- **ManoJugador.cs:** objetos sostenibles en 1.ª persona (abajo a la derecha, se acercan a la boca) y 3.ª (en la muñeca, animación Sostener/Comer). E comer/beber/leer (3 bocados con sonido), G soltar (los libros quedan en la mesa y se pueden recoger).
- **Libros de la Sala de Pitch:** 6 libros tomables (`tomar_libro`) → **LibroUI.cs** con 3 libros × 6 páginas ilustradas (¿Qué es un pitch?, Estructura, Cómo presentar). ←/→ o A/D, Esc/E cierra, sonido de página.
- **Cafetería:** al comprar del menú, el producto aparece en la mano (café, cappuccino, chocolate, jugo, sándwich, empanada — `Props/Objetos_Agarrables.glb`). Se guardan `pedidos`, `pedido_<producto>` y `consumos` (PlayerPrefs).
- **Sonidos:** `Resources/Audio/Efectos` (comer ×3, sorber ×2, tomar, soltar, página) además de las pisadas existentes.
- **UI:** barra fija «[E] Comer … [G] Soltar», ayuda (H) actualizada con V, C, 1–4 y G.
- **Prueba automática:** sentado 3P ✔, salto ✔, gestos ✔ (vuelve a 1P), comer 1P 3 bocados ✔, beber 3P ✔, libros 6 ✔ (abrir, pasar páginas, soltar y recoger) ✔. Capturas `Automation/capturas/v22_*.png`.

## v23 — 2026-11-24 · Sentarse bien, salto completo, agarrables con halo y física, taller de cableado, estación y opciones
Respaldo previo: `Parque_Maestro_respaldo_antes_v23.blend`. Sin build WebGL.
- **Sentarse (3.ª persona):** el modelo ya no se hunde: se busca la superficie real del asiento y la cadera del personaje se alinea con ella (`CamaraPersona.AlinearSentado`). El jugador queda mirando al frente del asiento y solo gira la cabeza (±110°). Transición a «Sentado» desde cualquier estado. En 1.ª persona la cámara va en la cabeza del personaje sentado.
- **Salto:** el clip Saltar ahora recoge las piernas (muslos al frente y rodillas dobladas), generado en el Setup para los 11 personajes.
- **Agarrables:** componente `Agarrable` con halo suave (shader `Parque/Halo`, aparece a ~10 m y se intensifica al apuntar) y colores más vivos. Teclas: **E** tomar · **F** usar (leer/comer/beber/examinar) · **G** soltar · **clic** lanzar. Lo soltado cae con física (Rigidbody + caja) y suena al golpear; máximo 12 objetos sueltos, los más antiguos se desvanecen. Los originales del escenario se ocultan al tomarlos y reaparecen a los 60 s.
- **Bug del libro:** E ya no cierra/reabre el libro; F abre y F/Esc cierran. El menú de pausa ya no aparece sobre el libro ni sobre el menú de opciones.
- **Blender (H - Taller Cableado y Agarrables):** mesa de trabajo en la esquina SE del Lab de Redes con tablero perforado, ganchos con cables en la pared, armario con rollos de cable, bobina de fibra, caja de herramientas y equipos, banco alto. 27 agarrables: cables Ethernet (azul, verde, rojo), fibra óptica, pelacable, crimpadora, tijera, cutter, tester, caja de RJ45, cinta, etiquetadora, patch cord; en Prototipado: destornillador, Arduino, pieza 3D, multímetro, cautín, calibrador, llave inglesa, lentes; en el Centro: tablet, libretas, marcador, control remoto. Cada uno con descripción para «Examinar».
- **Estación de pitch:** sentarse en la silla muestra **[E] Empezar simulación · [F] Levantarse**; usar la pantalla/escritorio sienta al jugador en la silla y empieza. GUI nueva: fondo sólido con **tema oscuro o claro** (T), pasos arriba como pestañas, panel derecho que explica la opción bajo el ratón, barra de atajos, teclas 1·2·3 para A·B·C y navegación con flechas.
- **QoL — menú de opciones (O):** pestañas Gráficos · Pantalla · Audio · Controles · Juego (Q/E), con explicación a la derecha: calidad, FPS, halos, pantalla completa, campo de visión, vista, tema, barra de teclas, volúmenes general/efectos/pisadas, sensibilidad, invertir Y, correr mantener/alternar, personaje, hora, **Desatascar**, volver a la entrada y restablecer.
- Prueba automática v23 ✔ (cadera 0.61 sobre asiento 0.52; 15 objetos soltados → quedan 12; libro no se reabre; silla de estación no inicia sola; pantalla sienta e inicia; temas y opciones). Capturas `Automation/capturas/v23_*.png`.
- FrameVR (24-11, 03:06): navmesh regenerado por muestreo del modelo (celdas de 0,6 m, pendientes ≤ 23°, escalón ≤ 0,38 m, 1,75 m de altura libre, conectado desde `REFERENCIA_APARICION_FRAMEVR`): **7 941 triángulos**, incluye 2.º pisos, escaleras y la terraza de la Sala de Pitch; respeta los stands girados y el taller de cableado. Navmesh anterior archivado en `Archive_v23_Navmesh`. Exportados `Parque_Tecnologico_FrameVR.glb` (23,7 MB, 2 073 objetos) y `Parque_Tecnologico_FrameVR__nm.glb` (257 KB).
- FrameVR v23b (24-11, 03:27) — **corrección de la navmesh** (la de las 03:06 no llegaba a la plaza circular ni a la cafetería):
  - Causa: normales invertidas en el modelo. `G_Feria-Plaza_Circular` miraba hacia abajo (1 384 caras volteadas) y `AD_Campus-Campus_FrameVR` (edificio de la cafetería) y `AD_Campus-Edificio_L` tenían las losas al revés → normales recalculadas; también en `Muro_08/10` y los acentos de los stands. Respaldo: `Parque_Maestro_respaldo_antes_v23b_normales.blend`.
  - El muestreo ahora acepta superficies horizontales sin importar el sentido de la normal, cubre los límites de la versión anterior (−180…130 × −134…100) y sube escaleras comprobando los peldaños intermedios (escalón ≤ 0,30 m) en vez de un salto grande, así no se sube a bancas, sillas ni mesas.
  - Resultado: **8 910 triángulos**, normales 100 % hacia arriba, cubre lo mismo que la v13b (98 % del área) + plaza, cafetería (1.º y 2.º piso), 2.º piso de la Sala de Pitch, Centro de Innovación y stands girados. Re-exportados `Parque_Tecnologico_FrameVR.glb` (23,8 MB) y `__nm.glb` (301 KB). Navmesh de las 03:06 archivada como `Parque__nm_v23a`. GLB de Unity re-exportados (AD, G, H) y setup OK.
- FrameVR v23c (24-11, 03:50) — **corrección de paredes atravesables**: la navmesh v23b unía celdas a ambos lados de muros delgados (1 291 aristas cruzaban geometría, p. ej. `I_Pitch-Wall_West`, `Wall_Divider_Central`, muros perimetrales). Nueva navmesh con celdas de 0,5 m y cada conexión comprobada con rayos horizontales a 0,35 / 0,95 / 1,55 m (8 122 conexiones bloqueadas por paredes o muebles): **13 900 triángulos**, 0 aristas cruzan muros (47 cruzan solo bolardos/postes delgados), entradas de la Sala de Pitch abiertas, material liso `NavMesh_Frame`, vértices fusionados. Normales del modelo visual revisadas desde los puntos caminables (Shift+N en mallas cerradas + volteo de 3 414 caras vistas por detrás: vegetación, edificio de la cafetería, Edificio L, acentos de stands, jardineras): quedan 1,8 % de impactos por detrás, ningún objeto mayoritariamente invertido. Re-exportados `Parque_Tecnologico_FrameVR.glb` (23,9 MB) y `__nm.glb` (431 KB); GLB de Unity re-exportados y copiados. v23b archivada.
- **Pendiente (reporte del usuario, 24-11 04:03, probado en FrameVR):**
  1. Pared invisible en el paso entre las 2 salas de la Sala de Pitch: la navmesh corta la abertura del muro divisorio. Revisar qué objeto bloquea los rayos en la abertura (dintel, letrero, vidrio o panel) y ajustar.
  2. Volvió el parpadeo de texturas (z-fighting) en pantallas y algunos pisos. Hipótesis: al voltear las 3 414 caras «vistas por detrás» se volvieron visibles caras coplanares que antes quedaban ocultas por backface culling. Revisar esas caras (respaldo previo: `Parque_Maestro_respaldo_antes_v23b_normales.blend`), deshacer el volteo donde haya una cara coplanar o separarlas con un pequeño desplazamiento.
  3. Paquete «Universal Animations» (lo pondrá en `Recursos_Personajes`): reemplazar las animaciones propias por las del pack y agregar todos los emotes que traiga (lucha, saludo, etc.) en los 11 personajes.

## v24 — 2026-11-24 · Parpadeo, paso de la Sala de Pitch, mesa de redes trasladada, animaciones UAL
Respaldo: `Parque_Maestro_respaldo_antes_v24.blend`. Sin build WebGL.
- **Parpadeo (z-fighting):** pantallas — las caras de imagen estaban a 0–5 mm del marco: se separaron y adelantaron a 1,5 cm (82 caras: Viewer_WallScreen, Pitch_Screen_0X, Screen_Main). Objetos planos encimados a menos de 1 cm de otro (vidrios sobre marcos, rótulos y alfombras sobre pisos, bases de sillas, barandas, estantes) se separaron 1,2 cm (130 objetos).
- **Paso entre las 2 salas de la Sala de Pitch:** el muestreo se detenía antes de llegar al piso bajo el tragaluz (demasiadas capas), dejando una franja sin navmesh delante de la abertura. Ahora se recorren hasta 16 capas; paso de 12 m totalmente abierto.
- **Navmesh:** el generador quedó guardado en Blender como texto `navmesh_frame.py` (funciones muestrear/conectar/construir/simplificar/instalar/exportar). Nueva: 14 087 triángulos, 15 aristas rozan objetos delgados, ninguna cruza muros. v23c archivada.
- **Lab de Redes:** la mesa de mantenimiento con sus 6 sillas, equipos y patch cord se trasladó al espacio libre junto al muro sur, entre el datacenter y el armario del taller (−6,29 m en X, −1,48 m en Y). Los equipos se separaron en piezas: **AG_Switch_1/2/3, AG_Router_WiFi, AG_Router, AG_Access_Point, AG_Router_Borde** (agarrables y lanzables, con descripción). Los 3 switches apilados se repartieron sobre la mesa.
- **Animaciones (Universal Animation Library, CC0):** retarget del esqueleto UAL al de los 11 personajes (rotaciones en espacio de armadura, cuerpo/piernas/pies por FK). Nuevas: UAL_Idle, UAL_Jog (caminar), UAL_Run, UAL_Jump, UAL_Sit, UAL_Dance, UAL_Talk, UAL_Punch_Jab, UAL_Punch_Cross, UAL_Sword, UAL_Spell, UAL_Roll, UAL_Death, UAL_Hit, UAL_Interact, UAL_PickUp, UAL_Crouch. Se conservan Saludar, Aplaudir, Sostener y Comer propias. Archivo de trabajo: `Recursos_Personajes/anim_UAL_retarget.blend`; skins anteriores en `Recursos_Personajes/Skins_respaldo_antes_UAL`.
- **Gestos (1-0):** 1 saludar · 2 bailar · 3 aplaudir · 4 hablar · 5 puñetazo · 6 gancho · 7 espadazo · 8 hechizo · 9 voltereta · 0 desmayo.
- Exportados `Parque_Tecnologico_FrameVR.glb` (23,9 MB) y `__nm.glb` (435 KB); GLB de Unity y setup OK (34 agarrables); prueba automática v22–v24 OK. Capturas `v24_*.png`.

## v25 — 2026-11-24 · Agarrar/lanzar con animación, brazo trabado, menú ≡, avisos y mesa de redes
Respaldo: `Parque_Maestro_respaldo_antes_v25.blend`. Sin build WebGL.
- **Universal Animation Library 2 (CC0):** retarget de Consume, OverhandThrow, Walk_Carry, Yes, Idle_No, Idle_FoldArms, Idle_TalkingPhone, Melee_Hook, Zombie_Walk, Sword_Regular_Combo y Chest_Open. Consume usa la mano izquierda: se reflejó (pegar pose invertida) → `UAL_EatR`, y «sostener» es la pose de ese clip con la mano frente al pecho.
- **Brazo trabado en 3.ª persona:** la capa «Brazo» tenía peso 1 con un estado vacío y conservaba la última pose de «sostener». Ahora su peso lo controla el código (sube al tomar, baja al soltar o lanzar). Animaciones: Tomar (UAL_PickUp, solo brazo), Sostener, Comer/Beber (UAL_EatR) y **Lanzar** (UAL_Throw, cuerpo completo; el objeto sale de la mano a los 0,5 s en 3.ª persona).
- **Gestos extra (desde el menú):** asentir, negar, brazos cruzados, al teléfono, zombi y combo de espada.
- **Menú ≡ (MenuRapido.cs):** botón arriba a la derecha (clic, TAB o C): mapa y teletransporte, personaje (submenú con los 11), gestos (submenú con los 16), vista, gráficos, audio, controles, pasaporte, ayuda y desatascar; explicación breve al pasar el ratón. La barra inferior quedó en lo esencial («TAB menú · E · F · G · clic · 1-0»). C ya no cambia de personaje.
- **Avisos:** el aviso naranja grande del centro pasó a uno pequeño, oscuro y translúcido arriba a la izquierda, que se desvanece en ≤ 3,5 s; el nombre de la zona también se oculta solo a los 4 s.
- **Lab de Redes:** mesa, sillas y equipos 2,4 m más hacia el datacenter (y 0,15 m hacia el muro). Navmesh regenerada (14 011 triángulos) y GLB de FrameVR y Unity re-exportados.
- Prueba automática v22–v25 OK (capa del brazo con peso 1 solo al sostener; muñeca frente al pecho; capturas `v25_*.png`).

## v26 (2026-11-24, en curso, pausado 12:08) — Guías NPC en la feria + Stylized Nature MegaKit
- Respaldo: `Parque_Maestro_respaldo_antes_v26.blend`.
- Unity: 6 guías (Valeria IA, Diego IoT, Lucía Redes, Andrés Robótica, Camila Ciberseguridad, Mateo VR) detrás de la mesa de cada stand. Scripts nuevos: `ContenidoFeria.cs`, `NPCGuiaStand.cs`, `GuiaStandUI.cs` (7 temas con gráficos simples: qué es, flujo de 4 pasos, usos, barras de resultados, dato curioso, prueba rápida A/B/C, votar; recuerda temas vistos, sugiere el siguiente stand, logro «Experto de la Feria»). Prueba `prueba.flag` = `v26` OK (capturas v26_*).
- Blender: vegetación vieja archivada en `Archive_v26_Vegetacion` (Veg_Parque, palmeras, árbol central, plantas H y J). 449 instancias MegaKit (229 árboles, 185 arbustos, 4 árboles en la feria, árbol central Twisted, plantas de interior, flores en jardineras). Corteza diezmada, texturas a 512 px. Fuentes en `Z_NatureKit_Fuente` (excluida).
- Unity: capa 8 «Vegetacion» con distancia de dibujo (75/115/170 m según calidad); árboles fuera del bosque con collider de tronco.
- Exportado: GLB de Unity (copiados a Modelos), navmesh FrameVR 14 124 tris, FrameVR glb 24.3 MB.
- Pendiente: setup + prueba en Unity con la textura de hojas corregida, animaciones KayKit (requieren retarget), revisar visualmente.

## v27 (2026-11-30) — Correcciones + optimización para FrameVR
- Respaldos: `Parque_Maestro_respaldo_antes_v27.blend` y `..._antes_optimizacion_v27.blend`.
- Archivado (Archive_v27_Correcciones): planta+maceta del cuarto de prototipado (Maceta_04, NK_Planta_004), tarima del aula de exhibición (Escenario; el atril bajó al piso), baranda flotante sobre el hueco de la escalera de la Sala de Proyectos, 11 sofás azules (Viewer_Sofa) de ambos pisos, texto original del cartel.
- Carteles Lab de Redes y Sala de Podcast pegados al muro W1 (estaban 3,3 m delante). Cartel "SALA DE PROYECTOS": se quitó "- TECSUP" y se centró.
- Asientos FrameVR: 24 Empties `I_Pitch-Asiento_NN_fcta` (sillas de estaciones, a 0,42 m, +Y hacia la mesa).
- Navmesh FrameVR regenerado tras las correcciones y ANTES de optimizar (14 119 tris), sin tocar después.
- Optimización: corteza de árboles re-hecha (soldada + Decimate collapse, sin cortes), hojas −40/50 %, raleo de árboles (8 m) y arbustos (5 m) archivado en Archive_v27_Vegetacion_raleo, 125 mallas decorativas con Decimate collapse (0,25–0,45), disolución planar 1° en todo, pasto −60 %, texturas ≤1024, 46 materiales duplicados fusionados.
- Triángulos visibles: 1 129 535 → ~444 000. GLB FrameVR 29,9 MB (sin Draco, secciones unidas por sección + árboles instanciados); variante Draco 9,2 MB en FrameVR_SalaPitch/.
- v27a: el escenario del aula de exhibición vuelve (atril encima) con 2 gradas al frente (3 contrahuellas de 0,128 m, 1,6 m de ancho) → se puede subir; navmesh regenerado (12 513 tris, cubre escenario y gradas). Los 24 asientos _fcta se archivaron (las sillas se pondrán en FrameVR). GLB FrameVR 29,9 MB.

## v28 — Simulador de Pitch v2 (estilo juego) — 2026-12-02
- `FRAMEVR/.../simulador-pitch/index.html` reescrito (respaldo: `index_v1_respaldo.html`, excluido de git).
- 6 casos con dificultad propia 🔥 (Fácil: AguaTic, EcoMenú · Media: RedPyme, TallerConecta · Difícil: SolarAula, TurnoSeguro). Datos en `pitch_casos_v2.json`.
- Jurado = dificultad extra (Amable/Exigente/Escéptico): tiempo, nº de preguntas, repregunta, multiplicador de puntos.
- Respuestas "trampa" (suenan bien pero fallan) en cada bloque y objeción, con nota explicativa.
- Pistas clasificadas: 💡 Consejo, 📁 Evidencia, ✂️ 50/50 (comodines según dificultad del caso).
- UI tipo Kahoot: 4 colores con formas ▲◆●■, texto centrado, animaciones, sonidos, racha 🔥, XP, confeti, ilustración en portada.
- Menú ☰ persistente: volver al inicio, carpeta de evidencias, tema claro/oscuro, A−/A+, sonido. Fuentes Fredoka + Nunito.
- Resultados: anillo animado, estrellas, 8 criterios agrupados por dimensión con nivel, fortalezas/mejoras y repaso respuesta vs. mejor.
- Se mantiene el reinicio al ocultar/volver la ventana y tras 2 min sin uso.
- v28a: pantalla "¿Cómo se juega?" (4 pasos) tras elegir jurado, también en portada y menú ☰. El reloj solo corre desde "Empezar el pitch"; se pausa al abrir la ayuda o la carpeta. Pistas rotuladas "gratis" / "usa 1 🃏".
