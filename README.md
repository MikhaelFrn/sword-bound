# Sword Bound

> *Gravis la tour. Terrasse le boss.*

**Sword Bound** est un jeu d'action en vue à la première personne, dans l'esprit des jeux de chasse aux monstres. On affronte des ennemis à l'épée et au bouclier, on gravit une tour et on termine chaque niveau en éliminant tous les ennemis (puis le boss) avant de franchir le portail.

Projet final 3D du cours *Développement de jeux vidéo 2D et 3D avec Unity* (Cégep Marie-Victorin, groupe 02), réalisé par l'équipe **Lewandoski** avec **Unity 6** et l'**Universal Render Pipeline (URP)**.

---

## Aperçu du jeu

- Vue à la première personne, avec un corps complet animé : l'épée et le bouclier sont visibles pendant les attaques et les blocages.
- Combat à l'épée et au bouclier : attaque, blocage qui réduit les dégâts reçus, ennemis qui ripostent.
- Ennemis avec une IA : patrouille, détection du joueur, poursuite, attaque, retour à la patrouille.
- Ennemis placés au hasard à chaque niveau, dont les PV et les dégâts augmentent d'un niveau à l'autre.
- Un **boss** plus grand, plus résistant et plus dangereux.
- Un niveau se termine quand tous les ennemis sont vaincus : le **portail** s'ouvre et mène à la suite.
- Les ennemis vaincus peuvent laisser tomber une **potion de vie**.
- Menu principal, menu pause, HUD (PV, ennemis restants, objets, indicateur d'accroupi) et musique originale.

### Niveaux

| Scène | Contenu |
|---|---|
| `MainMenu` | Écran titre (Jouer / Quitter) |
| `TerrainTest` | Niveau 1 : extérieur (forêt) |
| `InTheTowerLevel` | Niveau 2 : intérieur de la tour, boss final |

---

## Contrôles

| Action | Touche |
|---|---|
| Se déplacer | `W` `A` `S` `D` (ou les flèches) |
| Regarder | Souris |
| Sauter | `Espace` |
| Sprinter | `Maj gauche` (maintenir) |
| S'accroupir | `Ctrl gauche` (maintenir) |
| Attaquer | Clic gauche |
| Bloquer | Clic droit (maintenir) |
| Ramasser un objet | `E` |
| Pause | `Échap` |

Les potions de vie se ramassent en marchant dessus.

---

## Lancer le projet

1. Installer **Unity 6** avec la version indiquée dans `ProjectSettings/ProjectVersion.txt` (via Unity Hub).
2. Cloner le dépôt, puis l'ouvrir avec Unity Hub (*Add > Add project from disk*).
3. Ouvrir la scène `Assets/Scenes/MainMenu` et appuyer sur **Play**.

Ordre des scènes dans **File > Build Profiles** : `MainMenu`, `TerrainTest`, `InTheTowerLevel`.
Plateforme cible : build Windows (PC, 64 bits).

> Pour tester un niveau directement, on peut lancer sa scène sans passer par le menu : le menu pause s'ajoute automatiquement à chaque niveau.

---

## Architecture

Le code est écrit en C#, avec des commentaires en français.

| Élément | Rôle |
|---|---|
| **Joueur** | Déplacement basé sur le `Rigidbody` (marche, sprint, saut avec « coyote time » et tampon d'appui, accroupi avec redimensionnement du collider et vérification du plafond), vie, mort, ramassage. |
| **Caméra** (`CameraLook`) | Caméra première personne indépendante : le pitch tourne sur le rig, le yaw sur le joueur. |
| **Combat** (`CombatJoueur`) | Attaque et blocage, détection des cibles par `SphereCast`, dégâts via l'interface `IDamageable`. |
| **Ennemis** (`Assets/Enemies`) | `EnemyAI` (machine à états : patrouille, poursuite, attaque, retour, mort), `EnemyHealth`, `EnemyAnimation`. Assembly séparé (`SwordBound.Enemies`) sans dépendance vers les scripts du joueur. Voir [`Docs/Enemies.md`](Docs/Enemies.md). |
| **Apparition** (`EnemySpawner`) | Place un nombre fixe d'ennemis au hasard à chaque chargement de niveau (loin du joueur, sans obstacle), avec des multiplicateurs de PV et de dégâts par niveau et un taux de butin. |
| **Progression** (`LevelProgress`) | Compte les ennemis vaincus, fait apparaître le boss en finale et ouvre le portail. |
| **Portail** (`Portal`) | Fermé au départ ; charge le niveau suivant une fois ouvert. |
| **Potion** (`HealthPickup`) | Objet de soin qui tourne et flotte, soigne au contact, disparaît après un délai. |
| **Audio** (`AudioManager`) | Singleton persistant entre les scènes : musique avec fondu enchaîné, effets sonores avec légère variation de hauteur. |
| **Menus** (`Assets/Scripts/UI`) | Menu principal, menu pause, changement de scène. |
| **HUD** (`HUDController`) | Barre de vie, ennemis restants, objets, indicateur d'accroupi. |

### Choix techniques

- **Communication par interface** : le joueur et les ennemis implémentent `IDamageable`, donc aucun des deux côtés n'a besoin de connaître les scripts de l'autre.
- **Animations Humanoid** (Mixamo) avec un Animator à blend trees (marche, course, strafe, accroupi), piloté par le script de déplacement.
- **Pas de NavMesh** : les ennemis avancent en ligne droite, ce qui reste simple et lisible pour la taille du projet.
- **Prefabs réutilisables** : joueur, ennemi, boss, potion, effets de particules et menu pause.

---

## Documentation

- [`Docs/Enemies.md`](Docs/Enemies.md) : ennemis et boss (réglages, intégration, animations, effets).
- Menus et pause : voir le README du dossier `Assets/Scripts/UI`.

---

## État d'avancement

**Fait**
- [x] Environnement, joueur contrôlable (déplacement, saut, sprint, accroupi) et caméra première personne
- [x] Attaque, blocage, PV du joueur
- [x] Ennemis (patrouille, poursuite, retour), boss, animations et effets d'impact et de mort
- [x] Apparition aléatoire des ennemis, PV et dégâts par niveau, compteur d'ennemis restants, portail, potions de vie
- [x] Animator du joueur, menu principal, menu pause, HUD relié au joueur
- [x] Musique originale

### Limites connues

- Les ennemis n'ont pas de pathfinding : un mur entre eux et le joueur les bloque.
- Pas d'évitement entre ennemis.
- Le blocage réduit les dégâts de toutes les directions (les ennemis ne transmettent pas la direction de l'attaque).

---

## Équipe

| Membre | GitHub | Rôle |
|---|---|---|
| Mikhaël | [MikhaelFrn](https://github.com/MikhaelFrn) | Joueur (déplacement, combat, animations joueur), musique, intégration des niveaux |
| Adam | [AdamO1M](https://github.com/AdamO1M) | GameManager, HUD en jeu, prototypes de joueurs, logique collectibles, logique de déplacement joueur |
| Hanson | [HTranInteressant](https://github.com/HTranInteressant) | Environnements (les maps des niveau), décorations, terrain de jeu, portails, navigation entre levels |
| Mehdi | [MehdiKaouache](https://github.com/MehdiKaouache) | Ennemis (déplacement, combat, animations Ennemis), caméra 1ère personne, Accueil, menu pause, intégration des niveaux |

---

## Crédits

- **Musique** : faite par Mikhaël.
- **Personnage** : [*Lowpoly Universal Character Modular*](https://assetstore.unity.com/packages/3d/characters/lowpoly-universal-character-modular-199781) (Unity Asset Store).
- **Environnement** : [*Low Poly Environment Nature – Free (Medieval Fantasy Series)*](https://assetstore.unity.com/packages/3d/environments/low-poly-environment-nature-free-lowpolymedieval-fantasy-series-187052) et [*Ultimate Low Poly Dungeon*](https://assetstore.unity.com/packages/3d/environments/dungeons/ultimate-low-poly-dungeon-143535) (Unity Asset Store).
- **Animations** : Mixamo (pack *Pro Sword and Shield*).
- **Effets visuels** : Hovl Studio.

Le détail des licences est à tenir à jour dans [`CREDITS.md`](CREDITS.md).

> Les assets provenant de l'Asset Store et de Mixamo restent la propriété de leurs auteurs et ne peuvent pas être redistribués en dehors du projet.
