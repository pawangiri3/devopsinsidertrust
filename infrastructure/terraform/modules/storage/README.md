# Storage Module

## Purpose
Creates one or more Azure Storage Accounts with blob containers using `for_each` over a map of objects.

## Usage

```hcl
module "storage" {
  source = "../../modules/storage"

  resource_group_name = module.rg.resource_groups["main"].name
  location            = "centralindia"

  storage_accounts = {
    tfstate = {
      name                     = "stgdevopsinsidertrustdev01"
      account_tier             = "Standard"
      account_replication_type = "LRS"
      min_tls_version          = "TLS1_2"
      versioning_enabled       = true
      tfstate_container_name   = "tfstate"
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
| `storage_accounts` | Map of storage accounts with container configs | `map(object({...}))` | — | yes |
| `tags` | Common tags | `map(string)` | `{}` | no |

## Outputs

| Name | Description |
|------|-------------|
| `storage_accounts` | Map of storage account names to attributes (id, name, primary_blob_endpoint) |
| `storage_account_ids` | List of storage account IDs |
| `tfstate_container_names` | Map of storage account keys to tfstate container names |

## Notes
- Storage account names must be globally unique and alphanumeric only (Azure restriction).
- HTTPS traffic only is enforced on all storage accounts.
- Blob versioning is enabled by default for point-in-time recovery.
