output "url" {
  description = "Adresse publique de l'application."
  value       = "https://${local.domain}"
}

output "image" {
  description = "Image de l'application déployée, avec son empreinte."
  value       = "${local.app_image}@${data.docker_registry_image.app.sha256_digest}"
}
