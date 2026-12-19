# Networking Module

## Purpose
Creates one or more Virtual Networks with nested subnet maps using `for_each`.

## Usage

```hcl
module "networking" {
  source = "../../modules/networking"

  resource_group_name = module.rg.resource_groups["main"].name
  location            = "centralindia"

  virtual_networks = {
    main = {
      name = "vnet-devopsinsidertrust-dev"
      address_space = ["10.0.0.0/16"]
      subnets = {
        aks = {
          name             = "snet-aks"
          address_prefixes = ["10.0.1.0/24"]
        }
        db = {
          name             = "snet-db"
          address_prefixes = ["10.0.2.0/24"]
          delegation = [
            {
              name                   = "mysql-delegation"
              service_delegation_name = "Microsoft.DBforMySQL/flexibleServers"
              actions                = ["Microsoft.Network/virtualNetworks/subnets/join/action"]
            }
          ]
        }
        endpoints = {
          name             = "snet-endpoints"
          address_prefixes = ["10.0.3.0/24"]
        }
      }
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
| `virtual_networks` | Map of VNets with nested subnets | `map(object({...}))` | — | yes |
| `tags` | Common tags | `map(string)` | `{}` | no |

## Outputs

| Name | Description |
|------|-------------|
| `virtual_networks` | Map of VNet names to attributes (id, name) |
| `subnets` | Map of flattened subnet keys (`<vnet>.<subnet>`) to IDs |
| `vnet_subnets` | Map of VNet keys → subnet name → ID |

## Notes
- NSGs are intentionally NOT created in this module — use the dedicated `nsg` module and associate via `azurerm_subnet_network_security_group_association`.
- Subnet keys are flattened as `<vnet_key>.<subnet_key>` for uniqueness.
- Delegation blocks are optional and rendered via `dynamic` block.
