variable "resource_group_name" {
  type = string
}

variable "location" {
  type = string
}

variable "storage_account_name" {
  type        = string
  description = "Globally unique storage account name"
}

variable "tags" {
  type    = map(string)
  default = {}
}
