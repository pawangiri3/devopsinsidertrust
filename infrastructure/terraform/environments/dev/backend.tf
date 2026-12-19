terraform {
  backend "azurerm" {
    resource_group_name  = "devopsinsidertrust-tfstate"
    storage_account_name = "devopsinsidertrus"
    container_name       = "tfstate"
    key                  = "dev.tfstate"
  }
}
