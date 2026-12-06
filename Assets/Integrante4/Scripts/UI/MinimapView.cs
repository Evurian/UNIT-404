using System.Collections.Generic;
using System.Linq;
using Unit404.Integrante4.Core;
using UnityEngine;
using UnityEngine.UI;

// Minimap (ODD S64, T63; replaces the T52 dot map): a window of `windowMeters` that scrolls with the robot over the
// baked picture of the real level (MinimapSource), icons on top (robot arrow with its heading, checkpoint flags,
// pending glyph tablets, boss, portal arch) and a route bar with checkpoints, arena, portal and the robot's progress.
// Side view (X-Y) in levels 1-2, top view (X-Z) in levels 3-4. Lives on the clipped viewport ("Marco").
public class MinimapView : MonoBehaviour
{
    public Image mapImage;
    public RectTransform icons;
    public Sprite arrowSprite, flagSprite, tabletSprite, bossSprite, archSprite, dotSprite;
    public RectTransform routeBar, routeFill, routeMarker;
    public Color tint = new Color(1f, 0.94f, 0.82f);
    public float windowMeters = 50f;

    static readonly Color PlayerColor = new Color(0.35f, 0.9f, 1f), CheckpointColor = new Color(0.45f, 0.95f, 0.5f),
        GlyphColor = new Color(1f, 0.82f, 0.3f), BossColor = new Color(0.95f, 0.3f, 0.25f), PortalColor = Color.white,
        ArenaColor = new Color(0.9f, 0.25f, 0.2f, 0.75f);

    readonly List<(Transform target, RectTransform icon)> tracked = new List<(Transform, RectTransform)>();
    MinimapSource source;
    RectTransform player;
    Transform robot;
    Rigidbody robotBody;
    float pixelsPerMeter, routeStart, routeEnd;
    bool built;

    void Start() => Refresh();

    void LateUpdate() => Refresh();

    public void Refresh()
    {
        if (!built && !Build()) return;
        foreach (var (target, icon) in tracked)
        {
            bool alive = target != null && target.gameObject.activeInHierarchy;
            icon.gameObject.SetActive(alive);
            if (alive) Place(icon, target.position);
        }

        if (robot == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            robot = found != null ? found.transform : null;
            robotBody = found != null ? found.GetComponent<Rigidbody>() : null;
        }
        player.gameObject.SetActive(robot != null);
        if (robot == null) return;

        Vector3 p = robot.position;
        Place(player, p);
        if (robotBody != null)
        {
            Vector3 v = robotBody.linearVelocity;
            float vv = source.topView ? v.z : v.y;
            if (v.x * v.x + vv * vv > 0.25f) player.localEulerAngles = new Vector3(0f, 0f, MinimapMath.ArrowAngle(v.x, vv));
        }
        Scroll(p);

        float progress = MinimapMath.Fraction(p.x, routeStart, routeEnd);
        if (routeFill != null) routeFill.anchorMax = new Vector2(progress, 1f);
        if (routeMarker != null) routeMarker.anchorMin = routeMarker.anchorMax = new Vector2(progress, 0.5f);
    }

