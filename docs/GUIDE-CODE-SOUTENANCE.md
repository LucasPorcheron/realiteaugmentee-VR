# Guide du code – Plie ton avion (pour la soutenance)

À lire à deux (Lucas et Théo) avant la soutenance. Les scripts sont dans
`~/UnityProjects/PlieTonAvion/Assets/PlieTonAvion/Scripts` (branche GitHub `projet-unity`).

## 1. Le principe en 30 secondes

- Une seule scène Unity, en **réalité mixte** (passthrough : on voit la vraie pièce à travers le casque).
- Un **cadre A4 en pointillés** se pose sur la vraie table. L'utilisateur y met sa vraie feuille.
- À côté, une **feuille virtuelle** rejoue en boucle le pli de l'étape (le « modèle »).
- Deux panneaux : un **au fond** (consignes, liste des étapes) et un **à portée de main** (boutons, chrono).
- Le script `StepManager` est le chef d'orchestre : il dit à tout le monde quoi afficher.

## 2. Quel script fait quoi

| Script | Rôle (en une phrase) |
| --- | --- |
| `StepManager` | Le déroulé : menu → 5 étapes → fin. Chrono, liste cochée, sons, temps par étape. Les boutons appellent ses méthodes `StartTraining`, `Next`, `Previous`, `First`, `FinishTraining`, `Restart`. |
| `FoldingData` | Toutes les données : textes des étapes, astuces, et la définition des plis (lignes de pli, sens, angle). Pour changer un texte, c'est ici. |
| `FoldSimulation` | Le calcul du pliage, sans affichage : chaque pli coupe la feuille en morceaux (« facettes ») et on calcule où va chaque morceau quand on tourne autour du trait de pli. Repris de la maquette web 3D. |
| `PaperFolder` | Affiche la feuille virtuelle animée à partir du calcul : fabrique les maillages (meshes) par le code, anime le pli en boucle, colore en bleu ce qui bouge, à la fin l'avion se lève et tourne. |
| `GuideFrame` | Le cadre A4 sur la table : contour, coins en L, traits de pli bleus, flèche orange du sens du pli, silhouette attendue. |
| `DashedLine` | Petit outil qui dessine des pointillés et des flèches avec de fines boîtes 3D. |
| `TableCalibrator` | Pose le cadre sur la vraie table : lit le scan de la pièce du Quest (MR Utility Kit), sinon lance le scan, sinon on pose le doigt sur la table 1,5 s. Range ensuite les panneaux autour. |
| `PlaceInFrontOfUser` | Place un objet devant l'utilisateur au lancement (ex. panneau proche à 45 cm). |
| `FaceUser` | Garde un panneau tourné vers l'utilisateur (seulement autour de l'axe vertical). |
| `KeepFlat` | Garde le cadre bien à plat quand on le déplace (il ne peut tourner qu'autour de l'axe vertical). |
| `CornerResize` | Le coin orange pour agrandir / réduire un panneau, à la main ou au rayon de loin. Taille entre 0,5× et 2×. |
| `PanelLock` | Le bouton « Verrouiller l'affichage » : cache les poignées et coupe les saisies des 2 panneaux et du cadre. |
| `ControllerShortcuts` | Secours : boutons A / B / X des manettes, et clavier dans l'éditeur Unity (Espace, P, L, R). |

Les scripts du dossier `Editor/` ne vont **pas** dans le casque : ce sont des outils qui ont construit
la scène (menu « Plie ton avion > Créer la scène ») et des vérifications (menu « Plie ton avion > Vérif »).

## 3. Le parcours, côté code

1. **Lancement** : `TableCalibrator` pose le cadre sur la table. `StepManager.ShowMenu()` affiche « Formation pliage » et le bouton Lancer.
2. **Lancer** → `StartTraining()` : chrono à zéro, poignée du cadre cachée, `GoToStep(0)`.
3. **Chaque étape** → `GoToStep(i)` met à jour : textes du panneau du fond, compteur « Étape 2 sur 5 »,
   barre de progression, liste (cochée / surlignée), `PaperFolder.ShowStep(i)` (animation)
   et `GuideFrame.ShowStep(i)` (traits sur le cadre). Un son « clic » à chaque bouton.
4. **Fin** → `FinishTraining()` : son de réussite, toutes les cases cochées, temps total, temps de chaque étape
   et étape la plus longue, l'avion terminé s'anime.
