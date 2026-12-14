# Integración del trabajo del Integrante 2

Jefes 1 a 4 (Tiamat, Apofis, Cronos, Chiyou), Observadores y enemigos de los niveles 1 a 4, barra de anomalía, ritual de invocación y barra de vida común de los jefes. Todo está en `Assets/Integrante2/` y en la rama `integrante-2`.

## 1. Qué hay en la rama

| Sistema | Archivos (`Assets/Integrante2/`) | GDD |
|---|---|---|
| Máquina de estados común de los jefes, fases, castigo, reinicio, postura | `Scripts/Jefes/JefeBase.cs` | 5.5, 8 |
| Jefes | `Scripts/Jefes/Tiamat.cs`, `Apofis.cs`, `Cronos.cs`, `Chiyou.cs` | 8.1 a 8.4 |
| Biblioteca de ataques y proyectiles | `Scripts/Ataques/` (`AtaqueBase`, `AtaqueCarga`, `AtaqueProyectil`, `AtaqueArea`, `AtaqueBarrido`, `AtaqueMordida`, `AtaqueZonaLenta`, `AtaqueCombinacion`, `ProyectilJefe`...) | 8 |
| Animación de los jefes y persecución en 3D | `Scripts/Jefes/AnimacionJefe.cs`, `PersecucionJefe.cs` | 8 |
| Puerta de la arena (activa el jefe y fija el punto de reaparición) | `Scripts/Jefes/PuertaArena.cs` | 5.6, 5.8 |
| Barra de vida de los jefes | `Scripts/Jefes/BarraVidaJefe.cs` | 10 |
| Observadores (campo de visión) y barra de anomalía | `Scripts/Observador/Observador.cs`, `ObservadorVisual.cs`, `Anomalia.cs` | 5.4 |
| Enemigos humanos (lanceros, arqueros, sacerdotes) | `Scripts/Enemigos/EnemigoHumano.cs` | 5.5, 7.2 |
| Ritual de invocación y criaturas | `Scripts/Ritual/Ritual.cs`, `RitualSacerdote.cs`, `CriaturaInvocada.cs` | 4, 5.4 |
| Retrato animado y voz de Ada | `Scripts/Ada/RetratoAda.cs`, `AnimacionAda.cs`, `VozAda.cs`, `Resources/Ada/` | 6 |
| Escena de prueba y HUD de prueba | `Scenes/Test_Integrante2.unity`, `Scripts/Prueba/HudPruebaIntegrante2.cs` | — |

Prefabs en `Prefabs/` (`Tiamat`, `Apofis`, `Cronos`, `Chiyou`, proyectiles, olas, columnas, antorcha) y `Prefabs/Observadores/` (un personaje por tipo, en versión hombre y mujer). Modelos en `Modelos/<Jefe>/` y `Modelos/Observadores/`.

## 2. Jefes

| Nivel | Jefe | Vista | Fase 1 | Fase 2 (desde la mitad de la vida) | Castigo |
|---|---|---|---|---|---|
| 1 Mesopotamia | Tiamat | 2.5D | Chorros de agua en línea y coletazo (levanta la cola antes) | Esferas de agua en abanico desde 4 puntos del borde | Apoya la cabeza en el borde 2 s tras el chorro |
| 2 Egipto | Apofis | 2.5D | Olas de arena por el suelo, mordida deslizándose y veneno en arco | Apaga las antorchas (solo se ven sus ojos) y cae arena del techo | Encender las antorchas con disparos: la luz lo aturde 2 s |
| 3 Grecia | Cronos | 3D | Coz de arena (media luna que hay que saltar) y columnas con tres pisotones | Zonas de tiempo lento y eco de sus ataques | Jadea 2 s con el reloj del pecho expuesto: daño doble |
| 4 China | Chiyou | 3D | Combinaciones de tres hachazos; el hacha brilla de un color por golpe | Ataca desde una niebla espesa: solo se ve el hacha | Clava el hacha 2 s; postura llena: queda quebrado ~4,3 s con daño doble |

