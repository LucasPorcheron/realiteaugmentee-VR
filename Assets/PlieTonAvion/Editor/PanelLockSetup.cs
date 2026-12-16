using System.Collections.Generic;
using System.Linq;
using Oculus.Interaction;
using Oculus.Interaction.Surfaces;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 1) Coin de redimensionnement : au rayon, le coin n'est plus déplacé (CornerResize calcule la taille
//    à partir du point visé sur le plan du panneau).
// 2) Bouton « Verrouiller l'affichage » en bas du panneau proche (bloque déplacement + taille des 2 panneaux).
// 3) Déplacement au rayon (panneaux + cadre) : réglage du SDK Meta (MoveFromTargetAtAnchorProvider), l'objet suit
//    la main comme au bout d'un bâton. Sans lui, si le rayon glissait hors de la poignée, l'objet partait d'un coup au point zéro de la pièce.
[InitializeOnLoad]
public static class PanelLockSetup
{
    const string DoneKey = "PlieTonAvion.PanelLock";

    static PanelLockSetup()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Plie ton avion/Bouton verrouiller + coin au rayon")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Run; return; }
        // scène déjà ouverte : on travaille dessus (pas de fenêtre « enregistrer ? »)
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/PlieTonAvion.unity")
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene("Assets/Scenes/PlieTonAvion.unity", OpenSceneMode.Single);
        }
        EditorPrefs.SetBool(DoneKey, true);

        var root = GameObject.Find("PlieTonAvion");
        var manager = root.GetComponent<StepManager>();
        if (!root.TryGetComponent(out PanelLock panelLock)) panelLock = root.AddComponent<PanelLock>();

        var parts = new List<GameObject>();
        foreach (var name in new[] { "FarPanel", "NearPanel" })
        {
            var panel = root.transform.Find(name);
            var corner = panel.Find("ResizeCorner");
            FixCornerRay(panel, corner);
            // ce que le verrou cache : poignée, saisie à la main, saisie au rayon, coin
            parts.Add(panel.Cast<Transform>().First(t => t.name.StartsWith("Handle")).gameObject);
            parts.Add(panel.Find("ISDK_HandGrabInteraction").gameObject);
            parts.Add(panel.Find("RayGrab").gameObject);
            parts.Add(corner.gameObject);
        }
        foreach (var name in new[] { "FarPanel", "NearPanel", "TableAnchor" })
            FixMoveRay(root.transform.Find(name + "/RayGrab").GetComponent<RayInteractable>());
        // cadre de la feuille : saisies main + rayon désactivées, poignée cachée
        var frame = root.transform.Find("TableAnchor");
        parts.Add(frame.Find("ISDK_HandGrabInteraction").gameObject);
        parts.Add(frame.Find("RayGrab").gameObject);
        panelLock.frameHandle = frame.Cast<Transform>().First(t => t.name.StartsWith("Handle")).gameObject;
        panelLock.grabParts = parts.ToArray();
        AddLockButton(manager, panelLock);
        EditorUtility.SetDirty(panelLock);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Plie ton avion] Bouton verrouiller + coin au rayon installés.");
    }

    static void FixCornerRay(Transform panel, Transform corner)
    {
        var ray = corner.Find("RayGrab").GetComponent<RayInteractable>();

        // le rayon ne pilote plus le Grabbable du coin (c'est ce qui le faisait partir très loin)
        var so = new SerializedObject(ray);
        so.FindProperty("_pointableElement").objectReferenceValue = null;

        // pendant la saisie, le curseur du rayon reste sur le plan du panneau (repère visuel)
        var planeT = panel.Find("ResizePlane");
        if (planeT == null)
        {
            planeT = new GameObject("ResizePlane").transform;
            planeT.SetParent(panel, false);
        }
        if (!planeT.TryGetComponent(out PlaneSurface plane)) plane = planeT.gameObject.AddComponent<PlaneSurface>();
        var p = new SerializedObject(plane);
        p.FindProperty("_doubleSided").boolValue = true;
        p.ApplyModifiedPropertiesWithoutUndo();
        so.FindProperty("_selectSurface").objectReferenceValue = plane;
        so.ApplyModifiedPropertiesWithoutUndo();

        var resize = corner.GetComponent<CornerResize>();
        resize.rayGrab = ray;
        resize.maxScale = 2f;   // comme le GrabFreeTransformer du panneau, sinon la taille saute quand on le déplace
        EditorUtility.SetDirty(resize);
    }

    static void FixMoveRay(RayInteractable ray)
    {
        if (!ray.TryGetComponent(out MoveFromTargetAtAnchorProvider provider))
            provider = ray.gameObject.AddComponent<MoveFromTargetAtAnchorProvider>();
        var so = new SerializedObject(ray);
        so.FindProperty("_movementProvider").objectReferenceValue = provider;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AddLockButton(StepManager manager, PanelLock panelLock)
    {
        var canvas = manager.startGroup.transform.parent;   // Canvas du panneau proche
        if (canvas.Find("LockButton") != null) return;

        // un espace souple qui pousse le bouton tout en bas du panneau
        var spacer = new GameObject("Spacer", typeof(RectTransform));
        spacer.transform.SetParent(canvas, false);
        spacer.transform.SetSiblingIndex(manager.endGroup.transform.GetSiblingIndex() + 1);
        spacer.AddComponent<LayoutElement>().flexibleHeight = 1;

        // copie du bouton gris « Début », branchée sur PanelLock.Toggle
        var model = manager.stepsGroup.transform.Find("Row2/FirstButton");
        var go = Object.Instantiate(model.gameObject, canvas);
        go.name = "LockButton";
        go.SetActive(true);
        go.transform.SetSiblingIndex(spacer.transform.GetSiblingIndex() + 1);
        var size = go.GetComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = 56;
        var button = go.GetComponent<Button>();
        while (button.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(button.onClick, 0);
        UnityEventTools.AddPersistentListener(button.onClick, panelLock.Toggle);

        var label = go.GetComponentInChildren<TMP_Text>();
        label.text = "Verrouiller l'affichage";
        label.fontSize = 24;
        panelLock.label = label;
        panelLock.background = go.GetComponent<Image>();
    }
}
