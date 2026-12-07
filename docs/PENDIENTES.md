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

### Barra de vida de los jefes unificada
- **Qué pasa:** los jefes 1-4 usan `BarraVidaJefe`; los jefes 5-8 usan la barra del Integrante 4 (`BossBarView`).
  Se vio mejor la segunda y se quiere una sola.
- **Qué hay que decidir:** si la postura de Chiyou (que hoy muestra `BarraVidaJefe`) se muestra también en la barra nueva.
- **Se da por resuelto cuando:** los 8 jefes muestran la misma barra.

### Rituales
- **Qué pasa:** `Anomalia.OnAnomaliaLlena` no tiene oyente; los sacerdotes no lanzan `GameEvents.RaiseRitualCompleted`
  ni `RaiseRitualInterrupted`, así que los logros de ritual no se pueden desbloquear.

### Documento de integración
- Falta `docs/INTEGRACION-INTEGRANTE2.md` (los otros tres integrantes ya tienen el suyo).

### Tests que dependen del tiempo real
- Fallaron una vez y pasaron al repetirse: `EnemigoHumanoTests.Arquero_DisparaFlechasQueGolpean`,
  `JefeReinicioTests` (2), `TiamatTests.Barrido_GolpeaAlJugadorEnElSuelo` y
  `ChiyouAnimacionesTests.EnJuego_CadaGolpeDeLaCombinacionReproduceSuAnimacion`. Dependen de que la ventana de Unity
  tenga foco; conviene hacerlos independientes del tiempo real.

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
