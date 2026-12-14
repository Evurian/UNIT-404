using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menu: UNIT-404 > Integrante 2 > Regenerar niveles (con jefes y Observadores)
// LevelSceneBuilder.BuildAll (Integrante 4) rehace las escenas NivelN desde cero: deja los marcadores de los
// jefes y las capsulas grises de los Observadores, y al final llama a Insertar() para volver a poner los jefes
// (InsertarJefes) y los personajes de los Observadores (CrearObservadores). Este menu lo corre pidiendo permiso.
//   Unity.exe -batchmode -quit -projectPath <proyecto> -executeMethod RegenerarNiveles.Todo
// Ademas, al guardar una escena NivelN avisa en la consola si le faltan jefe u Observadores con personaje.
[InitializeOnLoad]
public static class RegenerarNiveles
{
    public const string Menu = "UNIT-404/Integrante 2/Regenerar niveles (con jefes y Observadores)";

    static RegenerarNiveles()
    {
        EditorSceneManager.sceneSaved -= AlGuardar;
        EditorSceneManager.sceneSaved += AlGuardar;
    }

    [MenuItem(Menu)]
    public static void Regenerar()
    {
        if (!EditorUtility.DisplayDialog("Regenerar niveles",
                "Se rehacen las escenas NivelN con LevelSceneBuilder.BuildAll (Integrante 4) y despues se vuelven a " +
                "poner los jefes y los Observadores. Los cambios hechos a mano en esas escenas se pierden.",
                "Regenerar", "Cancelar"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Todo();
    }

    // Tambien para batchmode (-executeMethod RegenerarNiveles.Todo).
    public static void Todo()
    {
        LevelSceneBuilder.BuildAll();      // ya termina llamando a Insertar()
    }

    // Solo la parte del Integrante 2 (la llama BuildAll al final; sirve tambien despues de regenerar a mano).
    public static void Insertar()
    {
        InsertarJefes.Run();
        CrearObservadores.InsertarObservadores();
        AssetDatabase.SaveAssets();
    }

    // Lo que le falta a una escena de nivel: jefe sin poner (marcador sin JefeBase) y capsulas Observador sin
    // personaje. Vacio = completa. Las escenas que no son NivelN no se revisan.
    public static List<string> Faltantes(Scene escena)
    {
        var faltan = new List<string>();
        int nivel = InsertarJefes.NumeroNivel(escena.name);
        if (nivel < 1) return faltan;
        var todos = escena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();

        foreach (InsertarJefes.Jefe j in InsertarJefes.Jefes.Where(j => j.nivel == nivel))
            if (!todos.Any(t => t.GetComponent<JefeBase>() != null))
                faltan.Add("el jefe (" + j.marcador + ")");

        if (CrearObservadores.Niveles.Contains(nivel))
        {
            var sinPersonaje = todos.Where(t => t.CompareTag(Tags.Observador) && t.Find("Personaje") == null
                                                && CrearObservadores.PersonajePara(nivel, t.name) != null)
                                    .Select(t => t.name).ToList();
            if (sinPersonaje.Count > 0)
                faltan.Add(sinPersonaje.Count + " Observadores sin personaje (" + string.Join(", ", sinPersonaje) + ")");
        }
        return faltan;
    }

    static void AlGuardar(Scene escena)
    {
        if (Application.isBatchMode) return;     // en batchmode se guardan a medio insertar
        List<string> faltan = Faltantes(escena);
        if (faltan.Count > 0)
            Debug.LogWarning("[Integrante 2] " + escena.name + " no tiene " + string.Join(" ni ", faltan) +
                             ". Si se regenero con LevelSceneBuilder, corre el menu " + Menu + " (o solo " +
                             "'Insertar jefes en niveles' y 'Insertar Observadores en niveles').");
    }
}
