# -----------------------------------------------------------------------------
# Module: Storage Account (Remote State & Assets)
# -----------------------------------------------------------------------------

resource "azurerm_storage_account" "storage" {
  for_each                 = var.storage_accounts
  name                     = each.value.name
  resource_group_name      = var.resource_group_name
  location                 = var.location
  account_tier             = each.value.account_tier
  account_replication_type = each.value.account_replication_type
  min_tls_version          = each.value.min_tls_version
  blob_properties {
    versioning_enabled = each.value.versioning_enabled
  }

  tags = var.tags
}

resource "azurerm_storage_container" "tfstate" {
  for_each              = var.storage_accounts
  name                  = each.value.tfstate_container_name
  storage_account_id    = azurerm_storage_account.storage[each.key].id
  container_access_type = "private"
}
