# Guía: agregar personajes (skins) al Parque Tecnológico Virtual

En el juego: tecla **C** (o Opciones → *Personaje*) cambia de personaje; **V** cambia entre 1.ª y 3.ª persona. La elección se guarda en el navegador.

## Personajes incluidos (11, Quaternius *Ultimate Modular Men*, CC0)
Estudiante Casual (por defecto), Estudiante Hoodie, Técnico Taller, Terno Ejecutivo, Astronauta, Aventurero, Granjero, Playa, Punk, Rey y SWAT. Los 4 modelos hechos en Blender se retiraron (están en `Recursos_Personajes/Generados_por_Claude/`).

## Cómo agregar uno nuevo
1. Descarga el modelo en **glTF/GLB** (recomendado) o FBX.
2. Cópialo en `ParqueVR_Unity/Assets/Parque/Avatar/Skins/` (el nombre del archivo es el nombre que se ve en el juego: `Profesor_Casual.glb` → "Profesor Casual").
3. Pide a Claude "corre setup" (o en Unity ejecuta el Setup del parque). El Setup lo escala a 1.75 m, lo apoya en el piso y lo agrega a la lista.
4. Si el modelo trae animaciones con nombres *Idle / Walk / Run / Sit*, se usan solas (tercera persona). Los modelos con esqueleto en 1.ª persona solo proyectan sombra; los de piezas (los nuestros) muestran piernas y zapatillas.

## Fuentes gratuitas recomendadas (estilo estudiante/casual, poco peso)
| Fuente | Qué tiene | Licencia | Formato |
|---|---|---|---|
| Quaternius — *Universal Base Characters* (quaternius.com / quaternius.itch.io) | 6 personajes base (normal y adolescente, hombre/mujer) con animaciones | CC0 | glTF, FBX |
| Quaternius — *Ultimate Modular Men / Women* y *Universal Animation Library* | ropa casual, animaciones de caminar/correr/sentarse | CC0 | glTF, FBX |
| Kenney — *Animated Characters 1/2/3*, *Mini Characters* (kenney.nl) | humanos simples con 3 animaciones y varias skins | CC0 | FBX/GLB |
| Polygonal Mind — *100 Avatars* (R1/R2) | 167 avatares con esqueleto humanoide | CC0 | FBX, glTF |
| Unity Asset Store (gratis): *City-Themed Low-Poly Characters*, *Low Poly Character Pack*, *Character Pack – Lowpoly FREE*, *(URP) Casual Boy & Girl* | personajes urbanos/casuales | EULA Asset Store | prefab (se agrega con Package Manager) |
| Mixamo (mixamo.com, cuenta Adobe gratis) | personajes y miles de animaciones; sirve para animar cualquier modelo | uso libre en juegos, no redistribuir archivos sueltos | FBX |

Evitar: modelos 4K/realistas (decenas de miles de triángulos y texturas de 2048+) porque WebGL en laptops sencillas se pone lento.