- `JefeBase` sigue el ciclo Inactivo → Esperando → Atacando → Castigo → … → Derrotado. Cada ataque se anuncia (brillo, sonido o pose) antes de golpear.
- En los niveles 3D (Cronos, Chiyou) el jefe camina hacia el jugador entre ataques (`PersecucionJefe`).
- Si un jefe tiene `fases` vacío al empezar, se configura solo con los valores del GDD. En los prefabs ya viene configurado y se ajusta en el Inspector.

## 3. Observadores y enemigos (niveles 1-4)

- **Observador:** campo de visión en un hijo `Vision` (cono de 7 m y 70°, visible en los niveles 1 y 2 y con el chip Visión). Mientras ve a UNIT-404 sin nada en medio, sube la anomalía. Ser visto no quita vida.
- **Enemigos humanos** (`EnemigoHumano`, en las cápsulas con tag `Observador` del Integrante 4):
  - **Lanceros** (guardias, hoplitas, alabarderos): se acercan y dan una estocada.
  - **Arqueros y ballesteros:** disparan flechas desde su puesto.
  - **Sacerdotes:** lanzan una esfera de luz lenta.
  - Patrullan de muro a muro sin caerse. Cada ataque se anuncia con una pose y los ojos encendidos. Al morir caen.
  - En la escena guardada su tag es `Observador`; en juego pasa a ser `Enemigo`.
- **Personajes:** cuerpos de hombre y mujer con el vestuario de cada cultura (guardia y sacerdote mesopotámicos, sacerdote y arquero egipcios, hoplita, ballestero y alabardero Han). Se alternan hombre y mujer. Cada nivel tiene 5 puestos más, repartidos por el recorrido y nunca dentro de la arena (x ≥ 120).

## 4. Anomalía y ritual de invocación (GDD 5.4)

1. Los Observadores llenan la barra de anomalía (0-100). El HUD del Integrante 4 la recibe por `GameEvents.OnAnomalyChanged`.
2. Al llegar al 100 %, `Ritual` elige al sacerdote vivo más cercano al jugador (a 30 m como mucho). El sacerdote se queda quieto y canta 5 s, con un símbolo brillante sobre la cabeza, luz, un aro a sus pies y sonido.
3. **Se cancela** si recibe un golpe, si muere o si lo alcanza la Onda de eco (`IRitual.Interrupt`). Entonces se lanza `GameEvents.RaiseRitualInterrupted()`.
4. **Si no se cancela**, aparece una **criatura invocada** y se lanza `GameEvents.RaiseRitualCompleted()`.
   - La criatura es una variante de un enemigo del nivel: más grande y oscura, con aura morada, el doble de vida y siempre persigue al jugador.
   - Al morir suelta siempre 2 fragmentos (tag `Fragmento`) y, con un 35 % de probabilidad, un chip de apoyo (`ChipPickup.Spawn`).
5. En los dos casos la barra vuelve a 0. Si no hay ningún sacerdote vivo cerca, la barra se vacía sola.

**Quién dirige el ritual:** se decide al cargar el nivel, sin cambiar las escenas.
- En los niveles 1 y 2, los sacerdotes.
- En los niveles 3 y 4 no hay sacerdotes, así que dirigen los lanceros: hoplitas ("ofrenda en el altar y canto del coro") y alabarderos ("ofrenda de tambores").
- Una escena puede elegir a mano poniendo `RitualSacerdote` en los enemigos que quiera. En los niveles sin enemigos humanos (5-8) no hay ritual.

## 5. Barra de vida de los jefes (una sola para los 8)

- Los 8 jefes usan la barra del Integrante 4 (`BossBarView`), arriba al centro y del color de la cultura.
  - En los niveles 1-4, `InsertarJefes` agrega el lienzo `JefeBarraCanvas` con su mismo constructor (`FlowSceneBuilder.AddBossBar`).
  - En juego, `BarraVidaJefe` (que va en el prefab de cada jefe) la llena con nombre, "Fase N" y vida.
- **Chiyou:** tiene una línea dorada fina bajo la vida con su postura. Se aclara cuando está casi llena y parpadea mientras está quebrado.
- `BossBarView` solo lee a los jefes del Integrante 3. En los niveles 1-4 deja la barra oculta y es `BarraVidaJefe` quien la muestra durante la pelea.
- En escenas sin `BossBarView` (las de prueba), `BarraVidaJefe` crea su propia barra.

## 6. Menú UNIT-404 → Integrante 2 (editor)

