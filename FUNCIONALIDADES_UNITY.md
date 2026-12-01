# Funcionalidades para Unity — Parque Tecnológico Virtual (TECSUP Arequipa)

Lista viva de lo que el equipo pidió para la parte interactiva en Unity (WebGL, publicado en itch.io).
Los objetos del modelo ya llevan la propiedad `interact_id` (y `tipo_interaccion`) para enlazarlos desde Unity.
Inventario completo de objetos: `inventario_nombres.csv`.

Estado: ☐ pendiente · ◐ en progreso · ☑ hecho

---

## 1. Jugador y controles (Fase 2)
- ☐ WASD caminar, **Shift** correr, **Espacio** saltar, **E** interactuar (aviso "Presiona E").
- ☐ Alternar **1.ª / 3.ª persona** con **V**, con transición suave de cámara (Cinemachine).
- ☐ **Menú** (Esc/Tab): reanudar, **cambiar avatar** (2–4 humanoides), sensibilidad, volumen, calidad gráfica, ver controles, salir.
- ☐ Controles táctiles (joystick de Starter Assets) — opcional.
- Base propuesta: Unity 6 LTS + URP + Starter Assets (First/Third Person) + Input System.

## 2. Sistema de interacciones (Fase 3)
- ☐ `IInteractable` + componente `Interactable` configurable por `interact_id`.
- ☐ `InteractionManager`: raycast desde la cámara, resalta el objeto y muestra el aviso.
- ☐ `SectionTrigger` por sección: muestra el nombre de la sección al entrar y suma la visita.
- ☐ `GameManager`, `ScoreManager` (puntos/monedas), `SaveService` (local + nube).
- ☐ Acción genérica **sentarse** (`tipo_interaccion = "sentarse"`): sillas, butacas y taburetes.

## 3. Interacciones por sección

### F — Sala de Procesos Creativos (Pabellón R)
- ☐ **NPC robot con IA** — `interact_id = F_NPC_IA_IDEAS` (objeto `F_Procesos-Bienvenida-Robot_NPC_IA`).
  - Clic / E sobre el robot → abre una **ventana de chat**.
  - El visitante conversa con la IA y **deja ideas sobre los proyectos que se están haciendo actualmente**.
  - La IA conoce la lista de proyectos vigentes (cargada desde un JSON o la base de datos) y ayuda a ordenar la idea (proyecto, problema, propuesta).
  - Cada idea se **guarda** (autor/anónimo, proyecto, texto, fecha) y se puede listar en un panel.
  - Implementación sugerida para WebGL:
    - UI de chat con TextMeshPro + `UnityWebRequest` hacia un **backend propio** (función serverless) que llama al modelo de IA. **Nunca** poner la API key dentro del build de itch.io.
    - Guardar ideas en la base de datos elegida en la Fase 4.
    - Animación simple del robot (girar la cabeza hacia el jugador, ojos/antena parpadeando).
- ☐ Estación de bienvenida — `F_BIENVENIDA` (info de la sala).
- ☐ Butacas de conferencia — `F_BUTACA_Fxx_yy` (sentarse, 176 butacas).
- ☐ Ver una presentación en la pantalla principal del escenario.
- ☐ Pizarras y post-its interactivos (escribir/pegar notas).

### J — Cafetería
- ☐ **NPC de recepción** — ancla `J_Cafeteria-P1-Recepcion-NPC_Anchor` (`J_CAFE_NPC_RECEPCION`).
  - Da la bienvenida e informa: horarios, menú, dónde está la barra.
  - El personaje (modelo + diálogo) se crea en Unity sobre el ancla.
- ☐ Recepción — `J_CAFE_RECEPCION` (info).
- ☐ **Barra** — `J_CAFE_BAR` (comprar con monedas ganadas).
- ☐ Mesas y sillas (sentarse) — `J_CAFE_Px_MESA_nn`, `J_CAFE_Px_MESA_nn_SILLA_k`.
- ☐ Taburetes de barra — `J_CAFE_BAR_TABURETE_nn`.

### I — Sala de Pitch
- ☐ Pantallas de las estaciones: video/diapositivas de cada proyecto.
- ☐ Temporizador de pitch, votación o puntaje del jurado, pantalla principal para la presentación.
- ☐ Botón VR de cada estación inicia el pitch.

### H — Centro de Innovación
- ☐ Panel de bienvenida; cuadros del portafolio (clic → ficha del proyecto).
- ☐ Impresoras 3D animadas, cortadora láser.
- ☐ Agendar asesoría en la oficina; vitrina con fichas.

### G — Feria (stands IA, IoT, REDES, ROBÓTICA, SEGURIDAD, VR LAB)
- ☐ Panel informativo por stand.
- ☐ "Pasaporte" de sellos al visitar todos los stands.
- ☐ Mini-quiz por stand.

### E — Salas (CI + SR1/SR2)
- ☐ Pizarras y post-its interactivos.

## 4. Gamificación y datos (Fase 4)
- ☐ Puntos por visitar secciones, completar quizzes y participar en el pitch.
- ☐ Monedas para la cafetería; **ranking**.
- ☐ Persistencia: Unity Gaming Services (Authentication, Cloud Save, Leaderboards, Economy) — verificar compatibilidad WebGL; respaldo local con PlayerPrefs. Alternativas: Firebase (puente JS) o PlayFab.
- ☐ Almacenar las **ideas del NPC IA** (sección F) en la misma base de datos.

## 5. Build y publicación (Fase 5)
- ☐ Build WebGL por sección para probar; luego el parque completo.
- ☐ Ajustes para itch.io: compresión con Decompression Fallback, memoria, texturas comprimidas; revisar límites de tamaño vigentes.
- ☐ Optimización: fusionar mallas por material, LODs, oclusión de interiores, GPU instancing para sillas/mesas repetidas.
