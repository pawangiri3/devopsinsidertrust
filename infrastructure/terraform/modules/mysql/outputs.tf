# -----------------------------------------------------------------------------
# Module: MySQL Flexible Server — Outputs
# -----------------------------------------------------------------------------

output "servers" {
  description = "Map of server names to their attributes."
  value = {
    for k, s in azurerm_mysql_flexible_server.mysql : k => {
      id                          = s.id
      name                        = s.name
      fqdn = s.fqdn
    }
  }
}

output "server_names" {
  description = "List of MySQL server names."
  value       = [for s in azurerm_mysql_flexible_server.mysql : s.name]
}

output "database_names" {
  description = "Map of server keys to database names."
  value = {
    for k, d in azurerm_mysql_flexible_database.db : k => d.name
  }
}
