using Meta.XR.MRUtilityKit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Ajoute le MR Utility Kit (lecture du scan de la pièce fait par le casque) et active la permission « scène ».
[InitializeOnLoad]
public static class SceneScanSetup
{
    const string DoneKey = "PlieTonAvion.SceneScan2";
    const string PrefabPath = "Packages/com.meta.xr.mrutilitykit/Core/Tools/MRUK.prefab";

    static SceneScanSetup()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Plie ton avion/Scan de la pièce (table automatique)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Run; return; }
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/PlieTonAvion.unity")
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene("Assets/Scenes/PlieTonAvion.unity", OpenSceneMode.Single);
        }
        EditorPrefs.SetBool(DoneKey, true);

        // 1. L'objet MRUK. Il ne charge rien tout seul : TableCalibrator demande l'autorisation,
        //    lit le scan et lance le scan du Quest si besoin.
        var mruk = Object.FindAnyObjectByType<MRUK>();
        if (mruk == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var go = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : new GameObject("MRUK", typeof(MRUK));
            mruk = go.GetComponent<MRUK>();
        }
        if (mruk.SceneSettings == null) mruk.SceneSettings = new MRUK.MRUKSettings();
        mruk.SceneSettings.DataSource = MRUK.SceneDataSource.Device;
        mruk.SceneSettings.LoadSceneOnStartup = false;
        EditorUtility.SetDirty(mruk);

        // 2. Permission « scène » dans le manifeste Android
        var config = OVRProjectConfig.CachedProjectConfig;
        config.sceneSupport = OVRProjectConfig.FeatureSupport.Required;
        OVRProjectConfig.CommitProjectConfig(config);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Plie ton avion] Scan de la pièce installé (MRUK + permission scène).");
    }
}
