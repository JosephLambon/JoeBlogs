variable "location" {
  description = "Azure region. Must match Neon region (eu-west-2) for low DB RTT."
  type        = string
  default     = "uksouth"
}

variable "resource_group_name" {
  description = "Resource group name."
  type        = string
  default     = "rg-joeblogs"
}

variable "app_name" {
  description = "Globally-unique Web App name -> https://<app_name>.azurewebsites.net"
  type        = string
}

variable "service_plan_sku" {
  description = "App Service Plan SKU. F1 = Free tier."
  type        = string
  default     = "F1"
}

# --- Secrets (passed via TF_VAR_* from pipeline secrets, never committed) ---

variable "neon_connection_string" {
  description = "Full Neon pooled Postgres connection string. Injected whole as one secret."
  type        = string
  sensitive   = true
}

variable "azuread_tenant_id" {
  description = "Entra ID tenant (GUID)."
  type        = string
  sensitive   = true
}

variable "azuread_client_id" {
  description = "Entra ID app registration client ID."
  type        = string
  sensitive   = true
}

variable "azuread_domain" {
  description = "Entra tenant domain, e.g. contoso.onmicrosoft.com"
  type        = string
}

variable "azuread_client_secret" {
  description = "Entra ID app registration client secret."
  type        = string
  sensitive   = true
}

variable "admin_allowed_email" {
  description = "Email allowed into /admin (Admin__AllowedEmails__0)."
  type        = string
}
