# Sword Bound

> *Traverse la forêt. Gravis la tour. Terrasse son gardien.*

**Sword Bound** est un jeu d'action à la première personne, à l'épée et au bouclier, réalisé avec **Unity 6000.2.5f1** et l'**Universal Render Pipeline (URP 17.2)**.

Projet final 3D du cours *Développement de jeux vidéo 2D et 3D avec Unity* (Cégep Marie-Victorin, groupe 02), équipe **Lewandoski**.

---

## Concept et histoire

Un guerrier solitaire arrive aux abords d'une tour gardée. Pour l'atteindre, il doit d'abord nettoyer la forêt des soldats qui la protègent, puis franchir le portail qui mène à l'intérieur. Au sommet l'attend le **gardien de la tour**, un boss plus grand, plus résistant et plus dangereux que ses soldats.

### Mission et objectifs

- **Niveau 1 (forêt)** : éliminer les 2 ennemis, puis le boss qui apparaît devant le portail ; une fois le boss vaincu, le portail s'ouvre et mène au niveau 2.
- **Niveau 2 (tour)** : éliminer les ennemis, puis le boss qui apparaît ensuite.
- Survivre : la vie du joueur ne remonte qu'avec les potions laissées par certains ennemis.

---

## Déroulement d'une partie

1. **Menu principal** (`MainMenu`) : **Jouer** ou **Quitter**, avec la musique du menu.
2. **Niveau 1** (`TerrainTest`) : extérieur en forêt. Les ennemis apparaissent à des endroits aléatoires (2 au niveau 1, 3 au niveau 2). Le HUD affiche la vie, le nombre d'ennemis tués et le nombre d'ennemis restants.
3. **Portail** : fermé au départ. Après les 2 ennemis du niveau 1, un boss apparaît devant le portail ; le portail s'ouvre quand ce boss est vaincu. Le traverser charge le niveau 2.
4. **Niveau 2** (`InTheTowerLevel`) : intérieur de la tour, sur deux étages reliés par des escaliers.
5. **Boss** : il apparaît après les ennemis du niveau 2 et peut descendre les escaliers pour rejoindre le joueur.
6. **Victoire** : quand le boss est vaincu, l'écran « Victoire » s'affiche (Rejouer / Menu principal).
7. **Défaite** : si la vie du joueur tombe à zéro, l'animation de mort se joue puis l'écran « Défaite » s'affiche (Réessayer / Menu principal).

À tout moment, **Échap** ouvre le menu pause (Continuer, Recommencer, Menu principal, Quitter).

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

