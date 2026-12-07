# Acuerdos del equipo UNIT-404

## 1. Versión de Unity
- Versión acordada: **Unity 6000.3.23f1**. **Todos usan exactamente la misma versión.**
- Unity 6 usa `linearDamping` / `angularDamping`.
- Plantilla: URP (el proyecto se creó con URP; ya no es 3D Built-in).
- Project Settings: Version Control = Visible Meta Files, Asset Serialization = Force Text, Active Input Handling = Both.

## 1.1 Git LFS (obligatorio)
Modelos, texturas, audio, fuentes y archivos de Blender (`*.fbx`, `*.png`, `*.wav`, `*.ttf`, `*.blend`, entre otros) se guardan con Git LFS. La lista completa está en `.gitattributes`. **Sin `git-lfs` instalado esos archivos llegan como un texto de unas 130 bytes y Unity no carga los modelos ni los sonidos.**

1. Instalar una vez por computadora:
   - Windows: Git for Windows ya lo incluye; si falta, usar el instalador de <https://git-lfs.com>.
   - Ubuntu/Debian: `sudo apt install git-lfs`
   - macOS: `brew install git-lfs`
2. Activar, dentro de la carpeta del proyecto: `git lfs install`
3. Descargar los archivos reales (también después de cambiar de rama si algo falta): `git lfs pull`
4. Comprobar: `git lfs ls-files` lista los archivos; un asterisco (`*`) indica que el archivo real está descargado y un guion (`-`) que solo está el puntero.

Reglas:
- Instalar `git-lfs` **antes** de agregar archivos binarios; si no, entran como archivos normales y hacen crecer el repositorio para siempre.
- No quitar reglas de `.gitattributes`.
- La cuota gratuita de LFS es limitada: no subir renders, videos ni archivos temporales (`*.blend1`).

## 2. Tags
`Player`, `Fragmento`, `Propulsor`, `Obstaculo`, `Contaminacion`, `Observador`, `Enemigo`, `Jefe`, `Chip`, `Glifo`, `Checkpoint`, `Plataforma`

## 3. Capas (Layers)
`Player`, `Enemigo`, `Jefe`, `Proyectil`, `Entorno`, `Coleccionable`

## 4. Escenas
`Inicio`, `Carga`, `Nivel1_Mesopotamia`, `Nivel2_Egipto`, `Nivel3_Grecia`, `Nivel4_China`, `Nivel5_Mayas`, `Nivel6_Aztecas`, `Nivel7_Incas`, `Nivel8_Archivo`, `Creditos`

Escenas del flujo (Integrante 4): `Introduccion`, `Transicion1_Mesopotamia` a `Transicion8_Archivo` (una antes de cada nivel; las de los niveles 5-8 se generan desde las escenas del Integrante 3), `Despedida` y `Cierre`. El orden está en `SceneFlow.Story`; las escenas de los niveles 5-8 están en `Assets/Integrante3/Niveles/Escenas/`.

Escenas de prueba personales: `Test_Integrante1` a `Test_Integrante4`.

## 5. Eventos comunes (`GameEvents`)
Semana 12: `OnLivesChanged(int)`, `OnScoreChanged(int)`, `OnFuelChanged(float)`, `OnPlayerHit`, `OnPlayerDied`, `OnBossDefeated`, `OnLevelCompleted`

Semana 13 (los lanza el jugador, Integrante 1, salvo que la tabla diga otra cosa):

| Evento | Cuándo | Quién lo escucha |
|---|---|---|
| `OnChipSlotChanged(int ranura, string nombre, int costo)` | Al equipar o vaciar una ranura (0-2). Nombre `""` = vacía | HUD (`HudExtrasView.SetChip`) |
| `OnChipUsed(int ranura, float recarga)` | Al usar un chip | HUD (barra de recarga) |
| `OnChipObtained(string nombre)` | Al recoger un chip nuevo | HUD (animación "Nuevo chip") |
| `OnLockOnChanged(bool)` | Al fijar o soltar objetivo (Q) | HUD (`HudExtrasView.SetLockOn`) |
| `OnGlyphsChanged(int recogidos, int total)` | Al empezar el nivel y al recoger un glifo | HUD (`HudExtrasView.ShowGlyphs`) |
| `OnCheckpointActivated(int indice)` | Al activar una terminal con E (0 = mitad, 1 = puerta de la arena) | HUD, Ada |
| `OnPlayerRespawned` | Al reaparecer | Jefes: volver a la fase 1 con toda la vida |
| `OnVisionActivated(float segundos)` | Chip Visión | Observadores: mostrar su campo de visión |
| `OnAnomalyChanged(float 0-100)` | Cuando cambia la anomalía; lo lanza `Anomalia` (Integrante 2, que también conserva su propio evento `OnAnomaliaCambiada`), con 0 tras la invocación | HUD (`HudExtrasView.SetAnomaly`) |

Semana 14:

