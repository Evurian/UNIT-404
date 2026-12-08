using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menu: UNIT-404 > Integrante 2 > Insertar jefes en niveles
// Pone el prefab de cada jefe en su escena NivelN_* (del Integrante 4), igual que InsertarJugador
// (Integrante 1) pone al jugador:
//   - cambia el marcador con tag Jefe (capsula "Tiamat", "Apofis"...) por el prefab, en su misma x, z;
//   - lo apoya en el suelo de la arena (lo mas alto del Entorno bajo esa x, como SurfaceTop del nivel);
//   - pone un trigger PuertaArena ("ActivadorJefe") dentro del "PuertaArena" del nivel: una franja de
//     LargoActivador m desde la puerta; al cruzarla, el jefe empieza a pelear; como alli reaparece el
//     jugador (puerta y Checkpoint_2, x 124), al volver tras morir se reactiva;
//   - pone la barra de vida comun de los jefes (BossBarView del Integrante 4) si la escena no la tiene.
// Se puede correr las veces que haga falta: reemplaza el jefe y el activador que ya hubiera.
// Para que no se pierdan al regenerar los niveles, LevelSceneBuilder.BuildAll puede llamar a
// InsertarJefes.Run() despues de InsertarJugador.Run().
// Niveles 1, 2, 3 y 4.
public static class InsertarJefes
{
    public const string NombreActivador = "ActivadorJefe";

    public struct Jefe
    {
        public int nivel;
        public string marcador;
        public string prefab;
        public Jefe(int nivel, string marcador, string prefab) { this.nivel = nivel; this.marcador = marcador; this.prefab = prefab; }
    }

    public static readonly Jefe[] Jefes =
    {
        new Jefe(1, "Tiamat", "Assets/Integrante2/Prefabs/Tiamat.prefab"),
        new Jefe(2, "Apofis", "Assets/Integrante2/Prefabs/Apofis.prefab"),
        new Jefe(3, "Cronos", "Assets/Integrante2/Prefabs/Cronos.prefab"),   // 3D: camina hacia el jugador
        new Jefe(4, "Chiyou", "Assets/Integrante2/Prefabs/Chiyou.prefab"),   // 3D: camina hacia el jugador
    };

    [MenuItem("UNIT-404/Integrante 2/Insertar jefes en niveles")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string activa = EditorSceneManager.GetActiveScene().path;

        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            int nivel = NumeroNivel(Path.GetFileNameWithoutExtension(ruta));
            foreach (Jefe j in Jefes)
            {
                if (j.nivel != nivel) continue;
                try
                {
                    Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
                    GameObject jefe = Insertar(escena, j);
                    EditorSceneManager.MarkSceneDirty(escena);
                    EditorSceneManager.SaveScene(escena);
                    Debug.Log("[InsertarJefes] " + escena.name + ": " + jefe.name + " en " + jefe.transform.position + ", base " + Fondo(jefe.GetComponent<Collider>()).ToString("0.00") + " sobre suelo " + AlturaSuelo(escena, jefe.transform.position.x).ToString("0.00"));
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[InsertarJefes] " + ruta + ": " + e.Message);
                }
            }
        }

