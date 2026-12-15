# Guide pas-à-pas Unity : Plie ton avion (Meta Quest 3S)

Ce guide sert pour la journée de dev. On le suit dans l'ordre, sans sauter le **jalon 1** (une scène vide en
passthrough qui tourne sur le casque) : c'est lui qui évite les mauvaises surprises en fin de projet.

> **La bonne nouvelle : pas besoin de Blender.** La feuille animée est **calculée par le code** (`PaperFolder.cs`),
> avec exactement le même pliage que la maquette 3D web (vérifié point par point). Les 5 plis, la ligne de pli
> en pointillés, la partie qui bouge en bleu et l'avion qui se met debout à la fin sont déjà faits.
> Blender reste un plan B seulement si vous voulez un modèle plus joli.

---

## 0. Ce qu'il y a dans le kit

```
plie-ton-avion/
├── CLAUDE.md                     contexte du projet pour Claude Code
├── docs/PROJET.md                dossier projet (concept, étapes, choix)
├── docs/GUIDE-UNITY.md           ce guide
├── docs/IDEES-BONUS-QCM-SOUTENANCE.md
├── maquette/index.html           maquette web de référence
└── unity/Assets/PlieTonAvion/    à copier tel quel dans le dossier Assets du projet Unity
    ├── Scripts/
    │   ├── FoldingData.cs        textes des 5 étapes + définition des plis (c'est ici qu'on modifie un texte)
    │   ├── FoldSimulation.cs     calcul du pliage (repris de la maquette 3D)
    │   ├── PaperFolder.cs        la feuille virtuelle animée (le « modèle » à côté du cadre)
    │   ├── GuideFrame.cs         le cadre A4 en pointillés + traits de pli + flèche + silhouette
    │   ├── DashedLine.cs         petit outil pour dessiner des pointillés
    │   ├── StepManager.cs        le déroulé : Lancer, Suivant, Précédent, Début, Fin, Recommencer, chrono, sons
    │   ├── FaceUser.cs           garde un panneau tourné vers l'utilisateur
    │   ├── PlaceInFrontOfUser.cs place un objet devant l'utilisateur au lancement
    │   ├── KeepFlat.cs           garde le cadre bien à plat quand on le déplace
    │   └── ControllerShortcuts.cs  A = Suivant, B = Précédent, X = Lancer (+ clavier dans l'éditeur)
    ├── Editor/PlieTonAvionSceneBuilder.cs   menu « Plie ton avion > Créer la scène »
    └── Audio/clic.wav, succes.wav
```

Répartition des rôles dans le code :

| Script | Ce qu'il fait | Qui l'appelle |
| --- | --- | --- |
| `StepManager` | phases menu / étapes / fin, chrono, liste cochée, sons, temps par étape | les boutons des panneaux |
| `PaperFolder` | anime le pli de l'étape en boucle, puis l'avion fini | `StepManager` |
| `GuideFrame` | dessine le cadre et, pour l'étape, les traits de pli (bleu), la flèche (orange), la silhouette | `StepManager` |
| `FoldingData` | tous les textes et la géométrie | lu par les autres |

---

## 1. Avant de commencer (15 min, à faire en premier)

- [ ] **Unity 6** avec le module **Android Build Support** (et ses cases **OpenJDK** et **Android SDK & NDK Tools**).
      Vérifier dans Unity Hub > Installs > roue dentée > Add modules.
      Le Meta XR SDK récent (v203) demande **au moins Unity 6000.0.66f2** : votre Unity 6.x récent convient.
- [ ] **Casque Quest 3S en mode développeur** (déjà fait par le formateur), chargé à fond.
- [ ] **Câble USB-C qui transporte les données** (pas un simple câble de charge).
- [ ] Brancher le casque au Mac, mettre le casque, **accepter « Autoriser le débogage USB »** (cocher « Toujours autoriser »).
- [ ] Optionnel mais pratique : **Meta Quest Developer Hub** (existe sur Mac, puces M incluses) pour voir le casque,
      installer des APK et filmer l'écran du casque (utile pour la soutenance).
- [ ] Une **feuille A4**, une **table dégagée et bien éclairée** (le suivi des mains aime la lumière).

