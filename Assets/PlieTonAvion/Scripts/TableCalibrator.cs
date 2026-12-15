using System.Collections;
using Meta.XR.MRUtilityKit;
using Oculus.Interaction.Input;
using TMPro;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

// Calage du cadre sur la vraie table : au lancement, avec le bouton « Placer le cadre » et avec « Refaire le scan ».
// 1) On lit le scan de la pièce enregistré dans le casque. S'il contient la table (ou le maillage de la pièce),
//    le cadre se pose dessus, devant l'utilisateur.
// 2) Sinon on lance le scan du Quest (l'écran où la pièce se couvre de triangles), puis on relit la pièce.
// 3) En dernier secours : poser le bout de l'index sur la table et ne plus bouger 1,5 s.
// Après le calage, les deux panneaux se rangent tout seuls autour du cadre.
public class TableCalibrator : MonoBehaviour
{
    public Transform tableAnchor;          // l'objet TableAnchor (cadre + modèle)
    public TMP_Text instruction;           // texte de consigne du panneau du fond
    public bool autoPlaceOnTable = true;   // lancer le calage tout seul au démarrage

    [Header("Scan")]
    public float lookAhead = 0.45f;        // on cherche la table à cette distance devant l'utilisateur (m)
    public float minTableHeight = 0.5f;    // hauteur mini au-dessus du sol (une chaise ou le sol ne comptent pas)
    public float maxTableDistance = 2.5f;  // table la plus proche acceptée (m)
    public float edgeInset = 0.22f;        // le cadre se pose à cette distance du bord de la table (m)

    [Header("Secours au doigt")]
    public float holdTime = 1.5f;
    public float stillTolerance = 0.012f;
    public float handHeightOffset = -0.008f;

    [Header("Rangement des panneaux après le calage (m)")]
    public Vector3 farPanelOffset = new Vector3(0f, 0.5f, 1f);     // (droite, haut, devant) par rapport au cadre
    public Vector3 nearPanelOffset = new Vector3(0.30f, 0.18f, -0.08f);

    bool busy;
    StepManager manager;
    MeshCollider meshCollider;   // collision du maillage de la pièce (pour trouver la hauteur de la table)

    IEnumerator Start()
    {
        manager = GetComponent<StepManager>();
        if (!autoPlaceOnTable || Application.isEditor) yield break;   // dans l'éditeur : pas de scan ni de mains
        yield return new WaitForSeconds(1.5f);   // laisser le casque démarrer
        StartCalibration();
    }

    // Bouton « Placer le cadre » : utilise le scan déjà enregistré, et ne lance le scan du Quest que s'il le faut.
    public void StartCalibration()
    {
        if (busy) return;
        StartCoroutine(Calibrate(false));
    }

    // Bouton « Refaire le scan » : relance toujours le scan du Quest, puis repose le cadre.
    public void RescanRoom()
    {
        if (busy) return;
        StartCoroutine(Calibrate(true));
    }

    IEnumerator Calibrate(bool forceScan)
    {
        busy = true;
        if (MRUK.Instance != null && !Application.isEditor)
        {
            yield return AskScenePermission();

            // 1. Le scan déjà enregistré dans le casque
            if (!forceScan)
            {
                SetText("Recherche de la table…");
                yield return LoadScan();
                if (TryPlaceFromScan()) { Done(); yield break; }
            }

            // 2. Le scan du Quest, puis on relit la pièce
            SetText("Scan de la pièce : suis les consignes du casque et regarde bien la table.");
            yield return new WaitForSeconds(2f);
            var setup = OVRScene.RequestSpaceSetup();
            while (!setup.IsCompleted) yield return null;
            try { Debug.Log("[Plie ton avion] Scan du Quest terminé : " + setup.GetResult()); }
            catch (System.Exception e) { Debug.LogWarning("[Plie ton avion] Scan du Quest : " + e.Message); }
            yield return new WaitForSeconds(0.5f);
            yield return LoadScan();
            if (TryPlaceFromScan()) { Done(); yield break; }
        }

        // 3. Secours : le doigt posé sur la table
        yield return FingerCalibration();
        Done();
    }

    void Done()
    {
        SetText("Cadre posé sur la table ! Pose ta feuille dedans, puis appuie sur Lancer.");
        busy = false;
    }

    // ---------- Scan de la pièce ----------

