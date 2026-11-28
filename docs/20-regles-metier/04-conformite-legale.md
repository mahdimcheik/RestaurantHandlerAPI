# Conformité légale

> Ce document recense les obligations identifiées ; il **ne remplace pas** l'avis d'un
> expert-comptable. Chaque point marqué « à valider » figure dans les
> [questions ouvertes](../50-feuille-de-route/02-questions-ouvertes.md).

## 1. Logiciel de caisse (loi anti-fraude TVA)

**Règle :** un assujetti à la TVA qui enregistre les paiements de clients particuliers dans un
logiciel ou système de caisse doit utiliser un système satisfaisant aux conditions
d'**inaltérabilité, sécurisation, conservation et archivage** (CGI art. 286, I-3° bis),
justifié par une **certification** (NF525 ou équivalent LNE). L'attestation individuelle de
l'éditeur n'est plus admise depuis la loi de finances 2025 *(à valider)*. Sanction : amende par
système non conforme.

**Décision V1** ([ADR-0013](../40-decisions/ADR-0013-paiement-en-ligne-seul.md), qui remplace
[ADR-0006](../40-decisions/ADR-0006-caisse-certifiee-tierce-v1.md)) :

- l'application n'enregistre **aucun encaissement sur place** : plus de comptoir, plus de
  paiement au retrait. Une vente faite au comptoir du restaurant passe par sa propre caisse
  (certifiée), hors de l'application ;
- l'application **ne fait pas office de caisse** : ses statistiques sont des indicateurs de
  pilotage ;
- les paiements **en ligne** via SumUp, seul moyen de paiement de l'application, sont des
  ventes à distance encaissées par un prestataire de paiement ; leur traitement fiscal
  (enregistrement dans une caisse certifiée ou non, justificatif à délivrer) est **à valider**.

Il n'y a plus de double saisie dans l'application.

**V2 — caisse maison certifiée :** journal des ventes chaîné et signé, clôtures journalières /
mensuelles / annuelles (« Z »), tickets numérotés, gestion des annulations par écritures
négatives, archivage 6 ans, impression ePOS/WebPRNT, puis audit de certification. Pour ne pas
tout refaire, la V1 respecte déjà : snapshots immuables, historique des statuts, aucune
suppression physique de commande.

## 2. Ticket et justificatif

- Depuis 2023, le ticket de caisse n'est plus imprimé systématiquement mais **reste dû à la
  demande** du client : pour une vente au comptoir (hors application), il vient de la caisse du
  restaurant.
- Paiement en ligne : la page reçu ([US-E05-5](../10-cahier-des-charges/E05-paiement.md#us-e05-5--délivrer-un-justificatif-de-paiement-en-ligne))
  porte les mentions utiles ; contenu exact **à valider**.
- Affichage obligatoire des prix TTC (carte en ligne comprise).

## 3. TVA en restauration à emporter

| Cas courant | Taux usuel |
|---|---|
| Aliments à consommer immédiatement (sandwichs, burgers, plats chauds) | 10 % |
| Boissons non alcoolisées | 10 % |
| Produits conditionnés pouvant être conservés (ex. canette fermée, dessert emballé) | 5,5 % ou 10 % selon le produit |
| Boissons alcoolisées | 20 % |

Chaque produit porte son taux ; **le taux par produit et la ventilation de TVA d'un menu
mêlant plusieurs taux sont à valider** avec l'expert-comptable. Le modèle permet un taux par
menu ; une ventilation par composant pourrait être nécessaire.

## 4. Allergènes (règlement UE 1169/2011 « INCO »)

L'information sur les **14 allergènes** est **obligatoire** pour les denrées non
préemballées, y compris en vente à distance où elle doit être disponible **avant** l'achat.
Depuis le 2026-11-28, l'application porte un **guide allergènes par produit**
([US-E02-8](../10-cahier-des-charges/E02-carte.md#us-e02-8--afficher-les-allergènes)) :

- en ligne : allergènes affichés avant l'achat sur chaque fiche produit, carte et choix de menu,
  et tableau complet sur `/allergenes` ; un produit non renseigné invite à demander au restaurant ;
- sur place : affichage ou classeur à disposition (le tableau de `/allergenes` peut être imprimé) ;
- le Manager reste **responsable de l'exactitude** du guide : il coche pour chaque produit les
  allergènes de toutes les options proposées, et le met à jour à chaque changement de recette ou
  de fournisseur. Les traces ne sont pas gérées ; la page invite à prévenir le restaurant en cas
  d'allergie sévère. Suffisance de ce dispositif : **à valider** (question ouverte 8).

## 5. Données personnelles (RGPD)

- Données collectées : identité, e-mail, téléphone, historique de commandes. Base légale :
  exécution du contrat (commande) ; pas de prospection en V1.
- Politique de confidentialité et CGU/CGV acceptées à l'inscription (consentements du socle) :
  cases à cocher pour l'inscription par e-mail ; pour Google, mention explicite sous le bouton
  dont le clic vaut acceptation (horodatée par `TermsAcceptedAt` et `TermsVersion`).
- Effacement : anonymisation du compte, conservation des commandes (obligation comptable
  10 ans pour les pièces).
- Sous-traitants : hébergeur (VPS), SumUp, Google (connexion), stockage objet OVH.
- Pas de cookie tiers de mesure d'audience en V1 (sinon : bandeau de consentement).

## 6. CGV de vente en ligne

À rédiger (hors code) : identité du vendeur, prix TTC, modalités de retrait, de paiement (carte
bancaire en ligne uniquement), d'annulation et de remboursement, non-application du droit de
rétractation aux denrées périssables (C. consom. L221-28), médiation de la consommation.

Annulation ([ADR-0013](../40-decisions/ADR-0013-paiement-en-ligne-seul.md)) : le client
n'annule pas en ligne ; il appelle le restaurant ou le demande sur place, et le restaurant
rembourse la carte. La section correspondante de la page CGV le dit déjà ; délais et conditions
de remboursement restent à compléter.

## 7. Facturation électronique

- **Calendrier :** réception des factures électroniques obligatoire pour toutes les entreprises
  au 1er septembre 2026 ; émission obligatoire pour les TPE et PME au 1er septembre 2027
  *(à valider)*. Les factures passent par une **plateforme agréée** (PA).
- **B2B seulement :** une facture électronique n'est due que pour une vente à une entreprise.
  Les ventes aux particuliers relèvent de l'**e-reporting** (transmission des données de
  vente), hors périmètre actuel (question 18).
- **Dans l'application** ([ADR-0014](../40-decisions/ADR-0014-facturation-electronique-interface.md),
  [US-E05-6](../10-cahier-des-charges/E05-paiement.md#us-e05-6--demander-une-facture-professionnelle)) :
  un client professionnel renseigne SIREN, raison sociale, n° de TVA et adresse de
  facturation, puis coche « facture » au panier. La demande, figée au paiement, attend d'être
  transmise à la plateforme, qui n'est pas encore choisie (question 16).
- **Mentions nouvelles** prévues par la réforme et portées par le document transmis : SIREN
  de l'acheteur, catégorie d'opération (livraison de biens), option pour la TVA sur les débits
  *(à valider)*.
- **Numérotation** : suite chronologique continue, sans trou ; qui la tient (la plateforme ou
  l'application) reste à décider (question 17).

