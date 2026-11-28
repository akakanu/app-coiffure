# Déploiement et exploitation

Ce guide permet de reconstruire la production d'AppCoiffure à partir de zéro, de la faire vivre, puis de l'arrêter. L'architecture est résumée dans le [README](../README.md#architecture-de-production).

## 1. Comptes et accès nécessaires

| Service | Usage | Ce qu'il faut |
|---|---|---|
| VPS (OVH) | Héberge les conteneurs | Ubuntu avec Docker, un accès `sudo` pour la préparation |
| OVH API | Enregistrement DNS `coiffure.akale.ovh` | Clé créée sur `https://ca.api.ovh.com/createToken`, limitée à la zone : `GET`, `POST`, `PUT` et `DELETE` sur `/domain/zone/akale.ovh/*`, plus `GET` sur `/domain/zone/akale.ovh` |
| GitLab | État Terraform (verrouillage, historique) | Un projet privé vide et un jeton avec la portée `api` |
| SonarQube Cloud | Analyse de chaque PR | Projet importé, **analyse automatique désactivée**, jeton |
| GitHub | Code, CI/CD, registre GHCR | Les secrets et variables ci-dessous |

> **Pourquoi GitLab et pas HCP Terraform ?** La création d'une organisation HCP a été refusée (limite d'organisations gratuites atteinte). GitLab héberge l'état Terraform gratuitement, avec verrouillage.

### Secrets GitHub (Settings > Secrets and variables > Actions)

| Secret | Contenu |
|---|---|
| `SONAR_TOKEN` | Jeton SonarQube Cloud |
| `GITLAB_TOKEN` | Jeton GitLab (portée `api`). **À renouveler avant son expiration**, sinon Terraform échoue |
| `OVH_APPLICATION_KEY`, `OVH_APPLICATION_SECRET`, `OVH_CONSUMER_KEY` | Clé API OVH limitée à la zone |
| `VPS_SSH_KEY` | Clé privée ed25519 de l'utilisateur `deploy` |
| `VPS_KNOWN_HOSTS` | Empreinte du serveur : `ssh-keyscan -t ed25519 <ip>`, à **comparer** avec celle connue avant de l'enregistrer |
| `MYSQL_ROOT_PASSWORD`, `MYSQL_APP_PASSWORD` | Deux mots de passe **distincts**, aléatoires, en lettres et chiffres (un `;` ou un `"` casse la chaîne de connexion) |
| `ADMIN_PASSWORD`, `DEMO_PASSWORD` | Comptes du site. Au moins 8 caractères avec **majuscule**, minuscule, chiffre et symbole, sinon Identity refuse de créer le compte |

Aucun jeton GHCR n'est nécessaire : le jeton éphémère de chaque job (`packages: read`) permet au Docker du VPS de tirer l'image privée.

### Variables GitHub

| Variable | Exemple |
|---|---|
| `GITLAB_STATE_PROJECT_ID` | ID numérique du projet GitLab de l'état |
| `GITLAB_STATE_USERNAME` | Utilisateur GitLab propriétaire du jeton |
| `ACME_EMAIL` | Adresse de contact Let's Encrypt |

## 2. Préparer le VPS (une seule fois)

Ces actions se font par SSH avec un compte `sudo`, dans cet ordre pour ne jamais se couper l'accès.

1. **Utilisateur `deploy`**, membre du groupe `docker`, sans sudo ni mot de passe, avec la clé publique dédiée à GitHub Actions :
   ```bash
   sudo useradd --create-home --shell /bin/bash --groups docker deploy
   sudo passwd -l deploy
   sudo install -d -m 700 -o deploy -g deploy /home/deploy/.ssh
   echo "ssh-ed25519 AAAA... github-actions@app-coiffure" | sudo tee /home/deploy/.ssh/authorized_keys
   sudo chown deploy:deploy /home/deploy/.ssh/authorized_keys && sudo chmod 600 /home/deploy/.ssh/authorized_keys
   ```
