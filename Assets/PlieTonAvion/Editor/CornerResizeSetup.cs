using System;
using System.Linq;
using System.Reflection;
using Oculus.Interaction;
using Oculus.Interaction.Surfaces;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Remplace les boutons − / + par un coin orange à tirer (main ou rayon) pour changer la taille des panneaux.
[InitializeOnLoad]
public static class CornerResizeSetup
{
    const string DoneKey = "PlieTonAvion.CornerResize";

    static CornerResizeSetup()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Plie ton avion/Coin pour redimensionner les panneaux")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Run; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/PlieTonAvion.unity", OpenSceneMode.Single);
        EditorPrefs.SetBool(DoneKey, true);

        foreach (var path in new[] { "PlieTonAvion/FarPanel", "PlieTonAvion/NearPanel" })
        {
            var panel = GameObject.Find(path);
            // retirer les boutons − / + (et le script manquant PanelResizer)
            var old = panel.transform.Find("SizeButtons");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(panel);
            AddCorner(panel);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Plie ton avion] Coins de redimensionnement installés.");
    }

    static void AddCorner(GameObject panel)
    {
        if (panel.transform.Find("ResizeCorner") != null) return;
        var canvas = (RectTransform)panel.transform.Find("Canvas");
        var handle = panel.transform.Cast<Transform>().First(t => t.name.StartsWith("Handle"));
        float w = canvas.sizeDelta.x * canvas.localScale.x, h = canvas.sizeDelta.y * canvas.localScale.y;

        // petite boule orange en bas à droite du panneau
        var corner = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        corner.name = "ResizeCorner";
        corner.transform.SetParent(panel.transform, false);
        corner.transform.localPosition = new Vector3(w / 2f + 0.01f, -h / 2f - 0.01f, 0f);
        corner.transform.localScale = Vector3.one * 0.035f;
        corner.GetComponent<Renderer>().sharedMaterial = handle.GetComponent<Renderer>().sharedMaterial;
        ((SphereCollider)corner.GetComponent<Collider>()).radius = 0.8f; // plus facile à viser

        // saisie à la main (Quick Action « Grab »)
        RunWizard("GrabWizard", corner);
        var grabbable = corner.GetComponent<Grabbable>();
        var transformer = corner.AddComponent<GrabFreeTransformer>();
        var g = new SerializedObject(grabbable);
        g.FindProperty("_oneGrabTransformer").objectReferenceValue = transformer;
        g.FindProperty("_twoGrabTransformer").objectReferenceValue = transformer;
        g.FindProperty("_throwWhenUnselected").boolValue = false;
        g.ApplyModifiedPropertiesWithoutUndo();

        // saisie au rayon
        var ray = new GameObject("RayGrab");
        ray.transform.SetParent(corner.transform, false);
        var surface = ray.AddComponent<ColliderSurface>();
        surface.InjectCollider(corner.GetComponent<Collider>());
        var interactable = ray.AddComponent<RayInteractable>();
        interactable.InjectSurface(surface);
        interactable.InjectOptionalPointableElement(grabbable);

        var resize = corner.AddComponent<CornerResize>();
        resize.panel = panel.transform;
        resize.grabbable = grabbable;
        Debug.Log("[Plie ton avion] Coin ajouté sur " + panel.name);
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
