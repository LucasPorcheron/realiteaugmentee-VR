# Idées bonus, révisions QCM et soutenance : Plie ton avion

Rien ici ne remet en cause les choix déjà validés (Quest 3S uniquement, cadre A4 + modèle sur le côté,
deux panneaux, 5 étapes). Ce sont des ajouts **à faire seulement si le parcours de base marche sur le casque**.

---

## 1. Ce qui a déjà été ajouté dans le kit (cette nuit)

| Ajout | Pourquoi c'est utile | Où |
| --- | --- | --- |
| Feuille 3D pliée par le code (plus besoin de Blender) | Gain de plusieurs heures, même rendu que la maquette | `PaperFolder.cs`, `FoldSimulation.cs` |
| Constructeur de scène en un clic | Cadre, modèle, 2 panneaux, boutons et sons déjà branchés | menu *Plie ton avion > Créer la scène* |
| **Temps par étape** + « étape la plus longue » sur l'écran de fin | Lien direct avec l'industrialisation : on repère le geste difficile à retravailler | `StepManager.cs` |
| Silhouette attendue en pointillés fins dans le cadre | Le stagiaire compare sa feuille à la forme visée | `GuideFrame.cs` |
| Poignée du cadre cachée pendant la formation | On ne déplace pas le cadre par erreur en manipulant la feuille | `StepManager > Hide During Training` |
| Raccourcis manette A / B / X et clavier | Plan de secours si les mains (occupées par la feuille) décrochent ; test sur Mac sans casque | `ControllerShortcuts.cs` |
| Sons clic et réussite générés | Rien à chercher sur internet | `Audio/` |

---

## 2. Idées d'ajouts, de la plus simple à la plus risquée

### Faciles (moins de 30 min chacune)
1. **Meilleur temps et numéro d'essai** (« Essai n°3, meilleur temps 1:58 ») avec `PlayerPrefs`.
   Montre la **courbe d'apprentissage** par la répétition : c'est exactement le discours « industrialisation / formation au geste ».
2. **Temps objectif** affiché à la fin (ex. 2:30), en vert si on fait mieux, en orange sinon.
3. **Vibration de la manette** au clic (`OVRInput.SetControllerVibration`), seulement si on utilise les manettes.
4. **Bouton « Recentrer »** dans le panneau proche, qui appelle `PlaceInFrontOfUser.Recenter()` sur les 3 objets.

### Moyennes (1 à 2 h)
5. **Bouton Suivant posé sur la table**, à côté du cadre : un gros bouton 3D à toucher du doigt
   (Building Block *Poke Interaction*), branché sur `StepManager.Next`. Utile car les mains tiennent la feuille.
6. **Mode « expert »** : à la 2e tentative on cache le modèle animé et on ne garde que les traits du cadre.
   Montre la progression du stagiaire, de guidé à autonome.
7. **Poser le cadre automatiquement sur la table** avec MR Utility Kit (MRUK), à partir de la configuration de l'espace
   du casque. Le Quest 3S n'a pas de capteur de profondeur : la table doit avoir été déclarée dans la configuration de l'espace.
   Garder la saisie à la main en secours.

### Risquées (seulement s'il reste vraiment du temps)
8. **Détecter la vraie feuille avec un QR code imprimé** (Passthrough Camera API). Une feuille blanche ne se reconnaît pas,
   il faut un marqueur. Gros risque pour 1,5 jour : à présenter plutôt comme « suite du projet ».
9. **Commande vocale « suivant »** (Voice SDK / Building Block *Dictation*) : parfait mains occupées, mais demande une configuration
   en ligne. À citer comme évolution.

---

## 3. Révisions pour le QCM (L3)

On ne connaît pas les questions : voici les notions qui reviennent le plus souvent dans un module RA/VR, appliquées au projet.

### Notions de base
- **Réalité virtuelle (VR)** : on est entièrement dans un monde virtuel, on ne voit plus le réel.
- **Réalité augmentée (RA / AR)** : on ajoute des éléments virtuels sur la vue du réel (téléphone, lunettes).
- **Réalité mixte (MR)** : les objets virtuels sont posés dans la pièce et réagissent à l'espace réel. C'est notre cas.
- **XR** : terme général qui regroupe VR, AR et MR. **Continuum de Milgram** : du réel pur au virtuel pur.
- **Passthrough** : le casque filme la pièce avec ses caméras et l'affiche en couleur dans le casque.
- **3DoF / 6DoF** : 3 degrés de liberté = on tourne la tête seulement ; 6 = on tourne **et** on se déplace. Le Quest est 6DoF.
- **Suivi « inside-out » / SLAM** : les caméras du casque repèrent la pièce pour savoir où est le casque, sans capteur externe.
- **Hand tracking** : le casque suit les mains et les doigts avec ses caméras, sans manettes.
- **Ancre spatiale** : point fixé dans la pièce réelle où l'on accroche un objet virtuel.
- **Occlusion** : un objet réel cache correctement un objet virtuel placé derrière lui.
- **Latence / mal des transports (cinétose)** : décalage entre le mouvement et l'image ; il faut un nombre d'images par seconde élevé et stable (72 à 120 Hz sur Quest).

