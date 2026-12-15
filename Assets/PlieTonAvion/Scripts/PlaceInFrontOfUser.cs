using System.Collections;
using UnityEngine;

// Place un objet devant l'utilisateur au lancement (et quand on appelle Recenter()).
// Exemple : panneau proche à 45 cm devant, 25 cm plus bas que les yeux, un peu à gauche.
// Les distances sont en mètres, relatives à la tête et à la direction du regard (à l'horizontale).
public class PlaceInFrontOfUser : MonoBehaviour
{
    public float forward = 0.45f;   // devant (+) / derrière (-)
    public float right = 0f;        // droite (+) / gauche (-)
    public float up = -0.25f;       // au-dessus (+) / en dessous (-) des yeux
    public bool faceUser = true;    // tourner l'objet vers l'utilisateur
    public float delay = 0.5f;      // laisser le temps au suivi de la tête de démarrer

    IEnumerator Start()
    {
        yield return new WaitForSeconds(delay);
        Recenter();
    }

    public void Recenter()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Transform head = cam.transform;
        Vector3 f = head.forward; f.y = 0f;
        if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
        f.Normalize();
        Vector3 r = Vector3.Cross(Vector3.up, f);
        transform.position = head.position + f * forward + r * right + Vector3.up * up;
        if (faceUser) transform.rotation = Quaternion.LookRotation(f, Vector3.up);
    }
}
