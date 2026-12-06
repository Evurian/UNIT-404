using System.Linq;
using UnityEditor;
using UnityEngine;

// Art pass of levels 1-4 (ODD integrante-4-arte-hud, T3-T6, T11): foreground detail, a historical landmark behind each
// level, contact shadows, sky decor and ambient life. Everything here is decorative: no colliders, nothing on the
// "Entorno" layer, so gameplay, play bounds and the minimap contract (S4) are untouched.
public static partial class LevelSceneBuilder
{
    const string GenFolder = "Assets/Integrante4/Art/Generado/";

    // Called from Finish after the day look. "Atmosfera" and "PrimerPlano" are hidden while the minimap is baked.
    static void ArtPass(int level, bool freeDepth)
    {
        Landmark(level);
        Foreground(level, freeDepth);
        ContactShadows();
        SkyLife(level, freeDepth);
        if (level == 4) { ChinaEntrance(); CorridorCamera(); }
    }

    // S17 (T23): the camera stays between the hillside walls along the pass and the entrance avenue.
    static void CorridorCamera()
    {
        var wall = GameObject.Find("Ladera_Der").GetComponent<Collider>().bounds;
        var guard = Camera.main.gameObject.AddComponent<CorridorCameraGuard>();
        guard.xMin = -EntranceLength;
        guard.xMax = wall.max.x;
        guard.halfWidth = Mathf.Abs(wall.min.z) - 0.6f;
        guard.wallTop = wall.max.y + 1f;
        // the first frame already shows the robot from behind, down the avenue, instead of the wall in front of z -16
        Vector3 start = GameObject.Find("PlayerStart").transform.position;
        Camera.main.transform.position = start + new Vector3(-10f, 4f, 0f);
        Camera.main.transform.LookAt(start);
    }

    // ---------------- China start (S14, T20) ----------------
    // "Solo algo estetico": a paved avenue behind the start (x < 0) between the same hillside walls, a paifang, guardian
    // lions, lanterns and a gate tower closing the view, so the camera never looks down the cliff behind the robot.
    // Kit meshes only, no colliders, default layer: the play limits, fall zone and PlayerStart do not move.
    const float EntranceLength = 56f;

