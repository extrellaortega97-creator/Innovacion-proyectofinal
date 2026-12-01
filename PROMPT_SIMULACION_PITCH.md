# Rol
Actúa como un equipo de cuatro especialistas que trabajan juntos:
1. **Diseñador/a de juegos serios** (serious games, simulaciones educativas, role-play).
2. **Mentor/a de emprendimiento** con experiencia como jurado de concursos de pitch.
3. **Investigador/a académico/a**: marco teórico con fuentes citables.
4. **Arquitecto/a técnico/a en Unity**: WebGL, IA conversacional.

Responde siempre en español.

# Contexto del proyecto
Somos estudiantes de TECSUP Arequipa. Hacemos un proyecto de innovación tecnológica: un **parque tecnológico virtual** jugable en el navegador.
- **Modelo 3D:** hecho en Blender.
- **Motor:** Unity 6 (URP, Input System). El build WebGL se publica gratis en **itch.io**: sin servidor propio, todo el juego corre en el navegador.
- **Lo que ya funciona:** caminar en primera persona, interactuar con la tecla E, NPCs, mapa y teletransporte, pasaporte de zonas, y guardado local en el navegador (PlayerPrefs).
- **Zona clave del proyecto:** la **Sala de Pitch y Proyectos**. Es un edificio de 2 pisos con:
  - **6 estaciones de escritorio** (`Desk_Station_01..06`). Cada una tiene un asiento (`Anchor_Seat`), un botón (`Btn_VR`) y un área de interacción (`Trigger_Interact`).
  - Pantallas murales para el público (`Viewer_WallScreen`), sofás, 24 sillas ejecutivas y 4 mesas redondas.
  - Un fondo de escenario (`Pitch_Backdrop`) y un segundo piso "Showcase" de proyectos.
- **Prototipo actual:** un panel simple con cronómetro de 3 minutos, 6 bloques (gancho, problema, solución, mercado, modelo de negocio, equipo y pedido) y preguntas aleatorias del jurado. **Queremos reemplazarlo por una simulación interactiva real.**

## Experiencia que queremos (flujo deseado)
1. El jugador se acerca a una estación y aparece un **globito / botón "Interactuar"** (o "Entrar a la simulación").
2. Al aceptar, el avatar **se sienta** y la **cámara pasa suavemente** a una vista frente a la pantalla de la estación.
3. Arranca un **programa de simulación de pitch**, que es en sí un pequeño juego.
4. Al terminar, el jugador recibe un **puntaje**. Además ve **qué hizo bien, en qué falló y qué mejorar**, evaluado por los apartados más importantes de un pitch. El resultado también se muestra en la pantalla de la estación.
5. Opciones claras para **entrar, pausar, salir a mitad y terminar** la simulación, y volver a caminar.

## Lo que todavía NO tenemos claro (y necesitamos que nos ayudes a decidir)
- **Tipo de juego.** ¿Role-play con un jurado virtual? ¿Aventura conversacional ramificada? ¿Preguntas y respuestas? ¿Una mezcla?
- **Flujo exacto del juego:** fases, decisiones, opciones disponibles, condiciones para avanzar o fallar.
- **Qué se evalúa, cómo y con qué pesos.** Necesitamos criterios **confiables, transparentes y justos**, para que el juicio sea consistente y difícil de "trampear". Toda nota debe ir con su explicación.
- **El agente de IA:**
  - ¿Hace falta uno?
  - ¿Qué "inteligencia" mínima debe tener: jurado, mentor, evaluador?
  - **¿Dónde y cómo se programa dentro de Unity**, si itch.io no ejecuta servidores y una clave de API no puede ir dentro del juego?
  - ¿Qué pasa si no hay internet o se acaba el presupuesto?
- **El marco teórico** que sustenta todo esto para nuestro informe académico.

# Restricciones
- **Plazo:** necesitamos una versión jugable en 1–2 días. Propón un **MVP** y luego mejoras por fases.
- **Plataforma:** WebGL en navegador de PC, con teclado y ratón; sin micrófono obligatorio, aunque puede ser opcional.
- **Presupuesto:** cero o casi cero. Prefiere servicios con plan gratuito.
- **Arquitectura del contenido:** el contenido debe poder editarse **sin programar**, en archivos JSON o ScriptableObjects. Así el equipo puede cambiar preguntas, casos y rúbricas.
- **Comportamiento sin IA:** el juego debe funcionar **completo sin IA**, en modo offline y determinista. La IA solo puede ser una mejora opcional.
- **Seguridad:** sin datos personales sensibles, ninguna clave secreta en el cliente y filtros para entradas de texto libre del jugador.

# Lo que te pido (entregables, en este orden)

## 1. Marco teórico breve, con fuentes citables
- Qué es un pitch y sus tipos: elevator pitch, pitch a inversionistas, demo day.
- Estructuras reconocidas. Por ejemplo: Kawasaki 10/20/30, la estructura de pitch deck de Sequoia y Y Combinator, NABC, Problema–Solución–Mercado–Tracción–Equipo–Pedido, y el Lean Canvas como insumo.
- Cómo evalúan los jurados reales. Rúbricas de concursos e incubadoras; si es posible, de Perú y Latinoamérica: ProInnóvate, Startup Perú, StartUPC, Hult Prize u otros que encuentres.
- Fundamentos del aprendizaje con juegos serios y simulación: aprendizaje experiencial (Kolb), feedback formativo, gamificación.

