# Integración del trabajo del Integrante 3

Jefes 5 a 8 (Camazotz, Tezcatlipoca, Supay, El Olvido) y niveles 5 a 8 (Mayas, Aztecas, Incas, Archivo). Todo está en `Assets/Integrante3/` y en la rama `integrante-3`.

## 1. Escenas

| Escena | Recorrido | Jefe en la arena |
|---|---|---|
| `Nivel5_Mayas` | Selva, plaza central, cancha de pelota con cenote, Casa de los Murciélagos, cima de la pirámide | Camazotz |
| `Nivel6_Aztecas` | Calzada, chinampas y canales, mercado, Templo Mayor, adoratorio | Tezcatlipoca |
| `Nivel7_Incas` | Terrazas agrícolas, sector urbano, puente de cuerda, Intihuatana, cima | Supay |
| `Nivel8_Archivo` | Entrada con estanterías móviles, sala de las páginas, pasillo de tinta, Libro gigante, Libro restaurado | El Olvido |

Están en `Assets/Integrante3/Niveles/Escenas/`. Siguen la receta de los niveles 1-4 del Integrante 4: recorrido de unos 190 m en +X, vuelo 3D con camino de 8 m, 8 glifos, `Checkpoint_1` (mitad) y `Checkpoint_2` (puerta de la arena), arena entre x 120 y 160, `PortalLlegada` (tag `Plataforma`, sólido), seis límites invisibles y una zona de caída.

## 2. Cómo regenerarlas

Las escenas se generan por código; no se editan a mano.

1. **UNIT-404 → Integrante 3 → Crear niveles 5 a 8 (bloques grises)** (`Unit404.Integrante3.Herramientas.ConstructorNiveles.ConstruirTodo`). Funciona en batchmode con `-nographics`.
2. Tests: Test Runner → EditMode → `Unit404.Integrante3.Tests.EditMode` (incluye `Nivel_TieneLaIntegracionDeLosNiveles1a4`), y los de interfaz del Integrante 4 (`Levels5to8InterfaceTests`).

## 2.1 Arte de los niveles

Kits de Blender con la skill `unit404-niveles-blender` del Integrante 4, **sin editarla**: `Assets/Integrante3/Art/Herramientas~/kits_integrante3.py` importa su `kits.py`, añade las culturas `mayas`, `aztecas`, `incas` y `archivo` a sus tablas y llama a su `build()`.

```
blender -b --python Assets/Integrante3/Art/Herramientas~/kits_integrante3.py -- --culture mayas
```

| Cultura | Piedra | Remates | Acento (grietas de la arena) |
|---|---|---|---|
| Mayas | Caliza tallada | Estuco rojo con bandas de jade | Jade `#33D17A` |
| Aztecas | Tezontle rojo | Estuco blanco con bandas turquesa | Turquesa `#21C7E0` |
| Incas | Andesita gris | Piedra ocre | Oro `#FFC233` |
| Archivo | Madera oscura | Pergamino con líneas de tinta | Violeta `#9B7BFF` |

Salida en `Assets/Integrante3/Art/<Cultura>/` (FBX y mapas a 2048, unos 93 MB por cultura en LFS) y `Art/BlenderSource~/<cultura>_kit.blend`. El constructor viste cada bloque con la pieza que indica su nombre (patrón de `ApplyKit`), el bloque queda como collider invisible y el arte nunca sobresale de él (test `ArteNivelesTests`). Árboles, chinampas, puestos, libro, adoratorios y piezas móviles conservan su forma y color.

### Elementos de juego

`Art/Herramientas~/elementos_integrante3.py` hace lo mismo con `elements.py` de la skill (sin editarla): fragmento, anillo Propulsor, glifo, terminal de checkpoint y arco del portal en las cuatro culturas, más piezas propias. El glifo y el arco tienen versión propia por cultura (panel de glifos maya, códice azteca, quipu inca, ficha de pergamino; arco falso maya, almenas aztecas, portada trapezoidal inca, arco de libros).

```
blender -b --factory-startup --python Assets/Integrante3/Art/Herramientas~/elementos_integrante3.py -- --culture mayas
```

