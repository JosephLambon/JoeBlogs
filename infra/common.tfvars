# Shared, non-secret config — same across all environments. SAFE to commit.
# Secrets (neon_connection_string, azuread_tenant_id/client_id/client_secret)
# are NEVER here — they come from env vars / GitHub Environment secrets.

admin_allowed_email = "joe.lambon25@gmail.com"
azuread_domain      = "joelambon25gmail.onmicrosoft.com"
