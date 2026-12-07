using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Crea un AnimatorController por modelo de jefe con un estado por clip del FBX (el de reposo como estado inicial).
/// Los jefes cruzan a los estados por nombre con Animator.CrossFade (JefeBase.Animar), sin transiciones a mano.
/// Si el controlador ya existe se actualiza en su sitio (mismo GUID): las escenas que lo usan no se rompen al añadir
/// clips nuevos al FBX.
/// </summary>
public static class AnimadoresJefesEditor
{
    public static readonly (string fbx, string controlador)[] Modelos =
    {
        ("Assets/Integrante3/Jefes/Camazotz/Modelos/Camazotz.fbx", "Assets/Integrante3/Jefes/Camazotz/Animacion/AC_Camazotz.controller"),
        ("Assets/Integrante3/Jefes/Tezcatlipoca/Modelos/Tezcatlipoca.fbx", "Assets/Integrante3/Jefes/Tezcatlipoca/Animacion/AC_Tezcatlipoca.controller"),
        ("Assets/Integrante3/Jefes/Tezcatlipoca/Modelos/Tezcatlipoca_Jaguar.fbx", "Assets/Integrante3/Jefes/Tezcatlipoca/Animacion/AC_Jaguar.controller"),
        ("Assets/Integrante3/Jefes/Supay/Modelos/Supay.fbx", "Assets/Integrante3/Jefes/Supay/Animacion/AC_Supay.controller"),
        ("Assets/Integrante3/Jefes/El_Olvido/Modelos/OLV_Masa.fbx", "Assets/Integrante3/Jefes/El_Olvido/Animacion/AC_Olvido_Masa.controller"),
        ("Assets/Integrante3/Jefes/El_Olvido/Modelos/OLV_Forma.fbx", "Assets/Integrante3/Jefes/El_Olvido/Animacion/AC_Olvido_Forma.controller"),
    };

    [MenuItem("UNIT-404/Jefes/Crear controladores de animación")]
    public static void CrearTodos()
    {
        foreach (var m in Modelos) Crear(m.fbx, m.controlador);
        AssetDatabase.SaveAssets();
    }

    public static AnimatorController Crear(string fbx, string ruta)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
        if (clips.Length == 0) { Debug.LogWarning("Jefes: sin clips en " + fbx); return null; }
        Directory.CreateDirectory(Path.GetDirectoryName(ruta));
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ruta);
        if (ac == null) ac = AnimatorController.CreateAnimatorControllerAtPath(ruta);
        var sm = ac.layers[0].stateMachine;
        // fuera los estados cuyo clip ya no está en el FBX
        foreach (var cs in sm.states.Where(cs => !clips.Any(c => c.name == cs.state.name)).ToArray()) sm.RemoveState(cs.state);
        AnimatorState inicial = null;
        foreach (var c in clips.OrderBy(c => c.name))
        {
            var s = sm.states.Select(cs => cs.state).FirstOrDefault(x => x.name == c.name) ?? sm.AddState(c.name);
            s.motion = c;
            if (c.name.EndsWith("Reposo")) inicial = s;
        }
        if (inicial != null) sm.defaultState = inicial;
        EditorUtility.SetDirty(ac);
        Debug.Log($"Jefes: {ruta} con {clips.Length} estados");
        return ac;
    }
}
