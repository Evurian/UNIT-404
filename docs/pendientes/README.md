# Pendientes de integración

Cambios que un integrante pide a otro para conectar su trabajo. Cada punto dice qué se pide, dónde, por qué
y cuándo se da por resuelto. La lista general tras unir las ramas sigue en `docs/PENDIENTES.md`.

## Para el Integrante 4: conectar el Mapa de niveles (selector de niveles)

**Pide:** Integrante 1 (rama `integrante-1`). **Estado:** pendiente de acuerdo del grupo.

### Qué hay hecho (Integrante 1)
- Escena `Assets/Integrante1/Scenes/Mapa.unity`: selector de niveles en vista frontal 2.5D, con las 8 islas en
  fila. El robot se mueve con A/D, Enter entra al nivel y Esc vuelve a Inicio. Muestra, por nivel, los glifos
  (`5/8`), los sellos, si el guardián está vencido y el mejor puntaje. Se rehace con
  "UNIT-404 > Construir escena Mapa (selector de niveles)".
- Guardado por nivel en `SaveSystem`: desbloqueos, récords y combustible sobrante de cada nivel. Rejugar un nivel
  no cambia el combustible con el que empiezan los demás ni hace retroceder la historia.
- `Assets/Integrante1/Scripts/Mapa/PuenteMapa.cs`: conecta el Mapa con tu flujo **sin tocar tus archivos**:
  - "Continuar" en Inicio abre el Mapa.
  - Un nivel rejugado desde el Mapa vuelve al Mapa al pulsar Continuar en el resumen, sin la transición de la
    cultura siguiente.
  - Jugar un nivel por primera vez sigue la historia como siempre.
- **El puente solo actúa si `Mapa` está en la lista de escenas del build.** Mientras no lo esté, el juego se
  comporta exactamente como ahora.

### Qué se pide
1. **Añadir `Mapa` a `SceneFlow.BuildOrder`** (`Assets/Integrante4/Scripts/Core/SceneFlow.cs`), justo después de
   `Loading` ("Carga"). No va en `Story`, porque el Mapa no forma parte de la secuencia de la historia.
   ```csharp
   static string[] BuildList()
   {
       var list = new string[Story.Length + 2];
       list[0] = Start;
       list[1] = Loading;
       list[2] = "Mapa";   // selector de niveles (Integrante 1)
       Array.Copy(Story, 1, list, 3, Story.Length - 1);
       return list;
   }
   ```
2. **Encontrar la escena** en `FlowSceneBuilder.ScenePath`: ya busca por nombre fuera de tu carpeta (como los
   niveles 5-8), así que no debería hacer falta tocarlo. Después ejecuta
   "UNIT-404 > Integrante 4 > Conectar escenas (Build Settings)".
3. *(Opcional, más limpio)* En `StartMenu.Continue`, ir al Mapa directamente:
   ```csharp
   public void Continue() => SceneLoader.Go("Mapa");
   ```
   Con este cambio, `PuenteMapa` deja de recablear el botón y solo se encarga de las rejugadas. Si prefieres que
   la vuelta al Mapa tras una rejugada también sea tuya, la otra opción es que `LevelNarrator.Continue` consulte
   `PuenteMapa.ReplayLevel`. Lo acordamos.

### Por qué no lo hace el Integrante 1
- `SceneFlow`, `StartMenu`, `LevelNarrator` y la lista de escenas del build son del Integrante 4.
- Tu test `BuildSettings_StartAtInicioAndHoldEveryFlowSceneInOrder` exige que las escenas activas sean
  exactamente `SceneFlow.BuildOrder`. Activar el Mapa por fuera rompería ese test, y tu menú "Conectar escenas"
  lo volvería a desactivar.
- Para probar antes del cambio existe "UNIT-404 > Mapa: activar en el build" / "Mapa: quitar del build" (solo
  para pruebas locales: mientras el Mapa está activo, tu test falla).

### Para darlo por resuelto
- `SceneFlowTests` pasa con `Mapa` en la lista, en la posición 2 (después de Inicio y Carga).
- Partida nueva → completar el nivel 1 → volver a Inicio → "Continuar" abre el Mapa con el nivel 2 disponible.
- Rejugar el nivel 1 desde el Mapa → al terminar, "Continuar" del resumen vuelve al Mapa con el récord de glifos
  actualizado.
- Jugar el nivel 2 por primera vez desde el Mapa → pasa por su transición y, al terminar, sigue la historia.
- `SelectorNivelesTests` (EditMode, Integrante 1) pasa entero, incluido
  `Recorrido_PartidaNuevaCompletarRejugarYVolverAlMapa`.

### Ajustes visuales que quedan por acordar con el grupo
La fase 3 cumple lo básico. Lo que el grupo quiera cambiar del aspecto del Mapa (cámara, neblina, textos,
piezas recicladas) se hace en `Assets/Integrante1/Editor/ConstruirMapa.cs` y se regenera con su menú.
