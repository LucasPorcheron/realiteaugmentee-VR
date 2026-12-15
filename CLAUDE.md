# CLAUDE.md – Plie ton avion (projet RA Industrialisation, Meta Quest 3S)

Ce fichier donne le contexte à Claude Code. Le détail complet est dans `docs/PROJET.md`.

## Le projet en une phrase
Application de **réalité mixte (passthrough) sur Meta Quest 3S** qui apprend à un salarié en formation
à réaliser un geste technique pas à pas : **plier un avion en papier** avec une vraie feuille A4,
guidé par une feuille virtuelle animée posée sur la vraie feuille.

## Contexte
- Projet d'école : M2, module Réalité Augmentée / VR, Campus La Salle Bourges. Binôme : Théo et Lucas.
- Thème / client imposé : **Industrialisation** (répétition de tâches, gestes techniques, formation).
- Temps de réalisation : **1 journée et demie**. Toujours privilégier la solution la plus simple qui marche.
- **Uniquement la version Quest.** Pas de version téléphone, pas d'Android mobile, pas d'iPhone.
- Les échanges et le texte de l'appli sont **en français**.

## Livrables du module
| Livrable | Contenu | Remarque |
| --- | --- | --- |
| L1 | Fiche concept | Faite (14 déc.), `Fiche Concept.pdf` |
| L2 | Prototype Quest | **Le cœur de ce dépôt** : l'appli Unity sur Meta Quest 3S |
| L3 | QCM | Individuel, rien à coder |
| L4 | Projet smartphone | À clarifier avec l'intervenante : le binôme a choisi « Quest uniquement » ; ne pas coder de version téléphone sans demande explicite |
| L6 | Support de soutenance | Slides de présentation à la fin (pas de L5 dans la liste reçue) |

## Contraintes de la consigne
- Une seule scène Unity.
- Expérience de 2 à 3 minutes.
- Au moins 2 interactions (ici : bouton Lancer, bouton Suivant, et Recommencer à la fin).

## Stack
- Unity 6 LTS + module Android Build Support (le Quest tourne sous Android).
- Meta XR SDK (paquet « Meta XR All-in-One SDK ») : Camera Rig, Passthrough, Interaction SDK
  (boutons « poke » au doigt et rayon des manettes), MR Utility Kit (MRUK) pour la table.
- Animations du pliage : **calculées par le code** (`PaperFolder.cs` + `FoldSimulation.cs`, portage C# de la maquette 3D,
  vérifié identique). Plus besoin de Blender. Plan B seulement : modèle Blender → FBX.
- C# pour la logique (un `StepManager` simple, pas d'architecture compliquée).
- Dépôt : https://github.com/LucasPorcheron/realiteaugmentee-VR (privé). Docs + kit sur la branche par défaut ;
  **projet Unity complet sur la branche `projet-unity`** (sur le Mac : `~/UnityProjects/PlieTonAvion`, déjà relié à cette branche).

## Sur la table : cadre + modèle (choix du 14 déc.)
- **Au centre, un cadre A4 en pointillés** (coins marqués) : l'utilisateur y pose sa **vraie feuille**. Pour l'étape en cours,
  le cadre affiche seulement les **traits de pli en bleu (pointillés)** et une **flèche orange** du sens du pli,
  plus la silhouette attendue de la feuille en pointillés fins.
- **Sur le côté, la feuille virtuelle animée** sert de **modèle** : elle rejoue le pli de l'étape en boucle.
- Pas de détection de la feuille : le cadre est **posé une fois à la main** sur la table (saisir / pincer pour le placer),
  puis l'utilisateur aligne sa feuille dedans. C'est plus simple et plus fiable que de suivre la vraie feuille.
- Limite connue : après les étapes 4 et 5 la feuille pliée bouge (on la soulève, on la retourne), les traits du cadre
  sont alors indicatifs ; le modèle sur le côté reste la référence.

## Interface : deux panneaux flottants
- **Panneau du fond** (plus loin, au-dessus / derrière la table) : titre, liste de toutes les étapes avec cases à cocher,
  consigne de l'étape en cours. Lecture seulement.
