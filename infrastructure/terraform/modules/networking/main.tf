# -----------------------------------------------------------------------------
# Module: Networking (VNet + Subnets)
# Creates one or more VNets with nested subnet maps using for_each.
# NSG resources are intentionally NOT created here — use the dedicated nsg module.
# -----------------------------------------------------------------------------

locals {
  flattened_subnets = merge([
    for vnet_key, vnet in var.virtual_networks : {
      for subnet_key, subnet in vnet.subnets : "${vnet_key}.${subnet_key}" => subnet
    }
  ]...)
}

resource "azurerm_virtual_network" "vnet" {
  for_each = var.virtual_networks

  name                = each.value.name
  location            = var.location
  resource_group_name = var.resource_group_name
  address_space       = each.value.address_space
  tags                = var.tags
}

resource "azurerm_subnet" "subnet" {
  for_each = local.flattened_subnets

  name                 = each.value.name
  resource_group_name  = var.resource_group_name
  virtual_network_name = azurerm_virtual_network.vnet[split(".", each.key)[0]].name
  address_prefixes     = each.value.address_prefixes

  dynamic "delegation" {
    for_each = each.value.delegation
    content {
      name = delegation.value.name
      service_delegation {
        name    = delegation.value.service_delegation_name
        actions = delegation.value.actions
      }
    }
  }
}