    // Reads the level once; false when the scene has no baked picture (not a level).
    bool Build()
    {
        source = FindFirstObjectByType<MinimapSource>();
        GameObject start = GameObject.Find("PlayerStart"), portal = GameObject.Find("PortalLlegada");
        if (source == null || source.map == null || start == null || portal == null || mapImage == null || icons == null) return false;

        ColorUtility.TryParseHtmlString(CulturePalette.AccentHex(source.level), out Color accent);
        mapImage.sprite = source.map;
        mapImage.color = tint;
        var viewport = (RectTransform)transform;
        pixelsPerMeter = viewport.rect.width / windowMeters;
        Vector2 size = (source.worldMax - source.worldMin) * pixelsPerMeter;
        RectTransform rt = mapImage.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
        rt.sizeDelta = size;

        foreach (var c in GameObject.FindGameObjectsWithTag("Checkpoint")) Track("Control", c.transform, flagSprite, new Vector2(16f, 20f), CheckpointColor);
        foreach (var g in GameObject.FindGameObjectsWithTag("Glifo")) Track("Glifo", g.transform, tabletSprite, new Vector2(12f, 16f), GlyphColor);
        GameObject boss = GameObject.FindGameObjectWithTag("Jefe");
        var arena = FindFirstObjectByType<ArenaAmbience>();
        if (boss != null) Track("Jefe", boss.transform, bossSprite, new Vector2(22f, 22f), BossColor);
        else if (arena != null) Place(Icon("Jefe", bossSprite, new Vector2(22f, 22f), BossColor, icons), new Vector3((arena.arenaStartX + arena.arenaEndX) * 0.5f, portal.transform.position.y, 0f));
        Track("Portal", portal.transform, archSprite, new Vector2(22f, 22f), PortalColor);
        player = Icon("Jugador", arrowSprite, new Vector2(22f, 22f), PlayerColor, icons);

        // Route bar: start to portal, with checkpoints, the arena and the portal marked
        routeStart = start.transform.position.x;
        routeEnd = portal.transform.position.x;
        if (routeBar != null)
        {
            if (routeFill != null) routeFill.GetComponent<Image>().color = accent;
            if (arena != null)
            {
                RectTransform span = Icon("Arena", null, Vector2.zero, ArenaColor, routeBar);
                span.anchorMin = new Vector2(MinimapMath.Fraction(arena.arenaStartX, routeStart, routeEnd), 0.15f);
                span.anchorMax = new Vector2(MinimapMath.Fraction(arena.arenaEndX, routeStart, routeEnd), 0.85f);
                span.offsetMin = span.offsetMax = Vector2.zero;
            }
            foreach (var c in GameObject.FindGameObjectsWithTag("Checkpoint")) RouteMark("Control", c.transform.position.x, flagSprite, CheckpointColor);
            RouteMark("Portal", routeEnd, archSprite, PortalColor);
            if (routeMarker != null) routeMarker.SetAsLastSibling();
        }
        player.SetAsLastSibling();
        built = true;
        return true;
    }

    // Moves the picture so the window of windowMeters stays on the robot, clamped to the level.
    void Scroll(Vector3 p)
    {
        var viewport = (RectTransform)transform;
        float windowV = viewport.rect.height / pixelsPerMeter;
        float x0 = MinimapMath.WindowStart(p.x, source.worldMin.x, source.worldMax.x, windowMeters);
        float v0 = MinimapMath.WindowStart(source.topView ? p.z : p.y, source.worldMin.y, source.worldMax.y, windowV);
        mapImage.rectTransform.anchoredPosition = new Vector2(-(x0 - source.worldMin.x), -(v0 - source.worldMin.y)) * pixelsPerMeter;
    }

    void Track(string name, Transform target, Sprite sprite, Vector2 size, Color color)
    {
        RectTransform icon = Icon(name, sprite, size, color, icons);
        Place(icon, target.position);
        tracked.Add((target, icon));
    }

    // Icon position in picture pixels (icons is stretched over the picture, anchored bottom-left).
    void Place(RectTransform icon, Vector3 world)
    {
        float v = source.topView ? world.z : world.y;
        icon.anchoredPosition = new Vector2(world.x - source.worldMin.x, v - source.worldMin.y) * pixelsPerMeter;
    }

    void RouteMark(string name, float x, Sprite sprite, Color color)
    {
        RectTransform mark = Icon(name, sprite, new Vector2(12f, 14f), color, routeBar);
        mark.anchorMin = mark.anchorMax = new Vector2(MinimapMath.Fraction(x, routeStart, routeEnd), 0.5f);
        mark.anchoredPosition = Vector2.zero;
    }

    RectTransform Icon(string name, Sprite sprite, Vector2 size, Color color, RectTransform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = sprite != null ? sprite : null;
        image.color = color;
        image.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.sizeDelta = size;
        return rt;
    }
}
