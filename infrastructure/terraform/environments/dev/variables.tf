# -----------------------------------------------------------------------------
# DevOpsInsiderTrust — Development Environment Variables
# Declares all input variables for the dev environment.
# Sensitive values (passwords, API keys, client secrets) are NOT stored here.
# Provide them via terraform.tfvars (not committed), environment variables, or Azure Key Vault.
# -----------------------------------------------------------------------------

variable "subscription_id" {
  description = "Azure subscription ID where resources will be deployed."
  type        = string
  validation {
    condition     = length(var.subscription_id) > 0
    error_message = "subscription_id is required."
  }
}

variable "tenant_id" {
  description = "Azure AD / Microsoft Entra tenant ID."
  type        = string
  validation {
    condition     = length(var.tenant_id) > 0
    error_message = "tenant_id is required."
  }
}

variable "environment" {
  description = "Environment name (dev | staging | prod)."
  type        = string
  default     = "dev"
  validation {
    condition     = contains(["dev", "staging", "prod"], var.environment)
    error_message = "environment must be one of: dev, staging, prod."
  }
}

variable "location" {
  description = "Azure region for all resources."
  type        = string
  default     = "centralindia"
}

variable "project_name" {
  description = "Project name used in resource naming conventions."
  type        = string
  default     = "devopsinsidertrust"
}

variable "resource_groups" {
  description = "Map of resource groups to create."
  type = map(object({
    name     = string
    location = string
  }))
  default = {
    main = {
      name     = "rg-devopsinsidertrust-dev"
      location = "centralindia"
    }
  }
}

variable "tags" {
  description = "Common tags applied to all resources."
  type        = map(string)
  default = {
    Environment = "dev"
    Project     = "DevOpsInsiderTrust"
    ManagedBy   = "Terraform"
  }
}

variable "virtual_networks" {
  description = "Map of VNets with nested subnets."
  type = map(object({
    name          = string
    address_space = list(string)
    subnets = map(object({
      name             = string
      address_prefixes = list(string)
      delegation = optional(list(object({
        name                    = string
        service_delegation_name = string
        actions                 = list(string)
      })), [])
    }))
  }))
  default = {
    main = {
      name          = "vnet-devopsinsidertrust-dev"
      address_space = ["10.0.0.0/16"]
      subnets = {
        aks = {
          name             = "snet-aks"
          address_prefixes = ["10.0.1.0/24"]
        }
        db = {
          name             = "snet-db"
          address_prefixes = ["10.0.2.0/24"]
          delegation = [
            {
              name                    = "mysql-delegation"
              service_delegation_name = "Microsoft.DBforMySQL/flexibleServers"
              actions                 = ["Microsoft.Network/virtualNetworks/subnets/join/action"]
            }
          ]
        }
        endpoints = {
          name             = "snet-endpoints"
          address_prefixes = ["10.0.3.0/24"]
        }
      }
    }
  }
}

variable "network_security_groups" {
  description = "Map of NSGs with nested rules."
  type = map(object({
    name = string
    rules = map(object({
      name                       = string
      priority                   = number
      direction                  = string
      access                     = string
      protocol                   = string
      source_port_range          = optional(string, "*")
      destination_port_range     = optional(string, "*")
      source_address_prefix      = optional(string, "*")
      destination_address_prefix = optional(string, "*")
    }))
  }))
  default = {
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
}

variable "storage_accounts" {
  description = "Map of storage accounts with container configurations."
  type = map(object({
    name                     = string
    account_tier             = optional(string, "Standard")
    account_replication_type = optional(string, "LRS")
    min_tls_version          = optional(string, "TLS1_2")
    versioning_enabled       = optional(bool, true)
    tfstate_container_name   = optional(string, "tfstate")
  }))
  default = {
    tfstate = {
      name                     = "stgditdev01"
      account_tier             = "Standard"
      account_replication_type = "LRS"
      min_tls_version          = "TLS1_2"
      versioning_enabled       = true
      tfstate_container_name   = "tfstate"
    }
  }
}

variable "container_registries" {
  description = "Map of container registries to create."
  type = map(object({
    name          = string
    sku           = optional(string, "Basic")
    admin_enabled = optional(bool, false)
  }))
  default = {
    dev = {
      name          = "ditacrhddev"
      sku           = "Basic"
      admin_enabled = true
    }
  }
}

variable "aks_clusters" {
  description = "Map of AKS clusters with default node pool settings."
  type = map(object({
    name               = string
    dns_prefix         = string
    kubernetes_version = optional(string, "1.28.3")
    service_cidr       = optional(string, "10.1.0.0/16")
    dns_service_ip     = optional(string, "10.1.0.10")
    default_node_pool = object({
      name                = optional(string, "systempool")
      node_count          = optional(number, 1)
      vm_size             = optional(string, "Standard_B2s")
      os_disk_size_gb     = optional(number, 50)
      enable_auto_scaling = optional(bool, true)
      min_count           = optional(number, 1)
      max_count           = optional(number, 4)
    })
  }))
  default = {
    dev = {
      name               = "aks-devopsinsidertrust-dev"
      dns_prefix         = "dit-aks-dev"
      kubernetes_version = "1.28.3"
      default_node_pool = {
        name                = "systempool"
        node_count          = 1
        vm_size             = "Standard_B2s"
        os_disk_size_gb     = 50
        enable_auto_scaling = true
        min_count           = 1
        max_count           = 4
      }
    }
  }
}

variable "key_vaults" {
  description = "Map of Key Vaults to create."
  type = map(object({
    name                       = string
    sku_name                   = optional(string, "standard")
    soft_delete_retention_days = optional(number, 7)
    purge_protection_enabled   = optional(bool, false)
  }))
  default = {
    dev = {
      name                       = "kv-dit-dev-dev"
      sku_name                   = "standard"
      soft_delete_retention_days = 7
      purge_protection_enabled   = false
    }
  }
}

variable "mysql_servers" {
  description = "Map of MySQL flexible servers with database configs."
  type = map(object({
    server_name           = string
    database_name         = optional(string, "devopsinsidertrust")
    admin_username        = optional(string, "mysqladmin")
    admin_password        = string
    sku_name              = optional(string, "B_Standard_B1ms")
    storage_gb            = optional(number, 32)
    backup_retention_days = optional(number, 7)
  }))
}

variable "private_dns_zone_id" {
  description = "ID of the private DNS zone for MySQL private endpoint. Leave empty if not using private DNS."
  type        = string
  default     = ""
}

variable "log_analytics_workspaces" {
  description = "Map of Log Analytics workspaces to create."
  type = map(object({
    name              = string
    sku               = optional(string, "PerGB2018")
    retention_in_days = optional(number, 30)
  }))
  default = {
    dev = {
      name              = "law-devopsinsidertrust-dev"
      sku               = "PerGB2018"
      retention_in_days = 30
    }
  }
}
