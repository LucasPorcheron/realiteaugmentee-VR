using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bouton « Verrouiller l'affichage » : les deux panneaux et le cadre de la feuille ne bougent plus
// (poignées et coins orange cachés), pour ne pas les attraper par erreur en pliant la feuille.
// Les boutons des panneaux restent utilisables. Un 2e appui déverrouille.
public class PanelLock : MonoBehaviour
{
    public GameObject[] grabParts;   // poignées, coins et saisies (main + rayon) des panneaux et du cadre
    public GameObject frameHandle;   // poignée du cadre : seulement cachée (StepManager l'active/désactive déjà)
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
        if (frameHandle)
        {
            foreach (var r in frameHandle.GetComponentsInChildren<Renderer>(true)) r.enabled = !locked;
            foreach (var c in frameHandle.GetComponentsInChildren<Collider>(true)) c.enabled = !locked;
        }
        if (label) label.text = locked ? "Déverrouiller l'affichage" : "Verrouiller l'affichage";
        if (background) background.color = locked ? lockedColor : unlockedColor;
    }
}