5. **Recommencer** → `Restart()` revient au menu.

## 4. Choix techniques (et pourquoi)

- **Animations calculées par le code, pas Blender** : un seul fichier de données décrit les plis, et le code
  fait l'animation. Plus rapide à faire en 1,5 jour, et on peut changer un pli sans refaire d'animation.
- **Cadre posé une fois, pas de suivi de la feuille** : le Quest 3S n'a ni suivi d'image tout prêt ni
  capteur de profondeur. Suivre une feuille blanche qui se plie serait très peu fiable.
- **OpenXR + Meta XR SDK** : OpenXR est le standard actuel (l'ancien plugin Oculus est déprécié).
- **Interaction SDK** : boutons « poke » au doigt, saisie à la main (`HandGrabInteractable`) et au rayon de loin
  (`RayInteractable`), déplacement avec `GrabFreeTransformer`.
- **MR Utility Kit (MRUK)** : lit le scan de la pièce pour trouver la table (étiquette TABLE ou maillage de la pièce).
- **Un seul `StepManager` simple** au lieu d'une architecture compliquée : la consigne demande une
  expérience de 2-3 minutes, une scène, 2 interactions minimum.

## 5. Optimisations faites (le 16 déc.)

- Le chrono ne réécrit son texte qu'**une fois par seconde** au lieu de chaque image (72 fois par seconde au casque).
- La feuille animée ne crée plus de liste ni ne relit les matériaux à chaque image (moins de travail pour le
  « ramasse-miettes » de C#, donc moins de petits à-coups).
- Déjà en place : un seul matériau par couleur pour tous les pointillés, ombres coupées sur les objets fins,
  pointillés et cadre dessinés une seule fois (pas à chaque image).

## 6. Questions probables du jury (et réponses)

**Pourquoi la feuille virtuelle n'est pas posée sur la vraie feuille ?**
Le casque ne voit pas précisément une feuille blanche, et elle bouge quand on plie. On montre donc les traits
sur un cadre fixe, et le geste complet sur un modèle à côté. C'est plus fiable.

**Comment le cadre trouve la table ?**
Avec le scan de la pièce du Quest (MR Utility Kit). On lance un rayon vers le bas devant l'utilisateur et on
garde une surface à hauteur de table. Sinon on lance le scan, et en dernier secours on pose le doigt sur la table.

**Comment sont faites les animations de pliage ?**
Par le code. Chaque pli est une rotation autour d'une ligne. On découpe la feuille en morceaux, et pour chaque
morceau on enchaîne les rotations des plis qui le font bouger (matrices de transformation). Les maillages sont
recalculés à chaque image.

**Pourquoi Unity et le Meta XR SDK ?**
C'est l'outil standard pour le Quest. Le SDK donne le passthrough, les mains, les boutons au doigt et la saisie
d'objets sans tout recoder.

**Comment on interagit sans manette ?**
Avec les mains : on appuie sur les boutons du bout du doigt (poke), on pince la poignée orange pour déplacer un
panneau, le coin orange pour le redimensionner. De loin, avec le rayon de la main. Les manettes marchent aussi (A, B, X).

**À quoi sert le bouton « Verrouiller l'affichage » ?**
Quand on plie la feuille, les mains passent près des panneaux et du cadre. Verrouiller évite de les attraper
par erreur. Les boutons restent utilisables.

**Quelles sont les limites ?**
Pas de vérification automatique que le pli est bien fait (le casque ne voit pas assez bien la feuille).
Aux étapes 4 et 5 la feuille est soulevée, les traits du cadre deviennent indicatifs, le modèle reste la référence.
Le suivi des mains peut perdre une main qui tient la feuille : d'où les raccourcis manette en secours.

**Comment ça s'applique à l'industrie ?**
Même principe pour n'importe quel geste technique répétitif : montage, contrôle, emballage. Consignes pas à pas
au poste de travail, modèle animé, temps par étape pour suivre la progression du salarié.

**Qu'est-ce que vous amélioreriez ?**
Détecter la feuille (QR code avec la caméra du casque), valider l'étape automatiquement, enregistrer les temps
de chaque salarié, ajouter d'autres gestes à partir du même `FoldingData`.

**Comment vous avez testé sans casque branché au Mac ?**
Dans l'éditeur Unity au clavier (raccourcis), avec des outils de vérification (photos des panneaux, faux rayon
de la main simulé, test du bouton verrouiller), puis Build And Run sur le Quest.
