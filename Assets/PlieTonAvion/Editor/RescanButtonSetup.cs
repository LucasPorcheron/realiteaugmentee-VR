using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Écran de départ du panneau proche : « Placer le cadre » et « Refaire le scan » côte à côte (même hauteur qu'avant).
[InitializeOnLoad]
public static class RescanButtonSetup
{
    const string DoneKey = "PlieTonAvion.RescanButton";

    static RescanButtonSetup()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Plie ton avion/Ajouter le bouton Refaire le scan")]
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

        var root = GameObject.Find("PlieTonAvion");
        var manager = root.GetComponent<StepManager>();
        var calib = root.GetComponent<TableCalibrator>();
        var start = manager.startGroup.transform;
        if (start.Find("CalibrationRow") != null) { Debug.Log("[Plie ton avion] Bouton Refaire le scan déjà présent."); return; }
        var place = start.Find("PlaceTableButton");

        // une ligne horizontale à la place du bouton « Placer le cadre »
        var row = new GameObject("CalibrationRow", typeof(RectTransform));
        row.transform.SetParent(start, false);
        row.transform.SetSiblingIndex(place.GetSiblingIndex());
        var layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        var rowSize = row.AddComponent<LayoutElement>();
        rowSize.minHeight = rowSize.preferredHeight = 70;
        place.SetParent(row.transform, false);

        // copie du bouton, branchée sur RescanRoom
        var rescan = Object.Instantiate(place.gameObject, row.transform);
        rescan.name = "RescanButton";
        var button = rescan.GetComponent<Button>();
        while (button.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(button.onClick, 0);
        UnityEventTools.AddPersistentListener(button.onClick, calib.RescanRoom);

        SetLabel(place, "Placer le cadre");
        SetLabel(rescan.transform, "Refaire le scan");

        var help = start.Find("Text");
        if (help != null && help.TryGetComponent(out TMP_Text text))
            text.text = "Le cadre se pose tout seul sur la table.\nMal placé ? Boutons ci-dessous.";

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Plie ton avion] Bouton « Refaire le scan » ajouté.");
    }

    static void SetLabel(Transform button, string label)
    {
        var size = button.GetComponent<LayoutElement>();
        if (size != null) size.flexibleWidth = 1;
        var text = button.GetComponentInChildren<TMP_Text>();
        text.text = label;
        text.enableAutoSizing = true;
        text.fontSizeMin = 16;
        text.fontSizeMax = 28;
    }
}
