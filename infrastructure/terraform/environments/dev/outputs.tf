# Outputs for Dev Environment

output "resource_group_name" {
  value = module.rg.resource_groups["main"].name
}

output "acr_login_server" {
  value = module.acr.registries["dev"].login_server
}

output "aks_cluster_name" {
  value = module.aks.clusters["dev"].name
}

output "key_vault_name" {
  value = module.key_vault.key_vaults["dev"].name
}
