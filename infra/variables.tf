variable "vps_ip" {
  description = "Adresse IPv4 publique du VPS OVH."
  type        = string
  default     = "51.79.53.241"
}

variable "dns_zone" {
  description = "Zone DNS gérée chez OVH."
  type        = string
  default     = "akale.ovh"
}

variable "subdomain" {
  description = "Sous-domaine de l'application."
  type        = string
  default     = "coiffure"
}

variable "image_tag" {
  description = "Tag de l'image ghcr.io/akakanu/app-coiffure à déployer (sha-xxxxxxx en continu, X.Y.Z pour une version)."
  type        = string
  default     = "latest"
}

variable "acme_email" {
  description = "Adresse de contact Let's Encrypt (avertissements d'expiration)."
  type        = string
}

variable "ghcr_username" {
  description = "Compte GitHub propriétaire du jeton de lecture GHCR."
  type        = string
  default     = "akakanu"
}

variable "ghcr_pull_token" {
  description = "Jeton GitHub limité à read:packages, pour tirer l'image privée."
  type        = string
  sensitive   = true
}

variable "mysql_root_password" {
  description = "Mot de passe root de MySQL (sauvegardes uniquement, jamais utilisé par l'application)."
  type        = string
  sensitive   = true
}

variable "mysql_app_password" {
  description = "Mot de passe du compte MySQL de l'application (droits sur sa seule base)."
  type        = string
  sensitive   = true
}

variable "admin_password" {
  description = "Mot de passe du compte Admin créé au premier démarrage."
  type        = string
  sensitive   = true
}

variable "demo_password" {
  description = "Mot de passe du compte client de démonstration (portfolio)."
  type        = string
  sensitive   = true
}
