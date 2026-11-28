# coiffure.akale.ovh → VPS. Le provider rafraîchit la zone après chaque changement.
resource "ovh_domain_zone_record" "app" {
  zone      = var.dns_zone
  subdomain = var.subdomain
  fieldtype = "A"
  ttl       = 300
  target    = var.vps_ip
}
