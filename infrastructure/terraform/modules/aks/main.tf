# -----------------------------------------------------------------------------
# Module: AKS
# Creates one or more AKS clusters using for_each over a map of objects.
# Each cluster can define multiple node pools via a nested map.
# Provider 4.x compatible: enable_auto_scaling replaces auto_scaling_enabled.
# -----------------------------------------------------------------------------

resource "azurerm_kubernetes_cluster" "aks" {
  for_each = var.clusters

  name                = each.value.name
  location            = var.location
  resource_group_name = var.resource_group_name
  dns_prefix          = each.value.dns_prefix
  kubernetes_version  = each.value.kubernetes_version

  default_node_pool {
    name            = each.value.default_node_pool.name
    node_count      = each.value.default_node_pool.node_count
    vm_size         = each.value.default_node_pool.vm_size
    vnet_subnet_id  = var.vnet_subnet_id
    os_disk_size_gb = each.value.default_node_pool.os_disk_size_gb
    min_count       = each.value.default_node_pool.min_count
    max_count       = each.value.default_node_pool.max_count
  }

  identity {
    type = "SystemAssigned"
  }

  network_profile {
    network_plugin    = "azure"
    load_balancer_sku = "standard"
    network_policy    = "azure"
  }

  tags = var.tags
}
