using System.Collections.Generic;
using UnityEditor;
using UnityEditor.XR.OpenXR;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

// Corrige ce qui bloque le build Quest (validation OpenXR) et allège le rendu pour le casque.
[InitializeOnLoad]
public static class FixQuestBuild
{
    const string DoneKey = "PlieTonAvion.FixQuestBuild";

    static FixQuestBuild()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Plie ton avion/Corriger les réglages du build Quest")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Run; return; }
        EditorPrefs.SetBool(DoneKey, true);

        // 1. Suivi des mains OpenXR (Hand Tracking Subsystem) exigé par Meta XR
        var oxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        foreach (var f in oxr.GetFeatures())
        {
            var n = f.GetType().Name;
            if (n == "HandTracking" || n == "MetaHandTrackingAim") { f.enabled = true; Debug.Log("[Plie ton avion] OpenXR : " + n + " activé"); }
        }
        EditorUtility.SetDirty(oxr);

        // 2. Corriger toutes les erreurs de validation OpenXR restantes (comme le bouton « Fix All »)
        for (int pass = 0; pass < 3; pass++)
        {
            var issues = new List<OpenXRFeature.ValidationRule>();
            OpenXRProjectValidation.GetCurrentValidationIssues(issues, BuildTargetGroup.Android);
            foreach (var r in issues)
                if (r.error && r.fixIt != null) { r.fixIt(); Debug.Log("[Plie ton avion] Corrigé : " + r.message); }
        }

        // 3. Performance casque : couper l'occlusion ambiante (SSAO), très coûteuse sur Quest
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets" }))
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
            foreach (var feature in data.rendererFeatures)
                if (feature != null && feature.GetType().Name.Contains("ScreenSpaceAmbientOcclusion") && feature.isActive)
                {
                    feature.SetActive(false);
                    EditorUtility.SetDirty(feature); EditorUtility.SetDirty(data);
                    Debug.Log("[Plie ton avion] SSAO désactivé dans " + data.name);
                }
        }

        AssetDatabase.SaveAssets();
        var left = new List<OpenXRFeature.ValidationRule>();
        OpenXRProjectValidation.GetCurrentValidationIssues(left, BuildTargetGroup.Android);
        int errors = left.FindAll(r => r.error).Count;
        Debug.Log($"[Plie ton avion] Réglages du build Quest corrigés ({errors} erreur(s) restante(s)).");
        foreach (var r in left) if (r.error) Debug.LogError("[Plie ton avion] Reste : " + r.message);
    }
}