| Opción | Para qué |
|---|---|
| Regenerar niveles (con jefes y Observadores) | Corre `LevelSceneBuilder.BuildAll()` del Integrante 4 y después pone jefes, Observadores y barra común. Usar esta opción en vez de BuildAll solo. |
| Insertar jefes en niveles | Cambia el marcador `Tiamat`/`Apofis`/`Cronos`/`Chiyou` (tag `Jefe`) por el prefab, lo apoya en el suelo de la arena, pone el `ActivadorJefe` (franja de 4 m desde la puerta) y la barra común. |
| Crear Observadores / Insertar Observadores en niveles | Configura los FBX de los personajes y sus prefabs; en cada nivel viste las cápsulas `Observador`, les pone visión y `EnemigoHumano` y coloca los puestos extra. |
| Crear prefabs de jefes | Arma los prefabs de los jefes en `Prefabs/` con su barra de vida (`CrearPrefabsJefes.CrearTodos`). |
| Configurar modelo / Tiamat, Apofis, Cronos, Chiyou | Importa el FBX del jefe con sus clips y su `AnimatorController`. Usar si se reexporta el modelo. |
| Crear proyectiles / Crear olas / Crear columnas de Cronos / Crear antorcha de Apofis | Prefabs de los ataques. |
| Crear escena de prueba | `Test_Integrante2.unity` en 2.5D: el jugador, un Observador con su cono y una arena con un jefe de prueba de 2 fases. |
| Probar jefe / Tiamat, Apofis, Cronos, Chiyou | Pone ese jefe en la escena de prueba y conecta la puerta. No guarda: al cerrar, elegir "No guardar". |

Todo se puede correr en batchmode, por ejemplo: `Unity.exe -batchmode -quit -projectPath <proyecto> -executeMethod RegenerarNiveles.Todo`.

## 7. Contrato con los otros integrantes (`docs/ACUERDOS.md` §5)

| Lo que hace el Integrante 2 | Quién lo usa |
|---|---|
| `JefeBase` lanza `GameEvents.RaiseBossDefeated()` al vencer al jefe | Integrante 1: entrega el chip del guardián y marca el jefe vencido |
| `JefeBase` escucha `OnPlayerRespawned`: vuelve a la fase 1 con toda la vida y borra solo sus proyectiles | Integrante 1 (`PlayerRespawn`), Integrante 4 ("Sistema caído") |
| Jefes y enemigos implementan `IDamageable` e `IStunnable`; los proyectiles, `IReflectable` (Escudo espejo); el sacerdote, `IRitual` (Onda de eco) | Chips del Integrante 1 |
| Todo se mueve con `LocalTime.Delta(...)` | Ralentí cronal del Integrante 1 |
| Los Observadores escuchan `OnVisionActivated` | Chip Visión del Integrante 1 |
| `Anomalia` lanza `OnAnomalyChanged(0-100)` | HUD del Integrante 4 (`HudExtrasView`) |
| `RaiseRitualCompleted` / `RaiseRitualInterrupted` | `AchievementTracker` del Integrante 1 (sello "sin ritual", logros Fantasma e Interruptor) |
| `BarraVidaJefe` llena la `BossBarView` | HUD del Integrante 4 |

Golpes al jugador: los proyectiles y las estocadas usan triggers con tag `Enemigo` o `Jefe`; `DanoJugador` encuentra al jugador por su collider.

### Retrato de Ada (HUD del Integrante 4)

- Al cargar cada escena, `RetratoAda` busca el recuadro `RetratoAda` del HUD y le agrega dentro la imagen `ImagenAda` (detrás del nombre "ADA") y un aura `BrilloAda`. No cambia el prefab `HUD.prefab` ni `HudPrefabBuilder`: si se regenera el HUD, basta con que el recuadro conserve ese nombre.
- `AnimacionAda` toma los cuadros de `Resources/Ada/ada_atlas.png` (3 inclinaciones × 7 giros de cabeza × 5 estados: ojos abiertos, medio parpadeo, cerrados, boca A y boca B).
  - Sin hablar: mira al jugador (de frente) y respira: la imagen sube y baja, se ladea y se balancea unos píxeles (el recuadro recibe un `RectMask2D` para que no se salga). Parpadea al azar y cada 6-12 s echa un vistazo a UNIT-404 en la pantalla y vuelve a mirarte.
  - Cuando cambia el texto `PanelAda/Mensaje` (lo pone `LevelNarrator` con `HudExtrasView.SetAdaMessage`): te mira, asiente al ritmo de la frase, mueve la boca según las vocales, da un pequeño salto y se enciende el aura. La frase dura entre 1,6 y 7 s según su largo; también dice la que ya está al empezar el nivel.
  - Usa `Time.unscaledDeltaTime`: sigue animada con el juego en pausa.
