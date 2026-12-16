using System.Collections.Generic;
using UnityEngine;

// Petit outil pour dessiner des traits en pointillés (ou pleins) avec de fines boîtes.
// Plus simple et plus fiable qu'un LineRenderer avec texture : marche avec n'importe quel matériau.
public static class DashedLine
{
    // un seul matériau par couleur, réutilisé par tous les traits (au lieu d'en créer un par tiret)
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    static Mesh cube;
    static Material fallback;

    static Material MaterialFor(Material baseMaterial, Color color)
    {
        if (baseMaterial == null)
        {
            if (fallback == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                fallback = new Material(shader);
            }
            baseMaterial = fallback;
        }
        string key = baseMaterial.GetHashCode() + "_" + ColorUtility.ToHtmlStringRGBA(color);
        if (!cache.TryGetValue(key, out var m) || m == null)
        {
            m = new Material(baseMaterial) { color = color };
            cache[key] = m;
        }
        return m;
    }

    static Mesh Cube()
    {
        if (cube == null)
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(tmp);
        }
        return cube;
    }

    // Supprime tous les traits dessinés sous ce parent.
    public static void Clear(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Object.Destroy(parent.GetChild(i).gameObject);
    }

    // Trait de a à b (coordonnées locales du parent). dash <= 0 : trait plein.
    public static void Draw(Transform parent, Vector3 a, Vector3 b, Color color, Material baseMaterial,
                            float width, float dash = 0.01f, float gap = 0.007f)
    {
        float length = Vector3.Distance(a, b);
        if (length < 1e-5f) return;
        Vector3 dir = (b - a) / length;
        var mat = MaterialFor(baseMaterial, color);

        if (dash <= 0f) { Segment(parent, a, b, width, mat); return; }
        for (float s = 0f; s < length; s += dash + gap)
        {
            float e = Mathf.Min(s + dash, length);
            Segment(parent, a + dir * s, a + dir * e, width, mat);
        }
    }

    // Contour fermé (liste de points).
    public static void DrawLoop(Transform parent, IList<Vector3> points, Color color, Material baseMaterial,
                                float width, float dash = 0.01f, float gap = 0.007f)
    {
        for (int i = 0; i < points.Count; i++)
            Draw(parent, points[i], points[(i + 1) % points.Count], color, baseMaterial, width, dash, gap);
    }

    // Flèche de a vers b (trait plein + deux branches à la pointe), à plat sur la table.
    public static void Arrow(Transform parent, Vector3 a, Vector3 b, Color color, Material baseMaterial, float width)
    {
        Draw(parent, a, b, color, baseMaterial, width, 0f);
        Vector3 dir = (b - a).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, dir);
        float head = Mathf.Min(0.025f, Vector3.Distance(a, b) * 0.4f);
        Draw(parent, b, b - dir * head + side * head * 0.6f, color, baseMaterial, width, 0f);
        Draw(parent, b, b - dir * head - side * head * 0.6f, color, baseMaterial, width, 0f);
    }

    static void Segment(Transform parent, Vector3 a, Vector3 b, float width, Material mat)
    {
        var go = new GameObject("Dash");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = (a + b) / 2f;
        Vector3 d = b - a;
        go.transform.localRotation = Quaternion.LookRotation(d.normalized, Mathf.Abs(d.normalized.y) > 0.99f ? Vector3.forward : Vector3.up);
        go.transform.localScale = new Vector3(width, width * 0.3f, d.magnitude);
        go.AddComponent<MeshFilter>().sharedMesh = Cube();
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }
}
