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
2. Tests: Test Runner → EditMode → `Unit404.Integrante3.Tests.EditMode` (32 casos, 8 reglas por nivel).

## 3. Jefes

| Jefe | Carpeta | Clips |
|---|---|---|
| Camazotz | `Jefes/Camazotz` | Reposo, Vuelo_Idle, Aturdido (bucle); Picada, Chillido, Invocar |
| Tezcatlipoca | `Jefes/Tezcatlipoca` | Guerrero: Reposo, Recarga (bucle); RayoHumo, Garras, ColocarEspejo, Transformacion. Jaguar: Reposo, Correr (bucle); Embestida, Zarpazo |
| Supay | `Jefes/Supay` | Reposo, Caminar (bucle); Embestida, Golpe, Coletazo, Llamarada, Dano, Muerte |
| El Olvido | `Jefes/El_Olvido` | Masa: Reposo (bucle), Abrir, Ataque, Dano, Hundirse, Surgir. Forma real: Reposo (bucle), Golpe, Lanzar_Paginas, Pulso, Dano, Muerte |

- Los FBX se importan solos con rig Generic, clips sin prefijo y materiales URP (`Jefes/Editor/JefesImportEditor.cs`, `El_Olvido/Editor/OlvidoTintaEditor.cs`).
- El Olvido usa el shader `UNIT404/Olvido/Tinta`. `TintaOlvido.cs` pone la tinta a cualquier modelo (también a los guardianes 1-4) y anima `Derretir()` / `Formar()`.
- En cada arena el jefe es un objeto con tag y capa `Jefe`, collider de cápsula y su modelo como hijo. La lógica de combate llega en el siguiente bloque de trabajo.

## 4. Contrato con los otros integrantes

- **Integrante 1 (jugador):** cada nivel tiene `PlayerStart`, `Main Camera` y un cubo `JugadorTemporal` (tag `Player`, `JugadorProvisional`) que se borra solo cuando aparece el robot real. La cámara `CamaraTerceraPersona` se apaga sola si el jugador no es el provisional. `ZonaCaida` devuelve al jugador al último punto de control mientras no esté integrada la reaparición del Integrante 1.
- **Integrante 4 (flujo):** para insertar los niveles 5-8 hay que agregarlos a `SceneFlow.Story` (con sus transiciones) y volver a correr **Conectar escenas (Build Settings)**. El HUD, el menú de pausa y la pantalla de caída de sus niveles se añadirán a estas escenas cuando su código esté en `main`.
- Todos los scripts del Integrante 3 están en el espacio de nombres `Unit404.Integrante3` para no chocar con las clases de otras ramas al integrar.

## 5. No subir

- `ProjectSettings/SceneTemplateSettings.json` (lo crea el editor y es local).
