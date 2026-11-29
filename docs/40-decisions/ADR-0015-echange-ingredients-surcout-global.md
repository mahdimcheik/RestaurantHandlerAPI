# ADR-0015 — Échange libre d'ingrédients au surcoût global

**Statut :** Accepté
**Date :** 2026-11-29

Remplace, pour la commande, la règle « un remplaçant par ingrédient » d'[ADR-0012](ADR-0012-remplacements-prix-ingredient.md).
Les prix de référence et la case « proposé en remplacement » restent ceux d'ADR-0012.

## Contexte

Un remplacement associait un ingrédient retiré à un seul remplaçant, avec un surcoût calculé
paire par paire. Le client ne pouvait ni remplacer un ingrédient par deux, ni doubler un
ingrédient de la composition (le serveur refusait un remplaçant identique). Un retrait cher ne
compensait pas non plus un ajout cher fait sur un autre ingrédient. Sur la fiche, une liste
déroulante par ingrédient prenait beaucoup de place.

## Décision

- Le client fait un **échange** dans un dialogue « Modifier les ingrédients » :
  - à gauche, la composition, cochée : décocher retire un ingrédient retirable ;
  - à droite, les ingrédients à ajouter, décochés : les ingrédients proposés en remplacement,
    et les ingrédients de la composition (les cocher les double).
- La sélection est **libre** : on peut retirer sans rien ajouter, ou ajouter plus qu'on ne
  retire. Chaque ingrédient est ajouté au plus une fois.
- Le panier envoie un `Remove` par retrait et un `Supplement` par ajout. `Supplement` est
  accepté si l'ingrédient est dans la composition, ou s'il est proposé en remplacement, non
  archivé et disponible.
- Le surcoût de la ligne vaut `max(0, Σ prix des ajouts − Σ prix des retraits)`. Le prix ne
  baisse jamais. Les retraits forment un crédit que les ajouts consomment dans l'ordre :
  chaque modification `Supplement` porte la part non couverte, donc la somme des snapshots
  donne le surcoût global (`SwapPolicy`).
- Un retrait imposé par une rupture compte dans le crédit.
- `Replace` reste accepté pour les paniers enregistrés avant ce changement. Une paire `Replace`
  garde son surcoût propre et n'entre pas dans le crédit. Le client relit un ancien `Replace`
  comme un retrait suivi d'un ajout, et ne l'envoie plus.

## Conséquences

- Pas de changement de schéma ni d'OpenAPI : `ModificationType.Supplement` existait déjà.
- Ticket, cuisine et reçu affichent « Sans X » et « + Y » (snapshots).
- Les statistiques comptent les ajouts comme des suppléments, déjà le cas pour `Supplement`.
- Le surcoût affiché dans le dialogue est indicatif : le serveur le recalcule (R2).
- Les suppléments payants d'un groupe d'options (ADR-0012) restent possibles et ne participent
  pas au crédit de l'échange.
