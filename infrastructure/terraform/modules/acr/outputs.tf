# -----------------------------------------------------------------------------
# Module: ACR — Outputs
# -----------------------------------------------------------------------------

output "registries" {
  description = "Map of registry names to their attributes."
  value = {
    for k, r in azurerm_container_registry.acr : k => {
      id           = r.id
      name         = r.name
      login_server = r.login_server
    }
  }
}

output "registry_ids" {
  description = "List of container registry IDs."
  value       = [for r in azurerm_container_registry.acr : r.id]
}

output "login_servers" {
  description = "List of container registry login servers."
  value       = [for r in azurerm_container_registry.acr : r.login_server]
}
