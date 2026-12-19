# -----------------------------------------------------------------------------
# Module: Networking — Input Variables
# -----------------------------------------------------------------------------

variable "resource_group_name" {
  description = "Name of the resource group where VNets and subnets will be created."
  type        = string
}

variable "location" {
  description = "Azure region for networking resources."
  type        = string
}

variable "virtual_networks" {
  description = "Map of VNets with nested subnet configurations."
  type = map(object({
    name          = string
    address_space = list(string)
    subnets = map(object({
      name             = string
      address_prefixes = list(string)
      delegation = list(object({
        name                    = string
        service_delegation_name = string
        actions                 = list(string)
      }))
    }))
  }))
  validation {
    condition     = length(var.virtual_networks) > 0
    error_message = "At least one virtual network must be defined."
  }
}

variable "tags" {
  description = "Common tags applied to all resources."
  type        = map(string)
  default     = {}
}
