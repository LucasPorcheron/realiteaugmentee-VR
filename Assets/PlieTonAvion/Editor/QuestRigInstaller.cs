using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.OpenXR;

// Ajoute dans la scène ce qui vient du Meta XR SDK : Camera Rig, Passthrough, Interactions Rig (mains + manettes).
// Se lance tout seul une fois à l'ouverture du projet, et reste disponible dans le menu « Plie ton avion ».
[InitializeOnLoad]
public static class QuestRigInstaller
{
    const string DoneKey = "PlieTonAvion.QuestRigInstalled";
    const string ScenePath = "Assets/Scenes/PlieTonAvion.unity";

    // Identifiants des Building Blocks Meta (Camera Rig, Passthrough, Interactions Rig)
    static readonly string[] Blocks =
    {
        "e47682b9-c270-40b1-b16d-90b627a5ce1b",
        "f0540b20-dfd6-420e-b20d-c270f88dc77e",
        "81f55626-5fad-45e9-a1df-184f330da7ba",
    };

    static QuestRigInstaller()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += () => _ = Install();
    }

    [MenuItem("Plie ton avion/Installer caméra Quest + passthrough + mains")]
    public static void InstallMenu() => _ = Install();

    static async Task Install()
    {
        EditorPrefs.SetBool(DoneKey, true);
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. OpenXR : activer les fonctions Meta pour Android
        var oxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        if (oxr != null)
            foreach (var f in oxr.GetFeatures())
            {
                var n = f.GetType().Name;
                if (n == "MetaXRFeature" || n == "MetaQuestFeature") { f.enabled = true; Debug.Log("[Plie ton avion] OpenXR : " + n + " activé"); }
            }

        // 2. Building Blocks (méthodes internes du SDK, appelées par réflexion)
        var utils = System.Type.GetType("Meta.XR.BuildingBlocks.Editor.Utils, Meta.XR.BuildingBlocks.Editor");
        var getData = utils?.GetMethod("GetBlockData", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
        if (getData == null) { Debug.LogError("[Plie ton avion] API Building Blocks introuvable : ajoute-les à la main (Meta > Tools > Building Blocks)."); return; }

        foreach (var id in Blocks)
        {
            var data = getData.Invoke(null, new object[] { id });
            if (data == null) { Debug.LogError("[Plie ton avion] Block introuvable : " + id); continue; }
            var bn = data.GetType().GetProperty("BlockName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(data);
            var name = bn?.GetType().GetProperty("Value")?.GetValue(bn)?.ToString() ?? id;
            var install = data.GetType().GetMethod("InstallWithDependencies", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(GameObject) }, null);
            try
            {
                var task = (Task<List<GameObject>>)install.Invoke(data, new object[] { null });
                await task;
                Debug.Log("[Plie ton avion] Ajouté : " + name);
            }
            catch (System.Exception e) { Debug.LogError("[Plie ton avion] Échec " + name + " : " + e); }
        }

        // 3. Supprimer l'ancienne Main Camera (le Camera Rig a la sienne)
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            if (cam.gameObject.name == "Main Camera" && cam.transform.parent == null) Object.DestroyImmediate(cam.gameObject);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // 4. Project Setup Tool : Fix All (Android)
        try { await OVRProjectSetup.FixAllAsync(BuildTargetGroup.Android); Debug.Log("[Plie ton avion] Project Setup Tool : Fix All fait"); }
        catch (System.Exception e) { Debug.LogWarning("[Plie ton avion] Fix All : " + e.Message); }
        AssetDatabase.SaveAssets();
        Debug.Log("[Plie ton avion] Installation terminée.");
    }
}
