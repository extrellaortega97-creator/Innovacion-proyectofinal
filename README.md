# Parque Tecnológico Virtual TECSUP – Proyecto de Innovación (Grupo 2 · IDEATEC)

Recorrido 3D del parque tecnológico de TECSUP Arequipa, con una Sala de Pitch para practicar presentaciones de emprendimiento.

| Carpeta / archivo | Contenido |
|---|---|
| `Parque_Maestro.blend` | Modelo maestro en Blender |
| `Parque_Tecnologico_FrameVR3.glb` + `__nm.glb` | Entorno y navmesh para FrameVR |
| `FRAMEVR/` | Assets de la Sala de Pitch para FrameVR (libros, paneles, video, simulador web, agente IA) y guía PDF |
| `FrameVR_SalaPitch/` | Paquete ZIP de assets |
| `FrameVR_Automatizacion/` | Scripts de prueba de la API de FrameVR (la clave NO se sube) |
| `ParqueVR_Unity/` | Proyecto Unity 6 (URP, WebGL) |
| `Exports/` | GLB por sección para Unity + `exportar_unity.py` |
| `BITACORA_PROYECTO.md` | Historial de cambios |

## Notas
- Unity regenera `Library/` al abrir el proyecto (la primera vez tarda).
- Los paquetes descargados (Quaternius, KayKit, Stylized Nature MegaKit) no se suben por tamaño; se descargan de sus sitios oficiales.
- Simulador web: `FRAMEVR/Assets_FrameVR_SalaPitch/04_Web_Interactivo/simulador-pitch/index.html`.