- Si falta el atlas, se muestra el retrato fijo `Resources/Ada/ada_retrato.png`.
- **Voz:** las 75 frases de Ada del juego (inicio, pistas y fin de los niveles 1-4; misión, pistas, avisos del jefe y fin de los niveles 5-8 del Integrante 3; cinemáticas de los 8 niveles; introducción) tienen audio en `Resources/Ada/Voz/` con su índice `indice.txt`. `VozAda` se crea sola, dura toda la partida y vigila los textos TextMeshPro de cada escena: cuando uno pasa a una frase que empieza con "Ada:" y tiene audio, la dice (también en pausa). Con voz, la boca y el aura del retrato siguen el volumen del audio. `VozAda.Volumen` ajusta su volumen.
  - La clave es el texto sin "Ada:", sin etiquetas y en minúsculas. **Si se cambia el texto de una frase hay que regenerar su audio**; `VozAdaTests.CadaFraseDeAdaDelJuego_TieneSuVoz` avisa cuál falta. Mientras tanto, esa frase se muestra igual, sin voz.

## 8. Cómo integrar o regenerar los niveles 1-4

1. Unir `integrante-2` en la rama de integración (`main`).
2. Si se regeneran los niveles 1-4, usar **UNIT-404 → Integrante 2 → Regenerar niveles (con jefes y Observadores)**. Si solo se corre `LevelSceneBuilder.BuildAll`, los niveles se quedan sin jefes, Observadores ni barra común.
3. Probar cada nivel:
   - Que los Observadores llenen la anomalía y que se pueda interrumpir el ritual.
   - Entrar en la arena, vencer al jefe y aterrizar en el portal.

## 9. Pruebas

Test Runner → EditMode: unos 250 casos en `Assets/Integrante2/Editor/Tests/` (30 archivos), entre ellos:
- `JefeReinicioTests`, `TiamatTests`, `ChiyouTests`, `CronosAnimacionesTests`, `EnemigoHumanoTests`, `RitualTests`, `BarraVidaJefeTests`, `InsertarJefesTests` y `RegenerarNivelesTests`.
- `RitualNivelesTests` y `BarraJefeNivelesTests`, que revisan las escenas de los niveles 1-4.

Las pruebas que entran en Play fijan el paso de tiempo a 1/60 s (`TiempoDePrueba.Fijar()`, con `Time.captureDeltaTime`). Así dan el mismo resultado aunque la ventana de Unity no tenga el foco.

## 10. Origen de los modelos y los sonidos

| Modelo | Origen |
|---|---|
| Apofis | Modelado por código en Blender (procedural) |
| Tiamat | Procedural, con partes de un modelo de mujer descargado gratis (licencia por confirmar) |
| Cronos | Base generada con IA y barda de hoplita procedural |
| Chiyou | Cabeza, manos y pies generados con IA (Tripo); cuerpo de una escultura descargada (licencia por confirmar); hacha "Fantasy Axe" de TurboSquid (gratis) |
| Voz de Ada | Sintetizada sin conexión con Kokoro TTS (modelo Kokoro-82M v1.0, de hexgrad, licencia Apache-2.0; se usó con kokoro-onnx), voz en español `ef_dora`, con un filtro propio suave (brillo y una sala corta) |
| Ada (retrato del HUD) | Cara del mismo modelo de mujer descargado que Tiamat (licencia por confirmar), con retoques propios por código en Blender (piel con grietas de kintsugi, ojos ámbar, pelo plateado, túnica, diadema, anillo de glifos) |
| Observadores y enemigos | Cuerpos de TurboSquid 1425443 "FreeM&F" (Royalty Free, permite juegos; falta confirmar que no sea de uso "Editorial") con vestuario procedural por cultura |

