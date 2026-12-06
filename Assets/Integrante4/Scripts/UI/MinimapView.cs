using System.Collections.Generic;
using System.Linq;
using Unit404.Integrante4.Core;
using UnityEngine;
using UnityEngine.UI;

// Schematic minimap (ODD S54), drawn with UI marks instead of a second camera: player, checkpoints, boss arena,
// portal and the glyphs not yet collected. Side view (X-Y) in levels 1-2, top view (X-Z, side paths) in levels 3-4.
public class MinimapView : MonoBehaviour
{
    public Sprite dotSprite;

    const float EndMargin = 4f, SideViewMargin = 3f, TopViewHalfDepth = 13f, Padding = 6f;
    static readonly Color PlayerColor = new Color(0.3f, 0.86f, 1f), CheckpointColor = new Color(0.4f, 0.95f, 0.45f),
        GlyphColor = new Color(1f, 0.82f, 0.25f), PortalColor = Color.white,
        ArenaColor = new Color(0.9f, 0.25f, 0.2f, 0.4f), PathColor = new Color(0.86f, 0.76f, 0.55f, 0.3f);

    readonly List<(Transform target, RectTransform mark)> tracked = new List<(Transform, RectTransform)>();
    RectTransform playerMark;
    Transform player;
    bool topView, built;
    float minX, maxX, minV, maxV;

    void Start() => Refresh();

    void LateUpdate() => Refresh();

    public void Refresh()
    {
        if (!built && !Build()) return;
        foreach (var (target, mark) in tracked)
        {
            bool alive = target != null && target.gameObject.activeInHierarchy;
            if (mark.gameObject.activeSelf != alive) mark.gameObject.SetActive(alive);
        }
        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            player = found != null ? found.transform : null;
        }
        playerMark.gameObject.SetActive(player != null);
        if (player != null) Place(playerMark, player.position);
    }

    // Reads the level once; false when the scene is not a level (no start or portal).
    bool Build()
    {
        GameObject start = GameObject.Find("PlayerStart"), portal = GameObject.Find("PortalLlegada");
        if (start == null || portal == null) return false;

        topView = LevelSettings.Instance != null ? LevelSettings.CurrentMode == FlightMode.Mode3D
            : FindFirstObjectByType<ThirdPersonCamera>() != null;
        GameObject[] checkpoints = GameObject.FindGameObjectsWithTag("Checkpoint");
        GameObject[] glyphs = GameObject.FindGameObjectsWithTag("Glifo");

        minX = start.transform.position.x - EndMargin;
        maxX = portal.transform.position.x + EndMargin;
        if (topView) { minV = -TopViewHalfDepth; maxV = TopViewHalfDepth; }
        else
        {
            float[] heights = checkpoints.Concat(glyphs).Append(start).Append(portal).Select(g => g.transform.position.y).ToArray();
            minV = heights.Min() - SideViewMargin;
            maxV = heights.Max() + SideViewMargin;
        }

        // areas first, so the dots draw over them
        var arena = FindFirstObjectByType<ArenaAmbience>();
        if (arena != null) Area("Arena", arena.arenaStartX, arena.arenaEndX, 0f, 1f, ArenaColor);
        if (topView)
        {
            Area("Recorrido", minX, maxX, V(-4f), V(4f), PathColor);
            foreach (var box in FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(c => c.name.StartsWith("SenderoLateral_")))
            {
                Bounds b = box.bounds;
                Area("Sendero", b.min.x, b.max.x, V(b.min.z), V(b.max.z), PathColor);
            }
        }

        foreach (var c in checkpoints) Track("Control", c.transform, CheckpointColor, 10f);
        foreach (var g in glyphs) Track("Glifo", g.transform, GlyphColor, 8f);
        Track("Portal", portal.transform, PortalColor, 14f);
        playerMark = Dot("Jugador", PlayerColor, 14f);
        built = true;
        return true;
    }

    float V(float value) => MinimapMath.Fraction(value, minV, maxV);

    void Track(string name, Transform target, Color color, float size)
    {
        RectTransform mark = Dot(name, color, size);
        Place(mark, target.position);
        tracked.Add((target, mark));
    }

    void Place(RectTransform mark, Vector3 world)
    {
        var anchor = new Vector2(MinimapMath.Fraction(world.x, minX, maxX), V(topView ? world.z : world.y));
        mark.anchorMin = mark.anchorMax = anchor;
        // keep the dot inside the frame at the edges
        mark.anchoredPosition = new Vector2(Mathf.Lerp(Padding, -Padding, anchor.x), Mathf.Lerp(Padding, -Padding, anchor.y));
    }

    RectTransform Dot(string name, Color color, float size)
    {
        RectTransform mark = Mark(name, color);
        mark.GetComponent<Image>().sprite = dotSprite;
        mark.sizeDelta = new Vector2(size, size);
        return mark;
    }

    void Area(string name, float x0, float x1, float v0, float v1, Color color)
    {
        RectTransform mark = Mark(name, color);
        mark.anchorMin = new Vector2(MinimapMath.Fraction(x0, minX, maxX), v0);
        mark.anchorMax = new Vector2(MinimapMath.Fraction(x1, minX, maxX), v1);
        mark.offsetMin = mark.offsetMax = Vector2.zero;
    }

    RectTransform Mark(string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return (RectTransform)go.transform;
    }
}
