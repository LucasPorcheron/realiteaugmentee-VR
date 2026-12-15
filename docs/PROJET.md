# Plie ton avion – Dossier projet complet

Projet M2 Réalité Augmentée / VR – Campus La Salle Bourges (fiches pratiques Auvexion).
Binôme : Théo et Lucas. Client choisi : Industrialisation.
Page Notion de cadrage : https://app.notion.com/p/436be8fe692681f69a97ff6fd6115c2b

---

## 1. La consigne (fiche concept, livrable L1, atelier du 14 décembre 2026)
- Décrire l'expérience avant de la construire.
- Une seule scène, 2 à 3 minutes.
- Au moins deux interactions.
- La fiche demandait une version casque et une version téléphone.
  **Choix du binôme : version Meta Quest 3S uniquement, pas de version téléphone.**
- Validation de l'intervenante : faisable en une journée et demie.
- Étape actuelle : bien cadrer le projet et faire de petites maquettes.

## 1 bis. Livrables du module
| Livrable | Contenu | État / remarque |
| --- | --- | --- |
| L1 | Fiche concept | Rendue le 14 décembre (`Fiche Concept.pdf`) |
| L2 | Prototype Quest | À construire : appli Unity sur Meta Quest 3S (ce projet) |
| L3 | QCM | Rien à préparer côté code |
| L4 | Projet smartphone | **À clarifier** : contredit le choix « Quest uniquement ». Demander à l'intervenante si L4 est obligatoire ; si oui, prévoir une version téléphone plus tard |
| L6 | Support de soutenance | Slides de présentation (captures de la maquette et du prototype) |

Remarque : la liste reçue ne contient pas de L5.

## 2. Fiche concept
| Rubrique | Contenu |
| --- | --- |
| Titre | Plie ton avion (provisoire) |
| Pour qui | Salarié en formation |
| Objectif | Former le salarié au montage de pièce ou aux gestes techniques, ici le pliage |
| Pourquoi la XR plutôt que la 2D | On manipule un vrai objet tout en voyant le geste en 3D, à taille réelle, mains libres |
| Version Quest | Réalité mixte (passthrough) sur Meta Quest 3S |
| Version téléphone | Aucune |
| Retours | Visuels (animation du pli, case cochée), son « clic », chrono à la fin |

## 3. Scénario en 5 temps
1. La feuille virtuelle est posée sur la vraie feuille, sur la table. Le panneau « Formation Pliage » apparaît avec le bouton **Lancer**.
2. L'utilisateur appuie sur Lancer : la liste des étapes s'affiche sur le côté, le chrono démarre.
3. La première étape s'anime sur la feuille virtuelle ; l'utilisateur reproduit le pli avec sa vraie feuille.
4. Il appuie sur **Suivant** : l'étape est cochée, le pli suivant s'anime (5 plis au total).
5. Fin : toutes les étapes cochées, l'avion terminé s'affiche, temps total, bouton **Recommencer**.

## 4. Interactions
1. Appuyer sur **Lancer** (doigt sur le bouton, ou rayon de la manette + gâchette).
2. Appuyer sur **Suivant** pour passer à l'étape suivante (et **Précédent** en option pour revoir).
3. Appuyer sur **Recommencer** à la fin.
4. (Placement) Saisir la feuille virtuelle pour la poser sur la vraie feuille au début.

## 4 ter. Sur la table : cadre pour la vraie feuille + modèle animé sur le côté
- Au centre : un **cadre A4 en pointillés** où l'on pose la vraie feuille. Il affiche uniquement les traits de pli
  de l'étape en cours (bleu, pointillés), une flèche du sens du pli, et la silhouette attendue en pointillés fins.
- Sur le côté : la **feuille virtuelle animée** (le modèle) qui rejoue le pli en boucle.
- Avis faisabilité (Quest 3S, sans détection) : **très faisable**, et même plus simple que de caler une feuille
  virtuelle sur la vraie. On place le cadre une seule fois (objet saisissable posé sur la table, ou sur la surface
  détectée par MRUK), puis tout est fixe. Limite : aux étapes 4 et 5 la feuille est soulevée/retournée, les traits du
  cadre deviennent indicatifs et le modèle reste la référence.
