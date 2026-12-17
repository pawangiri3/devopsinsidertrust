variable "resource_group_name" {
  type = string
}

variable "location" {
  type = string
}

variable "key_vault_name" {
  type        = string
  description = "Globally unique Key Vault name"
}

variable "tags" {
  type    = map(string)
  default = {}
}
