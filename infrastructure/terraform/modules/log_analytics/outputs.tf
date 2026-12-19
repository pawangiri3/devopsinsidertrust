# -----------------------------------------------------------------------------
# Module: Log Analytics — Outputs
# -----------------------------------------------------------------------------

output "workspaces" {
  description = "Map of workspace names to their attributes."
  value = {
    for k, w in azurerm_log_analytics_workspace.law : k => {
      id   = w.id
      name = w.name
    }
  }
}

output "workspace_ids" {
  description = "List of Log Analytics workspace IDs."
  value       = [for w in azurerm_log_analytics_workspace.law : w.id]
}
