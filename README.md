# SpaceScavenger

Projet de jeu 2D réalisé avec Unity, actuellement en cours de développement.

Le projet comprend notamment des systèmes de canon et de projectiles, de génération procédurale d'épaves, de ressources et d'interface. Leur contenu et leur fonctionnement sont susceptibles d'évoluer pendant le développement.

## Configuration requise

- Unity **6000.3.27f1**.
- Unity Hub pour installer cette version et ouvrir le projet.
- Git pour cloner le dépôt.

Les dépendances Unity sont déclarées dans `Packages/manifest.json` et verrouillées dans `Packages/packages-lock.json`. Elles comprennent notamment Universal Render Pipeline, Input System, Cinemachine et les packages Unity 2D. Unity Package Manager les résout à l'ouverture du projet.

## Cloner le projet

```powershell
git clone https://github.com/Cookie-SamaCreator/SpaceScavenger.git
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
