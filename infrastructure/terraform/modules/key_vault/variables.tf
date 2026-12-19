# -----------------------------------------------------------------------------
# Module: Key Vault — Input Variables
# -----------------------------------------------------------------------------

variable "resource_group_name" {
  description = "Name of the resource group where Key Vaults will be created."
  type        = string
}

variable "tenant_id" {
  description = "Azure AD tenant ID for Key Vault RBAC."
  type        = string
}

variable "location" {
  description = "Azure region for Key Vault resources."
  type        = string
}

variable "key_vaults" {
  description = "Map of Key Vaults to create."
  type = map(object({
    name                       = string
    sku_name                   = optional(string, "standard")
    soft_delete_retention_days = optional(number, 7)
    purge_protection_enabled   = optional(bool, false)
  }))
  validation {
    condition     = length(var.key_vaults) > 0
    error_message = "At least one key vault must be defined."
  }
}

variable "tags" {
  description = "Common tags applied to all resources."
  type        = map(string)
  default     = {}
}
