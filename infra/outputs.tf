output "app_url" {
  description = "Public URL of the deployed blog."
  value       = "https://${azurerm_linux_web_app.joeblogs.default_hostname}"
}

output "app_name" {
  description = "Web App name — set this as the AZURE_WEBAPP_NAME GitHub variable for deploy.yml."
  value       = azurerm_linux_web_app.joeblogs.name
}

output "resource_group_name" {
  value = azurerm_resource_group.joeblogs.name
}
