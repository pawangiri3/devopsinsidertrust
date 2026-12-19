# -----------------------------------------------------------------------------
# Module: MySQL Flexible Server
# Creates one or more MySQL Flexible Servers using for_each over a map of objects.
# -----------------------------------------------------------------------------

resource "azurerm_mysql_flexible_server" "mysql" {
  for_each = var.servers

  name                   = each.value.server_name
  resource_group_name    = var.resource_group_name
  location               = var.location
  administrator_login    = each.value.admin_username
  administrator_password = each.value.admin_password
  sku_name               = each.value.sku_name
  version                = "8.0.21"

  storage {
    size_gb = each.value.storage_gb
  }

  backup_retention_days = each.value.backup_retention_days
  delegated_subnet_id   = var.delegated_subnet_id
  private_dns_zone_id   = var.private_dns_zone_id == "" ? null : var.private_dns_zone_id

  tags = var.tags
}

resource "azurerm_mysql_flexible_database" "db" {
  for_each = var.servers

  name                = each.value.database_name
  resource_group_name = var.resource_group_name
  server_name         = azurerm_mysql_flexible_server.mysql[each.key].name
  charset             = "utf8mb4"
  collation           = "utf8mb4_unicode_ci"
}
