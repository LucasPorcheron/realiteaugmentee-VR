using System;
using System.Collections;
using System.Linq;
using Oculus.Interaction;
using UnityEditor;
using UnityEngine;

// Outil de vérification sans casque (en mode Play) : un vrai RayInteractor du SDK avec un faux pincement vise
// le coin du panneau proche (redimensionner), puis sa poignée (déplacer). Résultats dans la console « [Test rayon] ».
public static class RayTestMenu
{
    class FakePinch : ISelector
    {
        public event Action WhenSelected = delegate { };
        public event Action WhenUnselected = delegate { };
        public void Press() => WhenSelected();
        public void Release() => WhenUnselected();
    }

    [MenuItem("Plie ton avion/Vérif/Tester le rayon (en Play)")]
    static void Run()
    {
        Application.runInBackground = true;   // le jeu continue même si Unity n'est pas au premier plan
        GameObject.Find("PlieTonAvion").GetComponent<StepManager>().StartCoroutine(Test());
    }

    static void Log(string s) => Debug.Log("[Test rayon] " + s);
    static string V(Vector3 v) => $"({v.x:0.00}, {v.y:0.00}, {v.z:0.00})";

    static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

    static IEnumerator Test()
    {
        var near = GameObject.Find("PlieTonAvion/NearPanel").transform;
        var corner = near.Find("ResizeCorner");
        var handle = near.Cast<Transform>().First(t => t.name.StartsWith("Handle"));

        // faux rayon : RayInteractor du SDK, origine = une « main » placée à 1 m devant le panneau
        var origin = new GameObject("FakeRayOrigin").transform;
        var pinch = new FakePinch();
        var go = new GameObject("FakeRay");
        go.SetActive(false);
        var ray = go.AddComponent<RayInteractor>();
        ray.InjectAllRayInteractor(pinch, origin);
        go.SetActive(true);

        Vector3 hand = near.position - near.forward * 1f + Vector3.up * 0.1f;
        void Aim(Vector3 target) { origin.position = hand; origin.rotation = Quaternion.LookRotation(target - hand); }

        // ---------- 1) redimensionner avec le coin ----------
        yield return new WaitForSeconds(1.5f);   // le panneau a fini de se placer devant la tête
        hand = near.position - near.forward * 1f + Vector3.up * 0.1f;
        float s0 = near.localScale.x;
        Vector3 center = near.position, c0 = corner.position, rest = corner.localPosition;
        Aim(c0);
        yield return Frames(3);
        Log($"survol : {(ray.HasInteractable ? ray.Interactable.transform.parent.name + "/" + ray.Interactable.name : "rien")}");
        pinch.Press();
        string sizes = "";
        for (int f = 0; f < 5; f++) { yield return null; sizes += $" {near.localScale.x / s0:0.00}"; }
        Log($"pincé : {(ray.HasSelectedInteractable ? ray.SelectedInteractable.transform.parent.name : "rien")}, taille sur 5 images :{sizes} (doit rester 1,00)");
        Aim(center + (c0 - center) * 1.5f);
        yield return Frames(3);
        Log($"vise 1,5 x plus loin : taille {near.localScale.x / s0:0.00} x (attendu ~1,5)");
        Aim(center + (c0 - center) * 0.8f);
        yield return Frames(3);
        float before = near.localScale.x / s0;
        Log($"vise 0,8 x : taille {before:0.00} x (attendu ~0,8)");
        origin.rotation = Quaternion.AngleAxis(5f, Vector3.up) * origin.rotation;   // le rayon glisse de 5° hors du coin
        yield return Frames(3);
        Log($"rayon glisse de 5° : taille {before:0.00} -> {near.localScale.x / s0:0.00} x (petit changement, pas de saut à 2,00 ou 0,50)");
        origin.rotation = Quaternion.LookRotation(near.right);   // rayon tourné de 90° : reste dans les limites
        yield return Frames(3);
        Log($"rayon tourné de 90° : taille {near.localScale.x / s0:0.00} x (max 2,00)");
        Log($"coin toujours collé au panneau : {(Vector3.Distance(corner.localPosition, rest) < 1e-4f ? "oui" : "NON " + V(corner.localPosition))}");
        pinch.Release();
        yield return Frames(3);
        float after = near.localScale.x / s0;
        Log($"relâché : taille {after:0.00} x, coin encore saisi ? {(ray.HasSelectedInteractable ? "OUI (bug)" : "non")}");
        Aim(corner.position);   // 2e pincement sur le coin : la taille ne doit pas bouger
        yield return Frames(3);
        pinch.Press();
        yield return Frames(4);
        Log($"2e pincement : taille {after:0.00} -> {near.localScale.x / s0:0.00} x (doit rester pareille)");
        Aim(center + (corner.position - center) * 0.6f);   // on la ramène vers ~1 pour la suite
        yield return Frames(3);
        pinch.Release();
        yield return Frames(3);
        Log($"taille avant le test de déplacement : {near.localScale.x / s0:0.00} x");

        // ---------- 2) déplacer avec la poignée ----------
        Vector3 p0 = near.position;
        Aim(handle.position);
        yield return Frames(3);
        Log($"survol : {(ray.HasInteractable ? ray.Interactable.transform.parent.name + "/" + ray.Interactable.name : "rien")}");
        pinch.Press();
        yield return Frames(3);
        Log($"pincé : {(ray.HasSelectedInteractable ? ray.SelectedInteractable.transform.parent.name : "rien")}, déplacement {Vector3.Distance(near.position, p0) * 100f:0.0} cm (doit être ~0)");
        p0 = near.position;
        Vector3 side = Vector3.Cross(Vector3.up, (near.position - hand).normalized);
        origin.position += side * 0.10f;   // la main se décale de 10 cm
        yield return Frames(3);
        Log($"main décalée de 10 cm : panneau décalé de {Vector3.Distance(near.position, p0) * 100f:0.0} cm (attendu 10)");
        origin.rotation = Quaternion.AngleAxis(25f, Vector3.up) * origin.rotation;   // le rayon quitte la poignée d'un coup
        yield return Frames(3);
        float dist = Vector3.Distance(near.position, origin.position);
        Log($"rayon tourné de 25° (hors poignée) : panneau à {dist:0.00} m de la main (attendu ~1), position {V(near.position)} (pas (0,0,0))");
        pinch.Release();
        yield return Frames(3);

        UnityEngine.Object.Destroy(go);
        UnityEngine.Object.Destroy(origin.gameObject);
        Log("fin du test");
    }
}
