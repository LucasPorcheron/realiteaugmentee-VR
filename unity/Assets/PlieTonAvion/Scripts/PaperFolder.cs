using System.Collections.Generic;
using UnityEngine;

// La feuille virtuelle animée (le « modèle » posé à côté du cadre).
// Elle est fabriquée par le code : pas besoin de Blender ni d'animations.
// À mettre sur un objet vide. L'objet représente le centre de la feuille, posé sur la table.
public class PaperFolder : MonoBehaviour
{
    [Header("Matériaux (créés par le constructeur de scène)")]
    public Material frontMaterial;   // dessus de la feuille (blanc)
    public Material backMaterial;    // dessous de la feuille (bleu très clair)
    public Material movingMaterial;  // partie en train de bouger (bleu)
    public Material edgeMaterial;    // contours fins des morceaux de papier
    public Material lineMaterial;    // base des traits en pointillés (la couleur est changée par le code)

    [Header("Animation")]
    public float foldDuration = 1.5f;  // durée d'un pli
    public float holdDuration = 1.4f;  // pause quand l'étape est finie, avant de recommencer
    public Color foldLineColor = new Color(1f, 0.35f, 0.21f);
    public bool showEdges = true;

    enum Mode { Flat, Step, Finished }
    Mode mode = Mode.Flat;
    int step;
    float modeStartTime;

    FoldSimulation sim;
    float[] prog;
    readonly List<FacetView> views = new List<FacetView>();
    readonly List<Vector3> tmp = new List<Vector3>();
    Transform modelRoot;     // tourne/monte à la fin
    Transform foldLineRoot;
    int shownFoldLine = -2;

    class FacetView
    {
        public FoldSimulation.Facet facet;
        public Mesh mesh;
        public MeshRenderer renderer;
        public LineRenderer edge;
        public Vector3[] vertices;
        public bool flipped;   // ordre des sommets à inverser pour que le dessus regarde en haut
        public bool hot;
        public bool materialsSet;   // matériaux déjà posés une première fois
    }

    public FoldSimulation Simulation
    {
        get { if (sim == null) Build(); return sim; }
    }

    void Awake()
    {
        if (sim == null) Build();
    }

    void Build()
    {
        sim = new FoldSimulation();
        prog = new float[sim.axes.Count];

        modelRoot = new GameObject("Model").transform;
        modelRoot.SetParent(transform, false);
        foldLineRoot = new GameObject("FoldLine").transform;
        foldLineRoot.SetParent(modelRoot, false);

        foreach (var fc in sim.facets)
        {
            var go = new GameObject("Facet");
            go.transform.SetParent(modelRoot, false);
            var v = new FacetView { facet = fc, mesh = new Mesh() };
            v.mesh.MarkDynamic();
            int n = fc.poly.Count;
            v.vertices = new Vector3[n * 2];   // n pour le dessus, n pour le dessous

            // Sens du triangle pour que le dessus regarde vers le haut quand la feuille est à plat
            Vector3 a = FoldSimulation.ToWorld(fc.poly[0]), b = FoldSimulation.ToWorld(fc.poly[1]), c = FoldSimulation.ToWorld(fc.poly[2]);
            v.flipped = Vector3.Cross(b - a, c - a).y < 0f;

            var front = new List<int>();
            var back = new List<int>();
            for (int i = 1; i < n - 1; i++)
            {
                if (!v.flipped) { front.Add(0); front.Add(i); front.Add(i + 1); back.Add(n); back.Add(n + i + 1); back.Add(n + i); }
                else { front.Add(0); front.Add(i + 1); front.Add(i); back.Add(n); back.Add(n + i); back.Add(n + i + 1); }
            }
            UpdateVertices(v, Matrix4x4.identity);
            v.mesh.vertices = v.vertices;
            v.mesh.subMeshCount = 2;
            v.mesh.SetTriangles(front, 0);
            v.mesh.SetTriangles(back, 1);
            v.mesh.RecalculateNormals();
            v.mesh.RecalculateBounds();

            go.AddComponent<MeshFilter>().sharedMesh = v.mesh;
            v.renderer = go.AddComponent<MeshRenderer>();
            v.renderer.sharedMaterials = new[] { frontMaterial, backMaterial };
            v.renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            if (showEdges && edgeMaterial != null)
            {
                v.edge = go.AddComponent<LineRenderer>();
                v.edge.useWorldSpace = false;
                v.edge.loop = true;
                v.edge.widthMultiplier = 0.0008f;
                v.edge.sharedMaterial = edgeMaterial;
                v.edge.positionCount = n;
                v.edge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            views.Add(v);
        }
        Apply(-1);
    }

    void UpdateVertices(FacetView v, Matrix4x4 m)
    {
        int n = v.facet.poly.Count;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = m.MultiplyPoint3x4(FoldSimulation.ToWorld(v.facet.poly[i]));
            v.vertices[i] = p;
            v.vertices[n + i] = p;
        }
    }

