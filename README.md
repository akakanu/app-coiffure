# AppCoiffure

[![CI](https://github.com/akakanu/app-coiffure/actions/workflows/ci.yml/badge.svg)](https://github.com/akakanu/app-coiffure/actions/workflows/ci.yml)

Application web de gestion d'un salon de coiffure : vitrine publique, espace client (réservations, galerie, commentaires) et administration (employés, rôles, produits et stock).

Ce dépôt raconte deux histoires :

1. **Un projet d'équipe de 2020**, réalisé en fin de session du cours 420-669 (Équipe 5), en ASP.NET Core 2.2 MVC et MySQL.
2. **Sa modernisation en 2026**, un entraînement DevOps de bout en bout : migration vers .NET 10, correction des failles, conteneurisation, infrastructure en code, CI/CD, puis déploiement en production sur un VPS. Chaque étape est arrivée par une [pull request](https://github.com/akakanu/app-coiffure/pulls?q=is%3Apr) qui explique ses choix et les alternatives écartées.

> La démo a été déployée sur `https://coiffure.akale.ovh`, vérifiée, puis arrêtée à la fin de l'entraînement. Tout se reconstruit à partir de ce dépôt : voir [docs/deploiement.md](docs/deploiement.md).

## Fonctionnalités

| Rôle | Ce qu'il peut faire |
|---|---|
| Visiteur | Consulter l'accueil, les services et la boutique, créer un compte |
| Client | Réserver, modifier ou annuler ses rendez-vous, publier dans la galerie, commenter |
| Employé | Accéder au tableau de bord, gérer les produits et le stock de la boutique |
| Administrateur | Tout ce que fait l'employé, plus la gestion des employés et des rôles |

## La modernisation de 2026

| | 2020 | 2026 |
|---|---|---|
| Plateforme | ASP.NET Core 2.2 (plus supportée depuis 2019) | **.NET 10 LTS**, hébergement minimal |
| Accès MySQL | Pomelo, `EnsureCreated()` qui contournait les migrations | Pilote officiel d'Oracle, migrations EF Core appliquées au démarrage |
| Secrets | Mot de passe MySQL `root` et mot de passe admin écrits dans le code | Aucun secret dans le dépôt : user-secrets en local, secrets GitHub en production |
| Sécurité | Un simple GET donnait le rôle Admin à n'importe quel compte, un client pouvait supprimer les rendez-vous des autres | Autorisations par rôle et par propriétaire, jeton anti-falsification sur tous les POST, verrouillage après 5 échecs, envois d'images filtrés |
| Interface | Bibliothèques chargées depuis des CDN disparus, jQuery en double, pages cassées | Bibliothèques servies en local avec SRI, pages réparées |
| Tests | Aucun | Tests d'intégration sur un vrai MySQL : migrations, pages, autorisations, failles corrigées |
| Livraison | Visual Studio, poste local | Image Docker, Terraform, déploiement continu avec retour arrière |

## Architecture de production

```
GitHub (CI/CD)
  ci.yml       formatage, build sans avertissement, tests sur MySQL 8.4, SonarQube,
               image Docker scannée par Trivy et testée par compose, publication sur GHCR
  deploy.yml   après une CI verte sur main : terraform apply, tests de fumée HTTPS,
               retour arrière automatique en cas d'échec
                  │ état Terraform : GitLab (verrouillage, historique)
                  │ provider ovh    → coiffure.akale.ovh → VPS
                  │ provider docker → ssh://deploy@VPS
                  ▼
VPS OVH (Ubuntu 22.04, SSH par clé uniquement, ufw, fail2ban)
  réseau front   caddy (80/443, Let's Encrypt, HSTS, HTTP/3) → app:8080
  réseau back    app → mysql (réseau interne, sans accès à Internet)
  volumes        base, galerie, clés de chiffrement, certificats (protégés contre la destruction)
```

## Stack

- **Application** : ASP.NET Core 10 MVC et Razor Pages, Identity, Entity Framework Core, MySQL 8.4
- **Conteneur** : image `aspnet:10.0-noble-chiseled` (sans shell, non root), sonde de santé intégrée
- **Qualité** : analyseurs .NET (avertissements bloquants en CI), `dotnet format`, xUnit, couverture, SonarQube Cloud, Dependabot
- **Infrastructure** : Terraform (providers `ovh` et `kreuzwerker/docker`), Caddy, GitHub Actions, GHCR

## Lancer l'application

**Dans un Codespace** (rien à installer) : sur ce dépôt, **Code > Codespaces > Create codespace on main**, puis dans le terminal :

```bash
docker compose -f compose.dev.yml up --build
```

L'application s'ouvre sur le port 8080. Comptes de développement : `Admin` / `Dev-Admin-2026!` et `demo` / `Dev-Demo-2026!`. Ces mots de passe ne servent qu'à la base jetable de développement.

**En local sans Docker** (SDK .NET 10 et un MySQL 8.4) :

```bash
cd src/AppCoiffure
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "server=localhost;database=appcoiffure;user=...;password=..."
dotnet user-secrets set "Seed:AdminPassword" "..."
dotnet run
```

**Tests** : ils ont besoin d'un MySQL, fourni par la CI. En local, ils sont ignorés sans `MYSQL_TEST_CONNECTION`.

```bash
MYSQL_TEST_CONNECTION="server=127.0.0.1;port=3306;user=root;password=..." dotnet test
```

## Structure

```
src/AppCoiffure/     application (contrôleurs, vues, Identity, migrations)
tests/               tests d'intégration (WebApplicationFactory et MySQL)
infra/               Terraform : DNS OVH et conteneurs du VPS
ops/                 sauvegarde et restauration MySQL (script et timer systemd)
.github/             CI, déploiement, release, Dependabot, modèle de PR
docs/                guide de déploiement et d'exploitation
```

## Crédits

- **2020** : projet de fin de session du cours 420-669, réalisé par l'**Équipe 5** (initiales SL, JC, AL et ED) : conception, base de données et application d'origine.
- **2026** : modernisation, sécurité, conteneurisation, infrastructure et CI/CD par [akakanu](https://github.com/akakanu), avec l'assistance de Claude Code.
