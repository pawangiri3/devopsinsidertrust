# -----------------------------------------------------------------------------
# Module: Storage — Input Variables
# -----------------------------------------------------------------------------

variable "resource_group_name" {
  description = "Name of the resource group where storage accounts will be created."
  type        = string
}

variable "location" {
  description = "Azure region for storage resources."
  type        = string
}

variable "storage_accounts" {
  description = "Map of storage accounts with their container configurations."
  type = map(object({
    name                     = string
    account_tier             = optional(string, "Standard")
    account_replication_type = optional(string, "LRS")
    min_tls_version          = optional(string, "TLS1_2")
    versioning_enabled       = optional(bool, true)
    tfstate_container_name   = optional(string, "tfstate")
  }))
  validation {
    condition     = length(var.storage_accounts) > 0
    error_message = "At least one storage account must be defined."
  }
}

variable "tags" {
  description = "Common tags applied to all resources."
  type        = map(string)
  default     = {}
}