2. **SSH par clé uniquement**. Sur Ubuntu cloud, `50-cloud-init.conf` réactive les mots de passe : le fichier doit être lu **avant** lui.
   ```bash
   printf '%s\n' "PasswordAuthentication no" "KbdInteractiveAuthentication no" "PermitRootLogin no" \
     | sudo tee /etc/ssh/sshd_config.d/00-durcissement.conf
   sudo sshd -t && sudo sshd -T | grep -E "^(passwordauthentication|permitrootlogin) "
   sudo systemctl reload ssh
   ```
   Teste une **nouvelle** connexion avant de fermer la session en cours. En secours : la console KVM de l'espace client OVH.
3. **Pare-feu et fail2ban** :
   ```bash
   sudo apt-get install -y ufw fail2ban
   sudo ufw default deny incoming && sudo ufw default allow outgoing
   sudo ufw allow 22/tcp && sudo ufw allow 80/tcp && sudo ufw allow 443/tcp && sudo ufw --force enable
   ```
   Docker contourne ufw pour les ports qu'il publie : seul Caddy publie des ports (80 et 443), MySQL jamais.
4. **Logs Docker avec rotation** (`/etc/docker/daemon.json`), puis `sudo systemctl restart docker` :
   ```json
   { "log-driver": "local", "log-opts": { "max-size": "10m", "max-file": "3" } }
   ```

## 3. Premier déploiement

1. Secrets et variables en place (section 1), VPS préparé (section 2).
2. Une fusion sur `main` déclenche la CI, qui publie l'image `sha-xxxxxxx`, puis **Déploiement** (`deploy.yml`) :
   - `terraform apply` crée l'enregistrement DNS, les réseaux, les volumes et les conteneurs MySQL, application et Caddy ;
   - l'application applique ses migrations et crée les comptes `Admin` et `demo` ;
   - Caddy obtient le certificat Let's Encrypt ;
   - les tests de fumée vérifient en HTTPS `/health/ready`, l'accueil, la connexion et la protection de `/Admin`, avec jusqu'à 5 minutes de marge pour le certificat.
3. On peut aussi lancer le déploiement à la main : **Actions > Déploiement > Run workflow**, avec un tag d'image facultatif.

## 4. Vivre avec la production

**Déploiement continu** : chaque fusion sur `main` qui passe la CI part en production. Seul le conteneur de l'application est remplacé : MySQL, Caddy et leurs volumes restent en place.

**Retour arrière automatique** : si les tests de fumée échouent, `deploy.yml` redéploie la version précédente, relue dans l'état Terraform (sortie `image_tag`). Ce retour arrière porte sur l'image : il ne défait pas une migration de base de données.

**Retour arrière volontaire** : **Run workflow** avec le tag voulu, par exemple `sha-c084fe0` ou `1.0.0`.

**Publier une version** : la `<Version>` de `Directory.Build.props` doit correspondre au tag. Ensuite :
```bash
git tag v1.0.0 && git push origin v1.0.0
```
`release.yml` donne le tag `1.0.0` à l'image déjà testée, sans la reconstruire, et crée la Release GitHub.

**Débloquer un compte verrouillé** (5 échecs de connexion bloquent 15 minutes) :
```bash
docker exec app-coiffure-mysql sh -c 'exec mysql -uroot -p"$MYSQL_ROOT_PASSWORD" appcoiffure \
  -e "UPDATE AspNetUsers SET AccessFailedCount = 0, LockoutEnd = NULL WHERE UserName = \"demo\""'
```

## 5. Sauvegardes

Les scripts sont dans `ops/`. Ils ont été écrits pour la production, mais **pas installés** pendant l'entraînement (la démo a été arrêtée avant). Pour les installer, avec un compte `sudo` et à partir d'une copie du dépôt sur le VPS :

```bash
sudo install -d /opt/app-coiffure
sudo install -m 755 ops/backup.sh ops/restore.sh /opt/app-coiffure/
sudo install -m 644 ops/app-coiffure-backup.service ops/app-coiffure-backup.timer /etc/systemd/system/
sudo systemctl daemon-reload && sudo systemctl enable --now app-coiffure-backup.timer
sudo systemctl start app-coiffure-backup.service && ls -l /var/backups/app-coiffure/
```

