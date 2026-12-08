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
