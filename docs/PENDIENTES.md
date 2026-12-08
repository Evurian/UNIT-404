# Pendientes por integrante

Lista de lo que falta tras unir las cuatro ramas (rama `integracion-total`). Cada punto dice qué se vio, dónde
y cuándo se da por resuelto. El control 3D del robot, que antes estaba en `PENDIENTES-INTEGRANTE1.md`, ya quedó
resuelto con la versión del Integrante 1.

## Integrante 1 (jugador, chips, logros)

### El botón E del menú de chips no responde
- **Qué pasa:** en la build integrada la tecla E no abre el menú de chips. Antes sí abría.
- **Dónde:** `Assets/Integrante1/Scripts/ChipFolderUI.cs` (y su uso en `PlayerRespawn`, que también escucha E).
- **Se da por resuelto cuando:** E abre y cierra el menú en los 8 niveles, incluido junto a un punto de control.

### El menú de chips debe seguir el diseño del juego
- **Qué pasa:** el menú no usa el estilo de la interfaz (pergamino, tipografía y colores del HUD), por eso desentona.
- **Referencia:** `Assets/Integrante4/Editor/UiSkin.cs` (paneles, ranuras) y los textos TextMeshPro del HUD.
- **Se da por resuelto cuando:** el menú usa los mismos paneles, fuentes y colores que el HUD y la pausa.

### Prefab del jugador sin `AchievementTracker`
- **Qué pasaba:** `UNIT-404.prefab` no traía `AchievementTracker` y `PlayerController` lo agregaba en cada ejecución con un aviso
  en la consola. Ya se agregó al prefab y a la herramienta "Actualizar prefab del jugador" (`ActualizarPrefabJugador.cs`),
  ambos del Integrante 1. Queda por revisar que esa herramienta incluya todo componente nuevo que se sume al jugador.

## Integrante 2 (jefes 1-4, Observadores)

Los cuatro puntos quedaron resueltos en la rama `integrante-2`. Detalle en `docs/INTEGRACION-INTEGRANTE2.md`.

### Barra de vida de los jefes unificada — resuelto (5d22c89)
- Los 8 jefes usan `BossBarView`. En los niveles 1-4, `InsertarJefes` la pone con `FlowSceneBuilder.AddBossBar` y
  `BarraVidaJefe` la llena. La postura de Chiyou se muestra como una línea fina dorada bajo la vida.

### Rituales — resuelto (bf44854)
- `Ritual` escucha `Anomalia.OnAnomaliaLlena`: el sacerdote más cercano canta 5 s; un golpe, su derrota o la Onda de
  eco lo interrumpen (`RaiseRitualInterrupted`); si termina, aparece una criatura que suelta 2 fragmentos
  (`RaiseRitualCompleted`).

### Documento de integración — resuelto
- `docs/INTEGRACION-INTEGRANTE2.md`.

### Tests que dependen del tiempo real — resuelto (90d025e)
- Las pruebas en Play usan un paso de tiempo fijo (`TiempoDePrueba`, `Time.captureDeltaTime = 1/60`). Con el editor
  simulado lento fallaban 7 de 10 (también 5 de `JefeReinicioTests`); ahora pasan todas.

### Pedido al Integrante 4
- Que `LevelSceneBuilder.BuildAll()` llame a `RegenerarNiveles.Insertar()` después de `InsertarJugador.Run()`; si no,
  al regenerar los niveles 1-4 se pierden jefes, Observadores y la barra común (mientras tanto: menú
  **UNIT-404 → Integrante 2 → Regenerar niveles (con jefes y Observadores)**).

## Integrante 3 (niveles 5-8, jefes 5-8)

### Enemigos de nivel
- **Qué pasa:** los niveles 5-8 no tienen los enemigos de nivel (guardias, arqueros y Observadores) que sí tienen los
  niveles 1-4.
- **Se da por resuelto cuando:** cada nivel 5-8 tiene sus enemigos, como los niveles 1-4.

### `JefeBase` con espacio de nombres propio
- `Unit404.Integrante3.Jefes.JefeBase` comparte nombre con el `JefeBase` global del Integrante 2 y obliga a calificar
  el tipo en el código. Conviene renombrarlo o dejarlo siempre bajo su espacio de nombres.

### Cambio hecho en su carpeta durante la integración
- `Assets/Integrante3/Niveles/Scripts/ZonaCaida.cs`: si la escena tiene la pantalla "Sistema caído", es ella quien
  reaparece al jugador. Revisar que no rompa su flujo.
- `RevisionNivel.cs` y `ConstructorNiveles.cs` ahora califican `Jefes.JefeBase`.
