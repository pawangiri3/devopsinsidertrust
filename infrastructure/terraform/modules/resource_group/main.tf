# -----------------------------------------------------------------------------
# Module: Resource Group
# Creates one or more Azure Resource Groups using for_each over a map of objects.
# -----------------------------------------------------------------------------

resource "azurerm_resource_group" "this" {
  for_each = var.resource_groups

  name     = each.value.name
  location = each.value.location
  tags     = var.tags
}
