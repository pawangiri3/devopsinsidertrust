# ACR Module

## Purpose
Creates one or more Azure Container Registries using `for_each` over a map of objects.

## Usage

```hcl
module "acr" {
  source = "../../modules/acr"

  resource_group_name = module.rg.resource_groups["main"].name
  location            = "centralindia"

  registries = {
    dev = {
      name         = "ditacrhddev"
      sku          = "Basic"
      admin_enabled = true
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
| `registries` | Map of container registries | `map(object({...}))` | — | yes |
| `tags` | Common tags | `map(string)` | `{}` | no |

## Outputs

| Name | Description |
|------|-------------|
| `registries` | Map of registry names to attributes (id, name, login_server) |
| `registry_ids` | List of container registry IDs |
| `login_servers` | List of container registry login servers |

## Notes
- Registry names must be globally unique and alphanumeric only (Azure restriction).
- Admin user is disabled by default; enable only when needed for CI/CD pushes.