    // Le casque demande l'autorisation « données spatiales » la première fois.
    IEnumerator AskScenePermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        const string perm = OVRPermissionsRequester.ScenePermission;
        if (Permission.HasUserAuthorizedPermission(perm)) yield break;
        SetText("Autorise l'accès aux données de la pièce (fenêtre du casque).");
        bool answered = false;
        var callbacks = new PermissionCallbacks();
        callbacks.PermissionGranted += _ => answered = true;
        callbacks.PermissionDenied += _ => answered = true;
        Permission.RequestUserPermission(perm, callbacks);
        // Unity a parfois déjà ouvert la fenêtre au lancement : notre demande n'a alors pas de réponse,
        // donc on regarde aussi directement si l'autorisation est donnée.
        // Le temps ne compte que quand la fenêtre est fermée (l'appli a de nouveau la main).
        float t = 0f;
        while (!answered && !Permission.HasUserAuthorizedPermission(perm) && t < 8f)
        {
            if (Application.isFocused) t += Time.unscaledDeltaTime;
            yield return null;
        }
        Debug.Log("[Plie ton avion] Permission scan : " + Permission.HasUserAuthorizedPermission(perm));
#else
        yield break;
#endif
    }

    IEnumerator LoadScan()
    {
        var load = MRUK.Instance.LoadSceneFromDevice(false);
        while (!load.IsCompleted) yield return null;
        Debug.Log("[Plie ton avion] Lecture du scan : " + (load.IsFaulted ? load.Exception.Message : load.Result.ToString()));
    }

    bool TryPlaceFromScan()
    {
        try { return FindTableAndPlace(); }
        catch (System.Exception e) { Debug.LogWarning("[Plie ton avion] Erreur pendant la recherche de table : " + e); return false; }
    }

    bool FindTableAndPlace()
    {
        var room = MRUK.Instance.GetCurrentRoom();
        var cam = Camera.main;
        if (room == null || cam == null) { Debug.Log("[Plie ton avion] Aucun scan de pièce"); return false; }
        Vector3 head = cam.transform.position;
        if (!room.IsPositionInRoom(head, false)) { Debug.Log("[Plie ton avion] Le scan est celui d'une autre pièce"); return false; }

        float floorY = room.FloorAnchors.Count > 0 ? room.FloorAnchors[0].transform.position.y : head.y - 1.6f;
        Vector3 fwd = cam.transform.forward; fwd.y = 0f; fwd.Normalize();
        var down = new Ray(head + fwd * lookAhead, Vector3.down);

        // a) une table reconnue par le scan, juste devant l'utilisateur
        if (room.Raycast(down, 3f, new LabelFilter(MRUKAnchor.SceneLabels.TABLE), out RaycastHit hit) && IsTableHeight(hit.point.y, floorY, head.y))
        {
            Debug.Log("[Plie ton avion] Cadre posé sur la table du scan (devant)");
            Place(hit.point);
            return true;
        }

        // b) la table reconnue la plus proche
        bool found = false;
        Vector3 best = Vector3.zero;
        float bestDist = maxTableDistance;
        foreach (var a in room.Anchors)
        {
            if (!a.HasAnyLabel(MRUKAnchor.SceneLabels.TABLE)) continue;
            float d = a.GetClosestSurfacePosition(head, out Vector3 edge);
            if (d > bestDist) continue;
            // un peu à l'intérieur de la table, à partir du bord le plus proche
            Vector3 center = a.transform.position;
            Vector3 inward = center - edge; inward.y = 0f;
            Vector3 p = edge + inward.normalized * Mathf.Min(edgeInset, inward.magnitude);
            p.y = Mathf.Max(edge.y, center.y);
            if (!IsTableHeight(p.y, floorY, head.y)) continue;
            best = p; bestDist = d; found = true;
        }
        if (found)
        {
            Debug.Log("[Plie ton avion] Cadre posé sur la table du scan (la plus proche)");
            Place(best);
            return true;
        }

        // c) le maillage de la pièce (les triangles) : la surface juste devant, à hauteur de table
        if (RaycastGlobalMesh(room, down, out Vector3 m) && IsTableHeight(m.y, floorY, head.y))
        {
            Debug.Log("[Plie ton avion] Cadre posé sur le maillage de la pièce");
            Place(m);
            return true;
        }
        Debug.Log("[Plie ton avion] Pas de table trouvée dans le scan");
        return false;
    }

    bool IsTableHeight(float y, float floorY, float headY) => y > floorY + minTableHeight && y < headY - 0.15f;

    bool RaycastGlobalMesh(MRUKRoom room, Ray ray, out Vector3 point)
    {
        point = Vector3.zero;
        var anchor = room.GlobalMeshAnchor;
        if (anchor == null || anchor.GlobalMesh == null) return false;
        if (meshCollider == null)
        {
            var go = new GameObject("Maillage de la pièce (collision)") { layer = 2 };   // 2 = Ignore Raycast
            meshCollider = go.AddComponent<MeshCollider>();
        }
        meshCollider.transform.SetPositionAndRotation(anchor.transform.position, anchor.transform.rotation);
        meshCollider.sharedMesh = anchor.GlobalMesh;
        Physics.SyncTransforms();
        if (!meshCollider.Raycast(ray, out RaycastHit hit, 3f)) return false;
        point = hit.point;
        return true;
    }

    // ---------- Secours : le doigt posé sur la table ----------

    IEnumerator FingerCalibration()
    {
        SetText("Pose le bout de ton index sur la table, au centre de ta feuille, et ne bouge plus.");
        Vector3 anchor = Vector3.zero;
        float stillSince = -1f;
        while (true)
        {
            if (manager != null && manager.IsTraining) yield break;   // la formation a commencé : on abandonne
            if (IndexTipOnTable(out Vector3 tip))
            {
                if (stillSince < 0f || Vector3.Distance(tip, anchor) > stillTolerance) { anchor = tip; stillSince = Time.time; }
                float left = holdTime - (Time.time - stillSince);
                if (left <= 0f)
                {
                    Debug.Log("[Plie ton avion] Cadre posé au doigt");
                    Place(anchor + Vector3.up * handHeightOffset);
                    yield break;
                }
                SetText($"Ne bouge plus… {Mathf.CeilToInt(left * 2f) / 2f:0.0} s");
            }
            else stillSince = -1f;
            yield return null;
        }
    }

    // Le bout d'index le plus bas, devant l'utilisateur et à hauteur de table.
    // On ne prend que les deux mains principales du rig, et seulement si le casque les voit vraiment à cet instant :
    // une main sortie du champ des caméras garde sa dernière position (immobile) et ne doit pas compter.
    bool IndexTipOnTable(out Vector3 tip)
    {
        tip = Vector3.zero;
        var cam = Camera.main;
        if (cam == null) return false;
        Transform head = cam.transform;
        bool found = false;
        foreach (var h in FindObjectsByType<Hand>(FindObjectsInactive.Exclude))
        {
            if (!h.name.StartsWith("ComprehensiveInteractors")) continue;
            if (!SeenByHeadset(h.Handedness) || !h.IsTrackedDataValid || !h.GetJointPose(HandJointId.HandIndexTip, out Pose p)) continue;
            float below = head.position.y - p.position.y;
            Vector3 dir = (p.position - head.position).normalized;
            if (below < 0.25f || below > 1.1f || Vector3.Dot(head.forward, dir) < 0.5f) continue;
            if (!found || p.position.y < tip.y) { tip = p.position; found = true; }
        }
        return found;
    }

    static bool SeenByHeadset(Handedness side)
    {
        var state = new OVRPlugin.HandState();
        var hand = side == Handedness.Left ? OVRPlugin.Hand.HandLeft : OVRPlugin.Hand.HandRight;
        return OVRPlugin.GetHandState(OVRPlugin.Step.Render, hand, ref state)
            && (state.Status & OVRPlugin.HandStatus.HandTracked) != 0
            && state.HandConfidence == OVRPlugin.TrackingConfidence.High;
    }

    // ---------- Pose du cadre et des panneaux ----------

    void Place(Vector3 point)
    {
        // le nez de l'avion part à l'opposé de l'utilisateur
        var cam = Camera.main;
        Vector3 forward = cam != null ? point - cam.transform.position : tableAnchor.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 1e-4f) forward = tableAnchor.forward;
        forward.Normalize();
        tableAnchor.rotation = Quaternion.LookRotation(forward, Vector3.up);
        tableAnchor.position = point;

        Vector3 right = Vector3.Cross(Vector3.up, forward);
        PlacePanel(transform.Find("FarPanel"), point, right, forward, farPanelOffset);
        PlacePanel(transform.Find("NearPanel"), point, right, forward, nearPanelOffset);
    }

    static void PlacePanel(Transform panel, Vector3 origin, Vector3 right, Vector3 forward, Vector3 o)
    {
        if (panel == null) return;
        panel.position = origin + right * o.x + Vector3.up * o.y + forward * o.z;
        panel.rotation = Quaternion.LookRotation(forward, Vector3.up); // FaceUser l'ajuste ensuite
    }

    void SetText(string t)
    {
        if (manager != null && manager.IsTraining) return;   // ne pas écraser la consigne d'une étape
        if (instruction != null) instruction.text = t;
    }
}
