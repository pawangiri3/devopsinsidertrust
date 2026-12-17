terraform {
  backend "azurerm" {
    resource_group_name  = "devopsinsidertrust-tfstate"
    storage_account_name = "devopsinsidertrusttfstate"
    container_name       = "tfstate"
    key                  = "dev.tfstate"
  }
}
