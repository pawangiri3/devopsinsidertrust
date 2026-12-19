# -----------------------------------------------------------------------------
# Module: Key Vault
# Creates one or more Key Vaults using for_each over a map of objects.
# Provider 4.x: enable_rbac_authorization replaces rbac_authorization_enabled.
# -----------------------------------------------------------------------------

resource "azurerm_key_vault" "kv" {
  for_each = var.key_vaults

  name                        = each.value.name
  location                    = var.location
  resource_group_name         = var.resource_group_name
  tenant_id                   = var.tenant_id
  enabled_for_disk_encryption = true
  rbac_authorization_enabled  = true
  soft_delete_retention_days  = each.value.soft_delete_retention_days
  purge_protection_enabled    = each.value.purge_protection_enabled
  sku_name                    = each.value.sku_name

  tags = var.tags
}
