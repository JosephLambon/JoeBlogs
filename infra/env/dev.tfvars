# Dev environment — non-secret, per-env. SAFE to commit.
# Used with: -var-file=common.tfvars -var-file=env/dev.tfvars
# State isolated via terraform workspace "dev".

app_name            = "joeblogs-dev"
location            = "uksouth"
service_plan_sku    = "F1"
resource_group_name = "rg-joeblogs-dev"