| Cultura | Piezas propias (objeto del nivel) |
|---|---|
| Mayas | pelota de hule (`Pelota_`), estalactita (`Estalactita_`), liana (`Liana_`), estela (`Estela_`), tronco de ceiba (`Tronco_`), copa (`Copa_`) |
| Aztecas | canoa (`Canoa_`), puesto del tianguis (`Puesto_`), chinampa (`Chinampa_`), adoratorios de Tláloc y Huitzilopochtli (`Adoratorio_`) |
| Incas | roca (`Roca_`), tramo del puente de ichu (`Puente_Tablon_`) |
| Archivo | página voladora (`Pagina_Voladora_`), estantería móvil (`Estanteria_Movil_`), atril (`Atril_`) |

Mapas a 512, unos 15 MB en total. El constructor (`Elementos`, como `ApplyElements` del Integrante 4) pone cada modelo como hijo de su primitiva llenando su caja: la primitiva conserva collider, tag y comportamiento, así el arte se mueve con los obstáculos y se oculta con los recolectables. Las puertas de checkpoint, que cruzan todo el camino, llevan una terminal a cada lado. La plataforma del portal se viste con la losa de la arena y el faro brilla en el acento. Tests: `ArteNivelesTests.Elemento_*`.

### Paisaje de fondo, cielo y bruma

`Art/Herramientas~/fondos_integrante3.py` usa `backdrops.py` de la skill (sin editarla): añade las cuatro culturas a sus colores y cambia en memoria su `build_layer` por uno que dibuja las culturas nuevas. Tres capas de 60 m por cultura (cerca, media, lejos), solo albedo.

```
blender -b --factory-startup --python Assets/Integrante3/Art/Herramientas~/fondos_integrante3.py -- --culture incas
```

| Nivel | Cerca | Media | Lejos |
|---|---|---|---|
| 5 Mayas | milpa, sacbé y selva | ciudad maya (pirámides, palacio, juego de pelota) | gran templo sobre colinas de selva |
| 6 Aztecas | chinampas, tules y canoas | ciudad blanca sobre el lago, templo de Ehécatl, acueducto | Templo Mayor y volcanes nevados |
| 7 Incas | valle del Urubamba y andenes con qolqas y llamas | Huayna Picchu entre nubes | cordillera nevada y mar de nubes |
| 8 Archivo | estanterías gigantes, escaleras y mesas de lectura | pasillos de estanterías con pasarela y lámparas | torres de estanterías y un libro gigante flotando |

El constructor (`Paisaje`, como `Backdrop`/`Terrain`/`CultureDayLook` del Integrante 4) repite las capas a los dos lados del camino, pone terreno fuera del camino y entre el camino y los límites (con la boca del cenote abierta), y da a cada cultura su cielo degradado y su bruma (tabla `Ambientes`). En el nivel 7 el camino va sobre una meseta de roca y el valle queda 30 m abajo, abierto bajo el puente. Test: `ArteNivelesTests.Paisaje_QuedaFueraDelCaminoYNoChoca`.

Las montañas nevadas (cordillera inca y volcanes aztecas) son una sola malla de facetas (`montana_nevada`): la nieve va pintada en sus propias caras sobre una línea de nieve irregular, con lenguas por las quebradas, y el Popocatépetl tiene cráter. Antes la nieve era un cono aparte y la roca asomaba gris a través de ella cerca de la cima.

### Ambientación (como la del Integrante 4)

- `VidaAmbiente`: aves y motas de cada cultura, y en los niveles 5-7 nubes y sol (`AmbientDrift`, sprites `Nube`, `Sol` y `Ave` del Integrante 4 sin regenerarlos). La noche de la arena desvanece nubes y sol (`AmbienteArena.cielo`).
- `DetallesSuelo` (`Atmosfera_Suelo`): rocas con musgo, matojos, arbustos y flores en la selva; lirios, flores y tules en el lago; ichu dorado y rocas en el valle inca; pilas de libros, páginas y velas en el Archivo. Sin colliders, fuera del camino, nunca bajo una pieza del nivel ni sobre un pozo.
- `SombrasContacto` (`Atmosfera_Sombras`): sombra suave bajo cada prop y puerta de cultura.

Test: `ArteNivelesTests.Ambientacion_DetallesFueraDelCaminoSinCollidersYCieloQueSeApagaDeNoche`.

