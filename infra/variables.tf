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
  description = "Container image the app runs. deploy.yml pushes a SHA-tagged image to GHCR and updates the revision (terraform ignores that drift via lifecycle.ignore_changes). This default is only the bootstrap image for the first apply: a public image that needs no GHCR auth AND listens on 8080 to match ingress.target_port (the real app's ASPNETCORE_URLS). nginx-unprivileged listens on 8080 by default; the MS quickstart image listens on 80 and fails revision activation against target_port 8080."
  type        = string
  default     = "nginxinc/nginx-unprivileged:latest"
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
  sensitive   = true

  validation {
    condition     = length(trimspace(var.azuread_domain)) > 0
    error_message = "azuread_domain is empty: set the AZUREAD_DOMAIN secret (TF_VAR_azuread_domain)."
  }
}

variable "azuread_client_secret" {
  description = "Entra ID app registration client secret."
  type        = string
  sensitive   = true
}

variable "admin_allowed_email" {
  description = "Email allowed into /admin (Admin__AllowedEmails__0)."
  type        = string
  sensitive   = true

  validation {
    condition     = length(trimspace(var.admin_allowed_email)) > 0
    error_message = "admin_allowed_email is empty: set the ADMIN_ALLOWED_EMAIL secret (TF_VAR_admin_allowed_email)."
  }
}