| Evento | Cuándo | Quién lo lanza / escucha |
|---|---|---|
| `OnRitualCompleted` | El sacerdote termina la ceremonia y aparece la criatura | Lo lanza el Integrante 2; lo cuenta `AchievementTracker` (sello "sin ritual" y logro Fantasma) |
| `OnRitualInterrupted` | Se derrota o interrumpe al sacerdote a tiempo | Lo lanza el Integrante 2; 5 acumulados dan el logro Interruptor |
| `OnAchievementUnlocked(string)` | Se obtiene un logro nuevo | Lo lanza `AchievementTracker`; el toast del Integrante 4 (`AchievementToast`) lo escucha |

Jefes del Integrante 3 (`JefeBase` con espacio de nombres `Unit404.Integrante3.Jefes`): `OnVidaCambiada(vida, máxima)` y `OnFaseCambiada(fase)` los escucha la barra de vida del HUD (`BossBarView`); `JefeOlvido.OnBorrarInterfaz(0-1)` atenúa el HUD. Los jefes del Integrante 2 usan un `JefeBase` global distinto: en código que toque ambos hay que calificar el tipo.

Los eventos son estáticos y sobreviven al cambio de escena: todo suscriptor debe desuscribirse en `OnDisable`.

## 5.1 Contrato de combate (`Assets/Shared/Scripts/CombatInterfaces.cs`)
Los chips encuentran a sus objetivos por interfaz, en el objeto del collider o en un padre. Cada enemigo implementa solo las que le apliquen:

| Interfaz | La usa | Ejemplo |
|---|---|---|
| `IDamageable.TakeDamage(float)` | Pulso (1), Embestida (3), Cronoespada (4), Llamarada (3/s) | Todos los enemigos y jefes |
| `IStunnable.Stun(float)` | Onda de eco (2 s) | Enemigos, ventanas de castigo |
| `IRevealable.Reveal(float)` | Onda de eco | Camazotz a oscuras, enemigos ocultos |
| `IRitual.IsChanting` / `Interrupt()` | Onda de eco (radio 20 m) | Sacerdote del ritual |
| `IReflectable.Reflect(Vector3)` | Escudo espejo | Proyectiles enemigos |

- Ralentí cronal: enemigos, jefes y proyectiles deben moverse con `LocalTime.Delta(transform.position)` en vez de `Time.deltaTime` (`Assets/Shared/Scripts/LocalTime.cs`). Las animaciones dentro del campo se ralentizan solas.
- Golpes al jugador: colisión o trigger con tag `Enemigo` o `Jefe`. Los proyectiles enemigos van en la capa `Proyectil` (el Escudo espejo los ignora como golpe y los refleja).
- Ejemplo completo: `Assets/Integrante1/Scripts/DummyEnemy.cs`.

## 5.2 Guardado (`SaveSystem`, PlayerPrefs con prefijo `u404.`)
- Se guarda al aterrizar en el portal de llegada (nivel completado, combustible sobrante, glifos, puntaje) y en cada terminal activada (chips y carpeta).
- `SaveSystem.HasProgress` y `SaveSystem.NextLevel` para el botón "Continuar"; `SaveSystem.NewGame()` para "Nueva partida".

## 5.3 Sellos y logros (`AchievementTracker`, `AchievementRules`)
- Sellos por nivel (bits en `SaveSystem.BestSeals`): puntaje ≥ 80%, todos los glifos, ningún ritual completado.
- Logros en PlayerPrefs (`SaveSystem.LoadAchievements`): Primer vuelo, Sin un rasguño, Coleccionista, Fantasma, Interruptor, Administrador, Cazador de dioses, Archivista completo, El siguiente capítulo.
- Se evalúan al lanzarse `OnLevelCompleted`. El nivel 8 completo otorga "El siguiente capítulo".

## 6. Reglas de oro
- Nadie toca `ProjectSettings/TagManager.asset` salvo el Integrante 1.
- Cada quien trabaja solo en `Assets/IntegranteN` y en sus escenas.
- Cada quien trabaja en su rama `integrante-N`; nunca push directo a `main`.

## 7. Añadidos del Integrante 1 (no están en el GDD)
- Invulnerabilidad de 0.5 s tras un golpe (evita varias vidas perdidas por frames seguidos).
- 2.5D: A/D no actúan mientras el robot toca el suelo (es un propulsor). Espacio sí funciona en el suelo.
- 3D: W/S inclinan hasta 30° y el robot se endereza solo al soltar (solo en el aire); A/D giran sobre el eje vertical del mundo, también parado en el suelo. La cámara usa `PlayerController.Yaw3D`.
- 2.5D: A/D fijan un ángulo de inclinación objetivo (máx. 35°) y al soltarlas el robot vuelve a la vertical, para que el impulso no lance de lado.
- Un chip no puede gastar la última unidad de combustible (si no, usarlo apagaría el propulsor y contaría como golpe).
- Pasar por una terminal ya la marca como punto de reaparición; E además guarda combustible y chips y abre la carpeta. Así, morir contra el jefe siempre devuelve a la puerta de la arena aunque no se haya pulsado E.
- 1.5 s de invulnerabilidad al reaparecer.
- En 2.5D no hay fijación de objetivo (Q): se dispara hacia el último lado al que se inclinó el robot.
- Embestida: tocar un Enemigo o Jefe durante el impulso lo daña y no quita vida; los Obstáculos sí dañan.
