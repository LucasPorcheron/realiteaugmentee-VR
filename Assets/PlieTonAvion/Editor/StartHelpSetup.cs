using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Met l'aide « dans l'ordre » sur l'écran d'accueil du panneau proche (placer le cadre, poser la feuille, lancer).
[InitializeOnLoad]
public static class StartHelpSetup
{
    const string DoneKey = "PlieTonAvion.StartHelp";

    static StartHelpSetup()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Plie ton avion/Aide de départ (placer le cadre)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Run; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/PlieTonAvion.unity", OpenSceneMode.Single);
        EditorPrefs.SetBool(DoneKey, true);

        var manager = Object.FindAnyObjectByType<StepManager>();
        var text = manager.startGroup.transform.Find("Text").GetComponent<TMP_Text>();
        text.text = "D'abord, place le cadre sur la table.\nEnsuite, pose ta feuille dedans et lance.";
        EditorUtility.SetDirty(text);
        if (manager.farInstruction != null)
        {
            manager.farInstruction.text = "1. Appuie sur « Placer le cadre sur la table » puis pince tes doigts posés sur la table.\n2. Pose ta feuille A4 dans le cadre en pointillés.\n3. Appuie sur Lancer.";
            EditorUtility.SetDirty(manager.farInstruction);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Plie ton avion] Aide de départ installée.");
    }
}
