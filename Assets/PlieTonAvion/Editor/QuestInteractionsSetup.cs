using System;
using System.Linq;
using System.Reflection;
using Oculus.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

// Rend la scène utilisable au casque :
// - boutons des panneaux cliquables au doigt (poke) et au rayon (main / manette) ;
// - panneaux et cadre déplaçables en pinçant la poignée orange, panneaux redimensionnables à deux mains.
// Utilise les « Quick Actions » de l'Interaction SDK (les mêmes que le clic droit > Interaction SDK).
[InitializeOnLoad]
public static class QuestInteractionsSetup
{
    const string DoneKey = "PlieTonAvion.InteractionsSetup";

    static QuestInteractionsSetup()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Plie ton avion/Rendre les panneaux cliquables et déplaçables")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Run; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/PlieTonAvion.unity", OpenSceneMode.Single);
        EditorPrefs.SetBool(DoneKey, true);

        var far = GameObject.Find("PlieTonAvion/FarPanel");
        var near = GameObject.Find("PlieTonAvion/NearPanel");
        var table = GameObject.Find("PlieTonAvion/TableAnchor");
        if (far == null || near == null || table == null) { Debug.LogError("[Plie ton avion] FarPanel / NearPanel / TableAnchor introuvables."); return; }

        // 1. EventSystem + module de l'Interaction SDK (indispensable pour cliquer sur un Canvas)
        var es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        if (es == null) es = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        if (es.GetComponent<PointableCanvasModule>() == null) es.gameObject.AddComponent<PointableCanvasModule>();

        // 2. Poke (doigt) + Ray (rayon) sur les deux Canvas
        foreach (var panel in new[] { far, near })
        {
            var canvas = panel.transform.Find("Canvas")?.gameObject;
            if (canvas == null) { Debug.LogError("[Plie ton avion] Canvas introuvable sous " + panel.name); continue; }
            if (canvas.GetComponentInChildren<PointableCanvas>() != null) continue; // déjà fait
            RunWizard("PokeCanvasWizard", canvas);
            RunWizard("RayCanvasWizard", canvas);
        }

        // 3. Saisie à la poignée
        SetupGrab(far, true);
        SetupGrab(near, true);
        SetupGrab(table, false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Plie ton avion] Poke, rayon et saisie installés.");
    }

    static void SetupGrab(GameObject go, bool canScale)
    {
        if (go.GetComponent<Grabbable>() == null) RunWizard("GrabWizard", go);
        var grabbable = go.GetComponent<Grabbable>();
        if (grabbable == null) { Debug.LogError("[Plie ton avion] Grab non créé sur " + go.name); return; }

        var transformer = go.GetComponent<GrabFreeTransformer>() ?? go.AddComponent<GrabFreeTransformer>();

        var t = new SerializedObject(transformer);
        float min = canScale ? 0.5f : 1f, max = canScale ? 2f : 1f;
        t.FindProperty("_scaleConstraints.ConstraintsAreRelative").boolValue = true;
        foreach (var axis in new[] { "XAxis", "YAxis", "ZAxis" })
        {
            t.FindProperty($"_scaleConstraints.{axis}.ConstrainAxis").boolValue = true;
            t.FindProperty($"_scaleConstraints.{axis}.AxisRange.Min").floatValue = min;
            t.FindProperty($"_scaleConstraints.{axis}.AxisRange.Max").floatValue = max;
        }
        t.ApplyModifiedPropertiesWithoutUndo();

        var g = new SerializedObject(grabbable);
        g.FindProperty("_oneGrabTransformer").objectReferenceValue = transformer;
        g.FindProperty("_twoGrabTransformer").objectReferenceValue = transformer;
        g.FindProperty("_maxGrabPoints").intValue = 2;
        g.FindProperty("_transferOnSecondSelection").boolValue = false;
        g.FindProperty("_throwWhenUnselected").boolValue = false; // sinon le panneau « s'envole » quand on le lâche
        g.ApplyModifiedPropertiesWithoutUndo();
    }

    // Appelle QuickActionsWizard.CreateWithDefaults<T>(target) (méthode interne du SDK) par réflexion.
    static void RunWizard(string wizardName, GameObject target)
    {
        var asm = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Oculus.Interaction.Editor");
        var type = asm.GetType("Oculus.Interaction.Editor.QuickActions." + wizardName);
        var baseType = asm.GetType("Oculus.Interaction.Editor.QuickActions.QuickActionsWizard");
        var method = baseType.GetMethod("CreateWithDefaults", BindingFlags.NonPublic | BindingFlags.Static).MakeGenericMethod(type);
        try { method.Invoke(null, new object[] { target, true, null }); Debug.Log($"[Plie ton avion] {wizardName} sur {target.name}"); }
        catch (Exception e) { Debug.LogError($"[Plie ton avion] {wizardName} sur {target.name} : {e.InnerException ?? e}"); }
    }
}
