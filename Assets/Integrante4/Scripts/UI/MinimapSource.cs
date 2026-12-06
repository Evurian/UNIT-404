using UnityEngine;

// Baked minimap picture of one level (ODD S64, T63), written by LevelSceneBuilder: an orthographic render of the real
// level (side view X-Y in levels 1-2, top view X-Z in levels 3-4) and the world rectangle it covers.
public class MinimapSource : MonoBehaviour
{
    public Sprite map;
    public Vector2 worldMin;   // (x, y) in the side view, (x, z) in the top view
    public Vector2 worldMax;
    public bool topView;
    public int level = 1;
}
