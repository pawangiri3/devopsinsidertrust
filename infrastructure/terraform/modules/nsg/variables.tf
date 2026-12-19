# -----------------------------------------------------------------------------
# Module: NSG — Input Variables
# -----------------------------------------------------------------------------

variable "location" {
  description = "Azure region for the NSG resources."
  type        = string
}

variable "resource_group_name" {
  description = "Name of the resource group where NSGs will be created."
  type        = string
}

variable "network_security_groups" {
  description = "Map of NSGs with their rules."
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
  validation {
    condition     = length(var.network_security_groups) > 0
    error_message = "At least one network security group must be defined."
  }
}

variable "tags" {
  description = "Common tags applied to all resources."
  type        = map(string)
  default     = {}
}
