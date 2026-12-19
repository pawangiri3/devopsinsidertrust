# -----------------------------------------------------------------------------
# Module: Azure Container Registry (ACR)
# Creates one or more ACRs using for_each over a map of objects.
# -----------------------------------------------------------------------------

resource "azurerm_container_registry" "acr" {
  for_each = var.registries

  name                = each.value.name
  resource_group_name = var.resource_group_name
  location            = var.location
  sku                 = each.value.sku
  admin_enabled       = each.value.admin_enabled
  tags                = var.tags
}
