# Ennemy Troops Recogniser

Mod Bannerlord qui dessine un **contour coloré sur les ennemis proches**, pour les distinguer dans la mêlée **sans pastilles UI**.

## Comportement

- Modes visuels séparés : **mêlée** / **distance en main** / **visée** (défaut : contour corps / contour corps / anneau tête)
- Distances adaptatives : mêlée / arc+arbalète / armes de jet, avec ou sans visée
- LOS caméra + bascule auto FPS / 3e personne
- Couleur séparée pour les **fuyards** (orange par défaut)
- MCM + trad FR

L’API ne permet pas un contour depth-tested partiel sur un mesh skinné.

## Prérequis

- Mount & Blade II: Bannerlord **v1.5.7**
- Harmony, ButterLib, MCM

## Installation (Vortex)

```powershell
.\pack-release.ps1
```

Zip : `dist\EnnemyTroopsRecogniser-vX.Y.Z.zip`  
Désactiver `Highlight Enemies in Battle` en parallèle.

## Crédits

Idée de base inspirée de **Highlight Enemies in Battle** (Off the Clock).  
Réécriture indépendante.