Los archivos de Blender y los scripts que generan los modelos están fuera del repositorio, en la carpeta de trabajo del Integrante 2.

### Sonidos

Los 63 sonidos de los niveles 1-4 (jefes, ataques, enemigos, Observadores, ritual, braseros y ambiente de cada arena) son **sintetizados por código** (Python + numpy), sin grabaciones ni bancos de sonido externos: no hay licencias que confirmar. Están en `Assets/Integrante2/Resources/SonidosI2/` y `SonidosI2.cs` los busca por nombre:

- `<jefe>_rugido | golpe_recibido | derrota | cambio_fase | ambiente` (y `chiyou_quebrado`, `chiyou_niebla`, `cronos_reloj`, `apofis_antorchas_apagar`).
- `<jefe>_<ataque>_aviso | golpe | choque`, donde `<ataque>` es el nombre del ataque sin tildes y en minúsculas (`Coz de arena con eco` → `cronos_coz_de_arena_*`).
- `lancero_ataque`, `arquero_disparo`, `sacerdote_hechizo`, `enemigo_dano`, `enemigo_muerte`, `observador_alerta`, `ritual_canto`, `ritual_interrumpido`, `criatura_aparece`, `antorcha_encender`, `brasero`.

Para cambiar uno basta con reemplazar el `.wav` con el mismo nombre, o arrastrar otro clip al campo del componente (`JefeBase`, `AtaqueBase`, `EnemigoHumano`...): un campo lleno manda sobre la carpeta. El ambiente de la arena suena mientras dura la pelea y se apaga al vencer al jefe o al reaparecer. `SonidosI2.Volumen` baja todos a la vez.

### Música de los jefes

Cada jefe de los niveles 1-4 tiene su música de pelea, también **compuesta y sintetizada por código** (`Proyecto_IDSE/Musica/scripts/musica.py`, instrumentos en `instrumentos.py`), sin samples ni licencias externas: `<jefe>_musica` (fase 1) y `<jefe>_musica_fase2`, bucles de 37-42 s en `Resources/SonidosI2/`.

| Jefe | Fase 1 | Fase 2 (se suma) |
|---|---|---|
| Tiamat | Mi frigio, 92 BPM: dron, lira, tambor de marco, coro grave, olas | tambores grandes, coro abierto, flauta ney con el tema |
| Apofis | Re hiyaz, 104 BPM: darbuka (maqsum), sistro, arpa, dron, lamento de ney | siseos, darbuka doblada, metal grave, ney rápida |
| Cronos | La dórico en 7/8: kithara, aulos, timbales, tic-tac de reloj | reloj al doble, metales y coro |
| Chiyou | Pentatónica, 120 BPM: taikos, guzheng, erhu, gong | taikos dobles, platillos, dizi con el tema, erhu tenso |

`MusicaJefe` (la crea `JefeBase` en la raíz de la escena) hace sonar las dos pistas a la vez y sincronizadas: entra con fundido al empezar la pelea, cruza a la de fase 2 en 2,5 s al cambiar de fase y se va al vencer al jefe o al reaparecer el jugador. Volumen en `JefeBase.volumenMusica` (0,4, por debajo de los efectos). Un jefe sin pistas con su clave (los del Integrante 3) no tiene música. Pruebas: `MusicaJefeTests`.

### Música de fondo (menú, transiciones, niveles y créditos)

También compuesta y sintetizada por código (`Proyecto_IDSE/Musica/scripts/fondo.py`, con los instrumentos de la música de jefes y otros nuevos: celesta, ocarina, flauta de barro, quena, zampoña, charango, tambor de hendidura, sonaja y caracol). 18 bucles de 40-53 s, mono a 32 kHz, en `Resources/MusicaI2/` (importados en *streaming*, Vorbis 0,5, sin normalizar).

