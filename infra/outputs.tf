output "app_url" {
  description = "Public URL of the deployed blog."
  value       = "https://${azurerm_container_app.joeblogs.ingress[0].fqdn}"
}

output "app_name" {
  description = "Container App name — set this as the AZURE_CONTAINERAPP_NAME GitHub variable for deploy.yml."
  value       = azurerm_container_app.joeblogs.name
}

output "resource_group_name" {
  value = azurerm_resource_group.joeblogs.name
}
