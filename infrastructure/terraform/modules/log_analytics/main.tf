# -----------------------------------------------------------------------------
# Module: Log Analytics Workspace
# Creates one or more Log Analytics workspaces using for_each over a map of objects.
# -----------------------------------------------------------------------------

resource "azurerm_log_analytics_workspace" "law" {
  for_each = var.workspaces

  name                = each.value.name
  location            = var.location
  resource_group_name = var.resource_group_name
  sku                 = each.value.sku
  retention_in_days   = each.value.retention_in_days

  tags = var.tags
}
