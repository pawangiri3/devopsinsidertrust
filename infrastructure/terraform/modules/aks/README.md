# AKS Module

## Purpose
Creates one or more Azure Kubernetes Service (AKS) clusters using `for_each` over a map of objects.

## Usage

```hcl
module "aks" {
  source = "../../modules/aks"

  resource_group_name = module.rg.resource_groups["main"].name
  location            = "centralindia"
  vnet_subnet_id      = module.networking.vnet_subnets["aks"]

  clusters = {
    dev = {
      name          = "aks-devopsinsidertrust-dev"
      dns_prefix    = "dit-aks-dev"
      kubernetes_version = "1.28.3"
      default_node_pool = {
        name               = "systempool"
        node_count         = 1
        vm_size            = "Standard_B2s"
        os_disk_size_gb    = 50
        enable_auto_scaling = true
        min_count          = 1
        max_count          = 4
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
| `vnet_subnet_id` | Subnet ID for AKS nodes | `string` | — | yes |
| `clusters` | Map of clusters with default node pool config | `map(object({...}))` | — | yes |
| `tags` | Common tags | `map(string)` | `{}` | no |

## Outputs

| Name | Description |
|------|-------------|
| `clusters` | Map of cluster names to attributes (id, name, kube_config_raw, oidc_issuer_url) |
| `cluster_ids` | List of cluster IDs |
| `cluster_names` | List of cluster names |
| `oidc_issuer_urls` | Map of cluster keys to OIDC issuer URLs |

## Notes
- Provider 4.x: `enable_auto_scaling` replaces `auto_scaling_enabled`.
- System-assigned managed identity is enabled on all clusters.
- Azure CNI networking with standard load balancer and Azure network policy.
