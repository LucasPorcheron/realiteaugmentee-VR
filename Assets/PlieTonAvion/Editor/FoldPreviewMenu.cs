using UnityEditor;
using UnityEngine;

// Outil de vérification (en Play) : affiche directement une étape du pliage et centre la vue Scene dessus.
public static class FoldPreviewMenu
{
    static void Show(int step)
    {
        var paper = Object.FindAnyObjectByType<PaperFolder>();
        if (paper == null || !Application.isPlaying) { Debug.LogWarning("Lance Play d'abord."); return; }
        if (step < 0) paper.ShowFinished(); else paper.ShowStep(step);
        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.LookAt(paper.transform.position, Quaternion.Euler(50f, -30f, 0f), 0.45f);
            view.Repaint();
        }
    }

    [MenuItem("Plie ton avion/Vérif pliage/Étape 3")] static void S3() => Show(2);
    [MenuItem("Plie ton avion/Vérif pliage/Étape 4")] static void S4() => Show(3);
    [MenuItem("Plie ton avion/Vérif pliage/Étape 5")] static void S5() => Show(4);
    [MenuItem("Plie ton avion/Vérif pliage/Fin")] static void SEnd() => Show(-1);
}
