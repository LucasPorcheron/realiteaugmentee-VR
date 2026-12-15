using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Ajoute un sol invisible (juste un collider) à hauteur 0 : le rig d'interaction Meta
// contient une locomotion avec gravité, sans sol on « tombe » au lancement.
[InitializeOnLoad]
public static class AddInvisibleFloor
{
    const string DoneKey = "PlieTonAvion.FloorAdded";

    static AddInvisibleFloor()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Plie ton avion/Ajouter un sol invisible")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Run; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/PlieTonAvion.unity", OpenSceneMode.Single);
        EditorPrefs.SetBool(DoneKey, true);
        if (GameObject.Find("Sol invisible") != null) return;

        var floor = new GameObject("Sol invisible");
        floor.transform.position = new Vector3(0f, -0.05f, 0f);
        var box = floor.AddComponent<BoxCollider>();
        box.size = new Vector3(50f, 0.1f, 50f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Plie ton avion] Sol invisible ajouté.");
    }
}
