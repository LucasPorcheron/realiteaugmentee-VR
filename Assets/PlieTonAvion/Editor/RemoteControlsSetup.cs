using System;
using System.Linq;
using System.Reflection;
using Oculus.Interaction;
using Oculus.Interaction.Surfaces;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Après le premier test au casque :
// - déplacer panneaux et cadre À DISTANCE : viser la barre orange avec le rayon + pincer / gâchette ;
// - bouton « Placer le cadre sur la table » (TableCalibrator) dans l'écran de départ.
[InitializeOnLoad]
public static class RemoteControlsSetup
{
    const string DoneKey = "PlieTonAvion.RemoteControls";

    static RemoteControlsSetup()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Plie ton avion/Ajouter contrôle à distance + calage table")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Run; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/PlieTonAvion.unity", OpenSceneMode.Single);
        EditorPrefs.SetBool(DoneKey, true);

        var root = GameObject.Find("PlieTonAvion");
        var far = GameObject.Find("PlieTonAvion/FarPanel");
        var near = GameObject.Find("PlieTonAvion/NearPanel");
        var table = GameObject.Find("PlieTonAvion/TableAnchor");
        var manager = root.GetComponent<StepManager>();

        // 1. Rayon sur les poignées (déplacement à distance)
        foreach (var go in new[] { far, near, table }) AddRayGrab(go);


        // 3. Calage de la table
        var calib = root.GetComponent<TableCalibrator>() ?? root.AddComponent<TableCalibrator>();
        calib.tableAnchor = table.transform;
        calib.instruction = manager.farInstruction;
        AddCalibrationButton(manager, calib);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Plie ton avion] Contrôle à distance + calage table installés.");
    }

    static Transform FindHandle(GameObject go) =>
        go.transform.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Handle"));

    static void AddRayGrab(GameObject go)
    {
        var handle = FindHandle(go);
        var grabbable = go.GetComponent<Grabbable>();
        if (handle == null || grabbable == null) { Debug.LogError("[Plie ton avion] Poignée ou Grabbable manquant sur " + go.name); return; }

        // collider plus épais que la barre : plus facile à viser de loin
        var box = handle.GetComponent<BoxCollider>();
        box.size = new Vector3(1.1f, 3f, 3f);

        if (go.transform.Find("RayGrab") != null) return;
        var ray = new GameObject("RayGrab");
        ray.transform.SetParent(go.transform, false);
        var surface = ray.AddComponent<ColliderSurface>();
        surface.InjectCollider(box);
        var interactable = ray.AddComponent<RayInteractable>();
        interactable.InjectSurface(surface);
        interactable.InjectOptionalPointableElement(grabbable);
        Debug.Log("[Plie ton avion] Rayon de saisie sur " + go.name);
    }

    static void AddCalibrationButton(StepManager manager, TableCalibrator calib)
    {
        var start = manager.startGroup.transform;
        if (start.Find("PlaceTableButton") != null) return;
        var launch = start.Find("LaunchButton");
        var copy = UnityEngine.Object.Instantiate(launch.gameObject, start);
        copy.name = "PlaceTableButton";
        copy.transform.SetSiblingIndex(launch.GetSiblingIndex()); // juste avant « Lancer »
        var button = copy.GetComponent<Button>();
        while (button.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(button.onClick, 0);
        UnityEventTools.AddPersistentListener(button.onClick, calib.StartCalibration);
        copy.GetComponent<Image>().color = new Color(0.20f, 0.24f, 0.30f);
        var le = copy.GetComponent<LayoutElement>(); le.minHeight = le.preferredHeight = 70;
        var label = copy.GetComponentInChildren<TMP_Text>();
        label.text = "Placer le cadre sur la table"; label.fontSize = 28;
    }

    static void RunWizard(string wizardName, GameObject target)
    {
        var asm = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Oculus.Interaction.Editor");
        var type = asm.GetType("Oculus.Interaction.Editor.QuickActions." + wizardName);
        var baseType = asm.GetType("Oculus.Interaction.Editor.QuickActions.QuickActionsWizard");
        var method = baseType.GetMethod("CreateWithDefaults", BindingFlags.NonPublic | BindingFlags.Static).MakeGenericMethod(type);
        try { method.Invoke(null, new object[] { target, true, null }); }
        catch (Exception e) { Debug.LogError($"[Plie ton avion] {wizardName} sur {target.name} : {e.InnerException ?? e}"); }
    }
}
