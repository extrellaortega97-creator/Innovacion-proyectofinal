# Kit Unity — Parque Tecnológico Virtual (Fase 1)

## Principio: el modelo 3D puede cambiar
El modelo en Blender **seguirá mejorándose** (interiores de secciones no trabajadas, ajustes, etc.).
Por eso Unity **no guarda lógica dentro del modelo** ni se enlaza a mano:

| Capa | Dónde vive | Se rehace al cambiar el modelo |
|---|---|---|
| Geometría y materiales | `Exports/Unity/Parque_<Sección>.glb` (uno por sección) | Sí: se reexporta y reimporta solo la sección cambiada |
| Datos de interacción | `Exports/Unity/interacciones.json` (nombre + `interact_id` + tipo + textos) | Sí, automático en cada exportación |
| Lógica (C#) y contenido (diálogos, videos, quizzes) | Proyecto Unity (`Assets/Parque/...`) | **No**: se conserva |
| Enlace modelo ↔ lógica | Menú **Parque ▸ Enlazar interacciones y colisiones** | Se vuelve a ejecutar (es idempotente) |

**Reglas para que nada se rompa:** mantener estables los nombres de los objetos interactivos y sus `interact_id`; los objetos nuevos que deban interactuar llevan la propiedad `interact_id` en Blender.

## Decisiones (Fase 1)
- **Editor:** Unity **6000.6.2f1** (ya instalado en la PC). Es una versión *Update* de Unity 6, lista para producción. Alternativa conservadora: 6.3 LTS (soporte hasta dic. 2027).
- **Render:** URP (plantilla *Universal 3D*), adecuado para WebGL.
- **Importación del modelo:** **glTFast** (`com.unity.cloud.gltfast`): importa GLB directamente, conserva jerarquía y nombres de nodos y respeta materiales PBR, alfa en recorte (MASK, árboles) y transparencias (vidrio). Frente a FBX evita una conversión extra y es el mismo archivo que se usa en FrameVR. Las propiedades personalizadas viajan en `interacciones.json` (más simple y robusto que leer `extras` con un add-on).
- **Controlador:** Starter Assets (First/Third Person) de Unity: Input System + Cinemachine 3.
- **Publicación:** WebGL en itch.io (límites HTML5: 1000 archivos, 500 MB por zip, 200 MB por archivo). Los 10 GLB suman ~27 MB.

## Pasos para crear el proyecto (5 minutos)
1. **Unity Hub ▸ New project ▸ Universal 3D**, editor **6000.6.2f1**, nombre `ParqueVR_Unity`, ubicación `C:\Poryecto-Innovacion`.
2. **Window ▸ Package Manager ▸ + ▸ Install package by name…** → `com.unity.cloud.gltfast`.
3. **Asset Store** (con tu cuenta): agregar **Starter Assets – FirstPerson** y **Starter Assets – ThirdPerson** e importarlos (acepta instalar Input System / Cinemachine cuando lo pida).
4. Copiar `UnityKit/Assets/Parque` dentro de `ParqueVR_Unity/Assets/`.
5. Crear `Assets/Parque/Modelos/` y copiar ahí los `.glb` y `interacciones.json` de `Exports/Unity/`.
6. Arrastrar los 10 GLB a una escena `Parque.unity`, agregar el jugador de Starter Assets (tag `Player`) y ejecutar **Parque ▸ Enlazar interacciones y colisiones**.

> Claude puede hacer los pasos 4–6 y la configuración de la escena; los pasos 1–3 requieren tu cuenta de Unity/Asset Store.

## Scripts incluidos (`Assets/Parque/Scripts`)
- `Runtime/InteraccionesData.cs` — lee `interacciones.json`.
- `Runtime/Interactable.cs` — componente por objeto (`interactId`, `tipo`, `textoBoton`, `dialogo`, `radio`, evento `onInteractuar`).
- `Runtime/InteractionManager.cs` — raycast desde la cámara, aviso "Presiona E — …", despacho por tipo.
- `Runtime/InteractionUI.cs` — aviso, panel de diálogo, botón de saludo de NPC y panel placeholder del chat IA.
- `Runtime/NPCProximityGreeter.cs` — al acercarse al NPC aparece el botón (p. ej. **"Bienvenido a la cafetería"**) y el NPC gira hacia el jugador.
- `Editor/ParqueEnlazador.cs` — enlaza interacciones por nombre y agrega colisiones (MeshCollider en arquitectura, BoxCollider en interactivos).

## Volver a exportar desde Blender
Abrir `Parque_Maestro.blend` ▸ Scripting ▸ abrir `Exports/exportar_unity.py` ▸ *Run Script*.
Para exportar solo algunas secciones: `SOLO = ["J_Cafeteria"]`.


> **OBSOLETO (23 nov 2026):** este kit fue reemplazado por el proyecto `ParqueVR_Unity`. Ver `BITACORA_PROYECTO.md`.
