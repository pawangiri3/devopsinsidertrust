# -----------------------------------------------------------------------------
# DevOpsInsiderTrust — Development Environment Infrastructure
# Uses refactored modules with for_each / nested maps and typed variables.
# All environment-specific values come from terraform.tfvars (not committed).
# -----------------------------------------------------------------------------

module "rg" {
  source          = "../../modules/resource_group"
  resource_groups = var.resource_groups
  tags            = var.tags
}

module "networking" {
  source              = "../../modules/networking"
  resource_group_name = module.rg.resource_groups["main"].name
  location            = var.location
  virtual_networks    = var.virtual_networks
  tags                = var.tags
}

module "nsg" {
  source = "../../modules/nsg"

  location                = var.location
  resource_group_name     = module.rg.resource_groups["main"].name
  network_security_groups = var.network_security_groups
  tags                    = var.tags
}

module "acr" {
  source = "../../modules/acr"

  resource_group_name = module.rg.resource_groups["main"].name
  location            = var.location
  registries          = var.container_registries
  tags                = var.tags
}

module "aks" {
  source = "../../modules/aks"

  resource_group_name = module.rg.resource_groups["main"].name
  location            = var.location
  vnet_subnet_id      = module.networking.vnet_subnets["main"]["aks"]
  clusters            = var.aks_clusters
  tags                = var.tags
}

module "key_vault" {
  source = "../../modules/key_vault"

  resource_group_name = module.rg.resource_groups["main"].name
  location            = var.location
  tenant_id           = var.tenant_id
  key_vaults          = var.key_vaults
  tags                = var.tags
}

module "storage" {
  source = "../../modules/storage"

  resource_group_name = module.rg.resource_groups["main"].name
  location            = var.location
  storage_accounts    = var.storage_accounts
  tags                = var.tags
}

module "mysql" {
  source = "../../modules/mysql"

  resource_group_name = module.rg.resource_groups["main"].name
  location            = var.location
  delegated_subnet_id = module.networking.vnet_subnets["main"]["db"]
  private_dns_zone_id = var.private_dns_zone_id
  servers             = var.mysql_servers
  tags                = var.tags
}

module "log_analytics" {
  source = "../../modules/log_analytics"

  resource_group_name = module.rg.resource_groups["main"].name
  location            = var.location
  workspaces          = var.log_analytics_workspaces
  tags                = var.tags
}