    static void ChinaEntrance()
    {
        const string culture = "China";
        var root = new GameObject("Entrada").transform;
        System.Func<string, GameObject> load = piece => AssetDatabase.LoadAssetAtPath<GameObject>(ArtFolder + culture + "/china_" + piece + ".fbx");
        System.Action<string, Vector3, Vector3, float> put = (piece, at, scale, yaw) =>
        {
            var prefab = load(piece);
            if (prefab == null) { Debug.LogWarning("Entrance piece missing: china_" + piece); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            go.name = "Entrada_" + piece;
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = scale;
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            Skin(go, 0, KitMaterial(culture, "china_" + piece, Color.gray));
        };

        // paving: 4 m platform modules, top flush with the path (y 0), across the 8 m path and under the walls
        for (float x = -2f; x > -EntranceLength; x -= 4f)
            for (float z = -6f; z <= 6f; z += 4f)
                put("platform", new Vector3(x, -1f, z), Vector3.one, (Mathf.RoundToInt(x + z) & 4) == 0 ? 0f : 180f);
        // hillside walls carried on (10 m pieces, 12 m high, 2 m deep, like Ladera_*), and an earth bank below them
        for (float x = -5f; x > -EntranceLength; x -= 10f)
            foreach (int side in new[] { -1, 1 })
                put("wall", new Vector3(x, 0f, side * LaderaZ), new Vector3(1f, 2.4f, 2f), side < 0 ? 180f : 0f);
        var bank = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bank.name = "Entrada_Terraplen";
        Object.DestroyImmediate(bank.GetComponent<Collider>());
        bank.transform.SetParent(root, false);
        bank.transform.position = new Vector3(-EntranceLength / 2f, -6f, 0f);
        bank.transform.localScale = new Vector3(EntranceLength, 10f, 2f * LaderaZ + 2f);
        bank.GetComponent<Renderer>().sharedMaterial = Plain(Hex(ScatterHex[3][0]));
        // stone curbs fill the 0.5 m between the 8 m path floor and the closer walls along the mountain pass (x 0-40)
        foreach (int side in new[] { -1, 1 })
        {
            var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            curb.name = "Entrada_Bordillo_" + (side < 0 ? "I" : "D");
            Object.DestroyImmediate(curb.GetComponent<Collider>());
            curb.transform.SetParent(root, false);
            curb.transform.position = new Vector3(20f, -0.45f, side * (LaderaZ - 0.75f));
            curb.transform.localScale = new Vector3(40f, 1f, 0.6f);
            curb.GetComponent<Renderer>().sharedMaterial = bank.GetComponent<Renderer>().sharedMaterial;
        }
        // a paifang over the avenue, guardian lions and lanterns along it
        foreach (int side in new[] { -1, 1 })
        {
            put("column", new Vector3(-18f, 0f, side * 3.25f), Vector3.one, 0f);
            put("lion", new Vector3(-12f, 0f, side * 3.2f), Vector3.one, side < 0 ? 180f : 0f);
            for (float x = -8f; x > -EntranceLength + 4f; x -= 12f) put("lantern", new Vector3(x - 6f, 0f, side * 3.6f), Vector3.one, side < 0 ? 180f : 0f);
            put("banner", new Vector3(-30f, 0f, side * 3.8f), Vector3.one, side < 0 ? 180f : 0f);
        }
        put("lintel_cn", new Vector3(-18f, 6f, 0f), Vector3.one, 90f);
        // the far end: a cross wall with a gate tower in the middle
        put("tower", new Vector3(-EntranceLength - 1f, 0f, 0f), new Vector3(1.6f, 1.6f, 1.6f), 90f);
        foreach (int side in new[] { -1, 1 })
            put("wall", new Vector3(-EntranceLength - 1f, 0f, side * 9.5f), new Vector3(1f, 2.4f, 2f), 90f);
    }

    // ---------------- landmark (S9, T11) ----------------
    // Size of each landmark (width, height, depth) as exported by landmarks.py, and where it stands: x along the level,
    // gap behind the play area (between the mid hills and the far strip), uniform scale.
    static readonly Vector3[] LandmarkSizes = { new Vector3(58f, 20.8f, 9.6f), new Vector3(21.7f, 18.6f, 46.6f), new Vector3(57f, 30.3f, 58f), new Vector3(72f, 25.5f, 72f) };
    static readonly float[] LandmarkX = { 70f, 60f, 70f, 70f }, LandmarkGap = { 40f, 63f, 48f, 54f }, LandmarkScale = { 1.3f, 1.5f, 1.3f, 1.0f }, LandmarkLift = { 0f, 1f, 0f, 12f }, LandmarkYaw = { 180f, -100f, 180f, 180f }; // the FBX front (Blender -Y) lands on +Z in Unity: 180 turns the reliefs, colonnade and army to the camera (T18). The Sphinx (T22, S16) lies almost in profile (-100): face and nemes towards the start, the lion body along the level, so it needs little depth and sits between the mid layer (in front) and the pyramids (behind) without crossing either

    static void Landmark(int level)
    {
        string culture = Cultures[level - 1], mesh = culture.ToLowerInvariant() + "_landmark";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArtFolder + culture + "/" + mesh + ".fbx");
        if (prefab == null) { Debug.LogWarning("Landmark missing: " + mesh); return; }
        var root = GameObject.Find("Paisaje");
        float edge = GameObject.Find("Limites_Derecha").GetComponent<Collider>().bounds.max.z;
        float groundY = Mathf.Min(-BackdropDrop[BackdropDrop.Length - 1] - 0.5f, levelBounds.min.y - 1f);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root != null ? root.transform : null);
        go.name = "Hito_" + culture;
        go.transform.localScale = Vector3.one * LandmarkScale[level - 1];
        go.transform.position = new Vector3(LandmarkX[level - 1], groundY - 0.05f + LandmarkLift[level - 1] * LandmarkScale[level - 1], edge + LandmarkGap[level - 1]);
        go.transform.rotation = Quaternion.Euler(0f, LandmarkYaw[level - 1], 0f); // it faces -Z: towards the path and the camera
        Skin(go, 0, KitMaterial(culture, mesh, Color.gray));
    }

    // ---------------- generated sprites ----------------
    static Sprite GenSprite(string name, int size, System.Func<float, float, Color> pixel)
    {
        string path = GenFolder + name + ".png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;
        System.IO.Directory.CreateDirectory(GenFolder);
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, pixel((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f));
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = size; // exactly 1 unit across: scale the object to the wanted width
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite ShadowSprite() => GenSprite("Sombra", 64, (u, v) =>
    {
        float r = Mathf.Sqrt(u * u + v * v);
        return new Color(0f, 0f, 0f, Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f) * 0.6f);
    });

    static Sprite CloudSprite() => GenSprite("Nube", 256, (u, v) =>
    {
        // flat-bottomed cumulus: a few overlapping soft discs, noise-eaten edges, shaded underside
        float a = 0f;
        for (int i = 0; i < 6; i++)
        {
            float cx = -0.62f + i * 0.25f, cy = -0.1f + 0.28f * Mathf.Sin(i * 1.7f + 0.4f), r = 0.34f - 0.03f * Mathf.Abs(i - 2.5f);
            float d = Mathf.Sqrt((u - cx) * (u - cx) + ((v - cy) * 1.4f) * ((v - cy) * 1.4f)) / r;
            a = Mathf.Max(a, 1f - d);
        }
        float n = Mathf.PerlinNoise(u * 3f + 7f, v * 3f + 3f);
        a = Mathf.Clamp01(a * 1.8f - (1f - n) * 0.45f);
        if (v < -0.28f) a *= Mathf.Clamp01(1f - (-0.28f - v) * 9f); // flat base
        float shade = Mathf.Lerp(0.78f, 1f, Mathf.Clamp01((v + 0.3f) * 1.6f));
        return new Color(shade, shade, Mathf.Min(1f, shade + 0.03f), a * 0.92f);
    });

    static Sprite SunSprite() => GenSprite("Sol", 128, (u, v) =>
    {
        float r = Mathf.Sqrt(u * u + v * v);
        float disc = Mathf.Clamp01((0.22f - r) * 40f), halo = Mathf.Pow(Mathf.Clamp01(1f - r), 3.2f) * 0.55f;
        float a = Mathf.Max(disc, halo);
        return new Color(1f, Mathf.Lerp(0.9f, 1f, disc), Mathf.Lerp(0.7f, 0.92f, disc), a);
    });

    static Sprite BirdSprite() => GenSprite("Ave", 64, (u, v) =>
    {
        float wing = -0.55f * Mathf.Abs(u) + 0.3f; // a flat V seen from the front
        float a = Mathf.Clamp01((0.075f - Mathf.Abs(v - wing)) * 30f) * (Mathf.Abs(u) < 0.9f ? 1f : 0f);
        return new Color(0.1f, 0.1f, 0.12f, a);
    });

    static Mesh tuftMesh;
    static Mesh TuftMesh()
    {
        if (tuftMesh != null) return tuftMesh;
        string path = GenFolder + "Matojo.asset";
        tuftMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (tuftMesh != null) return tuftMesh;
        System.IO.Directory.CreateDirectory(GenFolder);
        var rnd = new System.Random(11);
        var v = new System.Collections.Generic.List<Vector3>();
        var t = new System.Collections.Generic.List<int>();
        for (int i = 0; i < 7; i++)
        {
            float yaw = (float)rnd.NextDouble() * Mathf.PI * 2f, lean = 0.12f + (float)rnd.NextDouble() * 0.22f, h = 0.35f + (float)rnd.NextDouble() * 0.4f;
            var dir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
            var side = new Vector3(-dir.z, 0f, dir.x) * 0.045f;
            Vector3 b = dir * ((float)rnd.NextDouble() * 0.12f);
            int k = v.Count;
            v.Add(b - side); v.Add(b + side); v.Add(b + dir * lean + Vector3.up * h);
            t.AddRange(new[] { k, k + 2, k + 1 });
        }
        tuftMesh = new Mesh { name = "Matojo" };
        tuftMesh.SetVertices(v);
        tuftMesh.SetTriangles(t, 0);
        tuftMesh.RecalculateNormals();
        tuftMesh.RecalculateBounds();
        AssetDatabase.CreateAsset(tuftMesh, path);
        return tuftMesh;
    }

    static Material Plain(Color c, float smooth = 0f, bool twoSided = false)
    {
        var m = Mat(c);
        m.SetFloat("_Smoothness", smooth);
        if (twoSided) m.SetFloat("_Cull", 0f);
        return m;
    }

    // ---------------- foreground (T3/T4: "empty foreground") ----------------
    // [rock, tuft, bush] colours per culture
    static readonly string[][] ScatterHex =
    {
        new[] { "#A38A66", "#7D8A45", "#6A7A3C", "#B79B6E" },  // Mesopotamia: river clay, reed green
        new[] { "#B89A6A", "#A8A057", "#7F8F45", "#D4B57E" },  // Egipto: sandstone, dry grass, desert shrub
        new[] { "#A8A399", "#7F9A4C", "#5E7D40", "#B8AE98" },  // Grecia: limestone, scrub, olive green
        new[] { "#7F8C88", "#4E7A3F", "#3A6A3A", "#8A8F6E" },  // China: slate, bamboo green
    };

    static void Foreground(int level, bool freeDepth)
    {
        var nivel = GameObject.Find("Nivel").transform;
        var root = new GameObject(freeDepth ? "Atmosfera_Suelo" : "PrimerPlano").transform;
        var rnd = new System.Random(level * 4421);
        string[] hex = ScatterHex[level - 1];
        Color rockCol = Hex(hex[0]), grass = Hex(hex[1]), bush = Hex(hex[2]), ground = Hex(hex[3]);
        var rockMats = new[] { Plain(rockCol), Plain(Color.Lerp(rockCol, Color.black, 0.15f)), Plain(Color.Lerp(rockCol, Color.white, 0.12f)) };
        var grassMats = new[] { Plain(grass, 0f, true), Plain(Color.Lerp(grass, bush, 0.5f), 0f, true), Plain(Color.Lerp(grass, ground, 0.4f), 0f, true) };
        var bushMat = Plain(bush);

        float x0 = levelBounds.min.x - 4f, x1 = levelBounds.max.x + 4f;
        if (freeDepth)
        {
            // 3D worlds: rocks and scrub on the ground far below, so the ground reads as a place when the camera looks down
            float inner = Mathf.Max(-levelBounds.min.z, levelBounds.max.z) + 3f;
            float y = Mathf.Min(-BackdropDrop[BackdropDrop.Length - 1] - 0.5f, levelBounds.min.y - 1f);
            for (float x = x0; x < x1; x += 2.2f)
                for (int side = -1; side <= 1; side += 2)
                    for (int k = 0; k < 2; k++)
                        Scatter(root, rnd, new Vector3(x + (float)rnd.NextDouble() * 2f, y, side * (inner + (float)rnd.NextDouble() * 38f)), rockMats, grassMats, bushMat, 1.7f);
            return;
        }

        // 2.5D: a lumpy strip of ground in front of the path, a little under its floors, with rocks and scrub on it
        float step = 2f, inner25 = 1.8f, span = 11f;
        int nx = Mathf.CeilToInt((x1 - x0) / step), nz = 6;
        var top = new float[nx + 1];
        for (int i = 0; i <= nx; i++) top[i] = SurfaceTop(nivel, x0 + i * step);
        var avg = new float[nx + 1];
        for (int i = 0; i <= nx; i++)
        {
            float sum = 0f; int n = 0;
            for (int d = -3; d <= 3; d++) { int j = Mathf.Clamp(i + d, 0, nx); sum += top[j]; n++; }
            avg[i] = sum / n;
        }
        System.Func<int, int, float> height = (i, j) =>
            avg[i] - 1.25f - 0.55f * j / nz + 0.3f * (Mathf.PerlinNoise(i * 0.35f, j * 0.6f + level) - 0.5f);
        var verts = new Vector3[(nx + 1) * (nz + 1)];
        for (int i = 0; i <= nx; i++)
            for (int j = 0; j <= nz; j++)
                verts[i * (nz + 1) + j] = new Vector3(x0 + i * step, height(i, j), -(inner25 + j * span / nz));
        var tris = new System.Collections.Generic.List<int>();
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                int a = i * (nz + 1) + j, b = (i + 1) * (nz + 1) + j, c = a + 1, d = b + 1;
                tris.AddRange(new[] { a, c, b, b, c, d });
            }
        if (Vector3.Cross(verts[tris[1]] - verts[tris[0]], verts[tris[2]] - verts[tris[0]]).y < 0f)
            for (int t = 0; t < tris.Count; t += 3) { int tmp = tris[t + 1]; tris[t + 1] = tris[t + 2]; tris[t + 2] = tmp; }
        var mesh = new Mesh { name = "Nivel" + level + "_PrimerPlano", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices = verts;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        System.IO.Directory.CreateDirectory(GenFolder);
        string meshPath = GenFolder + mesh.name + ".asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);
        var strip = new GameObject("Terreno_PrimerPlano", typeof(MeshFilter), typeof(MeshRenderer));
        strip.transform.SetParent(root, false);
        strip.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = strip.GetComponent<MeshRenderer>();
        mr.sharedMaterial = Plain(ground);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        for (int i = 0; i < nx; i++)
        {
            int count = 2 + rnd.Next(3);
            for (int k = 0; k < count; k++)
            {
                float fx = (float)rnd.NextDouble(), fz = (float)rnd.NextDouble() * nz * 0.95f;
                int j = Mathf.Min(nz - 1, (int)fz);
                float h = Mathf.Lerp(height(i, j), height(i + 1, j), fx);
                var p = new Vector3(x0 + (i + fx) * step, h, -(inner25 + fz * span / nz));
                if (p.x > ArenaStartX && p.x < ArenaEndX && rnd.NextDouble() < 0.5) continue; // the boss arena stays austere
                Scatter(root, rnd, p, rockMats, grassMats, bushMat, 1f);
            }
        }
    }

    // One piece of ground clutter: mostly scrub tufts, some rocks (a few in clusters), the odd bush.
    static void Scatter(Transform root, System.Random rnd, Vector3 pos, Material[] rocks, Material[] grass, Material bush, float scale)
    {
        double roll = rnd.NextDouble();
        float s = (0.7f + (float)rnd.NextDouble() * 0.9f) * scale;
        if (roll < 0.5)
        {
            var go = new GameObject("Det_Matojo", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = TuftMesh();
            go.GetComponent<MeshRenderer>().sharedMaterial = grass[rnd.Next(grass.Length)];
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, rnd.Next(360), 0f));
            go.transform.localScale = new Vector3(s, s * (0.8f + (float)rnd.NextDouble() * 0.6f), s);
        }
        else if (roll < 0.9)
        {
            int n = rnd.NextDouble() < 0.3 ? 3 : 1;
            for (int i = 0; i < n; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Det_Roca";
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(root, false);
                float r = s * (0.35f + (float)rnd.NextDouble() * 0.45f) * (i == 0 ? 1f : 0.55f);
                go.transform.localScale = new Vector3(r * 1.2f, r * 0.7f, r);
                go.transform.SetPositionAndRotation(pos + new Vector3(i * r * 0.9f, r * 0.2f, (float)rnd.NextDouble() * r), Quaternion.Euler(0f, rnd.Next(360), 0f));
                go.GetComponent<MeshRenderer>().sharedMaterial = rocks[rnd.Next(rocks.Length)];
            }
        }
        else
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Det_Arbusto";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(root, false);
            go.transform.localScale = new Vector3(1.3f * s, 0.8f * s, 1.1f * s);
            go.transform.position = pos + Vector3.up * 0.25f * s;
            go.GetComponent<MeshRenderer>().sharedMaterial = bush;
        }
    }

    static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString(h, out Color c);
        return c;
    }

    // ---------------- contact shadows (T4) ----------------
    // A soft dark blob under every prop that stands on the ground, so it sits on the floor instead of floating over it.
    static void ContactShadows()
    {
        var sprite = ShadowSprite();
        var root = new GameObject("Atmosfera_Sombras").transform;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).ToArray())
        {
            string n = r.gameObject.name;
            bool deco = n.StartsWith("Deco_") && !n.StartsWith("Deco_Explanada");
            if (!deco && !n.StartsWith("Kit_Prop_") && !n.StartsWith("Kit_Puerta")) continue;
            Bounds b = r.bounds;
            var go = new GameObject("Sombra_" + n);
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(new Vector3(b.center.x, b.min.y + 0.04f, b.center.z), Quaternion.Euler(90f, 0f, 0f));
            go.transform.localScale = new Vector3(Mathf.Max(0.8f, b.size.x * 1.3f), Mathf.Max(0.8f, b.size.z * 1.3f), 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -5;
        }
    }

    // ---------------- sky decor and ambient life (T5/T6) ----------------
    static void SkyLife(int level, bool freeDepth)
    {
        var root = new GameObject("Atmosfera").transform;
        float edge = GameObject.Find("Limites_Derecha").GetComponent<Collider>().bounds.max.z;
        var rnd = new System.Random(level * 977);
        DayLook day = Days[level - 1];
        float cx = GameObject.Find("PlayerStart").transform.position.x;
        int[] sides = freeDepth ? new[] { 1, -1 } : new[] { 1 };

        // clouds: flat-bottomed cumulus in two bands, drifting slowly and wrapping
        var cloud = CloudSprite();
        foreach (int side in sides)
            for (int i = 0; i < (freeDepth ? 9 : 14); i++)
            {
                var go = new GameObject("Nube_" + (side > 0 ? "D" : "I") + "_" + i, typeof(SpriteRenderer), typeof(AmbientDrift));
                go.transform.SetParent(root, false);
                float w = 70f + (float)rnd.NextDouble() * 70f, band = i % 2;
                go.transform.position = new Vector3(cx - 110f + i * (220f / 14f) + (float)rnd.NextDouble() * 12f, 48f + band * 26f + (float)rnd.NextDouble() * 20f, side * (edge + 320f + (float)rnd.NextDouble() * 80f));
                go.transform.localScale = new Vector3(w, w * 0.34f, 1f);
                go.transform.rotation = side > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = cloud;
                sr.color = Color.Lerp(Color.white, day.haze, 0.25f + 0.2f * band);
                sr.sortingOrder = -20;
                var drift = go.GetComponent<AmbientDrift>();
                drift.followFactor = 0.93f;
                drift.drift = 0.35f + (float)rnd.NextDouble() * 0.5f;
                drift.wrapHalfWidth = 130f;
                drift.faceCamera = freeDepth;
            }

        // the sun disc, low over the far horizon, with its glow
        var sun = new GameObject("Sol_Decorado", typeof(SpriteRenderer), typeof(AmbientDrift));
        sun.transform.SetParent(root, false);
        sun.transform.position = new Vector3(cx + 55f, 70f, edge + 420f);
        sun.transform.localScale = Vector3.one * 150f;
        var ssr = sun.GetComponent<SpriteRenderer>();
        ssr.sprite = SunSprite();
        ssr.color = Color.Lerp(day.sun, Color.white, 0.4f);
        ssr.sortingOrder = -30;
        var sd = sun.GetComponent<AmbientDrift>();
        sd.followFactor = 0.985f; sd.drift = 0f; sd.wrapHalfWidth = 0f; sd.faceCamera = freeDepth;

        // birds crossing in the middle distance
        var bird = BirdSprite();
        for (int i = 0; i < 5; i++)
        {
            var go = new GameObject("Ave_" + i, typeof(SpriteRenderer), typeof(AmbientDrift));
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(cx - 60f + i * 28f, 20f + (float)rnd.NextDouble() * 14f, edge + 60f + (float)rnd.NextDouble() * 60f);
            go.transform.localScale = new Vector3(2.4f, 1.6f, 1f);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = bird;
            sr.sortingOrder = -10;
            var d = go.GetComponent<AmbientDrift>();
            d.followFactor = 0.9f; d.drift = 2.5f + (float)rnd.NextDouble() * 2f; d.wrapHalfWidth = 90f;
            d.flapAmount = 0.45f; d.flapSpeed = 6f + (float)rnd.NextDouble() * 4f; d.faceCamera = freeDepth;
        }

        Air(root, level, freeDepth, cx);
    }

    // Floating motes in front of the scenery: dust (Mesopotamia), wind-blown sand (Egipto), white blossom (Grecia), pink petals (China).
    static void Air(Transform parent, int level, bool freeDepth, float cx)
    {
        Color color; float size0, size1, fall, wind; int rate;
        switch (level)
        {
            case 1: color = new Color(0.9f, 0.8f, 0.6f, 0.55f); size0 = 0.04f; size1 = 0.1f; fall = 0f; wind = 0.5f; rate = 40; break;
            case 2: color = new Color(0.95f, 0.84f, 0.62f, 0.5f); size0 = 0.03f; size1 = 0.09f; fall = 0f; wind = 2.2f; rate = 70; break;
            case 3: color = new Color(1f, 0.97f, 0.92f, 0.85f); size0 = 0.07f; size1 = 0.15f; fall = 0.15f; wind = 0.8f; rate = 22; break;
            default: color = new Color(1f, 0.72f, 0.8f, 0.9f); size0 = 0.08f; size1 = 0.17f; fall = 0.2f; wind = 0.7f; rate = 26; break;
        }
        var go = new GameObject("Aire");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(cx, 5f, freeDepth ? 0f : -4f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 14f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
        main.startColor = color;
        main.maxParticles = 600;
        main.prewarm = true;
        main.gravityModifier = fall;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(80f, 12f, freeDepth ? 26f : 16f);
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(wind * 0.5f, wind * 1.4f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.2f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.25f;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = AirMaterial();
        var drift = go.AddComponent<AmbientDrift>();
        drift.followFactor = 1f; drift.drift = 0f; drift.wrapHalfWidth = 0f;
    }

    static Material AirMaterial()
    {
        string path = GenFolder + "Aire.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        System.IO.Directory.CreateDirectory(GenFolder);
        mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit"));
        mat.SetFloat("_Surface", 1f);    // transparent
        mat.SetFloat("_Blend", 0f);      // alpha blend
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // ---------------- platform variants (T4) ----------------
    // Same baked maps, a slightly different tint: sandier, greyer, warmer, mossier. Saved next to the base material.
    static readonly Color[] VariantTints =
    {
        Color.white, new Color(0.9f, 0.9f, 0.93f), new Color(1.06f, 1.02f, 0.95f), new Color(0.86f, 0.92f, 0.84f),
    };

    static Material KitVariant(Material baseMat, string folder, string piece, int variant)
    {
        if (variant <= 0 || baseMat == null) return baseMat;
        string path = ArtFolder + folder + "/Materials/" + piece + "_v" + variant + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(baseMat); AssetDatabase.CreateAsset(mat, path); }
        else mat.CopyPropertiesFromMaterial(baseMat);
        mat.color = VariantTints[variant % VariantTints.Length];
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------------- colour grade per culture (T5) ----------------
    static void Grade(int level, UnityEngine.Rendering.VolumeProfile profile, UnityEngine.Rendering.Universal.ColorAdjustments color)
    {
        var white = profile.Add<UnityEngine.Rendering.Universal.WhiteBalance>(true);
        var vignette = profile.Add<UnityEngine.Rendering.Universal.Vignette>(true);
        vignette.intensity.Override(0.14f);
        vignette.smoothness.Override(0.6f);
        switch (level)
        {
            case 1: // river clay: warm amber haze
                white.temperature.Override(14f); white.tint.Override(2f);
                color.colorFilter.Override(new Color(1f, 0.97f, 0.9f)); color.saturation.Override(10f);
                break;
            case 2: // desert gold with teal in the shade
                white.temperature.Override(10f); white.tint.Override(-5f);
                color.colorFilter.Override(new Color(1f, 0.98f, 0.92f)); color.contrast.Override(10f); color.saturation.Override(12f);
                break;
            case 3: // Aegean: clear, cool, crisp
                white.temperature.Override(-9f); white.tint.Override(0f);
                color.colorFilter.Override(new Color(0.97f, 0.99f, 1f)); color.contrast.Override(12f); color.saturation.Override(6f);
                break;
            default: // China: misty jade grey
                white.temperature.Override(-3f); white.tint.Override(7f);
                color.colorFilter.Override(new Color(0.96f, 1f, 0.97f)); color.contrast.Override(3f); color.saturation.Override(-5f);
                break;
        }
    }

    // ---------------- sea surface (T3/T12) ----------------
    // Tileable wave streaks (integer frequencies, so it repeats seamlessly) tiled over the whole sea plane.
    static void WaterSurface(Material m, Vector2 size)
    {
        string path = GenFolder + "AguaEgea.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
        {
            System.IO.Directory.CreateDirectory(GenFolder);
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGB24, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n, tau = Mathf.PI * 2f;
                    float wave = Mathf.Sin(tau * (4f * u + 0.7f * Mathf.Sin(tau * 3f * v))) * 0.5f + 0.5f;
                    float wave2 = Mathf.Sin(tau * (9f * u + 1.3f * Mathf.Sin(tau * 5f * v + 1f))) * 0.5f + 0.5f;
                    float streak = Mathf.SmoothStep(0.62f, 0.95f, wave * 0.65f + wave2 * 0.35f);
                    float g = Mathf.Lerp(0.78f, 1f, streak);
                    tex.SetPixel(x, y, new Color(g * 0.93f, g * 0.98f, g, 1f));
                }
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        m.mainTextureScale = new Vector2(size.x / 18f, size.y / 18f);
        m.SetFloat("_Smoothness", 0.75f);
    }
}
