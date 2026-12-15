using System.Collections.Generic;
using UnityEngine;

// Le cadre A4 en pointillés posé sur la table : l'utilisateur met sa vraie feuille dedans.
// Pour chaque étape il affiche les traits de pli (bleu), la flèche du sens du pli (orange)
// et la silhouette attendue (pointillés fins). Rien ne cache la vraie feuille : que des traits.
// À mettre sur un objet vide (enfant de TableAnchor). L'objet = centre de la feuille, sur la table.
public class GuideFrame : MonoBehaviour
{
    public PaperFolder paper;          // pour récupérer les plis calculés
    public Material lineMaterial;      // matériau Unlit de base (la couleur est changée par le code)

    [Header("Couleurs")]
    public Color frameColor = new Color(1f, 1f, 1f, 1f);
    public Color foldColor = new Color(0.30f, 0.64f, 1f, 1f);
    public Color arrowColor = new Color(1f, 0.55f, 0.15f, 1f);
    public Color outlineColor = new Color(0.75f, 0.85f, 1f, 1f);

    [Header("Tailles (mètres)")]
    public float lineWidth = 0.002f;
    public float height = 0.001f;      // juste au-dessus de la table

    Transform frameRoot, stepRoot;

    void Start() { Init(); }

    void Init()
    {
        if (frameRoot != null) return;
        frameRoot = new GameObject("Frame").transform;
        frameRoot.SetParent(transform, false);
        stepRoot = new GameObject("StepLines").transform;
        stepRoot.SetParent(transform, false);
        DrawFrame();
    }

    void DrawFrame()
    {
        float w = FoldingData.W / 2f, h = FoldingData.H / 2f, y = height;
        var corners = new List<Vector3> { new Vector3(-w, y, -h), new Vector3(w, y, -h), new Vector3(w, y, h), new Vector3(-w, y, h) };
        DashedLine.DrawLoop(frameRoot, corners, frameColor, lineMaterial, lineWidth, 0.012f, 0.008f);
        // coins bien marqués (en L) pour aligner la feuille
        float c = 0.03f;
        foreach (var p in corners)
        {
            Vector3 dx = new Vector3(-Mathf.Sign(p.x) * c, 0, 0), dz = new Vector3(0, 0, -Mathf.Sign(p.z) * c);
            DashedLine.Draw(frameRoot, p, p + dx, frameColor, lineMaterial, lineWidth * 2f, 0f);
            DashedLine.Draw(frameRoot, p, p + dz, frameColor, lineMaterial, lineWidth * 2f, 0f);
        }
        // petit repère « nez de l'avion » : un trait plein au milieu du bord avant
        DashedLine.Arrow(frameRoot, new Vector3(0, y, h + 0.015f), new Vector3(0, y, h + 0.045f), frameColor, lineMaterial, lineWidth);
    }

    public void Clear()
    {
        if (stepRoot != null) DashedLine.Clear(stepRoot);
    }

    // Affiche les traits de l'étape (index 0 à 4).
    public void ShowStep(int step)
    {
        Init();
        Clear();
        if (paper == null) return;
        var sim = paper.Simulation;
        float y = height + 0.0005f;

        // Étapes 4 et 5 : la feuille est déjà pliée. On montre en trait blanc où poser l'avion
        // (sa forme avant ce pli), pour que les traits bleus retombent bien dessus.
        if (step >= 3)
        {
            var place = new List<Vector3>();
            foreach (var p in sim.OutlineAfter(step - 1)) place.Add(new Vector3(p.x, y, p.y));
            DashedLine.DrawLoop(stepRoot, place, frameColor, lineMaterial, lineWidth * 1.2f, 0.008f, 0.005f);
        }

        // silhouette attendue après cette étape
        var outline = sim.OutlineAfter(step);
        var pts = new List<Vector3>();
        foreach (var p in outline) pts.Add(new Vector3(p.x, y, p.y));
        DashedLine.DrawLoop(stepRoot, pts, outlineColor, lineMaterial, lineWidth * 0.6f, 0.005f, 0.006f);

        foreach (int j in FoldingData.StepFolds[step])
        {
            var ax = sim.axes[j];
            Vector3 a = new Vector3(ax.segA.x, y, ax.segA.z), b = new Vector3(ax.segB.x, y, ax.segB.z);
            DashedLine.Draw(stepRoot, a, b, foldColor, lineMaterial, lineWidth * 1.5f, 0.012f, 0.007f);

            // flèche : part de la partie qui bouge et traverse le trait de pli
            Vector3 mid = (a + b) / 2f;
            Vector3 along = (b - a).normalized;
            Vector3 normal = Vector3.Cross(Vector3.up, along);
            Vector3 toMoving = new Vector3(ax.movingCenter.x, y, ax.movingCenter.z) - mid;
            if (Vector3.Dot(normal, toMoving) < 0f) normal = -normal;
            // on place la flèche au niveau du centre de la partie qui bouge, le long du pli
            Vector3 anchor = mid + along * Vector3.Dot(toMoving, along);
            DashedLine.Arrow(stepRoot, anchor + normal * 0.06f, anchor - normal * 0.035f, arrowColor, lineMaterial, lineWidth * 1.5f);
        }
    }
}
