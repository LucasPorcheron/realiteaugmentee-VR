using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Outil de vérification (en mode Play) : appuie 2 fois sur « Verrouiller l'affichage » et écrit le résultat.
public static class LockTestMenu
{
    [MenuItem("Plie ton avion/Vérif/Tester le bouton verrouiller (en Play)")]
    static void Run()
    {
        var panelLock = GameObject.Find("PlieTonAvion").GetComponent<PanelLock>();
        var button = GameObject.Find("PlieTonAvion/NearPanel/Canvas/LockButton").GetComponent<Button>();
        for (int i = 0; i < 2; i++)
        {
            button.onClick.Invoke();
            var h = panelLock.frameHandle;
            Debug.Log($"[Test verrou] appui {i + 1} : « {panelLock.label.text} », pièces actives {panelLock.grabParts.Count(g => g.activeSelf)}/{panelLock.grabParts.Length}, poignée du cadre visible {h.GetComponent<Renderer>().enabled}, saisissable {h.GetComponent<Collider>().enabled}");
        }
    }
}
