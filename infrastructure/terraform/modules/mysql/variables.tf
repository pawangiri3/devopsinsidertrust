# -----------------------------------------------------------------------------
# Module: MySQL Flexible Server — Input Variables
# -----------------------------------------------------------------------------

variable "resource_group_name" {
  description = "Name of the resource group where MySQL servers will be created."
  type        = string
}

variable "location" {
  description = "Azure region for MySQL resources."
  type        = string
}

variable "delegated_subnet_id" {
  description = "ID of the subnet delegated to Microsoft.DBforMySQL/flexibleServers."
  type        = string
}

variable "private_dns_zone_id" {
  description = "ID of the private DNS zone for MySQL private endpoint."
  type        = string
  default     = ""
}

variable "servers" {
  description = "Map of MySQL flexible servers with their databases."
  type = map(object({
    server_name           = string
    database_name         = optional(string, "devopsinsidertrust")
    admin_username        = optional(string, "mysqladmin")
    admin_password        = string
    sku_name              = optional(string, "B_Standard_B1ms")
    storage_gb            = optional(number, 32)
    backup_retention_days = optional(number, 7)
  }))
  validation {
    condition     = length(var.servers) > 0
    error_message = "At least one MySQL server must be defined."
  }
}

variable "tags" {
  description = "Common tags applied to all resources."
  type        = map(string)
  default     = {}
}