Les potions de vie se ramassent en marchant dessus (seulement si la vie n'est pas pleine).

---

## Fonctionnalités

- **Joueur** : déplacement basé sur un `Rigidbody` (marche, sprint, saut avec tolérance après le bord et tampon d'appui, accroupi avec vérification du plafond), montée automatique des marches, corps complet animé (animations Mixamo), animation de mort.
- **Caméra** à la première personne : sensibilité réglable, angle vertical limité, léger élargissement du champ de vision au sprint et léger balancement de la tête en marchant.
- **Combat** : attaque à l'épée, blocage au bouclier qui réduit les dégâts reçus.
- **Ennemis** : machine à états (patrouille, poursuite, attaque, retour), détection avec ligne de vue, apparition aléatoire (PV et dégâts réglables par niveau), effets d'impact (étincelles) et de mort (fumée).
- **Boss** : plus grand, 5 fois plus de PV, coups plus forts ; il suit un chemin d'escalier pour changer d'étage.
- **Butin** : potion de vie laissée au hasard par les ennemis vaincus.
- **Progression** : compteur d'ennemis restants, portail qui s'ouvre à la fin du niveau, écrans de victoire et de défaite.
- **Interface** : menu principal, menu pause, HUD (barre de vie, ennemis tués, ennemis restants, objets ramassés, indicateur d'accroupi).
- **Audio** : trois musiques originales (menu, niveau 1, niveau 2) qui passent de l'une à l'autre en fondu, et des effets sonores discrets avec une légère variation de hauteur : coups d'épée (dans le vide ou au contact), blocage, coups reçus et mort du joueur, ramassage, potion, portail (ouverture et passage), boutons des menus, écrans de victoire et de défaite. Les sons des ennemis (coup reçu, attaque, mort) sont en 3D et plus graves pour le boss.

---

## Lancer le jeu

### Depuis l'éditeur

1. Installer **Unity 6000.2.5f1** avec Unity Hub (module *Windows Build Support* pour faire un build).
2. Cloner le dépôt, puis l'ouvrir avec Unity Hub (*Add > Add project from disk*).
3. Ouvrir `Assets/Scenes/MainMenu.unity` et appuyer sur **Play**.

On peut aussi lancer directement `TerrainTest` ou `InTheTowerLevel` : le menu pause s'ajoute tout seul à chaque niveau.

### Build Windows

*File > Build Profiles* : plateforme **Windows**, architecture **x86_64**. Ordre des scènes : `MainMenu`, `TerrainTest`, `InTheTowerLevel` (`SampleScene` est dans la liste mais décochée). Cliquer sur **Build**, puis lancer le `.exe` produit.

---

## Structure des dossiers

| Dossier | Contenu |
|---|---|
| `Assets/Scenes` | `MainMenu`, `TerrainTest` (niveau 1), `InTheTowerLevel` (niveau 2) et leurs données d'éclairage |
| `Assets/Scripts` | Joueur (`Mouvement.cs` : `ControleurRobot3D`), combat, GameManager, HUD, apparition des ennemis, progression, portail, potion, audio |
| `Assets/Scripts/Camera` | `CameraLook` (souris) et `CameraEffects` (sprint, balancement) |
| `Assets/Scripts/UI` | Menu principal, menu pause, écran de fin, changement de scène |
| `Assets/Enemies` | Ennemis et boss : scripts (assembly `SwordBound.Enemies`), prefabs, animations, matériaux, effets |
| `Assets/Prefabs` | Joueur (`Player 1`), GameManager, AudioManager, HUD, potion, `UI/EcranFin`, `UI/Resources/PauseMenu` |
| `Assets/Animation`, `Assets/Models` | Animations et modèles du joueur |
| `Assets/Music` | Les trois musiques du jeu |
| `Assets/Audio/SFX` | Les 15 effets sonores (Kenney, CC0) et leur fichier `CREDITS.txt` |
| `Assets/UI` | Logo et textures des menus |
| `Docs` | Documentation technique : [`Camera.md`](Docs/Camera.md), [`Enemies.md`](Docs/Enemies.md), [`Menus.md`](Docs/Menus.md) |
| Autres dossiers de `Assets` | Packs d'assets tiers (voir les crédits) |

---

## Équipe

| Membre | GitHub | Rôle |
|---|---|---|
| Mikhaël François | [MikhaelFrn](https://github.com/MikhaelFrn) | Joueur (déplacement, combat, animations du joueur), musique, intégration des niveaux |
| Mehdi Kaouache | [MehdiKaouache](https://github.com/MehdiKaouache) | Ennemis et boss (IA, combat, animations, effets), caméra à la première personne, menu principal, menu pause, intégration des niveaux |
| Hanson Tran | [HTranInteressant](https://github.com/HTranInteressant) | Environnements des niveaux, décors, terrain, portails, navigation entre les niveaux |
| Adam Outaleb | [AdamO1M](https://github.com/AdamO1M) | GameManager, HUD, objets à ramasser, prototypes et logique de déplacement du joueur |

---

## Crédits

- **Musique** : composée par Mikhaël François (`Assets/Music`).
- **Effets sonores** : Kenney ([kenney.nl](https://kenney.nl)), packs [*RPG Audio*](https://kenney.nl/assets/rpg-audio) et [*Impact Sounds*](https://kenney.nl/assets/impact-sounds), licence CC0 (domaine public). Détail dans `Assets/Audio/SFX/CREDITS.txt`.
- **Animations** : [Mixamo](https://www.mixamo.com) (Adobe), pack *Pro Sword and Shield*.
- **Personnages** : *Lowpoly Universal Character Modular* (`Assets/AA_UniversalCharacter`, Unity Asset Store).
- **Effets visuels** : packs Hovl Studio (`Assets/Hovl Studio`, Unity Asset Store).
- **Environnements** :
  - Polytope Studio, *Low Poly Environment Nature – Free (Medieval Fantasy Series)* (`Assets/Polytope Studio`) ;
  - BrokenVector, *Ultimate Low Poly Dungeon* (`Assets/BrokenVector`) ;
  - autres packs présents dans le projet : `CastlePack`, `TentPack`, `BasAssetStore/LowPolyVillage`, `Easy3D/Stylized Farm Asset Pack - Small`, `RetroStyleGames`, `3Dynamite/Real Ivy`, `IgniteCoders/Simple Water Shader`, `kawetofe_Assets` (Unity Asset Store).
- **Portail** : *Procedural Portal Effect* (`Assets/Procedural Portal Effect`).
- **Polices** : `LiberationSans` (fournie avec TextMesh Pro, licence SIL Open Font License) pour le HUD ; police intégrée de Unity (`LegacyRuntime`) pour les menus.

> Les assets de l'Asset Store et de Mixamo restent la propriété de leurs auteurs et ne peuvent pas être redistribués en dehors du projet.

---

## Limites connues

- **Pas de NavMesh** : les ennemis avancent en ligne droite ; un mur entre eux et le joueur les bloque, et ils finissent par revenir à leur patrouille. Seul le boss suit un chemin pour descendre les escaliers.
- Pas d'évitement entre ennemis (ils peuvent se pousser).
- Le blocage réduit les dégâts de toutes les directions.
- Les dégâts des ennemis sont décidés par la distance, pas par une collision de l'épée.
- Le boss utilise les mêmes animations que les ennemis, agrandies.
- Quelques arbres du pack de végétation utilisent un ancien shader (`Nature/Soft Occlusion`) : Unity affiche des avertissements à leur sujet dans la console de l'éditeur.
