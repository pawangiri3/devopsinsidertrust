# -----------------------------------------------------------------------------
# Module: ACR — Input Variables
# -----------------------------------------------------------------------------

variable "resource_group_name" {
  description = "Name of the resource group where ACRs will be created."
  type        = string
}

variable "location" {
  description = "Azure region for ACR resources."
  type        = string
}

variable "registries" {
  description = "Map of container registries to create."
  type = map(object({
    name          = string
    sku           = optional(string, "Standard")
    admin_enabled = optional(bool, false)
  }))
  validation {
    condition     = length(var.registries) > 0
    error_message = "At least one container registry must be defined."
  }
}

variable "tags" {
  description = "Common tags applied to all resources."
  type        = map(string)
  default     = {}
}
