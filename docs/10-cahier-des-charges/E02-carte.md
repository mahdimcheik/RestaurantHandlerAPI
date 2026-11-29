# E02 — Carte

Modèle ([modèle](../30-technique/02-modele-donnees.md)) et API faits en J1 ; aucun écran.
Toutes les écritures sont réservées au Manager.

### US-E02-1 — Consulter la carte

En tant que visiteur, je veux voir la carte par catégorie afin de choisir ce que je commande.

**Priorité :** V1
**État :** Partielle
**Avancement :** API faite en J1 (`GET /menu`, cache invalidé à chaque écriture) ; écran client en J4.

**Critères d'acceptation**
- Les catégories actives s'affichent dans l'ordre `Position` ; les produits actifs de chacune,
  dans leur ordre.
- Chaque produit montre nom, description, photo, prix TTC.
- Les menus actifs ont leur propre rubrique avec leurs emplacements et options.
- Un produit en rupture (cf. [E03](E03-ouverture-ruptures.md)) est grisé et non ajoutable.
- Les éléments archivés ou inactifs n'apparaissent jamais côté client.
- La carte publique est servie depuis le cache et invalidée à chaque écriture Manager.

### US-E02-2 — Gérer les catégories

En tant que Manager, je veux créer, modifier, réordonner, désactiver une catégorie afin
d'organiser la carte.

**Priorité :** V1
**État :** Partielle
**Avancement :** API faite en J1 (`/manage/categories`) ; glisser-déposer en J5.

**Critères d'acceptation**
- Le nom est unique et obligatoire (64 caractères max).
- Le réordonnancement se fait par glisser-déposer et enregistre toutes les positions d'un coup.
- Une catégorie contenant des produits actifs ne peut pas être archivée.

### US-E02-3 — Gérer les produits

En tant que Manager, je veux créer et modifier un produit (nom, description, photo, nature,
catégorie, prix TTC, taux de TVA, position) afin de tenir la carte à jour.

**Priorité :** V1
**État :** Partielle
**Avancement :** API faite en J1 (`/manage/products`, photo WebP publique) ; écran en J5.

**Critères d'acceptation**
- Le prix est saisi en euros et stocké en centimes ; il est ≥ 0.
- Le taux de TVA est choisi dans une liste fermée (5,5 %, 10 %, 20 %) — cf.
  [conformité](../20-regles-metier/04-conformite-legale.md).
- La photo passe par le stockage objet (taille et format validés) ; elle peut être retirée
  (`DELETE …/image`, comme pour les catégories, menus, groupes, choix et le logo).
- Un changement de prix ne modifie aucune commande existante (snapshot).
- Un produit utilisé dans des commandes n'est jamais supprimé, seulement **archivé**.

### US-E02-4 — Gérer les ingrédients

En tant que Manager, je veux gérer la liste des ingrédients (nom, prix de référence, proposé en
remplacement, photo) afin de décrire les compositions et de chiffrer les remplacements.

**Priorité :** V1
**État :** Partielle
**Avancement :** API faite en J1 (`/manage/ingredients`) ; écran back-office fait (client,
`/gestion/ingredients` : ajout, recherche, modification du nom, du prix et de la case « proposé
en remplacement », photo (envoi, retrait, vignette dans la liste), rupture, archivage ; création
rapide depuis la fiche produit).

**Critères d'acceptation**
- Le nom est unique.
- Un ingrédient peut être marqué indisponible (rupture) sans être supprimé.
- Le prix de référence (≥ 0, 0 par défaut) sert uniquement au surcoût des remplacements
  ([ADR-0012](../40-decisions/ADR-0012-remplacements-prix-ingredient.md)).
- « Proposé en remplacement » (vrai par défaut) se décoche pour la pâte, le pain…
- Photo facultative (`POST`/`DELETE /manage/ingredients/{id}/image`, même contrôle et format
  que les produits), affichée sur la carte publique avec la composition et les remplacements.

### US-E02-5 — Définir la composition d'un produit

En tant que Manager, je veux choisir les ingrédients d'un produit et indiquer lesquels sont
retirables (donc remplaçables) afin que le client personnalise sa commande. Les suppléments se
proposent par un groupe d'options facultatif ([US-E02-9](#us-e02-9--définir-les-groupes-doptions-et-les-proposer-sur-les-produits)).

**Priorité :** V1
**État :** Partielle
**Avancement :** API faite en J1 (`PUT /manage/products/{id}/composition`) ; section « Composition »
de la fiche produit faite (client, `/gestion/produits/:id`).

**Critères d'acceptation**
- Un ingrédient ne figure qu'une fois dans une composition.
- Un ingrédient retirable se retire gratuitement ou se remplace par n'importe quel ingrédient
  proposé en remplacement, au surcoût `max(0, écart de prix de référence)` (R4).

### US-E02-6 — Gérer les menus

En tant que Manager, je veux créer un menu à prix fixe composé d'emplacements (ex. Plat,
Accompagnement, Boisson) proposant chacun des produits, avec un surcoût par option, afin de
vendre des formules.

**Priorité :** V1
**État :** Complète
**Avancement :** API faite en J1 (`/manage/menus`, emplacements, options) ; écran fait en J5
(`/gestion/menus`).

**Critères d'acceptation**
- Chaque emplacement a un libellé, une position unique dans le menu, un minimum et un maximum
  de choix (`0 ≤ min ≤ max`).
