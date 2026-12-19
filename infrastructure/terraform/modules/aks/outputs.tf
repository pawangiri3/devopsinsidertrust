# -----------------------------------------------------------------------------
# Module: AKS — Outputs
# -----------------------------------------------------------------------------

output "clusters" {
  description = "Map of cluster names to their attributes."
  value = {
    for k, c in azurerm_kubernetes_cluster.aks : k => {
      id              = c.id
      name            = c.name
      kube_config_raw = c.kube_config_raw
      oidc_issuer_url = c.oidc_issuer_url
    }
  }
}

output "cluster_ids" {
  description = "List of AKS cluster IDs."
  value       = [for c in azurerm_kubernetes_cluster.aks : c.id]
}

output "cluster_names" {
  description = "List of AKS cluster names."
  value       = [for c in azurerm_kubernetes_cluster.aks : c.name]
}

output "oidc_issuer_urls" {
  description = "Map of cluster keys to OIDC issuer URLs."
  value = {
    for k, c in azurerm_kubernetes_cluster.aks : k => c.oidc_issuer_url
  }
}