### Props de cultura y puertas

`Art/Herramientas~/props_integrante3.py` usa `props.py` de la skill (sin editarla), con su misma comprobación de tamaño.

| Cultura | Props al borde del camino | Puerta (pilares + dintel) | Fuego de la arena |
|---|---|---|---|
| Mayas | incensario, altar redondo, trono jaguar, vasijas | serpiente emplumada + dintel de glifos | incensario |
| Aztecas | chac mool, brasero, piedra del Sol, maguey, cabeza de serpiente | guerrero águila + dintel | brasero |
| Incas | Intihuatana, qolqa, aríbalos, brasero, llama | jamba trapezoidal + dintel monolítico | brasero |
| Archivo | pila de libros, tintero, candelabro, globo, baúl | columna de libros + dintel libro | candelabro |

El constructor (`Props`, como `Prop`/`Gate` del Integrante 4) los pone como bloques sólidos que `Vestir` viste (`Prop_N_tipo`, `PuertaN_I|D|Dintel_tipo`). Se colocan solos: busca el suelo bajo cada sitio y descarta el sitio si el prop no queda entero sobre él o taparía algo del juego. Para moverlos, cambiar `PuertasX` o el paso del bucle en `Props`. Tests: `ArteNivelesTests.Props_*`.

### Noche de la arena

`Niveles/Scripts/AmbienteArena.cs` (como `ArenaAmbience` del Integrante 4): al entrar el robot en la arena (x 120-160) funde en 1,5 s a la noche del acento de la cultura (sol bajo, contraluz, bruma oscura, cielo sólido, postproceso de noche y brasas) y vuelve al día al vencer al jefe (`GameEvents.OnBossDefeated`). Su campo `oscuridad` lo usa Camazotz en la fase 2 para apagar la caverna. Perfiles de postproceso en `Art/<Cultura>/Materiales/<cultura>_dia|noche.asset`.

### Arenas de los jefes

Las cuatro arenas (x 120-160) miden 16 m de ancho (`ArenaFondo`), el doble que el camino, y los jefes reciben ese ancho como límite (`arenaMedioZ = 8`). Nivel 5: caverna con paredes, techo, diez estalactitas, estalagmitas junto a las paredes, tres antorchas y seis grietas (`Grieta_Murcielagos_N`, tres por pared) por las que salen los murciélagos de la fase 3. Nivel 8: suelo normal y el Libro 3D (`Libro_Olvido`, de `OLV_Libro.fbx`) solo bajo El Olvido: 11 x 1,4 x 14 m, con el lomo a lo largo del avance del nivel y un collider de malla que sigue las páginas. Las brasas de la noche salen del suelo de la arena (altura del jefe).

## 3. Jefes

| Jefe | Carpeta | Clips |
|---|---|---|
| Camazotz | `Jefes/Camazotz` | Reposo, Vuelo_Idle, Aturdido, Planeo, Giro_Izq, Giro_Der (bucle); Picada, Chillido, Invocar, Muerte |
| Tezcatlipoca | `Jefes/Tezcatlipoca` | Guerrero: Reposo, Recarga (bucle); RayoHumo, Garras, ColocarEspejo, Transformacion, Muerte. Jaguar: Reposo, Correr (bucle); Embestida, Zarpazo, Muerte |
| Supay | `Jefes/Supay` | Reposo, Caminar (bucle); Embestida, Golpe, Coletazo, Llamarada, Dano, Muerte |
| El Olvido | `Jefes/El_Olvido` | Masa: Reposo (bucle), Abrir, Ataque, Dano, Hundirse, Surgir. Forma real: Reposo (bucle), Golpe, Lanzar_Paginas, Pulso, Dano, Muerte |

