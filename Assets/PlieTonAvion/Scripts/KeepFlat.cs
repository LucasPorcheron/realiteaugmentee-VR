using UnityEngine;

// Garde un objet bien à plat (à mettre sur TableAnchor) : quand on le déplace avec la main,
// il peut seulement tourner autour de l'axe vertical, et sa taille ne change pas.
// Comme ça le cadre reste posé à plat sur la table, même si la main est un peu penchée.
public class KeepFlat : MonoBehaviour
{
    Vector3 startScale;

    void Awake() { startScale = transform.localScale; }

    void LateUpdate()
    {
        transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        transform.localScale = startScale;
    }
}
