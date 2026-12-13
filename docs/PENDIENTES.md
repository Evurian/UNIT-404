# Pendientes por integrante

Lista de lo que falta tras unir las cuatro ramas (rama `integracion-total`). Cada punto dice qué se vio, dónde
y cuándo se da por resuelto. El control 3D del robot, que antes estaba en `PENDIENTES-INTEGRANTE1.md`, ya quedó
resuelto con la versión del Integrante 1.

## Integrante 1 (jugador, chips, logros)

Sin pendientes abiertos. Resuelto:

- **Tecla E:** abre y cierra la carpeta de chips en cualquier momento del nivel (no en pausa, en "Sistema caído" ni
  tras completar el nivel). Junto a un punto de control sigue activando la terminal, que guarda y abre la carpeta.
  La recarga ahora es de cada chip: cambiarlo de ranura no la reinicia.
- **Diseño del menú:** usa el panel, el pergamino, las ranuras, las fuentes y los colores del HUD
  (`ChipFolderUI.cs`; los recursos se asignan con "UNIT-404 > Actualizar prefab del jugador").
- **Prefab del jugador:** tiene los mismos componentes que agrega `PlayerController`; no faltaba ninguno.

Pruebas: `Assets/Integrante1/Editor/Tests/CarpetaChipsTests.cs` (los 8 niveles).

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
