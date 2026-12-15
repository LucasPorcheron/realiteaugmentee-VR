using System.Collections.Generic;
using UnityEngine;

// Calcul du pliage, sans rien afficher (repris de la maquette web 3D).
// On part d'une feuille A4 à plat. Chaque pli coupe la feuille en morceaux (« facettes »)
// et retient l'axe de rotation. Ensuite, pour n'importe quel avancement des plis,
// on sait où se trouve chaque facette : c'est ce que PaperFolder affiche.
// Repère : x vers la droite, y vers le haut, z vers l'avant (le nez de l'avion part vers l'avant).
public class FoldSimulation
{
    public class Facet
    {
        public List<Vector2> poly;                       // contour, coordonnées de la feuille à plat
        public HashSet<int> moves = new HashSet<int>();  // plis qui font bouger cette facette
    }

    public class Axis
    {
        public Vector3 p, d;          // un point de l'axe et sa direction
        public float angle;           // angle final en radians (±PI)
        public bool back;             // pli marqué puis déplié
        public int of = -1;           // pli d'origine si c'est un pli « rejoué »
        public Vector3 segA, segB;    // le trait du pli (pour l'afficher)
        public Vector3 movingCenter;  // centre de la partie qui bouge, juste avant le pli
        public bool up;
    }

    public readonly List<Facet> facets = new List<Facet>();
    public readonly List<Axis> axes = new List<Axis>();

    const float Eps = 1e-6f;

    public static Vector3 ToWorld(Vector2 p) => new Vector3(p.x, 0f, p.y - FoldingData.H / 2f);

    public FoldSimulation()
    {
        float w = FoldingData.W, h = FoldingData.H;
        facets.Add(new Facet
        {
            poly = new List<Vector2> { new Vector2(-w / 2, 0), new Vector2(w / 2, 0), new Vector2(w / 2, h), new Vector2(-w / 2, h) }
        });

        var folds = FoldingData.Folds;
        for (int k = 0; k < folds.Length; k++)
            Apply(folds[k], k);
    }

    // ---------- Pose de la feuille pour un avancement donné ----------

    static Matrix4x4 RotationAround(Axis ax, float angle)
    {
        return Matrix4x4.Translate(ax.p)
             * Matrix4x4.Rotate(Quaternion.AngleAxis(angle * Mathf.Rad2Deg, ax.d))
             * Matrix4x4.Translate(-ax.p);
    }

    // Angle d'un pli pour un avancement u entre 0 et 1.
    public float AngleAt(int j, float u)
    {
        var ax = axes[j];
        if (u <= 0f) return 0f;
        if (ax.back) return u >= 1f ? 0f : ax.angle * Mathf.Sin(Mathf.PI * Mathf.Min(u, 1f)) * 0.94f;
        return ax.angle * Mathf.Min(u, 1f);
    }

    public bool FacetUses(Facet fc, int j)
    {
        return fc.moves.Contains(j) || (axes[j].of >= 0 && fc.moves.Contains(axes[j].of));
    }

    // prog[j] = avancement du pli j (0 = pas fait, 1 = fait).
    public Matrix4x4 MatrixFor(Facet fc, float[] prog)
    {
        Matrix4x4 m = Matrix4x4.identity;
        for (int j = 0; j < axes.Count; j++)
        {
            if (!FacetUses(fc, j)) continue;
            float a = AngleAt(j, j < prog.Length ? prog[j] : 0f);
            if (a == 0f) continue;
            m = RotationAround(axes[j], a) * m;
        }
        return m;
    }

    public void WorldPoints(Facet fc, float[] prog, List<Vector3> result)
    {
        result.Clear();
        Matrix4x4 m = MatrixFor(fc, prog);
        foreach (var p in fc.poly) result.Add(m.MultiplyPoint3x4(ToWorld(p)));
    }

    // ---------- Construction des plis ----------

    static List<Vector2> Clip(List<Vector2> poly, float[] s, int keep)
    {
        var o = new List<Vector2>();
        for (int i = 0; i < poly.Count; i++)
        {
            int j = (i + 1) % poly.Count;
            float si = s[i] * keep, sj = s[j] * keep;
            if (si >= 0f) o.Add(poly[i]);
            if ((si > 0f && sj < 0f) || (si < 0f && sj > 0f))
            {
                float t = si / (si - sj);
                o.Add(poly[i] + t * (poly[j] - poly[i]));
            }
        }
        return o;
    }

    static float Area(List<Vector2> p)
    {
        float s = 0f;
        for (int i = 0; i < p.Count; i++)
        {
            Vector2 a = p[i], b = p[(i + 1) % p.Count];
            s += a.x * b.y - b.x * a.y;
        }
        return Mathf.Abs(s) / 2f;
    }

