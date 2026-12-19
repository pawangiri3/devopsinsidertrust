# Resource Group Module

## Purpose
Creates one or more Azure Resource Groups using `for_each` over a map of objects.

## Usage

```hcl
module "rg" {
  source = "../../modules/resource_group"

  resource_groups = {
    main = {
      name     = "rg-devopsinsidertrust-dev"
      location = "centralindia"
    }
  }

  tags = {
    Environment = "dev"
    Project     = "DevOpsInsiderTrust"
    ManagedBy   = "Terraform"
  }
}
```

## Inputs

| Name | Description | Type | Default | Required |
|------|-------------|------|---------|----------|
| `resource_groups` | Map of resource groups to create | `map(object({ name = string, location = string }))` | — | yes |
| `tags` | Common tags applied to all resources | `map(string)` | `{}` | no |

## Outputs

| Name | Description |
|------|-------------|
| `resource_groups` | Map of resource group names to their attributes (id, name, location) |
| `names` | List of resource group names |
| `ids` | List of resource group IDs |

## Notes
- Resource group names must comply with Azure naming restrictions.
- Use the `main` key (or any stable key) for the primary resource group.
- Access outputs via `module.rg.resource_groups["main"].name` etc.
