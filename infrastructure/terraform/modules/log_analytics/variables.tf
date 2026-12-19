# -----------------------------------------------------------------------------
# Module: Log Analytics — Input Variables
# -----------------------------------------------------------------------------

variable "resource_group_name" {
  description = "Name of the resource group where Log Analytics workspaces will be created."
  type        = string
}

variable "location" {
  description = "Azure region for Log Analytics resources."
  type        = string
}

variable "workspaces" {
  description = "Map of Log Analytics workspaces to create."
  type = map(object({
    name              = string
    sku               = optional(string, "PerGB2018")
    retention_in_days = optional(number, 30)
  }))
  validation {
    condition     = length(var.workspaces) > 0
    error_message = "At least one Log Analytics workspace must be defined."
  }
}

variable "tags" {
  description = "Common tags applied to all resources."
  type        = map(string)
  default     = {}
}
