# Prod environment — non-secret, per-env. SAFE to commit.
# Used with: -var-file=common.tfvars -var-file=env/prod.tfvars
# State isolated via terraform workspace "prod".

app_name            = "joeblogs-prod"
location            = "uksouth"
service_plan_sku    = "F1"
resource_group_name = "rg-joeblogs-prod"
