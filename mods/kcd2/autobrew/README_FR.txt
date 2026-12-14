AutoBrew — Kingdom Come Deliverance 2 (1.3.4)
==============================================

Unlock:
  Craft n'importe quelle qualite (Q1 a Q4) a l'etabli d'alchimie.
  Loot / achat ne debloquent PAS Autobrew (uniquement le craft a la table).
  Autobrew produit ensuite la qualite max que tu as maitrisee (Q1/Q2/Q3/Q4).
  La maitrise est sauvee avec ta partie (perk cache).

XP alchimie (Autobrew reussi uniquement):
  Q1 = 80, Q2 = 90, Q3 = 100, Q4 = 110 (defaut 100).
  Echec (pas maitrise / ingredients) = 0 XP.

Fix 1.3.1 / 1.3.2:
  Tracking maitrise plus robuste (re-entree rapide a l'etabli).
  Unlock aussi en craft a l'aveugle (sans ouvrir le livre).
  Grace unlock allongee (~8s) apres sortie d'etabli.

Fix 1.3.3:
  Yield AutoBrew: Matter I/II. HasPerk arbre alchimie est unreliable.
  Auto: apprend +N au prochain craft MANUEL a l'etabli (puis sauvegarde).
  Ou: autobrew matter 2 (force +2, sauvegarde).

Fix 1.3.4:
  Detection recettes: preferer le set d'herbes exact (fix camomille vs
  recettes "superset" genre Aether Oil si une herbe fantome reste a l'etabli).
  F9 + hint aussi sur alchemy_reading (livre ouvert), pas seulement alchemy.

Flux Autobrew:
  1. Ouvre le livre, choisis une recette
  2. Maintiens Prefparer (E) — les herbes apparaissent a l'etabli
  3. Brassage auto. [F9] — craft 1x si maitrisee

Les herbes (fraiches ou sechees) viennent de l'inventaire.
Les bases (eau/vin/huile/spiritueux) restent sur la table (non consommees).

Installation
------------
Glisse AutoBrew-1.3.4.zip dans Vortex (id: autobrew), deploy, relance.

Console
-------
  autobrew              Craft la recette preparee
  autobrew list         Liste les recettes maitrisees
  autobrew reset <nom>  Retire la maitrise d'une recette
  autobrew reset all    Retire toutes les maitrises
  autobrew unlock <nom> [1-4]  Force unlock (debug)
  autobrew matter       Probe detection Matter I/II
  autobrew matter 2     Force +2 yield (Matter II) si auto-detect echoue
  autobrew matter auto  Revient a la detection auto
  autobrew scan         Debug: potions en inventaire (sans unlock)
  autobrew <nom|id>     Craft cette recette
  autobrew_debug        Affiche herbes + maitrise Q1-Q4

Compat: remplace defaultProfile.xml + defaultActionHelp.xml (ajoute alch_autobrew).

Recettes (31): absintium, aesop, aetherOil, antiInflamatoryPotion, antiPlaguePotion, antidote, archer, bane, bard, chamomile_decoction, embrocation, energy, fever, fevertonic, hair_o_dog, hooch, longWeak, marigold_decoction, nighthawk, painkiller, painterMedicine, paralysis, respec, shortStrong, shot_ball, shot_scatter, sleep, sneak, soap, stamina, vitality