- Dans Unity : `GuideFrame` = un Quad/LineRenderer en pointillés + un LineRenderer par trait de pli, mis à jour par
  `StepManager.GoToStep(i)` ; `PaperModel` décalé d'environ 30 cm sur le côté.

## 4 bis. Interface en deux panneaux (retour du 14 décembre)
- **Panneau du fond**, plus loin : la liste de toutes les étapes (cases cochées) et la consigne de l'étape en cours.
- **Panneau à portée de main**, plus proche : chrono, progression et boutons (Lancer, Précédent, Suivant, Début, Fin, Recommencer).
- **Déplacer et redimensionner à la main** : chaque panneau a une barre de saisie en haut (pincer pour le déplacer)
  et une poignée dans le coin (pincer et tirer pour changer sa taille, avec une taille mini et maxi).
  Dans Unity : Interaction SDK (`Grabbable`, `HandGrabInteractable`, `GrabFreeTransformer` pour le déplacement,
  `TwoGrabFreeTransformer` ou poignée de coin pour l'échelle). Garder le panneau toujours tourné vers l'utilisateur.
- Dans la maquette web, la souris simule les mains : barre du haut = déplacer, coin = redimensionner, double-clic sur la barre = remettre en place.
- La maquette web est une vraie scène 3D : glisser dans le décor = tourner la tête, molette ou + / − = avancer / reculer, clic droit ou Maj + glisser = se décaler, bouton Recentrer. Le panneau du fond est vraiment plus loin que le panneau proche, ce qui montre la profondeur.

## 5. Storyboard (dessiné sur la fiche)
- **Début** : panneau « FORMATION PLIAGE » avec un bouton « LANCER », à côté de la feuille à plat sur la table.
- **Milieu** : liste « Étape 1 (cochée), Étape 2, Étape 3, Fin » + bouton « Suivant » ; la feuille montre le pli en cours.
- **Fin** : toutes les étapes cochées et l'avion en papier terminé.

## 6. Les 5 étapes de pliage (texte affiché dans l'appli)
| # | Titre | Consigne affichée |
| --- | --- | --- |
| 1 | Pli central | Pliez la feuille en deux dans la longueur, marquez bien le pli, puis dépliez-la. |
| 2 | Les coins | Rabattez les deux coins du haut vers le pli central pour former une pointe. |
| 3 | Les bords | Rabattez à nouveau les deux bords obliques vers le pli central. |
| 4 | En deux | Pliez l'avion en deux le long du pli central, les rabats à l'extérieur. |
| 5 | Les ailes | Rabattez chaque aile vers le bas en suivant le bord du fuselage, puis ouvrez-les à plat. |

## 7. Architecture Unity proposée (simple)
```
Scene: PlieTonAvion
├── [BuildingBlock] Camera Rig (OVRCameraRig) + Passthrough
├── [BuildingBlock] Hand Tracking / Controller tracking + Interaction SDK
├── TableAnchor           // objet saisissable posé une fois sur la table
│   ├── GuideFrame        // cadre A4 en pointillés + traits de pli de l'étape (LineRenderer)
│   └── PaperModel        // modèle Blender animé, à ~30 cm sur le côté (une animation par étape)
├── FarPanel (World Space Canvas, saisissable : déplacer + redimensionner)
│   ├── Title / Subtitle  // « Formation pliage », puis « Avion terminé ! »
│   ├── StepsList         // toutes les étapes avec cases cochées
│   └── Instruction       // consigne de l'étape en cours
├── NearPanel (World Space Canvas, boutons poke/ray, saisissable)
│   ├── StartGroup        // bouton Lancer
│   ├── StepsGroup        // chrono, progression, Précédent / Suivant / Début / Fin
│   └── EndGroup          // temps total + Recommencer
├── AudioSource           // clic.wav, succes.wav
└── StepManager (script)
```

`StepManager.cs` (idée) :
- `string[] stepTitles`, `string[] stepTexts`, `int current = -1`.
- `StartTraining()` : cache StartScreen, montre StepsScreen, démarre le chrono, `GoToStep(0)`.
- `Next()` : coche l'étape courante, joue le son, `GoToStep(current + 1)` ou `Finish()`.
- `GoToStep(i)` : met à jour la liste et le texte, lance `animator.Play("Step" + (i+1))` sur le modèle.
- `Finish()` : affiche EndScreen avec le temps, joue l'animation finale.
- `Restart()` : remet tout à zéro et revient à StartScreen.

## 8. Mise en route (pour demain)
**Le guide détaillé est dans `docs/GUIDE-UNITY.md`** (et le kit Unity dans `unity/Assets/PlieTonAvion/`).
Résumé :
1. Installer Unity Hub + Unity 6 LTS avec **Android Build Support** (OpenJDK, Android SDK & NDK).
2. Activer le **mode développeur** du Quest 3S (appli Meta Horizon sur téléphone), brancher en USB-C, accepter le débogage.
3. Nouveau projet Unity (template 3D URP), importer **Meta XR All-in-One SDK** depuis l'Asset Store / Package Manager.
4. Lancer **Meta > Tools > Project Setup Tool** et corriger tous les points.
5. Building Blocks : **Camera Rig**, **Passthrough**, **Hand Tracking**, **Poke Interaction** / **Ray Interaction**.
6. Build & Run sur le casque : une scène vide en passthrough doit fonctionner avant d'aller plus loin.
7. Construire l'UI à partir de la maquette web, puis brancher le `StepManager`.
8. La feuille animée, le cadre, les sons et l'écran de fin sont fournis par le kit (menu *Plie ton avion > Créer la scène*).

## 9. Planning sur 1,5 jour
- [ ] Unity + Android installés, mode développeur du Quest activé
- [ ] Scène vide en passthrough qui tourne sur le casque
- [ ] UI : panneau du fond (étapes) + panneau proche (boutons, chrono), écran de fin
- [ ] Panneaux déplaçables et redimensionnables à la main (Interaction SDK)
- [ ] StepManager branché sur les boutons
- [x] Modèle de feuille + animations des 5 plis : fait par le code (`PaperFolder.cs`), rien à faire dans Blender
- [ ] Cadre en pointillés saisissable posé sur la table + traits de pli par étape
- [ ] Modèle animé sur le côté
- [ ] Sons, chrono, Recommencer
- [ ] Test complet à deux, 2 à 3 minutes

## 10. Points d'attention
- Pas de suivi d'image natif sur Quest : placement manuel de la feuille virtuelle. La Passthrough Camera API
  (lecture d'un QR code imprimé sur la feuille) est un bonus si tout le reste marche. Une feuille toute blanche
  ne peut pas être reconnue par la caméra.
- Quest 3S : pas de capteur de profondeur du Quest 3 → rester sur un placement manuel.
- Le texte doit rester lisible dans le casque : police grande (au moins 24–32 pt sur un canvas à l'échelle 0,001).
- Faire un build sur le casque dès le début pour éviter les surprises de fin de projet.

## 10 bis. Ajouts du 15 décembre (sans changer les choix validés)
- Écran de fin : temps total **et temps par étape**, avec l'étape la plus longue (lien direct avec l'industrialisation).
- Astuce affichée sous la consigne de chaque étape.
- Silhouette attendue en pointillés fins dans le cadre.
- Poignée du cadre cachée pendant la formation (pas de déplacement par erreur).
- Raccourcis manette A = Suivant, B = Précédent, X = Lancer (secours si les mains décrochent).
- Idées bonus, révisions QCM et plan de soutenance : `docs/IDEES-BONUS-QCM-SOUTENANCE.md`.

## 11. Questions encore ouvertes
- Titre définitif de l'expérience.
- ~~Faut-il une étape « Précédent » ?~~ Réglé : bouton Précédent dans le panneau proche.
- Mains seules, ou manettes aussi ?
