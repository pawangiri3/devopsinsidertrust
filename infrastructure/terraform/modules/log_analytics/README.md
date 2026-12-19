# Log Analytics Module

## Purpose
Creates one or more Azure Log Analytics workspaces using `for_each` over a map of objects.

## Usage

```hcl
module "log_analytics" {
  source = "../../modules/log_analytics"

  resource_group_name = module.rg.resource_groups["main"].name
  location            = "centralindia"

  workspaces = {
    dev = {
      name            = "law-devopsinsidertrust-dev"
      sku             = "PerGB2018"
      retention_in_days = 30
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
| `workspaces` | Map of Log Analytics workspaces | `map(object({...}))` | — | yes |
| `tags` | Common tags | `map(string)` | `{}` | no |

## Outputs

| Name | Description |
|------|-------------|
| `workspaces` | Map of workspace names to attributes (id, name) |
| `workspace_ids` | List of workspace IDs |

## Notes
- Default SKU is `PerGB2018` with 30-day retention.
- Workspace names must be unique within a resource group.