- Los FBX se importan solos con rig Generic, clips sin prefijo y materiales URP (`Jefes/Editor/JefesImportEditor.cs`, `El_Olvido/Editor/OlvidoTintaEditor.cs`).
- El Olvido usa el shader `UNIT404/Olvido/Tinta`. `TintaOlvido.cs` pone la tinta a cualquier modelo (también a los guardianes 1-4) y anima `Derretir()` / `Formar()`.
- Sus proyectiles los viste `TintaAtaques.cs`: chorro de tinta (Tiamat), veneno que gotea (Apofis), rayo de humo (Tezcatlipoca), rocas de tinta ardiendo (Supay) y páginas arrancadas con letras que se desprenden (forma real). Al chocar salpican y dejan una mancha que se seca. Solo es visual: el daño sigue en `ProyectilJefe`.
- En cada arena el jefe es un objeto con tag y capa `Jefe`, collider de cápsula, su modelo como hijo con su `AnimatorController` (`Jefes/<Jefe>/Animacion/`, menú **UNIT-404 → Jefes → Crear controladores de animación**) y su comportamiento.

### Lógica de combate (`Assets/Integrante3/Jefes/Scripts/`, espacio `Unit404.Integrante3.Jefes`)

`JefeBase` es la base común del GDD §8: turnos por fase (3 fases por tercios de vida), ventana de castigo (daño completo dentro, 30 % fuera), arranque al entrar el jugador en la arena (x 120-160) y biblioteca de ataques: carga, proyectil (`ProyectilJefe`), área (empuje), invocación (`EsbirroJefe`) y peligro anunciado (`AreaPeligro`).

| Jefe | Fase 1 | Fase 2 | Fase 3 | Ventana de castigo |
|---|---|---|---|---|
| `JefeCamazotz` | Picadas en curva desde un lado y una altura al azar (3,5-7 m), planea en círculo entre ataques y chilla para empujar | La caverna se apaga y él se funde con ella (silueta tenue con los ojos encendidos); se le ve entero al chillar o con la Onda de eco | Chilla y de dos grietas lejanas al robot salen murciélagos (`MurcielagoCamazotz`): revolotean delante de la grieta y luego se lanzan casi en línea recta | Aturdido 3 s si falla la picada |
| `JefeTezcatlipoca` | Rayos de humo desde el espejo de su espinilla (núcleo violeta y estela de humo) y zarpazo con marcas de garra; su espejo humea con luz violeta (`HumoTezcatlipoca`); ojos encendidos | Jaguar que rodea al robot y embiste hacia donde va | De 3 a 5 espejos al azar que hacen rebotar los rayos; romperlos le quita vida y, rotos todos, pone otra tanda | Inmóvil mientras el espejo recarga (humea mucho más) |
| `JefeSupay` | Bolas de fuego en arco desde las puntas del tridente (que arden y se cargan) y ráfagas de fuego hacia el abismo (`FuegoSupay`) | La plaza se hunde (con brasas) y emergen amarus (`AmaruSupay`: serpiente con cabeza de llama y alas de adorno que repta y muerde) | Crece y llueven rocas ardientes | El tocado brilla al invocar |
| `JefeOlvido` | Formas de Tiamat, Apofis y Cronos | Chiyou, Camazotz, Tezcatlipoca y Supay, más rápido | Forma real de 6,5 m (el doble que la masa; el collider crece con ella) quieta en el centro del Libro (se hunde donde esté y surge en el centro directamente como forma real, subiendo desde las páginas): golpe que hace brotar un géiser de tinta bajo el robot (charco que burbujea y luego brota), páginas, marea de tinta de lado a lado de la arena (hay que saltarla) y pulso que borra la interfaz; páginas en órbita y núcleo que late con luz violeta (`PresenciaFormaReal`); la cámara se aleja un 25 % mientras dura (`CameraFollow.distanceScale3D`, se restaura al vencerlo, al morir el robot o al salir) | La tinta se abre 2 s y deja ver el núcleo |

Golpes cuerpo a cuerpo: los jefes se paran al tocar al robot (no lo atraviesan), así que sus colliders no llegan a chocar; `JefeBase.Golpear()` pone un instante un trigger con tag `Jefe` sobre el robot y el contrato del Integrante 1 (`PlayerCollisions`) quita la vida, respeta la invulnerabilidad y la Embestida.

Murciélago de los enjambres: `Jefes/Camazotz/Modelos/CMZ_Murcielago.fbx` (768 triángulos, rig de 5 huesos, clip `Aleteo` en bucle), hecho con `Art/Herramientas~/murcielago_camazotz.py`; el constructor monta `Jefes/Camazotz/Prefabs/PF_Murcielago.prefab` (trigger con tag `Enemigo`, `AC_Murcielago.controller`, ojos con `M_Camazotz_Ojos`).

