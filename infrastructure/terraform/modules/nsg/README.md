# NSG Module

## Purpose
Creates one or more Azure Network Security Groups with associated inbound/outbound security rules using `for_each` over nested maps.

## Usage

```hcl
module "nsg" {
  source = "../../modules/nsg"

  location            = "centralindia"
  resource_group_name = module.rg.resource_groups["main"].name

  network_security_groups = {
    aks = {
      name = "nsg-aks-dev"
      rules = {
        allow_https = {
          name                       = "Allow-HTTPS-Inbound"
          priority                   = 100
          direction                  = "Inbound"
          access                     = "Allow"
          protocol                   = "Tcp"
          destination_port_range     = "443"
          source_address_prefix      = "*"
          destination_address_prefix = "*"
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
| `location` | Azure region | `string` | — | yes |
| `resource_group_name` | Target resource group name | `string` | — | yes |
| `network_security_groups` | Map of NSGs with nested rules | `map(object({...}))` | — | yes |
| `tags` | Common tags | `map(string)` | `{}` | no |

## Outputs

| Name | Description |
|------|-------------|
| `network_security_groups` | Map of NSG names to IDs |
| `network_security_rules` | Map of rule keys to IDs |

## Notes
- Rule keys are constructed as `<nsg_key>.<rule_key>` to ensure uniqueness across NSGs.
- The NSG name is referenced from the `azurerm_network_security_group.this` map using the first segment of the rule key.