### Le Meta Quest 3S (notre casque)
- Casque autonome sous **Android** (Meta Horizon OS), puce **Snapdragon XR2 Gen 2**, 8 Go de RAM.
- Lentilles **Fresnel** (le Quest 3 a des lentilles « pancake »), résolution plus faible que le Quest 3 (environ 20 pixels par degré).
- Passthrough **en couleur**, mais **pas de capteur de profondeur** (le Quest 3 en a un) : d'où notre choix de placer le cadre à la main.
- Suivi des mains et des manettes Touch Plus.

### Côté Unity et développement
- **Scène, GameObject, Component, Prefab, Inspector, Hierarchy**.
- **Canvas World Space** : une interface 2D posée dans l'espace 3D (nos panneaux).
- **Build Android / APK** : le Quest lance des applications Android ; on installe via câble USB-C en mode développeur.
- **OpenXR** : norme commune pour parler aux casques ; Meta recommande OpenXR (l'ancien plugin Oculus est déprécié).
- **Meta XR SDK** : Building Blocks (briques toutes prêtes), Interaction SDK (poke = toucher du doigt, ray = rayon, grab = saisir), MR Utility Kit (comprendre la pièce).
- **URP** : moteur de rendu léger d'Unity, conseillé sur casque autonome.

### Le lien avec l'industrialisation
- Formation au **geste technique répété**, montage, assemblage, maintenance, contrôle qualité.
- Avantages : **mains libres**, consigne **au bon endroit et au bon moment**, **standardisation** du geste,
  moins d'erreurs, **mesure** (temps par étape), formation sans immobiliser une vraie machine ni un formateur à plein temps.
- Limites : confort du casque sur la durée, coût, précision du suivi, hygiène, prise en main.

### Petit auto-test
1. Le Quest 3S en passthrough avec des objets posés sur la table, c'est : VR, RA ou réalité mixte ? → **Réalité mixte**.
2. Pourquoi ne pas détecter la feuille directement ? → **Pas de suivi d'image natif sur Quest, pas de capteur de profondeur sur le 3S, feuille blanche sans repère**.
3. 6DoF veut dire ? → **Rotation + déplacement dans les 3 axes**.
4. Quel système d'exploitation fait tourner le Quest ? → **Android (Meta Horizon OS)**.
5. Quel plugin XR choisir dans Unity pour un Quest aujourd'hui ? → **OpenXR**.

---

## 4. Soutenance (L6)

### Plan conseillé (10 min, 8 à 10 slides)
1. **Titre** : Plie ton avion, formation au geste en réalité mixte (Théo, Lucas).
2. **Le besoin industriel** : apprendre un geste précis et répétitif, sans formateur à côté en permanence.
3. **L'idée** : on plie une vraie feuille, guidé par un modèle 3D animé et des traits posés sur la table.
4. **Pourquoi la XR plutôt qu'une vidéo** : mains libres, consigne à taille réelle et au bon endroit, on manipule le vrai objet.
5. **Le parcours** (storyboard) : Lancer → 5 étapes cochées → fin avec chrono. Captures de la maquette web.
6. **Démo** (vidéo enregistrée du casque + démo en direct si possible).
7. **Techniquement** : Unity 6, Meta XR SDK (OpenXR, passthrough, mains, poke, grab), pliage 3D calculé par le code.
8. **Mesurer pour progresser** : temps total et temps par étape, l'étape la plus longue.
9. **Limites et choix** : pas de détection de la feuille (Quest 3S sans capteur de profondeur) → cadre posé à la main ;
   pas de version téléphone (choix du binôme, à confirmer avec l'intervenante pour L4).
10. **Et après** : QR code sur la feuille, commande vocale, autres gestes (montage de pièce), suivi des progrès par stagiaire.

### Script de la démo (2 à 3 min)
1. Mettre le casque, montrer le passthrough et le cadre sur la table.
2. Poser la feuille dans le cadre, appuyer sur **Lancer**.
3. Faire 2 ou 3 plis en commentant (modèle animé à droite, traits bleus sur la feuille, flèche orange).
4. Utiliser **Précédent** une fois pour montrer qu'on peut revoir un pli.
5. Finir, montrer l'écran de fin : temps total, temps par étape.
6. **Toujours avoir une vidéo de secours** si le casque ou le Wi-Fi fait des siennes.

### Questions probables du jury (et réponses courtes)
- *Pourquoi pas de détection de la feuille ?* Le Quest n'a pas de suivi d'image tout prêt et le 3S n'a pas de capteur de profondeur ;
  le cadre posé une fois est plus fiable et suffit pour former.
- *Comment savez-vous que l'utilisateur a bien plié ?* Il valide lui-même avec Suivant (auto-évaluation), comme une check-list
  d'atelier ; la silhouette attendue l'aide à comparer. Une vérification automatique serait l'évolution avec un marqueur.
- *En quoi c'est de l'industrialisation ?* Geste standardisé, répétable, mesuré (temps par étape), transposable au montage de pièces.
- *Pourquoi pas de version téléphone ?* On voulait les mains libres : sur téléphone, une main tient l'écran. (À adapter selon la réponse de l'intervenante sur L4.)
