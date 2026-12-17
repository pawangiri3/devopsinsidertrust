output "workspace_id" {
  value = azurerm_log_analytics_workspace.law.id
}

output "workspace_name" {
  value = azurerm_log_analytics_workspace.law.name
}

output "workspace_customer_id" {
  value = azurerm_log_analytics_workspace.law.workspace_id
}