- Une option ne référence qu'un produit actif.
- Le menu a son propre taux de TVA (cf. question ouverte sur la ventilation de TVA des menus).
- Le menu peut proposer des groupes d'options partagés sur le menu entier (suppléments), dans
  l'ordre voulu et avec des bornes propres (`PUT /manage/menus/{id}/option-groups`, même corps
  que pour un produit) ; le client les choisit en dernière étape, facturés en plus du prix du
  menu (R5).

### US-E02-7 — Prévisualiser la carte

En tant que Manager, je veux voir la carte telle que le client la verra afin de vérifier mes
modifications avant le service.

**Priorité :** V2
**État :** Absente

**Critères d'acceptation**
- La prévisualisation inclut les éléments inactifs, signalés comme tels.

### US-E02-8 — Afficher les allergènes

En tant que client, je veux connaître les allergènes d'un produit afin de commander sans risque.

**Priorité :** V1 (avancée de V2, risque R3)
**État :** Faite (2026-11-28)

**Critères d'acceptation**
- Guide allergènes au back-office (`/gestion/allergenes`) : une grille produits × 14 allergènes
  réglementaires (annexe II du règlement INCO), groupée par catégorie, où le Manager coche ce
  que **contient** chaque produit, **toutes ses options proposées comprises** (pains, sauces,
  suppléments, remplacements). Les traces (contamination croisée) ne sont pas gérées.
- Saisie **par produit**, pas par ingrédient : un produit porte sa propre liste
  (`Product.Allergens`). Un produit jamais enregistré est « non renseigné »
  (`AllergensUpdatedAt` nul), distinct d'une liste vide (« aucun allergène réglementaire »).
- `PUT /manage/products/allergens` enregistre plusieurs lignes en une fois (Manager) ;
  `GET /menu` expose `allergens` et `allergensKnown` pour chaque produit.
- Affichage client : fiche produit, cartes de `/carte` et `/commander`, choix des menus, et page
  `/allergenes` (tableau complet par rubrique, puis menus choix par choix). Non renseigné =
  « À demander au restaurant ». Toujours en toutes lettres, jamais par la couleur seule.

### US-E02-9 — Définir les groupes d'options et les proposer sur les produits

En tant que Manager, je veux définir des choix dans une liste (pain d'un sandwich, sauces, taille
d'une pizza), avec un minimum, un maximum et un surcoût éventuel par choix, et les
proposer sur plusieurs produits, afin que le client compose son plat sans passer par la
composition.

**Priorité :** V1
**État :** Partielle
**Avancement :** API faite : groupes partagés (`/manage/option-groups`), groupes proposés par
produit (`PUT /manage/products/{id}/option-groups`), carte publique, commande ; écran du
back-office en cours (client, `/gestion/options`).

**Critères d'acceptation**
- Un groupe est **partagé** : il se définit une fois (`/manage/option-groups`) et se propose sur
  autant de produits que voulu. Le modifier le modifie pour tous ces produits.
- Chaque produit choisit ses groupes et leur ordre d'affichage en un seul appel
  (`{ optionGroups: [{ optionGroupId, rules? }] }`) ; un groupe archivé ou inconnu est refusé.
- Un produit peut redéfinir min, max et choix inclus d'un groupe (`rules`) : une seule liste
  « Ingrédients » sert à la pizza 3 ingrédients et à la pizza 5 ingrédients. Le minimum doit
  rester atteignable ; modifier le groupe est refusé s'il ne l'est plus pour un produit.
- Un groupe peut autoriser plusieurs fois le même choix (`maxPerChoice`, 1 par défaut) : « double
  jambon + œuf » compte pour 3 ingrédients.
- Le libellé d'un groupe est unique parmi les groupes non archivés.
- Les choix d'un groupe sont remplacés en un seul appel, dans l'ordre d'affichage ; un choix
  retiré est archivé, jamais supprimé.
- Un groupe se propose aussi sur un menu entier (suppléments, US-E02-6), avec les mêmes bornes
  propres ; le détail d'un groupe indique combien de produits et de menus le proposent.
- Un groupe proposé sur un produit ou un menu non archivé ne peut pas être archivé ; l'archivage
  est définitif.
- Un groupe a un libellé, `0 ≤ min ≤ max`, au moins `min` unités possibles (choix × fois par choix) ;
  seul le surcoût propre de chaque choix est facturé, autant de fois qu'il est pris.
- Un choix a un nom unique dans son groupe, un surcoût ≥ 0 (ex. +3 € pour la grande taille) et
  peut être lié à un ingrédient : la rupture de l'ingrédient grise le choix.
- Un ingrédient lié à un choix d'un groupe non archivé ne peut pas être archivé.
- Groupes et choix peuvent avoir une photo (même contrôle et format que les produits),
  envoyée à part (`POST /manage/option-groups/{id}/image`, `…/choices/{choiceId}/image`) et
  conservée quand les choix sont remplacés. Un choix lié à un ingrédient et sans photo propre
  affiche sur la carte celle de l'ingrédient, lue à l'affichage (rien n'est recopié) ; le détail
  back-office la donne à part (`ingredientImageUrl`).
- Exemples : « Pain » 1 parmi baguette / pita ; « Sauces » 0 à 3, sauce truffe +1 € ;
  « Taille » 1 parmi 29 cm / 33 cm (+3 €).
