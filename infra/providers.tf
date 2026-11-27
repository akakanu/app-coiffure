# Identifiants OVH lus dans OVH_APPLICATION_KEY, OVH_APPLICATION_SECRET et OVH_CONSUMER_KEY.
# Clé API limitée à la zone akale.ovh.
provider "ovh" {
  endpoint = "ovh-ca"
}

# Docker du VPS piloté par SSH, avec l'utilisateur deploy (groupe docker, sans sudo).
# La clé et l'empreinte du serveur sont fournies par l'agent SSH et known_hosts du runner.
provider "docker" {
  host     = "ssh://deploy@${var.vps_ip}:22"
  ssh_opts = ["-o", "BatchMode=yes", "-o", "StrictHostKeyChecking=yes"]

  registry_auth {
    address  = "ghcr.io"
    username = var.ghcr_username
    password = var.ghcr_pull_token
  }
}