Tests: EditMode `JefesTests` (comportamiento y animador en cada escena), `MurcielagosTests`, `VueloCamazotzTests` y `LianasTests`; PlayMode `CombateJefesTests` (cada jefe arranca, ataca y pasa por sus 3 fases sin errores), `MovimientoJefesTests`, `FasesCamazotzTests`, `PicadasCamazotzTests`, `EnjambreCamazotzTests`, `EspejosTezcatlipocaTests`, `HumoTezcatlipocaTests`, `AtaquesTezcatlipocaTests`, `AcechoJaguarTests`, `FuegoSupayTests`, `AmarusSupayTests`, `FasesOlvidoTests`, `AtaquesOlvidoTests`, `FormasOlvidoTests` (formas con modelo y clips, ola de Cronos, géiser, charco en el suelo y no sobre el robot) y `DanoJefesTests`.

### Revisión de los jefes sin llegar volando (`RevisionNivel`)

En el editor (y en builds de desarrollo, nunca en la final) cualquier escena con un jefe 5-8 trae un panel de revisión: botón **Revisión (F1)** arriba a la derecha. No hay que tocar las escenas: aparece solo.

- **Cámara libre (F2):** WASD mover, Espacio/Ctrl subir/bajar, Shift rápido, botón derecho para mirar. El robot queda congelado mientras tanto.
- **Robot a la arena (F3):** el jefe empieza a atacar. **Modo dios (F4):** el robot no recibe golpes.
- **Jefe:** -10 % de vida (F5), **siguiente fase** (F6), aturdir 3 s para abrir la ventana de castigo (F7), reiniciar. Velocidad del juego x1/x0,5/x0,25/x2 (F8).
- Muestra la vida con los cortes de fase (2/3 y 1/3), la fase, si está vulnerable y un registro de los cambios.

## 4. Contrato con los otros integrantes

