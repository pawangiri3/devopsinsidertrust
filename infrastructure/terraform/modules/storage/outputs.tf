# -----------------------------------------------------------------------------
# Module: Storage — Outputs
# -----------------------------------------------------------------------------

output "storage_accounts" {
  description = "Map of storage account names to their attributes."
  value = {
    for k, sa in azurerm_storage_account.storage : k => {
      id                    = sa.id
      name                  = sa.name
      primary_blob_endpoint = sa.primary_blob_endpoint
    }
  }
}

output "storage_account_ids" {
  description = "List of storage account IDs."
  value       = [for sa in azurerm_storage_account.storage : sa.id]
}

output "tfstate_container_names" {
  description = "Map of storage account keys to their tfstate container names."
  value = {
    for k in keys(var.storage_accounts) : k => azurerm_storage_container.tfstate[k].name
  }
}
