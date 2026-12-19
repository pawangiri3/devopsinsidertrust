# -----------------------------------------------------------------------------
# Module: Key Vault — Outputs
# -----------------------------------------------------------------------------

output "key_vaults" {
  description = "Map of key vault names to their attributes."
  value = {
    for k, kv in azurerm_key_vault.kv : k => {
      id   = kv.id
      name = kv.name
      uri  = kv.vault_uri
    }
  }
}

output "key_vault_names" {
  description = "List of key vault names."
  value       = [for kv in azurerm_key_vault.kv : kv.name]
}

output "key_vault_uris" {
  description = "List of key vault URIs."
  value       = [for kv in azurerm_key_vault.kv : kv.vault_uri]
}
