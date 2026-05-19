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
  description = "Container App name (also the ingress subdomain)."
  type        = string
}

variable "min_replicas" {
  description = "Minimum Container App replicas. prod=1 (always-on so Blazor Server SignalR circuits survive). dev=0 (scale-to-zero when idle -> ~$0; circuits drop on scale-down, cold start on next request)."
  type        = number
  default     = 1
}

variable "container_image" {
  description = "Container image the app runs. deploy.yml pushes a SHA-tagged image to GHCR and updates the revision (terraform ignores that drift via lifecycle.ignore_changes). This default is only the bootstrap image for the first apply: a public Microsoft quickstart image so the first apply needs no GHCR auth and no pre-pushed :latest tag."
  type        = string
  default     = "mcr.microsoft.com/k8se/quickstart:latest"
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
