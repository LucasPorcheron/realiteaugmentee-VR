using UnityEngine;

// Raccourcis de secours : utile pour la démo si le suivi des mains a du mal (mains occupées avec la feuille).
// Manette droite : A = Suivant, B = Précédent. Manette gauche : X = Lancer / Recommencer.
// Clavier (pour tester dans l'éditeur sur le Mac) : Espace ou N = Suivant, P = Précédent, L = Lancer, R = Recommencer.
public class ControllerShortcuts : MonoBehaviour
{
    public StepManager manager;

    void Update()
    {
        if (manager == null) return;
        bool next = false, prev = false, launch = false, restart = false;

        // Manettes Quest (Meta XR Core SDK)
        next |= OVRInput.GetDown(OVRInput.Button.One);     // A
        prev |= OVRInput.GetDown(OVRInput.Button.Two);     // B
        launch |= OVRInput.GetDown(OVRInput.Button.Three); // X

#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            next |= kb.spaceKey.wasPressedThisFrame || kb.nKey.wasPressedThisFrame;
            prev |= kb.pKey.wasPressedThisFrame;
            launch |= kb.lKey.wasPressedThisFrame;
            restart |= kb.rKey.wasPressedThisFrame;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        next |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.N);
        prev |= Input.GetKeyDown(KeyCode.P);
        launch |= Input.GetKeyDown(KeyCode.L);
        restart |= Input.GetKeyDown(KeyCode.R);
#endif

        if (manager.IsTraining)
        {
            if (next) manager.Next();
            if (prev) manager.Previous();
        }
        else if (launch || next) manager.StartTraining();
        if (restart) manager.Restart();
    }
}
