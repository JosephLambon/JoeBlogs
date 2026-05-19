terraform {
  required_version = ">= 1.7.0"

  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 4.0"
    }
  }

  # Remote state in Azure Storage (RG/account bootstrapped once, out of band).
  # State holds secret values in plaintext — keep the storage account locked
  # down (no public blob access, RBAC-only, soft-delete on). Never commit
  # terraform.tfstate (see .gitignore).
  backend "azurerm" {
    resource_group_name  = "rg-terraform-state"
    storage_account_name = "stjoeblogstfstate"
    container_name       = "tfstate"
    key                  = "joeblogs.tfstate"
  }
}

provider "azurerm" {
  features {}
}
