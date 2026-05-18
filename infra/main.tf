resource "azurerm_resource_group" "joeblogs" {
  name     = var.resource_group_name
  location = var.location
}

# Container App Environment requires a Log Analytics workspace for logs.
# PerGB2018 + the 5 GB/mo free grant keeps this at ~$0 for this traffic.
resource "azurerm_log_analytics_workspace" "joeblogs" {
  name                = "log-joeblogs"
  resource_group_name = azurerm_resource_group.joeblogs.name
  location            = azurerm_resource_group.joeblogs.location
  sku                 = "PerGB2018"
  retention_in_days   = 30
}

resource "azurerm_container_app_environment" "joeblogs" {
  name                       = "cae-joeblogs"
  resource_group_name        = azurerm_resource_group.joeblogs.name
  location                   = azurerm_resource_group.joeblogs.location
  log_analytics_workspace_id = azurerm_log_analytics_workspace.joeblogs.id
}

resource "azurerm_container_app" "joeblogs" {
  name                         = var.app_name
  resource_group_name          = azurerm_resource_group.joeblogs.name
  container_app_environment_id = azurerm_container_app_environment.joeblogs.id
  revision_mode                = "Single"

  # Sensitive values live as secrets, referenced by env via secret_name.
  secret {
    name  = "connectionstrings-blogdb"
    value = var.neon_connection_string
  }
  secret {
    name  = "azuread-clientsecret"
    value = var.azuread_client_secret
  }

  ingress {
    external_enabled = true
    target_port      = 8080 # matches ASPNETCORE_URLS in the Dockerfile
    transport        = "auto"

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }

    # Blazor Server circuit is a stateful WebSocket pinned to one replica.
    sticky_sessions {
      affinity = "sticky"
    }
  }

  template {
    # min=max=1: always-on single replica. Scale-to-zero would drop live
    # SignalR circuits (public pages are Interactive Server too); >1 would
    # need a backplane. One replica is right for this workload.
    min_replicas = 1
    max_replicas = 1

    container {
      name   = "joeblogs"
      image  = var.container_image
      cpu    = 0.25
      memory = "0.5Gi"

      env {
        name        = "ConnectionStrings__BlogDb"
        secret_name = "connectionstrings-blogdb"
      }
      env {
        name        = "AzureAd__ClientSecret"
        secret_name = "azuread-clientsecret"
      }
      env {
        name  = "AzureAd__Instance"
        value = "https://login.microsoftonline.com/"
      }
      env {
        name  = "AzureAd__TenantId"
        value = var.azuread_tenant_id
      }
      env {
        name  = "AzureAd__ClientId"
        value = var.azuread_client_id
      }
      env {
        name  = "AzureAd__Domain"
        value = var.azuread_domain
      }
      env {
        name  = "AzureAd__CallbackPath"
        value = "/signin-oidc"
      }
      env {
        name  = "AzureAd__SignedOutCallbackPath"
        value = "/signout-callback-oidc"
      }
      env {
        name  = "Admin__AllowedEmails__0"
        value = var.admin_allowed_email
      }
      env {
        name  = "ASPNETCORE_ENVIRONMENT"
        value = "Production"
      }
    }
  }

  lifecycle {
    # The running image is owned by deploy.yml (it pushes a SHA-tagged image
    # and updates the revision). Terraform must not revert it on the next plan.
    ignore_changes = [
      template[0].container[0].image,
    ]
  }
}
