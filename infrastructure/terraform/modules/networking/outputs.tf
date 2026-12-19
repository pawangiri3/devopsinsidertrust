# -----------------------------------------------------------------------------
# Module: Networking — Outputs
# -----------------------------------------------------------------------------

output "virtual_networks" {
  description = "Map of VNet names to their attributes."
  value = {
    for k, v in azurerm_virtual_network.vnet : k => {
      id   = v.id
      name = v.name
    }
  }
}

output "subnets" {
  description = "Map of flattened subnet keys to their IDs."
  value = {
    for k, s in azurerm_subnet.subnet : k => s.id
  }
}

output "vnet_subnets" {
  description = "Map of VNet keys to maps of subnet names → IDs."
  value = {
    for vnet_key, vnet_val in var.virtual_networks : vnet_key => {
      for subnet_key, subnet_val in var.virtual_networks[vnet_key].subnets :
      subnet_key => azurerm_subnet.subnet["${vnet_key}.${subnet_key}"].id
    }
  }
}