- **Panneau à portée de main** (proche, environ 40 à 50 cm, à hauteur de main) : chrono, progression, boutons
  **Lancer**, **Précédent**, **Suivant**, **Début** (revenir à l'étape 1), **Fin** (terminer), puis **Recommencer**.
- **Les deux panneaux se déplacent et se redimensionnent avec les mains** : pincer la barre du haut pour déplacer,
  pincer le coin (ou à deux mains) pour redimensionner. Avec le Meta XR SDK : Interaction SDK, `Grabbable` +
  `HandGrabInteractable` / `DistanceHandGrabInteractable`, `GrabFreeTransformer` (déplacement) et
  `TwoGrabFreeTransformer` ou une poignée de coin (taille, avec une échelle min/max). Building Block conseillé :
  « Grab Interaction » sur une poignée attachée au Canvas.

## Déroulé attendu (storyboard)
1. **Début** : panneau « Formation Pliage » + bouton **Lancer**. La feuille virtuelle est posée sur la table.
2. **Milieu** : liste des étapes (cases à cocher) + bouton **Suivant**. Le cadre montre les traits de pli sur la vraie
   feuille, le modèle animé sur le côté montre le geste ; l'utilisateur reproduit le pli avec sa vraie feuille.
3. **Fin** : toutes les étapes cochées, l'avion terminé s'affiche, chrono, bouton **Recommencer**.

Étapes de pliage (5) :
1. Plier la feuille en deux dans la longueur, puis la déplier (pli central).
2. Rabattre les deux coins du haut vers le pli central.
3. Rabattre à nouveau les deux bords obliques vers le pli central.
4. Plier l'avion en deux le long du pli central.
5. Rabattre chaque aile vers le bas, puis les ouvrir à plat.

## Retours utilisateur
- Animation du pli en cours, ligne de pli en pointillés, flèche du mouvement.
- Case cochée dans la liste quand on passe à l'étape suivante.
- Son « clic » à chaque validation, petit son de réussite à la fin.
- Chrono affiché sur l'écran de fin.

## Points d'attention
- Le Quest n'a pas de suivi d'image tout prêt : le **cadre est posé à la main** (pincement / saisie) sur la table,
  et la vraie feuille se pose dedans. Détection par QR code via la Passthrough Camera API = bonus seulement.
- Le Quest 3S n'a pas de capteur de profondeur comme le Quest 3 : ne pas compter sur une détection fine.
- Tester tôt sur le casque (build Android, mode développeur activé).

## Kit Unity prêt à copier (ajouté le 15 déc.)
- `unity/Assets/PlieTonAvion/` : scripts (`StepManager`, `PaperFolder`, `FoldSimulation`, `GuideFrame`, `FoldingData`,
  `DashedLine`, `FaceUser`, `PlaceInFrontOfUser`, `KeepFlat`, `ControllerShortcuts`), sons, et un menu éditeur
  **Plie ton avion > Créer la scène** qui fabrique cadre, modèle, 2 panneaux et branche tous les boutons.
- `unity/.gitignore` : à mettre à la racine du projet Unity.
- `docs/GUIDE-UNITY.md` : guide pas-à-pas de la journée de dev (réglages, Building Blocks, poke, grab, build, dépannage, planning).
- `docs/IDEES-BONUS-QCM-SOUTENANCE.md` : idées d'ajouts classées par effort, révisions QCM, plan de soutenance.
- Les textes des étapes sont dans `FoldingData.cs` (même textes que la maquette).
- Choix techniques : OpenXR (le plugin Oculus est déprécié), `GrabFreeTransformer` pour déplacer + redimensionner
  (One/TwoGrabFreeTransformer dépréciés), poignée orange cachée pendant la formation, A/B/X manette en secours.
- Sur Mac : pas de Quest Link → tester la logique au clavier dans l'éditeur, le reste en Build And Run.

## Maquette de référence
`maquette/index.html` : maquette web interactive du parcours en 3D navigable (tourner la vue, zoomer, se décaler), deux panneaux déplaçables à la souris, étapes avec astuce, pliage animé, fin avec temps par étape, étape la plus longue, numéro d'essai et meilleur temps.
Elle sert de référence pour l'interface et l'ordre des étapes. L'appli Unity doit reproduire ce parcours.
`maquette-3d/index.html` : brouillon de maquette avec le pliage de la feuille en 3D.
`Fiche Concept.pdf` : la fiche concept scannée, avec le storyboard dessiné.

## Règles de travail pour Claude
- Expliquer simplement, en français, étape par étape (les étudiants découvrent Unity / Meta XR SDK).
- Donner des étapes Unity concrètes (menus, composants, réglages) en plus du code.
- Garder le code court et lisible, avec des noms en anglais et des commentaires en français.
- Ne pas ajouter de fonctionnalités hors du parcours ci-dessus sans demander.
