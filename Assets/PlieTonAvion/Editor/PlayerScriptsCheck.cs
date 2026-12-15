using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

// Vérification rapide : compile les scripts comme pour le casque (Android), sans faire de build.
// Utile pour le code entre #if UNITY_ANDROID && !UNITY_EDITOR, que l'éditeur ne compile pas.
public static class PlayerScriptsCheck
{
    [MenuItem("Plie ton avion/Vérif/Compiler les scripts pour le casque")]
    static void Run()
    {
        var settings = new ScriptCompilationSettings
        {
            target = BuildTarget.Android,
            group = BuildTargetGroup.Android,
            options = ScriptCompilationOptions.None
        };
        var result = PlayerBuildInterface.CompilePlayerScripts(settings, "Temp/PlayerScriptsCheck");
        bool ok = result.assemblies != null && result.assemblies.Contains("Assembly-CSharp.dll");
        Debug.Log("[Plie ton avion] Compilation casque : " + (ok ? "OK" : "ÉCHEC (voir les erreurs)"));
    }
}