**Important sur Mac :** Quest Link (jouer dans l'éditeur directement dans le casque) n'existe pas sur Mac.
On teste donc de 3 façons :
1. **Dans l'éditeur, sans casque**, avec le clavier (L = Lancer, Espace = Suivant, P = Précédent, R = Recommencer)
   pour vérifier la logique et les textes.
2. **Build And Run** sur le casque (2 à 4 min par build) pour tout ce qui touche aux mains, au passthrough, au placement.
3. Optionnel : **Meta XR Simulator** (version Mac ARM disponible) pour simuler les mains au clavier/souris.

---

## 2. Créer le projet (30 à 45 min)

### Option A (la plus rapide) : avec Meta Quest Developer Hub
MQDH > **XR Projects** > **Create project** > choisir votre version d'Unity, **XR Plugin = OpenXR**, **SDKs = All**.
Le projet s'ouvre avec le Meta XR All-in-One SDK déjà installé. Passer directement au point 2.4.

### Option B : à la main dans Unity Hub
1. Unity Hub > **New project** > modèle **Universal 3D** (URP). Nom : `PlieTonAvion`.
2. **File > Build Profiles** > **Meta Quest** > **Switch Platform** (ou **Enable Platform**).
   Ce profil règle tout seul : Vulkan, Android 10 minimum (API 29), cible API 32, IL2CPP, ARM64, rendu stéréo « Instancing ».
   Il installe aussi le plugin OpenXR.
3. **Window > Package Management > Package Manager** (ou l'Asset Store) : installer **Meta XR All-in-One SDK**.
   Accepter les redémarrages de l'éditeur.

### 2.4 Réglages communs (les deux options)
1. **Edit > Project Settings > XR Plug-in Management** : onglet Android, cocher **OpenXR**.
   Puis **OpenXR** > **OpenXR Feature Groups** : cocher **Meta XR** (Android, et Standalone si demandé).
   L'ancien plugin « Oculus » est déprécié : on reste sur **OpenXR**.
2. **Meta > Tools > Project Setup Tool** (selon la version : *Window > Meta > Tools > Project Setup Tool*) :
   onglet Android, **Fix All**, puis **Apply All** sur les recommandations. Recommencer jusqu'à ce qu'il n'y ait plus d'erreur rouge.
3. **Window > TextMeshPro > Import TMP Essential Resources** (indispensable, sinon les textes sont invisibles).
4. **Project Settings > Quality** : Anti Aliasing **4x** (URP ne le règle pas tout seul, les bords seront plus nets).

---

## 3. Jalon 1 : une scène passthrough sur le casque (45 min)

1. Nouvelle scène `PlieTonAvion` (File > New Scene > Basic), l'enregistrer dans `Assets/Scenes`.
2. **Supprimer la Main Camera** de la Hierarchy (le Camera Rig apporte la sienne).
3. Ouvrir **Meta > Tools > Building Blocks** et ajouter (glisser dans la scène ou cliquer sur la carte) :
   - **Camera Rig**
   - **Passthrough**
   - **Interactions Rig** (mains + manettes de l'Interaction SDK ; il ajoute le suivi des mains)
4. Sur l'objet **OVRCameraRig** > composant **OVRManager** (section Quest Features) vérifier :
   *Hand Tracking Support* = **Controllers And Hands**, *Passthrough Support* = **Required** ou **Supported**,
   et **Insight Passthrough > Enable Passthrough** coché.
5. **File > Build Profiles** > ajouter la scène (**Add Open Scenes**) > **Build And Run**. Enregistrer l'APK dans un dossier `Builds/`.

**Résultat attendu :** dans le casque on voit la pièce en vrai (passthrough) et ses mains virtuelles.
Si c'est le cas, faire un commit Git tout de suite.

---

## 4. Importer le kit et créer la scène en un clic (15 min)

1. Dans le Finder, copier le dossier `unity/Assets/PlieTonAvion` dans le dossier `Assets` du projet Unity.
   Attendre la compilation (pas d'erreur rouge dans la Console).
2. Menu **Plie ton avion > Créer la scène (cadre, modèle, panneaux)**.
   Il crée sous un objet `PlieTonAvion` :
   ```
   PlieTonAvion            (StepManager, AudioSource, ControllerShortcuts)
   ├── TableAnchor         (KeepFlat, Rigidbody, PlaceInFrontOfUser)
   │   ├── Handle          cube orange : la poignée pour déplacer le cadre
   │   ├── GuideFrame      le cadre A4 en pointillés
   │   └── PaperModel      la feuille animée, 30 cm à droite du cadre
   ├── FarPanel            (Rigidbody, FaceUser, PlaceInFrontOfUser) panneau du fond à 1,1 m
   │   ├── Canvas          titre, consigne, astuce, liste des étapes avec coches
   │   └── Handle          barre orange au-dessus : la poignée
   └── NearPanel           panneau à portée de main (45 cm, à gauche, incliné)
       ├── Canvas          StartGroup (Lancer) / StepsGroup (chrono, Précédent, Suivant, Début, Fin) / EndGroup (Recommencer)
       └── Handle
   ```
   Tous les boutons sont déjà branchés sur le `StepManager`, les sons aussi.
3. Appuyer sur **Play**, cliquer dans la vue Game puis tester au clavier : **L** (Lancer), **Espace** (Suivant),
   **P** (Précédent), **R** (Recommencer). On doit voir la feuille se plier étape par étape et la liste se cocher.

Réglages utiles (dans l'Inspector, sans toucher au code) :
- `PlaceInFrontOfUser` sur chaque objet : distance devant, décalage à droite/gauche, hauteur par rapport aux yeux.
- `PaperFolder` : durée d'un pli (`foldDuration`), pause entre deux boucles (`holdDuration`).
- `FaceUser` > `tilt` : inclinaison du panneau proche (25° par défaut).
- Textes des étapes : `Scripts/FoldingData.cs`.

---

## 5. Rendre les panneaux cliquables au doigt et au rayon (20 min)

Pour **chaque** Canvas (celui du FarPanel et celui du NearPanel) :
1. Clic droit sur le **Canvas** dans la Hierarchy > **Interaction SDK** > **Add Poke Interaction to Canvas**
   (quick action « Poke Canvas »). Si l'assistant signale un `PointableCanvasModule` manquant : **Fix**. Puis **Create**.
2. Même chose avec **Add Ray Interaction to Canvas** (quick action « Ray Canvas ») : permet de viser avec la manette
   ou le rayon de la main, pratique pour le panneau du fond qui est loin.

Le panneau du fond n'a pas de bouton, mais le rendre « pointable » ne coûte rien et aide pour la suite.

---

## 6. Déplacer et redimensionner avec les mains (30 à 45 min)

Les objets à saisir sont **FarPanel**, **NearPanel** et **TableAnchor** (les racines, pas les Canvas).
Ils ont déjà un **Rigidbody** (cinématique) et une **poignée** (cube orange avec un collider) : on saisit la poignée,
tout le panneau suit.

Pour chacun des trois :
1. Clic droit sur l'objet racine > **Interaction SDK** > **Add Grab Interaction** (quick action « Grab »).
   Interacteurs : **Hands** et **Controllers**. Types de saisie : **Pinch** et **Palm**.
   **Auto Generate Collider : décoché** (la poignée a déjà son collider). **Create**.
   Si un grand collider a quand même été créé autour du panneau entier, le supprimer : seule la poignée doit être saisissable.
2. Sur le composant **Grabbable** qui a été ajouté :
   - **Max Grab Points** = **2** (pour saisir à deux mains) ;
   - déplier *Pointable Element* et **décocher « Transfer On Second Selection »** ;
   - ajouter un composant **Grab Free Transformer** et le glisser dans **One Grab Transformer** et **Two Grab Transformer**.
3. Taille, sur le **Grab Free Transformer** > *Scale Constraints* :
   - **FarPanel et NearPanel** : cocher *Constrain* sur X, Y, Z avec **Min 0.5** et **Max 2** → à deux mains on agrandit / rétrécit.
   - **TableAnchor** : laisser la taille bloquée (réglage par défaut). Le script `KeepFlat` garde en plus le cadre à plat.
4. Optionnel pour le panneau du fond (hors de portée) : clic droit > Interaction SDK > **Add Distance Grab Interaction**
   pour l'attraper de loin.

Sécurité déjà prévue : la poignée du cadre est **cachée pendant la formation** (`StepManager > Hide During Training`),
pour ne pas déplacer le cadre par erreur quand on manipule la feuille. Elle revient au menu.

> Les noms exacts des menus Interaction SDK changent un peu selon la version du SDK. S'il manque une entrée,
> chercher le même mot dans le menu clic droit > Interaction SDK (« Poke Canvas », « Ray Canvas », « Grab »).

---

## 7. Build complet et test à deux (30 min)

1. **Build And Run**.
2. Dans le casque : pincer la poignée orange du cadre et poser le cadre **à plat sur la table**, puis poser la vraie feuille
   dedans, le haut de la feuille vers la petite flèche blanche (le nez de l'avion part vers l'avant).
3. Appuyer sur **Lancer** au doigt, faire les 5 plis, regarder l'écran de fin (temps total + temps par étape).
4. Chronométrer : l'expérience doit durer **2 à 3 minutes**.

Si les mains sont occupées par la feuille et que le suivi des mains décroche : **A = Suivant, B = Précédent** sur la manette
droite (`ControllerShortcuts`). C'est aussi une bonne sécurité pour la démo devant le jury.

---

## 8. Si ça bloque

| Problème | Que faire |
| --- | --- |
| Erreurs rouges dans la Console après l'import du kit | Vérifier que le Meta XR SDK est bien installé (`ControllerShortcuts` utilise `OVRInput`). En dernier recours, supprimer `ControllerShortcuts.cs` : le reste marche sans. |
| Le menu « Plie ton avion » n'apparaît pas | Il y a une erreur de compilation quelque part : la corriger d'abord. Le menu est dans `Editor/`. |
| Les textes sont invisibles | Window > TextMeshPro > Import TMP Essential Resources, puis relancer « Créer la scène ». |
| Fond noir au lieu de la pièce | OVRManager : *Passthrough Support* et *Enable Passthrough* ; relancer le Project Setup Tool ; vérifier que le building block Passthrough est dans la scène. |
| Pas de mains | OVRManager > *Hand Tracking Support* = Controllers And Hands ; poser les manettes ; activer le suivi des mains dans les réglages du casque. |
| Le casque n'apparaît pas pour Build And Run | Câble données, accepter le débogage USB dans le casque, débrancher / rebrancher. MQDH aide à voir si le casque est reconnu. |
| Les boutons ne réagissent pas au doigt | Refaire « Add Poke Interaction to Canvas » sur le bon Canvas ; vérifier qu'il y a un EventSystem avec `PointableCanvasModule`. |
| Le panneau tourne dans tous les sens quand on le déplace | Normal pendant la saisie, `FaceUser` le remet face à vous en le lâchant. Mettre `smooth = 0` pour un effet immédiat. |
| Les panneaux ou le cadre n'apparaissent pas devant soi | Vérifier que la caméra `CenterEyeAnchor` (dans OVRCameraRig) a le tag **MainCamera** : `PlaceInFrontOfUser` et `FaceUser` s'en servent. |
| Le texte est flou | Rapprocher le panneau ou l'agrandir à deux mains ; Anti Aliasing 4x ; garder des tailles de police ≥ 24. |
| Le build est long | Normal la première fois (IL2CPP). Les suivants sont plus rapides. Tester un maximum dans l'éditeur au clavier. |

---

## 9. Planning conseillé (1,5 jour à deux)

| Quand | Lucas | Théo |
| --- | --- | --- |
| Jour 1, matin (3 h) | Points 1 à 3 : projet, réglages, **jalon 1 sur le casque** | Prépare la soutenance (plan, captures de la maquette web), teste le pliage à la main et chronomètre les 5 étapes |
| Jour 1, après-midi (3 h) | Point 4 et 5 : kit, scène, poke ; build | Point 6 : grab sur les 3 objets ; relit les textes de `FoldingData.cs` |
| Jour 2, matin (3 h) | Test complet à deux, réglages des positions, corrections | Vidéo de démo (MQDH ou enregistrement du casque), captures pour les slides |
| Marge | Bonus seulement si tout marche (voir `IDEES-BONUS-QCM-SOUTENANCE.md`) | Finalise les slides |

Règle d'or : **un commit Git à chaque jalon qui marche** (jalon 1, scène créée, poke OK, grab OK, test complet OK).

---

## 10. Pour Git

Copier le fichier `.gitignore` fourni à la racine du dépôt (il ignore `Library/`, `Temp/`, `Builds/`, etc.).
Ne jamais versionner `Library/` : Unity la recrée.

---

## Sources (vérifiées le 15 décembre 2026)
- Meta, réglage d'un projet Unity (OpenXR, Project Setup Tool, plugin Oculus déprécié) : https://developers.meta.com/horizon/documentation/unity/unity-project-setup/
- Meta, liste des Building Blocks : https://developers.meta.com/horizon/documentation/unity/unity-building-blocks-overview/
- Meta, Meta XR Core SDK v203 (Unity minimum 6000.0.66f2) : https://developers.meta.com/vr/downloads/package/meta-xr-core-sdk/203.0/
- Meta, quick actions Interaction SDK : https://developers.meta.com/horizon/documentation/unity/unity-isdk-quick-actions/
- Meta, UI au doigt (Poke Canvas) : https://developers.meta.com/vr/documentation/unity/unity-isdk-create-pokeable-ui
- Meta, saisie à deux mains et `GrabFreeTransformer` (One/TwoGrabFreeTransformer dépréciés) : https://developers.meta.com/horizon/documentation/unity/unity-isdk-two-handed-grab-interaction/
- Meta, quick action Grab : https://developers.meta.com/horizon/documentation/unity/unity-isdk-grab-quick-action
- Unity, profil de build Meta Quest et ses réglages : https://docs.unity.com/en-us/engine/6000.7/manual/xr/configuring-project-for/meta-quest-develop/build-profile-settings
- Meta, outils sur Mac (MQDH, XR Simulator) : https://developers.meta.com/horizon/blog/mac-support-unity-meta-quest-horizon-developer/
