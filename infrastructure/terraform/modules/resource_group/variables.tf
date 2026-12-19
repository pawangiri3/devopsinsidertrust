# -----------------------------------------------------------------------------
# Module: Resource Group — Input Variables
# -----------------------------------------------------------------------------

variable "resource_groups" {
  description = "Map of resource groups to create."
  type = map(object({
    name     = string
    location = string
  }))
  validation {
    condition     = length(var.resource_groups) > 0
    error_message = "At least one resource group must be defined."
  }
}

variable "tags" {
  description = "Common tags applied to all resources."
  type        = map(string)
  default     = {}
}
