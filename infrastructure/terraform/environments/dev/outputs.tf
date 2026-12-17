# Outputs for Dev Environment

output "resource_group_name" {
  value = module.rg.name
}

output "acr_login_server" {
  value = module.acr.login_server
}

output "aks_cluster_name" {
  value = module.aks.cluster_name
}

output "key_vault_name" {
  value = module.key_vault.key_vault_name
}