        if (!Application.isBatchMode && !string.IsNullOrEmpty(activa) && File.Exists(activa))
            EditorSceneManager.OpenScene(activa, OpenSceneMode.Single);
    }

    public static int NumeroNivel(string nombreEscena)
    {
        for (int i = 1; i <= 8; i++)
            if (nombreEscena.StartsWith("Nivel" + i + "_")) return i;
        return 0;
    }

    // Pone el jefe en la escena abierta y devuelve la instancia.
    public static GameObject Insertar(Scene escena, Jefe j)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(j.prefab);
        if (prefab == null) throw new System.Exception("No existe " + j.prefab + " (Crear prefabs de jefes)");

        // Sitio: el marcador del Integrante 4, o el jefe puesto en una pasada anterior.
        Vector3? sitio = null;
        var sobran = new System.Collections.Generic.List<GameObject>();
        foreach (GameObject go in escena.GetRootGameObjects())
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                bool esMarcador = t.name == j.marcador && t.CompareTag(Tags.Jefe) && t.GetComponent<JefeBase>() == null;
                if (!esMarcador && t.GetComponent<JefeBase>() == null) continue;
                if (sitio == null || esMarcador) sitio = t.position;   // el marcador manda
                sobran.Add(t.gameObject);
            }
        if (sitio == null) throw new System.Exception("No hay marcador '" + j.marcador + "' con tag Jefe");
        foreach (GameObject go in sobran)
            if (go != null) Object.DestroyImmediate(go);

        var jefe = (GameObject)PrefabUtility.InstantiatePrefab(prefab, escena);
        jefe.name = prefab.name;
        float suelo = AlturaSuelo(escena, sitio.Value.x);
        jefe.transform.position = new Vector3(sitio.Value.x, 0f, 0f);
        Collider c = jefe.GetComponent<Collider>();
        float base_ = c != null ? jefe.transform.position.y - Fondo(c) : 0f;
        jefe.transform.position = new Vector3(sitio.Value.x, suelo + base_, 0f);

        ConectarPuerta(escena, jefe.GetComponent<JefeBase>());
        PonerBarraComun(escena, j.nivel);
        return jefe;
    }

    // Barra de vida unica de los 8 jefes: la del Integrante 4 (BossBarView, hecha con su FlowSceneBuilder, en el
    // color de la cultura). BarraVidaJefe la encuentra al empezar y la llena. Si ya hay una, no se toca.
    public static BossBarView PonerBarraComun(Scene escena, int nivel)
    {
        foreach (GameObject go in escena.GetRootGameObjects())
        {
            var ya = go.GetComponentInChildren<BossBarView>(true);
            if (ya != null) return ya;
        }
        Scene activa = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(escena);             // AddBossBar crea el lienzo en la escena activa
        try { return FlowSceneBuilder.AddBossBar(nivel, null); }   // sin interfaceGroup: solo lo usa El Olvido
        finally { if (activa.IsValid() && activa != escena) SceneManager.SetActiveScene(activa); }
    }

    // Altura (mundo) de la parte mas baja del collider, calculada con su forma y su Transform.
    // No se usa Collider.bounds: en batchmode no se actualiza al mover un objeto recien instanciado
    // (ni con Physics.SyncTransforms) y el jefe quedaba flotando 14-22 m sobre la arena.
    public static float Fondo(Collider c)
    {
        Vector3 centro, ext;
        switch (c)
        {
            case CapsuleCollider cap:
                centro = cap.center;
                ext = Vector3.one * cap.radius;
                ext[cap.direction] = Mathf.Max(cap.height / 2f, cap.radius);
                break;
            case BoxCollider box: centro = box.center; ext = box.size / 2f; break;
            case SphereCollider sph: centro = sph.center; ext = Vector3.one * sph.radius; break;
            default: return c.bounds.min.y;
        }
        float fondo = float.MaxValue;
        for (int i = 0; i < 8; i++)
        {
            var esquina = new Vector3((i & 1) == 0 ? -ext.x : ext.x, (i & 2) == 0 ? -ext.y : ext.y, (i & 4) == 0 ? -ext.z : ext.z);
            fondo = Mathf.Min(fondo, c.transform.TransformPoint(centro + esquina).y);
        }
        return fondo;
    }

    // Lo mas alto del Entorno solido bajo (x, z = 0): lo mismo que usa LevelSceneBuilder (SurfaceTop)
    // para la puerta de la arena: solo las piezas bajo la raiz "Nivel". Las piezas altas (columnas, muros de mas de 4 m) no cuentan.
    public static float AlturaSuelo(Scene escena, float x)
    {
        int entorno = LayerMask.NameToLayer("Entorno");
        float alto = 0f;
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            if (raiz.name != "Nivel") continue;   // como SurfaceTop: fuera quedan los Limites (techo invisible)
            foreach (Collider c in raiz.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || c.gameObject.layer != entorno || !c.CompareTag("Untagged")) continue;
                Bounds b = c.bounds;
                if (b.min.x <= x && b.max.x >= x && b.min.z <= 0f && b.max.z >= 0f && b.size.y < 4f)
                    alto = Mathf.Max(alto, b.max.y);
            }
        }
        return alto;
    }

    // Fondo de la franja en los niveles 3D: todo el ancho entre los limites del nivel (z +-13).
    public const float AnchoArena3D = 26f;
    // Largo de la franja desde la puerta (x 122): cubre la reaparicion (Checkpoint_2, x 124) y acaba antes
    // de la decoracion de la arena (braseros del nivel 3 en x 127); LevelSceneTests no deja triggers encima.
    public const float LargoActivador = 4f;

    public static bool EsNivel3D(Scene escena)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
            foreach (LevelSettings ls in raiz.GetComponentsInChildren<LevelSettings>(true))
                return ls.mode == FlightMode.Mode3D;
        return false;
    }

    static void ConectarPuerta(Scene escena, JefeBase jefe)
    {
        Transform puerta = null;
        foreach (GameObject raiz in escena.GetRootGameObjects())
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == "PuertaArena" && t.GetComponent<PuertaArena>() == null) { puerta = t; break; }
        if (puerta == null) throw new System.Exception("El nivel no tiene 'PuertaArena'");

        Transform viejo = puerta.Find(NombreActivador);
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        // Franja de la entrada: desde la puerta (x 122) LargoActivador m, del suelo (la puerta esta 1 m
        // sobre el) a 11 m de alto (bajo el techo del nivel, suelo + 12) y 2 m de fondo (el camino 2.5D).
        // Cubre la reaparicion (puerta y Checkpoint_2, x 124) para que, al volver tras morir, el jefe
        // reiniciado vuelva a pelear (PuertaArena.Update). No cubre toda la arena: chocaba con su decoracion.
        float largo = LargoActivador;
        var go = new GameObject(NombreActivador);
        go.transform.SetParent(puerta, false);
        var caja = go.AddComponent<BoxCollider>();
        caja.isTrigger = true;
        // En los niveles 3D el jugador vuela a lo ancho (adarve de 8 m y senderos laterales a z +-9..12):
        // la franja cubre todo ese fondo, hasta los limites del nivel.
        float fondo = EsNivel3D(escena) ? AnchoArena3D : 2f;
        caja.center = new Vector3(largo / 2f, 4.5f, 0f);
        caja.size = new Vector3(largo, 11f, fondo);
        var p = go.AddComponent<PuertaArena>();
        p.jefe = jefe;
        p.mostrarFranja = false;
    }
}
