# -----------------------------------------------------------------------------
# Module: Resource Group — Outputs
# -----------------------------------------------------------------------------

output "resource_groups" {
  description = "Map of resource group names to their attributes."
  value = {
    for k, rg in azurerm_resource_group.this : k => {
      id       = rg.id
      name     = rg.name
      location = rg.location
    }
  }
}

output "names" {
  description = "List of resource group names."
  value       = [for rg in azurerm_resource_group.this : rg.name]
}

output "ids" {
  description = "List of resource group IDs."
  value       = [for rg in azurerm_resource_group.this : rg.id]
}