- `backup.sh` : `mysqldump` compressé chaque nuit à 3 h 30, 7 jours conservés. Le fichier est vérifié avant de remplacer quoi que ce soit, et aucun mot de passe n'est stocké sur l'hôte : il est lu dans le conteneur.
- `restore.sh <sauvegarde.sql.gz> [base]` : restaure par défaut dans `appcoiffure_restauration`, une base de test. Écraser la production demande `CONFIRM=oui`.

**Une sauvegarde non testée n'est pas une sauvegarde** : restaure-la au moins une fois dans la base de test.

## 6. Arrêter la production

Les volumes ont `prevent_destroy` : `terraform destroy` refuse volontairement de les supprimer. Pour tout arrêter :

1. **Désactiver le déploiement continu**, sinon la prochaine fusion recréerait tout : **Actions > Déploiement > « ... » > Disable workflow**.
2. Supprimer les conteneurs, les réseaux, les images et l'enregistrement DNS, en gardant les volumes :
   ```bash
   cd infra
   terraform destroy \
     -target=docker_container.caddy -target=docker_container.app -target=docker_container.mysql \
     -target=docker_network.front -target=docker_network.back \
     -target=docker_image.app -target=docker_image.mysql -target=docker_image.caddy \
     -target=ovh_domain_zone_record.app
   ```
3. Pour supprimer aussi les données : retirer les volumes de l'état (`terraform state rm docker_volume.<nom>`), puis `docker volume rm` sur le VPS.

Pour reconstruire : réactiver le workflow, puis **Run workflow**.

## 7. Dépannage

| Symptôme | Cause et solution |
|---|---|
| Le Codespace ne se crée pas (`Failed to create container`, code 1302) | Le tag `devcontainers/dotnet:10.0` est passé à Ubuntu 26.04, où `docker-in-docker` ne s'installe pas. L'image est fixée sur `10.0-noble` |
| `git push` attend sans fin ou échoue (`could not read Username`) | L'identifiant de Git Credential Manager a expiré, ou il est enregistré sous un nom d'utilisateur. Relancer `git push` dans un terminal interactif. Dans ce dépôt : `git config credential.https://github.com.username <utilisateur>` |
| Un script de `ops/` échoue sur le VPS (`$'\r': command not found`) | Fins de ligne Windows. `.gitattributes` impose LF : copier les scripts depuis git, pas depuis un poste qui convertit en CRLF |
| Le compte `Admin` ou `demo` n'existe pas après le déploiement | Mot de passe refusé par Identity (pas de majuscule, trop court…). Voir les logs : `docker logs app-coiffure-app` |
| L'application ne démarre pas, erreur de connexion à MySQL | Un `;` ou un `"` dans le mot de passe MySQL casse la chaîne de connexion |
| Le job Terraform échoue sur l'état (401 ou 403) | Le jeton GitLab a expiré : le renouveler, puis mettre à jour le secret `GITLAB_TOKEN` |
| Déconnexion de tout le monde à chaque redéploiement | Les clés Data Protection doivent être dans un volume (`DataProtection__KeysPath=/data/keys`) |
| Changer un mot de passe MySQL n'a aucun effet | Les variables `MYSQL_*` ne servent qu'à initialiser un volume vide. Changer d'abord le mot de passe dans MySQL (`ALTER USER`), puis le secret GitHub |

## 8. Limites connues

- **Secrets dans l'état Terraform** : les mots de passe passés aux conteneurs y figurent. L'état est chiffré chez GitLab, dans un projet privé.
- **Clés Data Protection non chiffrées** dans leur volume. C'est acceptable sur un serveur maîtrisé. Pour aller plus loin : chiffrement par certificat.
- **Variables d'environnement visibles** par `docker inspect` pour les membres du groupe `docker`, dont `deploy`.
- **Le retour arrière ne défait pas les migrations** de base de données.