| Pista | Dónde suena | Qué es |
|---|---|---|
| `tema_menu_0` | Inicio sin progreso e Introducción | Tema principal (Re eolio, 80 BPM) con celesta y arpa: la nave-archivo |
| `tema_menu_1`..`8` | Inicio y Mapa (según la última cultura alcanzada, GDD 11.1) y la transición a cada cultura | El mismo tema con el instrumento de cada cultura: lira, ney, aulos, erhu, ocarina, flauta de barro, quena, celesta del Archivo |
| `nivel_1`..`8` | Cada nivel | Fondo tranquilo en el modo de su cultura, con su textura (polvo, río, mar, selva, lago, viento, páginas); en la arena lo reemplaza la música del jefe |
| `tema_creditos` | Despedida, Créditos y Cierre (GDD 11.8) | El tema pasa de cultura en cultura, dos compases cada una, en el orden del viaje |

`MusicaFondo` (se crea sola al arrancar, como `VozAda`) elige la pista por el nombre de la escena con un fundido de 1,5 s; la pantalla de carga sigue con lo que sonaba y las escenas que no son del juego quedan en silencio. Se calla mientras suena la música de un jefe (`MusicaJefe.AlgunaSonando`) y baja a 0,55 mientras Ada habla. Volumen: `volumen` 0,32 y `MusicaFondo.Volumen` para un futuro menú de Opciones. Pruebas: `MusicaFondoTests`.

### Sonidos y música de los jefes 5-8

Camazotz, Tezcatlipoca, Supay y El Olvido (del Integrante 3) también suenan, con 74 efectos y 12 pistas **sintetizados por código** (`Proyecto_IDSE/Sonidos/scripts/sonidos58.py` y `Musica/scripts/musica58.py`), en `Resources/SonidosI2/`.

- **Enganche:** `JefeBase` del Integrante 3 avisa cada acción con el evento estático `JefeBase.OnAccion(jefe, accion, donde, espera)`. La acción es el estado que anima (`Picada`, `RayoHumo`, `Llamarada`...) o un aviso de su base: `_inicio`, `_dano`, `_fase2`/`_fase3`, `_castigo`, `_toque`, `_proyectil`, `_invocar`, `_empuje`, `_avisoempuje`, `_peligro`, `_dano_directo`, `_reinicio`. El aviso no cambia nada del combate.
- **Quién suena:** `SonidosJefes58` (se engancha solo al arrancar) pone un `AudioJefe58` a cada jefe 5-8 y toca `<jefe>_<acción>` (`camazotz_picada`, `supay_peligro_aviso` y, al caer, `supay_peligro_golpe`). Una acción sin clip no suena. Los quejidos de daño van separados al menos 0,35 s.
- **Las formas de El Olvido** (chorro, veneno, coz, tajo, hachazo, embestida, picada, chillido, rayo de humo, llamarada) son los sonidos de cada guardián "en tinta": más graves, apagados y con una cola invertida.
- **Música en tres fases:** `<jefe>_musica`, `_musica_fase2` y `_musica_fase3`, del mismo largo (34-46 s). `MusicaJefe` admite ahora una tercera pista (`Fase(n)`): las tres suenan sincronizadas y se cruzan al cambiar de fase.

| Jefe | Fase 1 | Fase 2 | Fase 3 |
|---|---|---|---|
| Camazotz | La frigio, 112 BPM: tunkul, sonajas, ocarina | caverna a oscuras: latido, silbidos disonantes, gotas | enjambre: sonajas en trémolo, tunkul doble, chillidos |
| Tezcatlipoca | Re pentatónico, 100 BPM: huehuetl, teponaztli, caracol, flauta | jaguar: tambores al doble, metal grave, ayoyotes | espejos: cristal en arpegio, campanas al revés |
| Supay | Mi pentatónico, 96 BPM: bombo, charango, quena, zampoña | la plaza se hunde: tierra, coro grave | crece: taikos, metal, quena aguda |
| El Olvido | El tema principal en celesta, con reloj y coro | el tema pasa por los instrumentos de cada guardián | forma real: coro grande, taikos, tema entero |

Pruebas: `SonidosJefes58Tests`: cada `Animar` de los 4 jefes tiene su sonido, y en juego la música pasa por las 3 fases.

### Pantalla de carga con línea de tiempo (GDD 11.3)

La escena `Carga` del Integrante 4 cambia la barra simple por una línea de tiempo (`LoadingTimelineView`, que arma `LoadingScreen` al empezar; la lógica está en `LoadingTimeline`, en el núcleo del Integrante 4):

