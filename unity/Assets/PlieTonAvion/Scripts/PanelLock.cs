using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bouton « Verrouiller l'affichage » : les deux panneaux ne bougent plus et ne changent plus de taille
// (poignées et coins orange cachés), pour ne pas les attraper par erreur en pliant la feuille.
// Les boutons des panneaux restent utilisables. Un 2e appui déverrouille.
public class PanelLock : MonoBehaviour
{
    public GameObject[] grabParts;   // poignées, coins et saisies (main + rayon) des panneaux
    public TMP_Text label;           // texte du bouton
    public Image background;         // fond du bouton
    public Color lockedColor = new Color(0.85f, 0.55f, 0.20f);

    bool locked;
    Color unlockedColor;

    void Awake()
    {
        if (background) unlockedColor = background.color;
        Apply();
    }

    public void Toggle()
    {
        locked = !locked;
        Apply();
    }

    void Apply()
    {
        foreach (var g in grabParts) if (g) g.SetActive(!locked);
        if (label) label.text = locked ? "Déverrouiller l'affichage" : "Verrouiller l'affichage";
        if (background) background.color = locked ? lockedColor : unlockedColor;
    }
}
