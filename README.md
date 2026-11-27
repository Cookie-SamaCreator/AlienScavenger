<a id="francais"></a>

# SpaceScavenger

[⬇️ English version below](#english-version)

Projet de jeu 2D réalisé avec Unity, actuellement en cours de développement.

Le projet comprend notamment des systèmes de canon et de projectiles, de génération procédurale d'épaves, de ressources et d'interface. Leur contenu et leur fonctionnement sont susceptibles d'évoluer pendant le développement.

## Configuration requise

- Unity **6000.3.27f1**.
- Unity Hub pour installer cette version et ouvrir le projet.
- Git pour cloner le dépôt.

Les dépendances Unity sont déclarées dans `Packages/manifest.json` et verrouillées dans `Packages/packages-lock.json`. Elles comprennent notamment Universal Render Pipeline, Input System, Cinemachine et les packages Unity 2D. Unity Package Manager les résout à l'ouverture du projet.

## Cloner le projet

```powershell
git clone https://github.com/Cookie-SamaCreator/AlienScavenger.git
```

Le dépôt doit contenir le projet publié pour que le clonage fournisse les fichiers Unity.

## Ouvrir et lancer le jeu

1. Installe Unity **6000.3.27f1** avec Unity Hub.
2. Dans Unity Hub, sélectionne **Add project from disk** et choisis le dossier cloné.
3. Ouvre le projet avec la version Unity indiquée.
4. Ouvre `Assets/Scenes/TitleScreen_Scene.unity` et appuie sur **Play** dans l'éditeur.

Les scènes activées pour le build sont, dans l'ordre :

1. `Assets/Scenes/TitleScreen_Scene.unity`
2. `Assets/Scenes/MainMenu_Scene.unity`
3. `Assets/Scenes/Game_Scene.unity`

## Structure du projet

- `Assets/` : scènes, scripts, ressources et autres assets du jeu.
- `Packages/` : manifeste et verrouillage des packages Unity.
- `ProjectSettings/` : paramètres du projet Unity.

Les dossiers générés par Unity, dont `Library/`, `Temp/` et `Builds/`, ne sont pas versionnés. Ils sont recréés localement par l'éditeur ou lors de la production d'un build.

## État du projet

Le jeu est en développement. Les systèmes, scènes et instructions pourront changer au fil des mises à jour.

---

<a id="english-version"></a>

# SpaceScavenger (English)

[⬆️ French version above](#francais)

A 2D game project developed with Unity and currently under development.

The project includes cannon and projectile systems, procedural wreck generation, resource management, and a user interface. Their content and behavior may evolve during development.

## Requirements

- Unity **6000.3.27f1**
- Unity Hub to install this version and open the project
- Git to clone the repository

The Unity dependencies are declared in `Packages/manifest.json` and locked in `Packages/packages-lock.json`. They include, among others, the Universal Render Pipeline, Input System, Cinemachine, and the Unity 2D packages. Unity Package Manager resolves them when the project is opened.

## Clone the project

```powershell
git clone https://github.com/Cookie-SamaCreator/AlienScavenger.git
```

The repository must contain the published project files for the clone to provide the Unity project.

## Open and run the game

1. Install Unity **6000.3.27f1** through Unity Hub.
2. In Unity Hub, select **Add project from disk** and choose the cloned folder.
3. Open the project with the specified Unity version.
4. Open `Assets/Scenes/TitleScreen_Scene.unity` and press **Play** in the editor.

The scenes enabled in the build settings are, in order:

1. `Assets/Scenes/TitleScreen_Scene.unity`
2. `Assets/Scenes/MainMenu_Scene.unity`
3. `Assets/Scenes/Game_Scene.unity`

## Project structure

- `Assets/`: scenes, scripts, resources, and other game assets.
- `Packages/`: Unity package manifest and lock file.
- `ProjectSettings/`: Unity project settings.

Generated Unity folders, including `Library/`, `Temp/`, and `Builds/`, are not versioned. They are recreated locally by the editor or during build production.

## Project status

The game is under development. Systems, scenes, and instructions may change as updates are released.
