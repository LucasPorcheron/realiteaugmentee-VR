using Oculus.Interaction;
using UnityEngine;

// Coin orange d'un panneau : on l'attrape (main ou rayon) et on le tire pour agrandir,
// on le pousse vers le centre pour réduire. Quand on le lâche, il revient se coller au coin.
// À mettre sur l'objet « ResizeCorner » (enfant de la racine du panneau, avec un Grabbable).
public class CornerResize : MonoBehaviour
{
    public Transform panel;          // la racine du panneau à redimensionner
    public Grabbable grabbable;      // le Grabbable de ce coin
    public float minScale = 0.5f;    // par rapport à la taille de départ
    public float maxScale = 2.5f;

    Vector3 restLocalPos;
    Quaternion restLocalRot;
    Vector3 baseScale;
    bool grabbing;
    float startDist, startScale;

    void Awake()
    {
        restLocalPos = transform.localPosition;
        restLocalRot = transform.localRotation;
        baseScale = panel.localScale;
    }

    void LateUpdate()
    {
        bool now = grabbable != null && grabbable.SelectingPointsCount > 0;

        if (now && !grabbing)
        {
            startDist = Vector3.Distance(panel.position, transform.position);
            startScale = panel.localScale.x / baseScale.x;
        }

        if (now && startDist > 1e-3f)
        {
            float d = Vector3.Distance(panel.position, transform.position);
            float s = Mathf.Clamp(startScale * d / startDist, minScale, maxScale);
            panel.localScale = baseScale * s;
        }

        if (!now)
        {
            transform.localPosition = restLocalPos;
            transform.localRotation = restLocalRot;
        }
        grabbing = now;
    }
}
