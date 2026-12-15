using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Outil de vérification : écrit la hiérarchie de PlieTonAvion (avec les composants) dans un fichier texte.
public static class HierarchyDumpMenu
{
    [MenuItem("Plie ton avion/Vérif/Lister la hiérarchie")]
    static void Run()
    {
        var sb = new StringBuilder();
        Dump(GameObject.Find("PlieTonAvion").transform, 0, sb);
        System.IO.File.WriteAllText("Logs/hierarchy.txt", sb.ToString());
        Debug.Log("[Plie ton avion] Hiérarchie écrite");
    }

    static void Dump(Transform t, int depth, StringBuilder sb)
    {
        var comps = t.GetComponents<Component>().Where(c => c != null && !(c is Transform))
            .Select(c => c.GetType().Name + ((c is Behaviour b && !b.enabled) ? "(off)" : ""));
        sb.AppendLine(new string(' ', depth * 2) + (t.gameObject.activeSelf ? "" : "[inactif] ") + t.name + "  : " + string.Join(", ", comps));
        foreach (Transform c in t) Dump(c, depth + 1, sb);
    }
}
