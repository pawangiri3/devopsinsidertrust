# MySQL Flexible Server Module

## Purpose
Creates one or more Azure Database for MySQL Flexible Servers using `for_each` over a map of objects.

## Usage

```hcl
module "mysql" {
  source = "../../modules/mysql"

  resource_group_name = module.rg.resource_groups["main"].name
  location            = "centralindia"
  delegated_subnet_id = module.networking.vnet_subnets["db"]
  private_dns_zone_id = azurerm_private_dns_zone.mysql.id

  servers = {
    dev = {
      server_name       = "mysql-devopsinsidertrust-dev"
      database_name     = "devopsinsidertrust"
      admin_username    = "mysqladmin"
      admin_password    = var.mysql_admin_password
      sku_name          = "B_Standard_B1ms"
      storage_gb        = 32
      backup_retention_days = 7
    }
  }

  tags = {
    Environment = "dev"
    Project     = "DevOpsInsiderTrust"
  }
}
```

## Inputs

| Name | Description | Type | Default | Required |
|------|-------------|------|---------|----------|
| `resource_group_name` | Target resource group name | `string` | — | yes |
| `location` | Azure region | `string` | — | yes |
| `delegated_subnet_id` | Delegated subnet ID | `string` | — | yes |
| `private_dns_zone_id` | Private DNS zone ID | `string` | — | yes |
| `servers` | Map of MySQL servers with DB config | `map(object({...}))` | — | yes |
| `tags` | Common tags | `map(string)` | `{}` | no |

## Outputs

| Name | Description |
|------|-------------|
| `servers` | Map of server names to attributes (id, name, fqdn) |
| `server_names` | List of MySQL server names |
| `database_names` | Map of server keys to database names |

## Notes
- `admin_password` is marked `sensitive` — never store it in tfvars; use Key Vault or environment variables.
- Storage size is specified in GB (not MB) per azurerm provider schema.
- Subnet must have `Microsoft.DBforMySQL/flexibleServers` delegation.
