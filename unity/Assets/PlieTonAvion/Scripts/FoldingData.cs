using UnityEngine;

// Toutes les données du pliage au même endroit : textes affichés et définition des plis.
// Pour changer un texte, c'est ici. Pas besoin de toucher au reste du code.
public static class FoldingData
{
    // ---------- Textes affichés (5 étapes) ----------
    public static readonly string[] Titles =
    {
        "Pli central",
        "Les coins",
        "Les bords",
        "En deux",
        "Les ailes",
    };

    public static readonly string[] Instructions =
    {
        "Plie la feuille en deux dans la longueur, marque bien le pli, puis déplie-la.",
        "Rabats les deux coins du haut sur le pli du milieu pour former une pointe.",
        "Rabats encore les deux bords en biais vers le pli du milieu.",
        "Plie l'avion en deux le long du pli du milieu, les rabats à l'extérieur.",
        "Rabats chaque aile vers le bas le long du corps, puis ouvre-les à plat.",
    };

    public static readonly string[] Tips =
    {
        "Ce pli du milieu sert de repère pour toute la suite.",
        "Les bords du haut doivent toucher exactement la ligne du milieu.",
        "La pointe devient plus fine : ce sera le nez de l'avion.",
        "Retourne la feuille si besoin, puis referme-la le long du pli du milieu.",
        "Aligne le bord de l'aile avec le bas de l'avion, des deux côtés.",
    };

    public static int StepCount => Titles.Length;

    // Plis joués à chaque étape (indices dans Folds ci-dessous).
    public static readonly int[][] StepFolds =
    {
        new[] { 0 },
        new[] { 1, 2 },
        new[] { 3, 4 },
        new[] { 5 },
        new[] { 6, 7 },
    };

    // Plis joués sur l'écran de fin (ouvrir les ailes).
    public static readonly int[] FinishFolds = { 8, 9 };

    // ---------- Géométrie (en mètres) ----------
    public const float W = 0.21f;      // largeur A4
    public const float H = 0.297f;     // hauteur A4
    public const float Wing = 0.028f;  // largeur du corps de l'avion (pli des ailes)
    public const float Gap = 0.0006f;  // petit écart entre les couches de papier (évite le scintillement)

    // Où le 2e pli en biais touche le bord de la feuille (pente de 22,5°).
    static readonly float YL3 = H - (W / 2f) / Mathf.Tan(Mathf.PI / 8f);

    // Un pli = une droite (a -> b) dans les coordonnées de la feuille à plat
    // (x de -W/2 à W/2, y de 0 en bas à H en haut = le nez).
    // side = un point du côté qui bouge. up = le rabat passe au-dessus (sinon en dessous).
    // back = pli marqué puis déplié. half = 1 ou -1 pour ne bouger qu'une moitié de la feuille.
    // reuse = rejouer un pli déjà fait avec un facteur k (ici : ouvrir les ailes à la fin).
    public class Fold
    {
        public Vector2 a, b, side;
        public bool up = true, back;
        public int half;
        public int reuse = -1;
        public float k = 1f;
    }

    public static readonly Fold[] Folds =
    {
        new Fold { a = new Vector2(0, H), b = new Vector2(0, 0), side = new Vector2(0.05f, 0.10f), up = true, back = true },        // 0 marquer le milieu
        new Fold { a = new Vector2(0, H), b = new Vector2(W / 2, H - W / 2), side = new Vector2(W / 2 - 0.005f, H - 0.005f) },        // 1 coin droit
        new Fold { a = new Vector2(0, H), b = new Vector2(-W / 2, H - W / 2), side = new Vector2(-W / 2 + 0.005f, H - 0.005f) },      // 2 coin gauche
        new Fold { a = new Vector2(0, H), b = new Vector2(W / 2, YL3), side = new Vector2(W / 2 - 0.002f, YL3 + 0.03f) },             // 3 bord droit
        new Fold { a = new Vector2(0, H), b = new Vector2(-W / 2, YL3), side = new Vector2(-W / 2 + 0.002f, YL3 + 0.03f) },           // 4 bord gauche
        new Fold { a = new Vector2(0, H), b = new Vector2(0, 0), side = new Vector2(-0.05f, 0.10f), up = false },                     // 5 plier en deux (dessous)
        new Fold { a = new Vector2(Wing, H), b = new Vector2(Wing, 0), side = new Vector2(Wing + 0.03f, 0.03f), up = true, half = 1 },  // 6 aile du dessus
        new Fold { a = new Vector2(Wing, H), b = new Vector2(Wing, 0), side = new Vector2(Wing + 0.03f, 0.03f), up = false, half = -1 },// 7 aile du dessous
        new Fold { reuse = 6, k = -0.5f },                                                                                            // 8 ouvrir aile 1
        new Fold { reuse = 7, k = -0.5f },                                                                                            // 9 ouvrir aile 2
    };
}
