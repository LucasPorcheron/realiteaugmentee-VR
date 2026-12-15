using Oculus.Interaction;
using UnityEngine;

// Coin orange d'un panneau : on le tire pour agrandir, on le pousse vers le centre pour réduire.
// - À la main (saisie directe) : le coin suit la main, puis revient se coller au coin quand on le lâche.
// - De loin (rayon) : on vise le coin, on pince, puis on déplace le rayon. Le point qui compte est au bout
//   du rayon, à la distance où était le coin au moment du pincement (comme un bâton tenu par la main).
//   Le rayon ne déplace pas le coin lui-même : avant, il le faisait parfois partir très loin
//   et le panneau passait d'un coup en très grand.
// À mettre sur l'objet « ResizeCorner » (enfant de la racine du panneau, avec un Grabbable).
public class CornerResize : MonoBehaviour
{
    public Transform panel;          // la racine du panneau à redimensionner
    public Grabbable grabbable;      // saisie à la main de ce coin
    public RayInteractable rayGrab;  // saisie au rayon de ce coin (pas reliée au Grabbable)
    public float minScale = 0.5f;    // par rapport à la taille de départ
    public float maxScale = 2f;      // mêmes limites que le déplacement du panneau (GrabFreeTransformer)

    Vector3 restLocalPos;
    Quaternion restLocalRot;
    Vector3 baseScale;
    bool grabbing;
    float startDist, startScale;
    bool rayHeld;          // le rayon tenait déjà le coin à l'image d'avant
    float rayLength;       // distance main → coin au moment du pincement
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

    // Rayon qui tient le coin : point au bout du rayon, à la distance du pincement
    bool RayTarget()
    {
        bool held = false;
        if (rayGrab != null)
        {
            foreach (var ray in rayGrab.SelectingInteractors)
            {
                if (!rayHeld) rayLength = Vector3.Distance(ray.Origin, transform.position);
                rayTarget = ray.Origin + ray.Forward * rayLength;
                held = true;
                break;
            }
        }
        rayHeld = held;
        return held;
    }
}