- **Integrante 1 (jugador):** el constructor pone en cada nivel su prefab `UNIT-404` en `PlayerStart`, `LevelSettings` (modo 3D y número de nivel) y `CameraFollow` en la `Main Camera`, igual que `InsertarJugador`. `ZonaCaida` usa su `PlayerRespawn.RespawnNow(true)` al caer al vacío (vidas, combustible y `OnPlayerRespawned`).
- **Integrante 4 (flujo):** el constructor deja cada escena con la misma interfaz que los niveles 1-4, sin pasarle herramientas después: `HUD.prefab`, menú de pausa, narradora Ada (`FlowSceneBuilder.AddNarrator`: hoja de resumen, logros, transición de cultura y `AdaCheckpointMessage` en los dos puntos de control), pantalla "Sistema caído" (`AddFallScreen`, con `PlayerStart`, los puntos de control y `PuertaArena`; `ZonaCaida` la abre al caer), barra de vida del jefe (`AddBossBar`, con el grupo del HUD que borra El Olvido) y minimapa (`MinimapSource` con su imagen ya horneada `Integrante4/Art/Minimap/Minimapa_NivelN.png`, vista desde arriba). También sus piezas de nivel: anillos con `PropulsorRing` (raíz con trigger esférico y aro `AroVisual` que lleva el arte), glifos de cara al recorrido, `ZonaLlegada` con `ArrivalZone` y `CirculoLlegada` sobre el portal, y vida ambiental con `AmbientDrift` (aves y motas de cada cultura, con su sprite `Ave` y su material `Aire`). La cadena de escenas (`SceneFlow.Story` y Build Settings) la mantiene el Integrante 4.
- **Integrante 2 (Observadores y enemigos):** los enemigos de los niveles 5-8 usan su sistema tal cual: `EnemigoHumano` (tipos `Arquero` y `Lancero`), `Observador` (cono de 7 m y 70°, sube la anomalía) y `ObservadorVisual` (parámetros del Animator y ojos que se encienden), sus 6 clips con los mismos rangos (`CrearObservadores.Clips`), su rig de 21 huesos y sus texturas de piel. Nada de su carpeta se modifica; ver la sección 5.
- **Contrato de combate (Integrante 1):** los jefes implementan `IDamageable` e `IStunnable`; Camazotz además `IRevealable`; los proyectiles, `IReflectable` (capa `Proyectil`, tag `Enemigo`). Todo se mueve con `LocalTime`. `CombatInterfaces.cs` y `LocalTime.cs` se trajeron sin cambios de la rama `integrante-1` (mismo contenido y GUID), así que se juntan sin conflicto.
- **Reinicio del jefe:** escuchan `GameEvents.OnPlayerRespawned` (Integrante 1) y vuelven a la fase 1 con toda la vida.
- **Al vencerlo:** `GameEvents.RaiseBossDefeated()`.
- **Ada (Integrante 4):** `AdaDialogue` solo tiene frases para los niveles 1 a 4. En los niveles 5 a 8 el constructor añade `Unit404.Integrante3.AdaNiveles` al objeto `LevelNarrator`: dice por `HudExtrasView.SetAdaMessage` la misión al empezar, la pista al cerrar (T) cada `AdaCheckpointMessage`, avisos del jefe (al aparecer y en las fases 2 y 3), su derrota y la frase final; los textos están en `DialogosAda`. Si el Integrante 4 añade frases propias para 5 a 8, basta con quitar ese componente.
- **HUD (Integrante 4):** `JefeBase.OnVidaCambiada(vida, máxima)` y `OnFaseCambiada(fase)` para una barra de vida; `JefeOlvido.OnBorrarInterfaz(0..1)` para ir borrando vidas, combustible y chips en la pelea final (vuelve a 0 al vencerlo o si el jugador muere). `BossBarView` (Integrante 4) atenúa todo el HUD con ese valor; además `Jefes.BorradoInterfaz` (propio), que el constructor añade a la instancia del HUD solo en el nivel 8, borra las piezas de una en una (2 s entre ellas, cada una con un destello y chispas en un lienzo propio por encima del HUD) por prioridad para el jugador: glifos, minimapa, puntaje, Ada, anomalía, chips, combustible, marca de objetivo, núcleos (vidas) y el cuadro de arriba a la derecha. Cada pulso de la forma real sube el borrado 0,2 (`JefeOlvido.pasoBorrado`) y libera dos piezas. Busca las piezas por nombre: si se renombran en `HUD.prefab`, hay que cambiarlas en `BorradoInterfaz.piezas`. 
- **Integrante 2:** El Olvido usa sus modelos de Tiamat, Apofis, Cronos y Chiyou (`Integrante2/Modelos/<Jefe>/<Jefe>.fbx` y `.controller`; el giro se lee de `Integrante2/Prefabs/<Jefe>.prefab`), cubiertos de tinta y con sus clips (`Idle`, `Chorro`, `Veneno`, `Coz`, `Tajo`, `Hachazo`, `Embestida`). Solo se leen: no se modifica nada suyo. Se colocan con el pie de su `Idle` sobre el Libro y suben lo justo para que nada quede bajo sus páginas abiertas. La coz de Cronos es una ola de tinta que corre por el suelo y se salta (`TintaAtaques.Ola`); la forma de Chiyou salta del Libro hacia el robot por toda la arena y vuelve; el rayo de la forma de Tezcatlipoca va a 12 m/s (el de Tezcatlipoca, 11) y no se acelera en la fase 2. Si falta algún modelo, esa forma la hace la masa.
- Todos los scripts del Integrante 3 están en el espacio de nombres `Unit404.Integrante3` para no chocar con las clases de otras ramas al integrar.

## 5. No subir

- `ProjectSettings/SceneTemplateSettings.json` (lo crea el editor y es local).

## 5. Enemigos de los niveles 5-8

| Nivel | Cápsulas `Observador` | Personaje | Lógica |
|---|---|---|---|
| 5 Mayas (6) | `Guerrero_Atlatl_N` | Guerrero/a maya: chaleco de algodón acolchado, faldellín o falda con greca, penacho de quetzal, átlatl con dardo | `EnemigoHumano` Arquero |
| 6 Aztecas (8) | `Guerrero_Aguila_N`, `Guerrero_Jaguar_N` | Guerreros/as águila y jaguar: traje entero de plumas o piel, casco con la cara asomando, macuahuitl y chimalli | `EnemigoHumano` Lancero |
| 7 Incas (6) | `Guerrero_Honda_N` | Él: unku a cuadros con canesú rojo; ella: anaku y lliclla con tupu de oro. Chumpi de tocapu, gorro con la honda atada, chuspa, honda en la mano | `EnemigoHumano` Arquero + `PiedraHonda` (lanza piedras) |
| 8 Archivo (5) | `Ojo_Tinta_N` | Ojo de tinta flotante (sin cuerpo) que sigue al robot con la mirada (`OjoTinta`) | `OjoTintaEnemigo` (propio) |

