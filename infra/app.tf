locals {
  domain    = "${var.subdomain}.${var.dns_zone}"
  app_image = "ghcr.io/akakanu/app-coiffure:${var.image_tag}"
}

# --- Réseaux ---
# front : Caddy et l'application. back (interne, sans accès à Internet) : l'application et MySQL.
resource "docker_network" "front" {
  name = "app-coiffure-front"
}

resource "docker_network" "back" {
  name     = "app-coiffure-back"
  internal = true
}

# --- Volumes : les données survivent aux redéploiements, et Terraform refuse de les détruire ---
resource "docker_volume" "mysql_data" {
  name = "app-coiffure-mysql-data"
  lifecycle {
    prevent_destroy = true
  }
}

resource "docker_volume" "galerie" {
  name = "app-coiffure-galerie"
  lifecycle {
    prevent_destroy = true
  }
}

resource "docker_volume" "keys" {
  name = "app-coiffure-keys"
  lifecycle {
    prevent_destroy = true
  }
}

resource "docker_volume" "caddy_data" {
  name = "app-coiffure-caddy-data"
  lifecycle {
    prevent_destroy = true
  }
}

resource "docker_volume" "caddy_config" {
  name = "app-coiffure-caddy-config"
}

# --- Images ---
# Empreinte lue dans le registre : un nouveau push sous le même tag déclenche bien un redéploiement.
data "docker_registry_image" "app" {
  name = local.app_image
}

resource "docker_image" "app" {
  name          = local.app_image
  pull_triggers = [data.docker_registry_image.app.sha256_digest]
  keep_locally  = true
}

resource "docker_image" "mysql" {
  name         = "mysql:8.4.13"
  keep_locally = true
}

resource "docker_image" "caddy" {
  name         = "caddy:2.11.9"
  keep_locally = true
}

# --- MySQL ---
# Les mots de passe ne servent qu'à l'initialisation du volume vide : les changer ensuite
# demande aussi de les changer dans MySQL (voir docs/deploiement.md).
resource "docker_container" "mysql" {
  name    = "app-coiffure-mysql"
  image   = docker_image.mysql.image_id
  restart = "unless-stopped"
  memory  = 1024

  env = [
    "MYSQL_ROOT_PASSWORD=${var.mysql_root_password}",
    "MYSQL_DATABASE=appcoiffure",
    "MYSQL_USER=appcoiffure",
    "MYSQL_PASSWORD=${var.mysql_app_password}",
  ]

  networks_advanced {
    name    = docker_network.back.name
    aliases = ["mysql"]
  }

  volumes {
    volume_name    = docker_volume.mysql_data.name
    container_path = "/var/lib/mysql"
  }

  healthcheck {
    test         = ["CMD-SHELL", "mysqladmin ping -h 127.0.0.1 -uroot -p\"$MYSQL_ROOT_PASSWORD\" --silent"]
    interval     = "10s"
    timeout      = "5s"
    retries      = 10
    start_period = "60s"
  }

  wait         = true
  wait_timeout = 180
}

# --- Application ---
resource "docker_container" "app" {
  name    = "app-coiffure-app"
  image   = docker_image.app.image_id
  restart = "unless-stopped"
  memory  = 512

  env = [
    "ConnectionStrings__DefaultConnection=server=mysql;port=3306;database=appcoiffure;user=appcoiffure;password=${var.mysql_app_password}",
    "Seed__AdminPassword=${var.admin_password}",
    "Seed__DemoUserName=demo",
    "Seed__DemoPassword=${var.demo_password}",
  ]

  networks_advanced {
    name    = docker_network.front.name
    aliases = ["app"]
  }

  networks_advanced {
    name = docker_network.back.name
  }

  volumes {
    volume_name    = docker_volume.galerie.name
    container_path = "/app/wwwroot/images/galerie"
  }

  volumes {
    volume_name    = docker_volume.keys.name
    container_path = "/data/keys"
  }

  # Même sonde que le HEALTHCHECK de l'image (Infrastructure/HealthProbe.cs).
  healthcheck {
    test         = ["CMD", "dotnet", "AppCoiffure.dll", "healthcheck"]
    interval     = "30s"
    timeout      = "5s"
    retries      = 3
    start_period = "90s"
  }

  wait         = true
  wait_timeout = 240

  depends_on = [docker_container.mysql]
}

# --- Caddy : HTTPS Let's Encrypt automatique, seul conteneur exposé ---
resource "docker_container" "caddy" {
  name    = "app-coiffure-caddy"
  image   = docker_image.caddy.image_id
  restart = "unless-stopped"
  memory  = 128

  ports {
    internal = 80
    external = 80
  }

  ports {
    internal = 443
    external = 443
  }

  # HTTP/3
  ports {
    internal = 443
    external = 443
    protocol = "udp"
  }

  networks_advanced {
    name = docker_network.front.name
  }

  upload {
    file = "/etc/caddy/Caddyfile"
    content = templatefile("${path.module}/Caddyfile.tftpl", {
      domain     = local.domain
      acme_email = var.acme_email
    })
  }

  volumes {
    volume_name    = docker_volume.caddy_data.name
    container_path = "/data"
  }

  volumes {
    volume_name    = docker_volume.caddy_config.name
    container_path = "/config"
  }

  # Le certificat n'est demandé qu'une fois le DNS en place.
  depends_on = [docker_container.app, ovh_domain_zone_record.app]
}
