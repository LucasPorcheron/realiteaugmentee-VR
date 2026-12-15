using UnityEngine;

// Garde un panneau tourné vers l'utilisateur (seulement autour de l'axe vertical, le texte reste droit).
// À mettre sur la racine d'un panneau (celle que l'on déplace avec les mains).
public class FaceUser : MonoBehaviour
{
    [Tooltip("Vitesse à laquelle le panneau se retourne vers l'utilisateur (0 = immédiat)")]
    public float smooth = 6f;
    [Tooltip("Inclinaison vers l'arrière en degrés (pratique pour un panneau bas, à hauteur de main)")]
    public float tilt = 0f;

    Transform head;

    void LateUpdate()
    {
        if (head == null)
        {
            var cam = Camera.main;
            if (cam == null) return;
            head = cam.transform;
        }
        Vector3 dir = transform.position - head.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 1e-4f) return;
        Quaternion target = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(tilt, 0f, 0f);
        transform.rotation = smooth <= 0f ? target : Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-smooth * Time.deltaTime));
    }
}
