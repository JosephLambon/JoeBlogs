resource "azurerm_resource_group" "joeblogs" {
  name     = var.resource_group_name
  location = var.location
}

resource "azurerm_service_plan" "joeblogs" {
  name                = "asp-joeblogs"
  resource_group_name = azurerm_resource_group.joeblogs.name
  location            = azurerm_resource_group.joeblogs.location
  os_type             = "Linux"
  sku_name            = var.service_plan_sku
}

resource "azurerm_linux_web_app" "joeblogs" {
  name                = var.app_name
  resource_group_name = azurerm_resource_group.joeblogs.name
  location            = azurerm_service_plan.joeblogs.location
  service_plan_id     = azurerm_service_plan.joeblogs.id

  https_only = true

  site_config {
    # F1 (Free) does not support Always On; must be false or apply fails.
    always_on = false

    application_stack {
      dotnet_version = "10.0"
    }
  }

  app_settings = {
    "ConnectionStrings__BlogDb"      = var.neon_connection_string
    "AzureAd__Instance"              = "https://login.microsoftonline.com/"
    "AzureAd__TenantId"              = var.azuread_tenant_id
    "AzureAd__ClientId"              = var.azuread_client_id
    "AzureAd__Domain"                = var.azuread_domain
    "AzureAd__ClientSecret"          = var.azuread_client_secret
    "AzureAd__CallbackPath"          = "/signin-oidc"
    "AzureAd__SignedOutCallbackPath" = "/signout-callback-oidc"
    "Admin__AllowedEmails__0"        = var.admin_allowed_email
    "ASPNETCORE_ENVIRONMENT"         = "Production"
  }

  lifecycle {
    # App code is deployed by the separate deploy.yml pipeline; don't let
    # Terraform fight it over the running package.
    ignore_changes = [
      app_settings["WEBSITE_RUN_FROM_PACKAGE"],
    ]
  }
}
