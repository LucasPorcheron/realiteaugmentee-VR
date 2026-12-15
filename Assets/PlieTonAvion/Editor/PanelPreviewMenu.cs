using UnityEditor;
using UnityEngine;

// Outil de vérification : cadre la vue Scène sur le panneau proche, vu de face.
public static class PanelPreviewMenu
{
    [MenuItem("Plie ton avion/Vérif/Voir le panneau proche")]
    static void Run()
    {
        var near = GameObject.Find("PlieTonAvion/NearPanel");
        var rect = near.GetComponentInChildren<RectTransform>();
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var bounds = new Bounds(corners[0], Vector3.zero);
        foreach (var c in corners) bounds.Encapsulate(c);
        var view = SceneView.lastActiveSceneView;
        view.Focus();
        view.LookAt(bounds.center, rect.rotation, bounds.size.magnitude * 0.6f);
        view.Repaint();
    }
}

// Photo du panneau proche seul (caméra avec une profondeur très courte), enregistrée en PNG.
public static class PanelPhotoMenu
{
    [MenuItem("Plie ton avion/Vérif/Photo du panneau proche")]
    static void Run()
    {
        var near = GameObject.Find("PlieTonAvion/NearPanel");
        var rect = near.GetComponentInChildren<Canvas>().GetComponent<RectTransform>();
        var c = new Vector3[4];
        rect.GetWorldCorners(c);
        float w = Vector3.Distance(c[0], c[3]), h = Vector3.Distance(c[0], c[1]);
        var go = new GameObject("PhotoCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = h * 0.55f;
        go.transform.rotation = rect.rotation;
        go.transform.position = (c[0] + c[2]) / 2f - rect.forward * 0.3f;
        cam.nearClipPlane = 0.27f;
        cam.farClipPlane = 0.33f;
        // seul le panneau proche est photographié : on le met un instant sur le calque 31
        var parts = near.GetComponentsInChildren<Transform>(true);
        var layers = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++) { layers[i] = parts[i].gameObject.layer; parts[i].gameObject.layer = 31; }
        cam.cullingMask = 1 << 31;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 2f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.gray;
        int pw = 900, ph = Mathf.RoundToInt(900 * 1.1f * h / w);
        cam.aspect = (float)pw / ph;
        var rt = new RenderTexture(pw, ph, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(pw, ph, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, pw, ph), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        for (int i = 0; i < parts.Length; i++) parts[i].gameObject.layer = layers[i];
        System.IO.File.WriteAllBytes("/private/tmp/claude-501/s/150436445196/scratchpad/near_panel.png", tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(rt);
        Debug.Log("[Plie ton avion] Photo du panneau proche enregistrée");
    }
}
