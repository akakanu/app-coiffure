output "url" {
  description = "Adresse publique de l'application."
  value       = "https://${local.domain}"
}

output "image" {
  description = "Image de l'application déployée, avec son empreinte."
  value       = "${local.app_image}@${data.docker_registry_image.app.sha256_digest}"
}

output "image_tag" {
  description = "Tag déployé : deploy.yml le relit pour revenir à la version précédente en cas d'échec."
  value       = var.image_tag
}
