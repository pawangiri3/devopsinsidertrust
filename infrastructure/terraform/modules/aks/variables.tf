# -----------------------------------------------------------------------------
# Module: AKS — Input Variables
# -----------------------------------------------------------------------------

variable "resource_group_name" {
  description = "Name of the resource group where AKS clusters will be created."
  type        = string
}

variable "location" {
  description = "Azure region for AKS resources."
  type        = string
}

variable "vnet_subnet_id" {
  description = "ID of the subnet where AKS nodes will be deployed."
  type        = string
}

variable "clusters" {
  description = "Map of AKS clusters with their default node pool settings."
  type = map(object({
    name               = string
    dns_prefix         = string
    kubernetes_version = optional(string, "1.28.3")
    default_node_pool = object({
      name                = optional(string, "systempool")
      node_count          = optional(number, 2)
      vm_size             = optional(string, "Standard_B2s")
      os_disk_size_gb     = optional(number, 50)
      enable_auto_scaling = optional(bool, true)
      min_count           = optional(number, 1)
      max_count           = optional(number, 4)
    })
  }))
  validation {
    condition     = length(var.clusters) > 0
    error_message = "At least one AKS cluster must be defined."
  }
}

variable "tags" {
  description = "Common tags applied to all resources."
  type        = map(string)
  default     = {}
}
