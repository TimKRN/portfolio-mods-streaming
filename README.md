# Portfolio — mods & automatisation streaming

Profil **TimKRN** / **TiimRK** — projets personnels autour du game modding (C#, Lua, scripting Paradox) et de l’automatisation Twitch (APIs, TTS, moderation).

> Les builds jouables restent sur [Nexus Mods — TiimRK](https://www.nexusmods.com/profile/TiimRK/mods) (~3 900 téléchargements).  
> Ce dépôt met en avant le **code source** et l’**architecture**, sans secrets ni binaires tiers.

## Nexus Mods (publiés)

| Mod | Jeu | Rôle |
|---|---|---|
| [Alchemy - auto brew return on KCD2](https://www.nexusmods.com/kingdomcomedeliverance2/mods/3681) | Kingdom Come: Deliverance II | Autobrew + XP / maîtrise recettes (~3,8k DL) |
| [Ennemy Troops Recogniser](https://www.nexusmods.com/mountandblade2bannerlord/mods/14643) | Bannerlord | Contours / anneaux ennemis en combat |
| [Cheer Mod Reforged](https://www.nexusmods.com/mountandblade2bannerlord/mods/14506) | Bannerlord | Cheer d’armée + morale |
| [Army Composition Rebalance](https://www.nexusmods.com/mountandblade2bannerlord/mods/14502) | Bannerlord | Rebalance compositions IA par culture |
| [Become a Gladiator](https://www.nexusmods.com/mountandblade2bannerlord/mods/13336) | Bannerlord | Carrière de gladiateur |
| [Become a Gladiator — Eagle Rising](https://www.nexusmods.com/mountandblade2bannerlord/mods/13371) | Bannerlord | Variante Eagle Rising |

## Contenu de ce dépôt

```
mods/
  ck3/          Crusader Kings III (playstyles, traits héritables, blasons)
  kcd2/         AutoBrew (Lua / manifest)
  bannerlord/   Sources C# sélectionnées (Recogniser, Cheer, Army Composition…)
twitch/
  tts/          Pipeline TTS ElevenLabs + modération (sans clé API)
```

### Twitch / streaming

Chaîne : [twitch.tv/tiimrk](https://www.twitch.tv/tiimrk)

- Script TTS (`twitch/tts/Speak-ElevenLabs.ps1`) : appels API, file d’attente, modération, volume isolé
- **Aucune clé API** dans le dépôt — voir `secrets/elevenlabs.apikey.example`
- Config Streamer.bot / OBS / tokens : **volontairement exclus** (données sensibles)

### Crusader Kings III (en cours / locaux)

- `playstyles` — hub de playstyles configurable (UI FR/EN)
- `dynasty-heritable-traits` — héritage de traits congénitaux réglable
- `blasons-custom` — blasons / coats of arms

## Compétences illustrées

- Développement de mods (C# / Harmony, Lua, scripting Paradox)
- Conception produit joueur (MCM, UX, localisation FR)
- Intégrations API & automatisation (TTS, moderation, workflows)
- Livraison publique (Nexus, itérations de versions, support)

## Hors périmètre (volontaire)

- Mods téléchargés d’autres auteurs
- Dumps / décompilations de référence
- Secrets (ElevenLabs, Streamlabs, OAuth Streamer.bot)
- Projet applicatif confidentiel hors gaming

## Licence

Code original TimKRN — usage personnel / portfolio.  
Les jeux et moteurs restent la propriété de leurs éditeurs. Les mods Nexus restent soumis aux conditions Nexus Mods.
