terraform {
  required_version = ">= 1.15"

  required_providers {
    ovh = {
      source  = "ovh/ovh"
      version = "~> 2.26"
    }
    docker = {
      source  = "kreuzwerker/docker"
      version = "~> 4.7"
    }
  }

  # État hébergé par GitLab (projet privé app-coiffure-infra) : verrouillage et historique.
  # Adresse et identifiants passés par les variables TF_HTTP_* (voir docs/deploiement.md).
  backend "http" {}
}