- **Modelos:** `Assets/Integrante3/Enemigos/Modelos/*.fbx` (hombre y mujer de cada tipo, que se alternan como en los niveles 1-4). Se hicieron en Blender sobre los cuerpos, el rig y la acción de los FBX del Integrante 2 (sin su ropa); los fuentes están fuera del repo (`Conceptos/Enemigos/blender/`: `kit_enemigos.py`, `trajes.py`, `anim_lanzar.py`, `anim_correcciones.py`, `exportar.py`). Las prendas del torso y las faldas son tubos simétricos medidos a cada altura del cuerpo (bordes rectos, sin que asome la piel); cada mitad de una falda sigue a su pierna. Una malla por personaje con 3 materiales: `MAT_Enemigos58_Atlas` (atlas propio de 512×256), `MAT_Enemigos58_Ojos` y `MAT_Piel_<Hombre|Mujer>_<Maya|Azteca|Inca>`.
- **Animación:** sobre una copia de la acción del guardia del Integrante 2 con la postura corregida (hombros atrás, espalda más recta). Águila y jaguar alzan el macuahuitl en `Alerta` y en `Ataque` lo cargan y lo descargan en arco por encima de la cabeza. Átlatl y honda tienen su propia `Alerta` (brazo arriba) y su propio `Ataque` (lanzamiento por encima del hombro). Fuera del ataque el arma cuelga vertical al costado y al caer se aparta del cuerpo; se comprobó fotograma a fotograma que ningún arma ni escudo atraviesa el cuerpo. Los rangos de fotogramas son los mismos.
- **Unity:** `Unit404.Integrante3.Herramientas.CrearEnemigos` (menú **UNIT-404 → Integrante 3 → Crear enemigos 5-8**) configura los FBX, los materiales, los controladores (mismo grafo que los del Integrante 2) y los prefabs de `Enemigos/Prefabs/`. El constructor de niveles llama a `CrearEnemigos.Insertar(nivel)`, equivalente a su `Vestir`: oculta la cápsula, ajusta su collider, añade los hijos `Personaje` y `Vision` (sin tag) y el `EnemigoHumano`.
- **Ojos de tinta (`OjoTintaEnemigo`, en la cápsula):** patrullan deslizándose junto a la estantería (± 3 m en X), dan media vuelta en cada extremo o ante un obstáculo y barren el pasillo con la mirada, que baja hacia el suelo un poco por delante (alcance 9 m, 80°: ven al robot aunque pase por debajo). El globo ocular (`OjoTinta`) mira hacia donde apunta la visión y la gota solo gira en horizontal (sus goterones cuelgan siempre hacia abajo); de vez en cuando levanta la vista. Cada ojo varía (`variacion`) su rango, velocidad, giro, barrido, punto de partida y pausa al girar, sube y baja a su ritmo y está a una altura distinta, así que no van al compás. Cuando su `Observador` ve al robot se detienen, se giran hacia él, se hinchan 0,7 s y le escupen un chorro de tinta como los de El Olvido (`Jefes.ProyectilJefe` vestido con `TintaAtaques.Tipo.Chorro`: estela, salpicadura y mancha; tag `Enemigo`: golpea al jugador; el Escudo espejo lo devuelve). Tienen 2 de vida (`IDamageable`), la Onda de eco los aturde (`IStunnable`) y al morir se encogen y dejan de vigilar.
- **Tests:** `EnemigosTests` (materiales, rig, clips y rangos de cada prefab; en cada nivel, al menos 5 cápsulas vestidas, con visión y su tipo, de pie sobre algo y fuera de la arena; los ojos con su `OjoTintaEnemigo` conectado) y en PlayMode `OjoTintaTests` (patrulla, ráfaga de chorros hacia el robot, muerte) y `PiedraHondaTests`.
- **Honda inca (`PiedraHonda`, en la cápsula de los `Guerrero_Honda_N`):** `EnemigoHumano` del Integrante 2 siempre dispara una flecha; este componente cambia cada flecha de su dueño por una piedra que gira (mismo proyectil y mismo daño, sin tocar el script del Integrante 2).
- **Ropa:** las prendas cubren los hombros y se separan de la piel (sin piezas del pecho que se hundan en el cuerpo).

