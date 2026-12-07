using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Colliders que siguen el cuerpo del modelo de un jefe. La capsula del jefe mide 3 m de ancho y los
// modelos llegan a 9 m (la cola enroscada de Tiamat y de Apofis, el cuerpo de caballo de Cronos):
// sin esto los disparos y la Embestida atravesaban buena parte del cuerpo.
//
// Se calcula al crear el prefab, con el modelo en su pose de reposo:
//  - Mallas con huesos: cada vertice cuenta para su hueso de mayor peso. Por cada hueso con
//    vertices suficientes se ajusta una capsula (o una caja si la nube es plana, como las alas) en
//    el espacio del hueso, asi que sigue al hueso cuando la animacion lo mueve.
//  - Mallas rigidas (la cabeza de Apofis, las cabezas de dragon de Tiamat): un collider en la pieza.
// Los colliders van en hijos "Col_<hueso>" con la capa del jefe y SIN tag (ver ContactoCuerpoJefe).
public static class CollidersCuerpo
{
    public const string Prefijo = "Col_";

    // excluir: trozos de nombre de huesos o mallas que no deben chocar (dedos, crin, ojos...).
    // Devuelve cuantos colliders se crearon.
    public static int Poner(GameObject modelo, int capa, string[] excluir,
                            int minVertices = 60, float minPiezaRigida = 0.4f)
    {
        bool Excluido(string nombre) => excluir.Any(e => nombre.Contains(e));
        int creados = 0;

        // 1. Mallas con huesos: vertices (en el mundo, pose de reposo) agrupados por hueso dominante.
        var porHueso = new Dictionary<Transform, List<Vector3>>();
        var temp = new Mesh();
        foreach (SkinnedMeshRenderer s in modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (Excluido(s.name) || s.sharedMesh == null || s.bones.Length == 0) continue;
            BoneWeight[] pesos = s.sharedMesh.boneWeights;
            if (pesos.Length == 0) continue;
            s.BakeMesh(temp, true);                    // ya incluye la escala del objeto
            Vector3[] vs = temp.vertices;
            Matrix4x4 m = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one);
            for (int i = 0; i < vs.Length && i < pesos.Length; i++)
            {
                Transform hueso = s.bones[pesos[i].boneIndex0];
                if (hueso == null || Excluido(hueso.name)) continue;
                if (!porHueso.TryGetValue(hueso, out List<Vector3> lista)) porHueso[hueso] = lista = new List<Vector3>();
                lista.Add(m.MultiplyPoint3x4(vs[i]));
            }
        }
        Object.DestroyImmediate(temp);

        foreach (var par in porHueso.OrderBy(p => p.Key.name))
        {
            if (par.Value.Count < minVertices) continue;
            Transform hueso = par.Key;
            List<Vector3> locales = par.Value.Select(p => hueso.InverseTransformPoint(p)).ToList();
            if (Ajustar(hueso, locales, capa)) creados++;
        }

        // 2. Piezas rigidas (MeshRenderer) de tamano suficiente.
        foreach (MeshFilter mf in modelo.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || Excluido(mf.name) || mf.GetComponent<MeshRenderer>() == null) continue;
            Vector3 tam = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale);
            if (Mathf.Max(tam.x, tam.y, tam.z) < minPiezaRigida) continue;
            if (Ajustar(mf.transform, mf.sharedMesh.vertices.ToList(), capa)) creados++;
        }
        return creados;
    }

    // Ajusta un collider a una nube de puntos en el espacio local de "padre". Recorta el 3 % de cada
    // extremo por eje para que una pua o un vertice suelto no lo agranden.
    static bool Ajustar(Transform padre, List<Vector3> puntos, int capa)
    {
        if (puntos.Count < 4) return false;
        Vector3 min = new Vector3(Percentil(puntos, 0, 0.03f), Percentil(puntos, 1, 0.03f), Percentil(puntos, 2, 0.03f));
        Vector3 max = new Vector3(Percentil(puntos, 0, 0.97f), Percentil(puntos, 1, 0.97f), Percentil(puntos, 2, 0.97f));
        Vector3 centro = (min + max) * 0.5f;
        Vector3 tam = max - min;

        // Grosor minimo de 25 cm en el mundo, para que una membrana plana siga siendo un blanco.
        Vector3 escala = padre.lossyScale;
        for (int e = 0; e < 3; e++)
        {
            float minimoLocal = 0.25f / Mathf.Max(Mathf.Abs(escala[e]), 0.0001f);
            tam[e] = Mathf.Max(tam[e], minimoLocal);
        }

        var go = new GameObject(Prefijo + padre.name);
        go.layer = capa;
        go.transform.SetParent(padre, false);

        // Ejes ordenados por tamano en el mundo (la escala puede no ser igual en los tres).
        Vector3 tamMundo = Vector3.Scale(tam, new Vector3(Mathf.Abs(escala.x), Mathf.Abs(escala.y), Mathf.Abs(escala.z)));
        int[] ejes = { 0, 1, 2 };
        System.Array.Sort(ejes, (a, b) => tamMundo[b].CompareTo(tamMundo[a]));
        int largo = ejes[0], medio = ejes[1], corto = ejes[2];

        // Nube plana (ala, aleta): caja. Si no, capsula a lo largo del eje mas largo.
        if (tamMundo[corto] < tamMundo[medio] * 0.5f)
        {
            var caja = go.AddComponent<BoxCollider>();
            caja.center = centro;
            caja.size = tam;
        }
        else
        {
            var cap = go.AddComponent<CapsuleCollider>();
            cap.direction = largo;
            cap.center = centro;
            // Radio: promedio de los dos semiejes cortos (en unidades locales del eje "medio").
            cap.radius = (tam[medio] + tam[corto]) * 0.25f;
            cap.height = Mathf.Max(tam[largo], cap.radius * 2f);
        }
        return true;
    }

    static float Percentil(List<Vector3> puntos, int eje, float p)
    {
        var valores = puntos.Select(v => v[eje]).OrderBy(v => v).ToList();
        int i = Mathf.Clamp(Mathf.RoundToInt(p * (valores.Count - 1)), 0, valores.Count - 1);
        return valores[i];
    }
}