    void Apply(FoldingData.Fold f, int k)
    {
        var prog = new float[k];
        for (int j = 0; j < k; j++) prog[j] = 1f;

        if (f.reuse >= 0)
        {
            var o = axes[f.reuse];
            axes.Add(new Axis
            {
                p = o.p, d = o.d, angle = o.angle * f.k, of = f.reuse,
                segA = o.segA, segB = o.segB, movingCenter = o.movingCenter, up = !o.up
            });
            return;
        }

        Vector3 A = ToWorld(f.a), B = ToWorld(f.b), d = (B - A).normalized;
        // de quel côté de la droite du pli est un point (vu de dessus)
        System.Func<Vector3, float> side = v =>
        {
            float r = d.x * (v.z - A.z) - d.z * (v.x - A.x);
            return Mathf.Abs(r) < Eps ? 0f : r;
        };
        float sideSign = Mathf.Sign(side(ToWorld(f.side)));

        var next = new List<Facet>();
        var moving = new List<Facet>();
        var wp = new List<Vector3>();
        foreach (var fc in facets)
        {
            WorldPoints(fc, prog, wp);
            var s = new float[wp.Count];
            float sum = 0f, sumX = 0f;
            for (int i = 0; i < wp.Count; i++) { s[i] = side(wp[i]); sum += s[i]; }
            foreach (var p in fc.poly) sumX += p.x;
            bool halfOk = f.half == 0 || (int)Mathf.Sign(sumX) == f.half;

            var pos = Clip(fc.poly, s, 1);
            var neg = Clip(fc.poly, s, -1);
            if (Area(pos) > 1e-8f && Area(neg) > 1e-8f)
            {
                var n1 = new Facet { poly = pos, moves = new HashSet<int>(fc.moves) };
                var n2 = new Facet { poly = neg, moves = new HashSet<int>(fc.moves) };
                next.Add(n1); next.Add(n2);
                if (sideSign > 0 && halfOk) moving.Add(n1);
                if (sideSign < 0 && halfOk) moving.Add(n2);
            }
            else
            {
                var n = new Facet { poly = fc.poly, moves = new HashSet<int>(fc.moves) };
                next.Add(n);
                if (Mathf.Sign(sum) == sideSign && sum != 0f && halfOk) moving.Add(n);
            }
        }
        facets.Clear();
        facets.AddRange(next);

        // Hauteur de l'axe : la partie pliée vient se poser au-dessus (ou en dessous) de la pile.
        // Le pli retourne la partie qui bouge : son haut (mTop) devient son bas. Pour qu'elle passe
        // entièrement au-dessus de la pile, c'est mTop qui doit arriver sur « top » (et mBot sur « bot » en dessous).
        float top = -1e9f, bot = 1e9f, mTop = -1e9f, mBot = 1e9f;
        Vector3 center = Vector3.zero; int count = 0;
        foreach (var fc in facets)
        {
            WorldPoints(fc, prog, wp);
            bool isMoving = moving.Contains(fc);
            foreach (var v in wp)
            {
                top = Mathf.Max(top, v.y); bot = Mathf.Min(bot, v.y);
                if (isMoving) { mTop = Mathf.Max(mTop, v.y); mBot = Mathf.Min(mBot, v.y); center += v; count++; }
            }
        }
        float hAxis = f.up ? (top + FoldingData.Gap + mTop) / 2f : (bot - FoldingData.Gap + mBot) / 2f;
        Vector3 p0 = new Vector3(A.x, hAxis, A.z);
        var ax = new Axis
        {
            p = p0, d = d, angle = Mathf.PI, back = f.back, up = f.up,
            segA = new Vector3(A.x, hAxis, A.z), segB = new Vector3(B.x, hAxis, B.z),
            movingCenter = count > 0 ? center / count : ToWorld(f.side),
        };
        // Sens de rotation : on teste un petit angle et on regarde si le rabat monte ou descend.
        Vector3 c = ToWorld(f.side);
        Vector3 test = RotationAround(ax, 0.2f).MultiplyPoint3x4(c);
        if ((test.y > c.y) != f.up) ax.angle = -Mathf.PI;
        axes.Add(ax);
        foreach (var fc in moving) fc.moves.Add(k);
    }

    // Avancement de tous les plis quand les étapes 0..lastStep sont faites.
    public float[] ProgressAfter(int lastStep)
    {
        var prog = new float[axes.Count];
        for (int i = 0; i <= lastStep && i < FoldingData.StepCount; i++)
            foreach (int j in FoldingData.StepFolds[i]) prog[j] = 1f;
        return prog;
    }

    // Contour (enveloppe convexe vue de dessus) de la feuille après une étape : la « silhouette attendue ».
    public List<Vector2> OutlineAfter(int step)
    {
        var prog = ProgressAfter(step);
        var pts = new List<Vector2>();
        var wp = new List<Vector3>();
        foreach (var fc in facets)
        {
            WorldPoints(fc, prog, wp);
            foreach (var v in wp) pts.Add(new Vector2(v.x, v.z));
        }
        return ConvexHull(pts);
    }

    static List<Vector2> ConvexHull(List<Vector2> pts)
    {
        pts.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        var hull = new List<Vector2>();
        System.Func<Vector2, Vector2, Vector2, float> cross = (o, a, b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
        for (int pass = 0; pass < 2; pass++)
        {
            int start = hull.Count;
            for (int i = 0; i < pts.Count; i++)
            {
                var p = pts[pass == 0 ? i : pts.Count - 1 - i];
                while (hull.Count >= start + 2 && cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 1e-9f)
                    hull.RemoveAt(hull.Count - 1);
                hull.Add(p);
            }
            hull.RemoveAt(hull.Count - 1);
        }
        return hull;
    }
}
