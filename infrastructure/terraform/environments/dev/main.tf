# -----------------------------------------------------------------------------
# DevOpsInsiderTrust — Development Environment Infrastructure
# -----------------------------------------------------------------------------

locals {
  environment = "dev"
  location    = "eastus"
  tags = {
    Environment = "Dev"
    Project     = "DevOpsInsiderTrust"
    ManagedBy   = "Terraform"
  }
}

module "rg" {
  source              = "../../modules/resource_group"
  resource_group_name = "rg-devopsinsidertrust-${local.environment}"
  location            = local.location
  tags                = local.tags
}

module "networking" {
  source              = "../../modules/networking"
  resource_group_name = module.rg.name
  location            = module.rg.location
  vnet_name           = "vnet-devopsinsidertrust-${local.environment}"
  tags                = local.tags
}

module "acr" {
  source              = "../../modules/acr"
  resource_group_name = module.rg.name
  location            = module.rg.location
  acr_name            = "ditacrhddev"
  sku                 = "Basic"
  tags                = local.tags
}

module "aks" {
  source              = "../../modules/aks"
  resource_group_name = module.rg.name
  location            = module.rg.location
  cluster_name        = "aks-devopsinsidertrust-${local.environment}"
  dns_prefix          = "dit-aks-${local.environment}"
  vnet_subnet_id      = module.networking.aks_subnet_id
  node_count          = 1
  vm_size             = "Standard_B2s"
  tags                = local.tags
}

module "key_vault" {
  source              = "../../modules/key_vault"
  resource_group_name = module.rg.name
  location            = module.rg.location
  key_vault_name      = "kv-dit-dev-${local.environment}"
  tags                = local.tags
}

module "storage" {
  source               = "../../modules/storage"
  resource_group_name  = module.rg.name
  location             = module.rg.location
  storage_account_name = "stgditdev01"
  tags                 = local.tags
}

module "log_analytics" {
  source              = "../../modules/log_analytics"
  resource_group_name = module.rg.name
  location            = module.rg.location
  workspace_name      = "law-devopsinsidertrust-${local.environment}"
  tags                = local.tags
}
