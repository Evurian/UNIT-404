# Integración del trabajo del Integrante 4

Qué necesita el equipo para juntar la rama `integrante-4` con las demás: escenas, orden del flujo, dependencias y lo que queda por conectar.

## 1. Escenas en Build Settings (en este orden)

El orden sale de `SceneFlow.BuildOrder` (`Assets/Integrante4/Scripts/Core/SceneFlow.cs`). El menú **UNIT-404 → Integrante 4 → Conectar escenas (Build Settings)** las agrega solo; las escenas de otros integrantes que ya estén en la lista se conservan, pero desactivadas.

| # | Escena | Qué es |
|---|--------|--------|
| 0 | `Inicio` | Menú principal (abre el juego) |
| 1 | `Carga` | Pantalla de carga entre escenas |
| 2 | `Introduccion` | Historia inicial |
| 3 | `Transicion1_Mesopotamia` | Cinemática de la cultura |
| 4 | `Nivel1_Mesopotamia` | Nivel 1 |
| 5 | `Transicion2_Egipto` | Cinemática |
| 6 | `Nivel2_Egipto` | Nivel 2 |
| 7 | `Transicion3_Grecia` | Cinemática |
| 8 | `Nivel3_Grecia` | Nivel 3 (semiabierto 3D) |
| 9 | `Transicion4_China` | Cinemática |
| 10 | `Nivel4_China` | Nivel 4 (semiabierto 3D) |
| 11-18 | `Transicion5_Mayas`, `Nivel5_Mayas` ... `Transicion8_Archivo`, `Nivel8_Archivo` | Cinemática y nivel de cada cultura 5-8 |
| 19 | `Despedida` | Epílogo |
| 20 | `Creditos` | Créditos |
| 21 | `Cierre` | Pantalla final (vuelve a `Inicio`) |

Las escenas del flujo y las transiciones están en `Assets/Integrante4/Scenes/`; los niveles 5-8 están en `Assets/Integrante3/Niveles/Escenas/`. Las transiciones 5-8 se generan con **UNIT-404 → Integrante 4 → Crear cinematicas de transicion (niveles 5-8)** a partir de esas escenas, sin tocarlas. `docs/ACUERDOS.md` §4 ya las incluye.

## 2. Dependencias que tienen que estar en el proyecto

- **TextMesh Pro Essentials** importado en `Assets/TextMesh Pro/` (ya está en la rama). Sin esto, las pantallas y los menús se ven sin texto.
- **Fuentes** en `Assets/Integrante4/Art/Fonts/`: Metamorphous (títulos, SIL OFL) y Kenney Future (texto, CC0), con sus licencias. Si faltan los `.asset` SDF, usar **UNIT-404 → Integrante 4 → Crear fuentes SDF**.
- Unity **6000.3.23f1** con URP (ver `docs/ACUERDOS.md` §1).

## 3. Contrato con los otros integrantes

- **Integrante 1 (jugador):** cada nivel tiene `PlayerStart` y `Main Camera`. `LevelSceneBuilder.BuildAll` llama a `InsertarJugador.Run()`, así que al regenerar cada nivel queda con el prefab `UNIT-404` en `PlayerStart` (el cubo `JugadorTemporal` se borra). La pantalla "Sistema caído" reaparece con `PlayerRespawn.RespawnNow(true)` (vidas, combustible y `OnPlayerRespawned` para el jefe). En `Inicio`, "Jugar" llama a `SaveSystem.NewGame()` y "Continuar" (solo si `SaveSystem.HasProgress`) abre `SaveSystem.NextLevel`.
- **Integrante 2 (jefes):** cada nivel tiene un marcador con tag `Jefe` en la arena (`Tiamat` en el nivel 1, etc.) y una puerta de arena; el reinicio del jefe tras una caída queda a cargo del Integrante 2.
- **Integrante 3 (niveles 5-8):** ya están en `SceneFlow.Story` (con sus transiciones, pantalla de carga, minimapa, pantalla "Sistema caído" y barra de vida del jefe, añadidos con **Completar interfaz de niveles 5-8**). Si se regeneran, hay que volver a correr "Conectar escenas (Build Settings)", "Crear cinematicas de transicion (niveles 5-8)" y "Completar interfaz de niveles 5-8". Para construirlos igual que los niveles 1-4, ver la skill `.claude/skills/unit404-generar-niveles/`.
- Eventos usados: `GameEvents` (`docs/ACUERDOS.md` §5). El HUD escucha vidas, puntaje y combustible, y también chips (`OnChipSlotChanged`, `OnChipUsed`, `OnChipObtained`), objetivo fijado (`OnLockOnChanged`) y glifos (`OnGlyphsChanged`); el narrador escucha `OnLevelCompleted` y `OnGlyphsChanged` (para los glifos de la tarjeta de fin de nivel).

## 4. Solo para pruebas (quitar o ignorar al integrar)

- `HudEventSimulator` ya no se agrega a los niveles: la tecla **L** es la ranura 3 de chips del Integrante 1. Para terminar un nivel hay que aterrizar en el portal (`PortalLlegada`).
- `JugadorTemporal`: el builder lo crea y `InsertarJugador` lo borra al poner el jugador real.

## 5. Cómo regenerar las escenas

Las escenas del Integrante 4 se generan por código; no conviene editarlas a mano porque se pisan al regenerar.

1. **UNIT-404 → Integrante 4 → Crear niveles 1 y 2 (bloques grises)** (`LevelSceneBuilder.BuildAll`): niveles 1-4, cinemáticas y pantallas del flujo. También funciona en batchmode con `-nographics`.
2. **UNIT-404 → Integrante 4 → Renderizar fondos de pantallas** (`ScreenArtBuilder.RenderAndRebuildScreens`): los fondos del menú y de la carga. Necesita GPU (no usar `-nographics`).
3. Tests: Test Runner → EditMode → `Unit404.Integrante4.Tests.EditMode`.

## 6. No subir

- `ProjectSettings/SceneTemplateSettings.json` (lo crea el editor y es local).
- Los cambios de los Volumes (`Assets/Integrante4/Art/Volumes/*.asset`) que aparecen al abrir el editor sin haberlos tocado.
