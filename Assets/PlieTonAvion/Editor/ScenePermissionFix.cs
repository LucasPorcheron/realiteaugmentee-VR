using System.IO;
using UnityEditor;
using UnityEngine;

// Écrit la permission « scène » (scan de la pièce) directement dans le manifeste Android du projet,
// en plus de ce que le SDK Meta ajoute au moment du build, et met le suivi des mains en fréquence haute.
[InitializeOnLoad]
public static class ScenePermissionFix
{
    const string DoneKey = "PlieTonAvion.ScenePermissionFix";
    const string ManifestPath = "Assets/Plugins/Android/AndroidManifest.xml";

    static ScenePermissionFix()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Plie ton avion/Corriger la permission du scan")]
    public static void Run()
    {
        EditorPrefs.SetBool(DoneKey, true);
        var config = OVRProjectConfig.CachedProjectConfig;
        config.sceneSupport = OVRProjectConfig.FeatureSupport.Required;
        config.handTrackingFrequency = OVRProjectConfig.HandTrackingFrequency.HIGH;
        OVRProjectConfig.CommitProjectConfig(config);
        OVRManifestPreprocessor.GenerateOrUpdateAndroidManifest(true);

        // Sécurité : si l'outil Meta n'a pas ajouté les lignes, on les ajoute à la main.
        string xml = File.ReadAllText(ManifestPath);
        foreach (var perm in new[] { "com.oculus.permission.USE_SCENE", "com.oculus.permission.USE_ANCHOR_API" })
            if (!xml.Contains(perm))
                xml = xml.Replace("</manifest>", $"  <uses-permission android:name=\"{perm}\" />\n</manifest>");
        File.WriteAllText(ManifestPath, xml);
        AssetDatabase.ImportAsset(ManifestPath);
        Debug.Log("[Plie ton avion] Permission scan ajoutée : " + xml.Contains("USE_SCENE"));
    }
}
