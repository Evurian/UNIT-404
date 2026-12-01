# Integración del trabajo del Integrante 1 (semana 13)

Jugador UNIT-404 con modelo 3D, carpeta de chips, fijación de objetivo, puntos de control, reaparición y guardado. Todo está en la rama `integrante-1`.

## 1. Qué hay en la rama

| Sistema | Archivos | GDD |
|---|---|---|
| Vuelo, vidas, puntaje, combustible, colisiones por tag | `Scripts/PlayerController.cs`, `PlayerHealth.cs`, `FuelSystem.cs`, `PlayerCollisions.cs` | 5.1 a 5.3, 5.9 |
| Carpeta de 3 chips (J, K, L) y los 13 chips | `Scripts/Chips/` (`ChipCatalog`, `ChipLoadout`, `ChipAbilities`, `ChipFolderUI`, `PulseProjectile`, `ChipPickup`) | 6 |
| Fijar objetivo (Q, solo 3D) | `Scripts/TargetLock.cs` | 5.1 |
| Terminales, reaparición, combustible mínimo | `Scripts/PlayerRespawn.cs` | 5.6, 5.7 |
| Glifos, chip del guardián, guardado al terminar | `Scripts/PlayerProgress.cs`, `Scripts/SaveSystem.cs` | 3.3, 12 |
| Modelo 3D, llamas, giro en 2.5D, golpe | `Scripts/PlayerVisual.cs`, `Modelos/UNIT404.fbx`, `Materiales/` | 4 |
| HUD de prueba | `Scripts/DebugHud.cs` | — |
| Contrato con enemigos y HUD | `Assets/Shared/Scripts/GameEvents.cs`, `CombatInterfaces.cs`, `LocalTime.cs` | — |

El prefab es `Assets/Integrante1/Prefabs/UNIT-404.prefab`. El modelo sale de `unit_juego.blend` (1 m de diámetro, frente hacia +Z, ~50k triángulos).

## 2. Menú UNIT-404 (editor)

| Opción | Para qué |
|---|---|
| Insertar jugador en niveles | Pone el prefab en cada escena `NivelN_*` sobre `PlayerStart`, configura `LevelSettings` (2.5D en niveles 1-2, número de nivel), conecta la cámara y borra el `JugadorTemporal`. |
| Actualizar prefab del jugador | Agrega al prefab los componentes que falten. |
| Conectar modelo 3D al prefab | Vuelve a poner `UNIT404.fbx` en el prefab con sus materiales. Usar si se reexporta el modelo. |
| Crear punto de control de prueba | Agrega una terminal (tag `Checkpoint`, trigger 1x4x1) junto al jugador. |
| Borrar progreso guardado | Borra las claves `u404.*` de PlayerPrefs. |

## 3. Controles

Espacio impulso · A/D girar (W/S inclinar en 3D) · J, K, L chips · Q fijar objetivo · E terminal / cerrar carpeta · Esc pausa (Integrante 4).

## 4. Lo que necesita cada integrante

**Integrante 2 (jefes 1-4, enemigos, rituales)**
- Implementar las interfaces de `docs/ACUERDOS.md` §5.1. Sin `IDamageable` los chips no hacen daño.
- Lanzar `GameEvents.RaiseBossDefeated()` al vencer al jefe: el jugador recibe el chip del guardián.
- Escuchar `OnPlayerRespawned` para devolver al jefe a la fase 1 con toda la vida.
- Mover enemigos y proyectiles con `LocalTime.Delta(...)` para que funcione el Ralentí cronal.
- Criaturas invocadas: `ChipPickup.Spawn(ChipId.PulsoTriple, posicion)` suelta un chip de apoyo.
- Escuchar `OnVisionActivated` para mostrar los campos de visión de los Observadores.

**Integrante 3 (jefes 5-8, niveles 5-8)**
- Igual que el Integrante 2 para Camazotz, Tezcatlipoca, Supay y El Olvido (Camazotz: `IRevealable`).
- Terminales: objetos con tag `Checkpoint`, collider trigger, nombres `Checkpoint_1` (mitad) y `Checkpoint_2` (puerta de la arena).
- Portal: tag `Plataforma`, collider sólido; el nivel termina al aterrizar a menos de 3 m/s y menos de 35° de inclinación.

**Integrante 4 (niveles 1-4, HUD, pantallas)**
- HUD: suscribir `HudExtrasView` a `OnChipSlotChanged`, `OnChipUsed`, `OnChipObtained`, `OnLockOnChanged` y `OnGlyphsChanged`. Después se puede quitar `DebugHud`.
- "Sistema caído": en `FallScreen.Retry()` llamar a `player.GetComponent<PlayerRespawn>().RespawnNow(true)` en vez de mover al jugador a mano.
- Menú de inicio: "Nueva partida" → `SaveSystem.NewGame()`; "Continuar" visible si `SaveSystem.HasProgress`, y carga el nivel `SaveSystem.NextLevel`.
- **Conflicto de teclas:** `HudEventSimulator` usa **L** para completar el nivel y L es la ranura 3 de chips. Quitar el simulador al integrar.
- La carpeta de chips (`ChipFolderUI`) es provisional (IMGUI): se puede rehacer leyendo `ChipLoadout.Owned` y llamando a `ChipLoadout.Equip(ranura, chip)`.

## 5. Cómo integrar

1. Fusionar `integrante-1` en `main`.
2. Abrir el proyecto y correr **UNIT-404 → Insertar jugador en niveles**.
3. Probar cada nivel: Espacio, J, una terminal con E, chocar y morir para reaparecer.

## 6. Pendiente del Integrante 1 (semana 14)
- Lógica de sellos (80% de puntaje, 8 glifos, sin rituales completados) y logros.
- Ajuste de combustible y dificultad con el juego completo.