## 6. Fondo del nivel 8: Ecos de las siete culturas

El GDD pide para el Archivo "fragmentos de cada escenario anterior, a medio borrar". La capa lejana del paisaje del Archivo se sustituye por siete fragmentos que flotan sobre las estanterías: las tiras `*_bg_mid` de Mesopotamia, Egipto, Grecia y China (del Integrante 4, solo se leen sus FBX y albedos) y de Mayas, Aztecas e Incas. Usan el shader propio `UNIT404/Archivo/EcoBorrado` (`Assets/Integrante3/Niveles/Shaders/`): el albedo original apagado y teñido de violeta, comido por manchas de tinta que crecen hacia las puntas y hacia arriba, con un borde de tinta que brilla un poco. Materiales en `Art/Archivo/Materiales/eco_*.mat`; lo coloca `ConstructorNiveles.Ecos`.

Cada fragmento flota entero por encima de las estanterías (sin taparlas) sobre una isla de roca arrancada (`Eco_Base_<cultura>`, malla generada) con el color de la tierra de su cultura y siete trozos sueltos que caen (`Eco_Trozo_*`), con el mismo shader en modo roca (`_Vetas`) para que también se borren por los bordes. Materiales `eco_base_*.mat`; sin colliders ni sombras. Los fragmentos no se inclinan y la tapa de la isla es la planta real del suelo de la tira (la franja más ancha de sus 4 m más bajos), así que calza con él. La segunda fila de estanterías del Archivo se hunde 6 m (`ArchivoMidBaja`) para que los ecos se vean desde el camino.

## 7. Sonido de los niveles 5-8

Todo el audio de los niveles 5-8 es propio y está sintetizado por código, como el de los Integrantes 1 y 4. No hay grabaciones.

- **Generador:** `Assets/Integrante3/Audio/Herramientas~/generar_sonidos.py` (Python con numpy y scipy). Combina ondas, ruido filtrado, envolventes, distorsión, reducción de bits, eco y reverberación. Escribe los WAV (44,1 kHz, 16 bits, mono) en `Audio/Jefes/` y `Audio/Ambiente/`, junto con `Audio/INDICE.md` y `Herramientas~/escuchar.html`, que sirve para oírlos todos en el navegador. Para regenerar uno: `python generar_sonidos.py <nombre>`. Cada sonido tiene su propia semilla, así que los demás no cambian.
- **Jefes:**
  - `SonidosJefe` (en `Jefes/Scripts`) reproduce un clip por su nombre.
  - El constructor se lo pone a cada jefe con todos los clips de `Audio/Jefes`, porque El Olvido también usa los de los otros guardianes.
  - Desde el código del jefe se llama `JefeBase.Sonar("nombre", volumen, retardo)`.
  - Los sonidos comunes son aparecer, daño, cambio de fase, aturdido, aviso de empuje y muerte. Cada ataque tiene además el suyo.
  - Los bucles continuos, como la presencia de la forma real de El Olvido, usan `JefeBase.SonarBucle`.
- **Ambiente:**
  - `AmbienteSonoro` (en `Niveles/Scripts`) va en el objeto `AmbienteArena` y tiene dos bucles de 12 s: uno para el recorrido de cada cultura y otro para la tensión de la arena.
  - Pasa de uno a otro con la noche de la arena (`AmbienteArena.Noche`). Al vencer al jefe vuelve el bucle del recorrido.
- **Tests:**
  - `SonidosTests`: cada nombre que piden los scripts existe, y cada jefe y cada nivel tienen sus sonidos.
  - `MuerteJefesTests` (PlayMode): los jefes se quedan en su pose de muerte, y Camazotz cae del aire.
  - `VibracionCamazotzTests` (PlayMode): Camazotz no cambia de rumbo ni de alabeo de un fotograma a otro.