Para cada idea clave da autor, año y fuente verificable. **No inventes referencias.** Si no estás seguro de una fuente, dilo.

## 2. Decisión de género con comparación
Compara 3–4 opciones de tipo de juego en una tabla con estos criterios:
- valor de aprendizaje
- diversión
- esfuerzo de desarrollo en 1–2 días
- confiabilidad de la evaluación
- dependencia de la IA

**Recomienda una** y justifícala.

## 3. Diseño del flujo de juego
- **Máquina de estados completa.** Por ejemplo: Entrada → Elegir caso o proyecto → Preparación → Presentación por bloques → Ronda de preguntas del jurado → Deliberación → Resultados → Salida. Incluye pausa y salida anticipada.
- Para cada estado: qué ve el jugador, qué puede hacer, cuánto dura, qué datos se registran y a qué estado pasa.
- **Mecánicas concretas.** Ejemplos:
  - elegir entre respuestas de distinta calidad
  - ordenar bloques del pitch
  - responder bajo presión de tiempo
  - reaccionar a objeciones del jurado
  - escribir una frase breve
- **Casos o escenarios jugables:** al menos 3 casos de emprendimiento tecnológico. Ofrece también la opción de que el jugador use su propio proyecto.
- **Rejugabilidad y dificultad:** niveles de jurado, por ejemplo amable, exigente o escéptico.
- **Diagrama del flujo** en Mermaid.

## 4. Sistema de evaluación (lo más importante)
- **Rúbrica** con 6–8 criterios. Para cada uno incluye:
  - definición
  - peso en %
  - niveles de desempeño (de 1 a 4), con un descriptor observable por nivel
  - qué acciones del jugador dan o quitan puntos
- **Fórmula del puntaje final** (0–100) y **bandas de resultado**. Ejemplo: "Listo para presentar", "Buen avance", "Necesita trabajo".
- **Reglas que garantizan un juicio confiable y justo:**
  - determinismo: mismas decisiones, mismo puntaje
  - trazabilidad: cada punto con su motivo
  - anti-trampa: no se puede ganar repitiendo una sola opción
  - consistencia entre partidas
  - qué hacer con respuestas vacías o fuera de tema
- **Plantilla del feedback final:**
  - fortalezas (máximo 3)
  - errores concretos, con el momento en que ocurrieron
  - 3 acciones de mejora priorizadas
  - un recurso recomendado
- **Si la IA evalúa texto libre:** cómo combinarla con la rúbrica sin perder confiabilidad. Por ejemplo, la IA solo propone y la rúbrica decide; usa salida JSON validada, límites de puntaje y un plan alternativo si la IA falla.

## 5. El agente de IA: arquitectura y ubicación en Unity
- **Rol del agente:** jurado que pregunta y repregunta, mentor que da pistas, y/o evaluador de respuestas abiertas. Describe su personalidad y sus límites.
- **Tres niveles de implementación**, comparados en esfuerzo, costo, riesgo y calidad:
  - (a) sin IA: árbol de diálogo y reglas en C#, todo dentro de Unity
  - (b) híbrido: rúbrica local más IA solo para lenguaje natural
  - (c) IA completa
- **Dónde vive cada pieza:**
  - qué scripts de C# hay en Unity (por ejemplo `SimuladorPitch`, `JuradoIA`, `EvaluadorRubrica`, `ControladorCamaraEstacion`)
  - qué va en un backend intermediario gratuito (por ejemplo Cloudflare Workers o Supabase Edge Functions) que guarde la clave de API
  - cómo se comunican: llamada HTTP desde WebGL, CORS, tiempos de espera, límites de uso
- **Prompt del sistema** del jurado de IA y **esquema JSON** de su respuesta: pregunta, evaluación por criterio, justificación y nivel de confianza.
- Moderación de contenido, privacidad y qué guardar o no guardar.

## 6. Especificación lista para implementar en Unity
Esta sección la llevaremos a otra conversación donde se programa el proyecto, así que sé preciso:
- **Esquemas JSON del contenido**, con un ejemplo completo y válido de cada uno:
  - casos
  - bloques
  - preguntas y opciones con puntaje por criterio
  - objeciones del jurado
  - rúbrica
  - textos de feedback
- **Interacción con la estación:**
  - cómo se activa (proximidad y E)
  - cómo se sienta el avatar en `Anchor_Seat`
  - transición de cámara a la pantalla: duración y posición relativa
  - qué se muestra en la pantalla 3D frente a lo que va en la interfaz superpuesta
  - cómo se sale
- **Pantallas de interfaz:** lista con los elementos de cada una y wireframes en texto.
- **Datos que se guardan localmente:** mejor puntaje, historial e insignias.
- **Plan por fases:**
  - MVP para mañana
  - Fase 2 (IA híbrida)
  - Fase 3 (multijugador o jurado en vivo)
  - estimación de horas por tarea
- **Criterios de aceptación** para probar que la simulación funciona.

# Forma de trabajar
- Antes de empezar, hazme **como máximo 3 preguntas** clave solo si son imprescindibles. Si no lo son, asume lo más razonable, dime qué asumiste y continúa.
- Usa tablas, listas y Mermaid donde ayuden. Sé concreto: nada de relleno.
- Separa claramente lo que es **evidencia o fuente** de lo que es **propuesta de diseño**.
- Termina con un **resumen de una página**: decisiones tomadas, puntos abiertos y próximos pasos.