    // ---------- Ce que StepManager appelle ----------

    public void ShowFlat()
    {
        mode = Mode.Flat; modeStartTime = Time.time;
    }

    public void ShowStep(int stepIndex)
    {
        mode = Mode.Step; step = Mathf.Clamp(stepIndex, 0, FoldingData.StepCount - 1); modeStartTime = Time.time;
    }

    public void ShowFinished()
    {
        mode = Mode.Finished; modeStartTime = Time.time;
    }

    // ---------- Animation ----------

    static float Ease(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

    void Update()
    {
        if (sim == null) return;
        for (int j = 0; j < prog.Length; j++) prog[j] = 0f;
        float t = Time.time - modeStartTime;
        int moving = -1;   // pli en train de bouger (coloré en bleu), -1 = aucun
        int lineFold = -1;
        modelRoot.localRotation = Quaternion.identity;
        modelRoot.localPosition = Vector3.zero;

        if (mode == Mode.Step)
        {
            for (int i = 0; i < step; i++)
                foreach (int j in FoldingData.StepFolds[i]) prog[j] = 1f;
            int[] folds = FoldingData.StepFolds[step];
            float cycle = folds.Length * foldDuration + holdDuration + 0.6f;
            t = t > 0.4f ? (t - 0.4f) % cycle : 0f;
            int cur = folds[folds.Length - 1];
            for (int k = 0; k < folds.Length; k++)
            {
                prog[folds[k]] = Ease((t - k * foldDuration) / foldDuration);
                if (t >= k * foldDuration && t < (k + 1) * foldDuration) cur = folds[k];
            }
            if (t < folds.Length * foldDuration) moving = cur;
            lineFold = cur;
        }
        else if (mode == Mode.Finished)
        {
            for (int i = 0; i < FoldingData.StepCount; i++)
                foreach (int j in FoldingData.StepFolds[i]) prog[j] = 1f;
            float u = Ease(t / 2.2f);
            foreach (int j in FoldingData.FinishFolds) prog[j] = u;
            // l'avion se met debout et se soulève, puis tourne lentement
            Quaternion spin = Quaternion.Euler(0f, Mathf.Max(0f, t - 2.2f) * 20f, 0f);
            modelRoot.localRotation = spin * Quaternion.Euler(0f, 0f, 90f * u);
            modelRoot.localPosition = spin * new Vector3(-0.014f * u, 0.09f * u, 0f);
        }
        Apply(moving);
        ShowFoldLine(lineFold);

        // Quand un rabat passe « en dessous » (étapes 4 et 5), il ne doit pas traverser la table :
        // on soulève la feuille juste assez, comme quand on la tient en l'air pour plier.
        if (mode != Mode.Finished)
        {
            float minY = 0f;
            foreach (var v in views) foreach (var p in v.vertices) minY = Mathf.Min(minY, p.y);
            modelRoot.localPosition = Vector3.up * -minY;
        }
    }

    // Recalcule la position de chaque morceau de papier selon l'avancement des plis (prog),
    // et colore en bleu les morceaux qui bougent pendant le pli « moving ».
    void Apply(int moving)
    {
        foreach (var v in views)
        {
            UpdateVertices(v, sim.MatrixFor(v.facet, prog));
            v.mesh.vertices = v.vertices;
            v.mesh.RecalculateNormals();
            v.mesh.RecalculateBounds();

            // on ne change les matériaux que s'il le faut (lire sharedMaterials crée un tableau à chaque fois)
            bool hot = moving >= 0 && sim.FacetUses(v.facet, moving);
            if (hot != v.hot || !v.materialsSet)
            {
                v.hot = hot;
                v.materialsSet = true;
                v.renderer.sharedMaterials = hot && movingMaterial != null
                    ? new[] { movingMaterial, movingMaterial }
                    : new[] { frontMaterial, backMaterial };
            }
            if (v.edge != null)
            {
                int n = v.facet.poly.Count;
                for (int i = 0; i < n; i++) v.edge.SetPosition(i, v.vertices[i] + Vector3.up * 0.0003f);
            }
        }
    }

    void ShowFoldLine(int fold)
    {
        if (fold == shownFoldLine) return;
        shownFoldLine = fold;
        DashedLine.Clear(foldLineRoot);
        if (fold < 0) return;
        var ax = sim.axes[fold];
        Vector3 lift = Vector3.up * 0.002f;
        DashedLine.Draw(foldLineRoot, ax.segA + lift, ax.segB + lift, foldLineColor, lineMaterial, 0.0025f, 0.009f, 0.006f);
    }
}