- Bajo el título, la cultura y su época ("Antiguo Egipto · hacia 1300 a. C.").
- Ocho puntos, uno por cultura, con su nombre y su época. Los niveles ya terminados van en su color y el que se carga late.
- Un pequeño UNIT-404 va del punto anterior al que se carga, según el progreso de `LoadSceneAsync`.
- Abajo, un consejo de juego o un dato de esa cultura, que cambia en cada carga.
- Una sombra desde el borde inferior para que se lea sobre cualquier fondo.

No hace falta regenerar la escena. Pruebas: `LineaTiempoCargaTests` (con `U404_CAPTURA=<carpeta>` también guarda una captura de cómo se ve).

### Pantalla de cierre con estadísticas (GDD 11.8)

En `Cierre`, Ada se despide con voz ("Ada: Gracias por recordar.", `ada_voz_75`). La frase se queda arriba y aparece una tarjeta con las estadísticas de la partida; cada número sube uno tras otro:

| Fila | Valor |
|---|---|
| Puntaje total | suma del mejor puntaje de cada nivel, de 800 |
| Sellos | de 24 |
| Glifos | de 64 |
| Guardianes vencidos | de 8 |
| Logros | de los 9 de `AchievementRules.All` |
| Rituales interrumpidos | sin máximo |
| Tiempo de juego | en horas, minutos y segundos |

Un total completo se pinta en ámbar. La primera tecla termina el conteo y la segunda vuelve al inicio; si nadie toca nada, vuelve solo a los 30 s.

- **Tiempo de juego:** lo cuenta `ContadorTiempoJuego` (Integrante 1, se crea solo). Solo suma tiempo dentro de los niveles y con `Time.deltaTime`, así que la pausa no cuenta. Lo guarda en `SaveSystem.PlayTime` (`u404.tiempoJuego`) cada 15 s y al cambiar de escena. "Nueva partida" lo borra.
- **Código:** la lógica está en `ClosingStats` (núcleo del Integrante 4) y la tarjeta en `ClosingStatsView`, que arma `StoryScene` al terminar la despedida.
- **Pruebas:** `CierreEstadisticasTests`, que guarda y restaura el guardado que toca. Con `U404_CAPTURA` también guarda una captura.

### Epílogo ilustrado (GDD 11.8)

En `Despedida`, `StoryScene` abre el Libro de la Humanidad (`EpilogueBook`) en lugar de las tres líneas de texto. Dura unos 40 s y Espacio lo salta:

1. **El libro se reconstruye:** 18 hojas sueltas entran volando y se asientan mientras el libro aparece, con el sonido `libro_reconstruye`.
2. **Las siete culturas restauradas, página por página:**
   - a la izquierda, la ilustración, el guardián vencido y la época;
   - a la derecha, "Escrito recuperado", la cultura y lo que dejó a la humanidad (`EpiloguePages.Legacy`).
   - Cada página pasa con el giro de la hoja y el sonido `libro_pagina`.
3. **La última página queda en blanco** y "El siguiente capítulo lo escribes tú" se escribe sola con tinta dorada. Después vienen los créditos.

**Ilustraciones:** son los fondos de cada nivel (`Art/Screens/Fondo_*.png`) pasados a tinta y aguada sobre pergamino. Las hace el menú *UNIT-404 → Integrante 4 → Ilustrar páginas del epílogo* (`EpilogueArtBuilder`) y quedan en `Resources/Epilogo/Pagina_1..7.png`. Si faltan, la escena vuelve a las líneas de texto de siempre. Los sonidos están sintetizados en `sonidos58.py`.

**Pruebas:** `EpilogoIlustradoTests` recorre el libro entero a velocidad x6. Con `U404_CAPTURA` también guarda una captura.

## 11. Lo que queda

- **Integrante 4:** que `LevelSceneBuilder.BuildAll()` llame a `RegenerarNiveles.Insertar()` después de `InsertarJugador.Run()`, para que regenerar los niveles no borre jefes, Observadores ni barra común.
- **Integrante 3:** los niveles 5-8 no tienen enemigos de nivel. Se pueden reutilizar `EnemigoHumano`, `Observador` y `CrearObservadores.Vestir`; con enemigos humanos, el ritual funcionará allí sin más cambios.
- **Integrante 2:**
  - Confirmar las licencias de la tabla anterior.
