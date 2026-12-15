using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// En réalité mixte, on ne se déplace pas avec le joystick : un téléport ou une rotation décalerait
// le cadre virtuel par rapport à la vraie table. On désactive donc la locomotion du rig Meta.
[InitializeOnLoad]
public static class DisableLocomotion
{
    const string DoneKey = "PlieTonAvion.LocomotionDisabled";

    static DisableLocomotion()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Plie ton avion/Désactiver la locomotion (joystick, téléport)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Run; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/PlieTonAvion.unity", OpenSceneMode.Single);
        EditorPrefs.SetBool(DoneKey, true);

        int n = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.Contains("Locomot")) continue;
                // on ne désactive que le plus haut objet « Locomotion » de chaque branche
                if (t.parent != null && t.parent.GetComponentsInParent<Transform>(true).Any(p => p.name.Contains("Locomot"))) continue;
                if (!t.gameObject.activeSelf) continue;
                t.gameObject.SetActive(false);
                Debug.Log("[Plie ton avion] Désactivé : " + t.name);
                n++;
            }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Plie ton avion] Locomotion désactivée ({n} objet(s)).");
    }
}
