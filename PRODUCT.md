# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

- **Clients** : recherchent des films à l'affiche, consultent les horaires et détails des séances, choisissent leurs sièges sur le plan de salle, réservent et téléchargent/impriment leurs billets avec QR code.
- **Caissiers** : vendent des places au guichet à partir des séances du jour, suivent le remplissage des salles et valident les billets à l'entrée (`Area Caisse`).
- **Administrateurs** : gèrent le catalogue des films (avec affiches), les salles, les séances, les tarifs, les événements, les utilisateurs et suivent l'activité via le tableau de bord statistique et les exports PDF/Excel (`Area Admin`).

## Product Purpose

CineManager est une application web complète de gestion de cinéma et de billetterie en français, avec tarification en dirham marocain (MAD).

## Positioning

Une interface unifiée reliant le parcours public client (catalogue, plan de salle interactif, billets QR imprimables) aux outils opérationnels temps réel du guichet et du back-office d'administration.

## Operating Context

- Interface entièrement en français (`lang="fr"`), devise **MAD**.
- Accès cloisonné par rôles ASP.NET Core Identity : `Client`, `Caissier`, `Administrateur`.
- Utilisation mixte : navigation grand public sur desktop/mobile, poste de caisse rapide pour les caissiers, écrans d'analyse et d'export pour les administrateurs, impression papier des billets QR.

## Capabilities and Constraints

- Stack imposée et conservée : **ASP.NET Core 8 MVC**, **Razor Views**, **Bootstrap 5**, **jQuery**, **Chart.js**.
- Conserver l'intégralité des routes, contrôleurs, attributs `asp-*`, noms de champs de formulaires, jetons anti-CSRF et sélecteurs JavaScript existants (`#chartFrequentation`, `#chartRecettes`, `#chartOccupation`, `#dashboard-config`, `.seat-btn`, etc.).
- Ne pas inventer de fonctionnalités ou de données commerciales absentes du backend.

## Product Principles

1. **Lisibilité opérationnelle immédiate** : les horaires, tarifs en MAD, statuts de sièges et indicateurs clés doivent se lire d'un coup d'œil.
2. **Cohérence inter-rôles** : une seule grammaire visuelle traverse le catalogue client, le guichet caissier et le back-office administrateur.
3. **Contraste et accessibilité** : chaque texte, lien de navigation, bouton et badge respecte un contraste élevé (≥ 4,5:1).
4. **Impression et terrain** : les billets QR sont conçus pour s'imprimer proprement ; les tableaux et plans de salle restent exploitables sur écran large comme sur mobile.
