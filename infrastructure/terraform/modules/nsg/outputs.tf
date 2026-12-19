# -----------------------------------------------------------------------------
# Module: NSG — Outputs
# -----------------------------------------------------------------------------

output "network_security_groups" {
  description = "Map of NSG names to their IDs."
  value = {
    for k, nsg in azurerm_network_security_group.this : k => {
      id   = nsg.id
      name = nsg.name
    }
  }
}

output "network_security_rules" {
  description = "Map of NSG rule keys to their IDs."
  value = {
    for k, rule in azurerm_network_security_rule.this : k => rule.id
  }
}
