using Oculus.Interaction;
using UnityEngine;

// Coin orange d'un panneau : on le tire pour agrandir, on le pousse vers le centre pour réduire.
// - À la main (saisie directe) : le coin suit la main, puis revient se coller au coin quand on le lâche.
// - De loin (rayon) : on vise le coin, on pince, puis on vise l'endroit où doit aller le coin.
//   Ce point est calculé sur le plan du panneau ; le rayon ne déplace pas le coin lui-même
//   (avant, il le faisait parfois partir très loin et le panneau passait d'un coup en très grand).
// À mettre sur l'objet « ResizeCorner » (enfant de la racine du panneau, avec un Grabbable).
public class CornerResize : MonoBehaviour
{
    public Transform panel;          // la racine du panneau à redimensionner
    public Grabbable grabbable;      // saisie à la main de ce coin
    public RayInteractable rayGrab;  // saisie au rayon de ce coin (pas reliée au Grabbable)
    public float minScale = 0.5f;    // par rapport à la taille de départ
    public float maxScale = 2.5f;

    Vector3 restLocalPos;
    Quaternion restLocalRot;
    Vector3 baseScale;
    bool grabbing;
    float startDist, startScale;
    Vector3 rayTarget;

    void Awake()
    {
        restLocalPos = transform.localPosition;
        restLocalRot = transform.localRotation;
        baseScale = panel.localScale;
    }

    void LateUpdate()
    {
        bool byHand = grabbable != null && grabbable.SelectingPointsCount > 0;
        bool now = byHand || RayTarget();
        Vector3 target = byHand ? transform.position : rayTarget;

        if (now && !grabbing)
        {
            startDist = Vector3.Distance(panel.position, target);
            startScale = panel.localScale.x / baseScale.x;
        }

        if (now && startDist > 1e-3f)
        {
            float d = Vector3.Distance(panel.position, target);
            float s = Mathf.Clamp(startScale * d / startDist, minScale, maxScale);
            panel.localScale = baseScale * s;
        }

        // le coin reste collé au panneau, sauf quand la main le tient
        if (!byHand)
        {
            transform.localPosition = restLocalPos;
            transform.localRotation = restLocalRot;
        }
        grabbing = now;
    }

    // Rayon qui tient le coin : point où il traverse le plan du panneau
    bool RayTarget()
    {
        if (rayGrab == null) return false;
        foreach (var ray in rayGrab.SelectingInteractors)
        {
            var r = new Ray(ray.Origin, ray.Forward);
            if (new Plane(panel.forward, panel.position).Raycast(r, out float enter)) rayTarget = r.GetPoint(enter);
            else if (!grabbing) rayTarget = transform.position;   // rayon parallèle au panneau : on garde le dernier point
            return true;
        }
        return false;
    }
}
