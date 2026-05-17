terraform {
  required_version = ">= 1.7.0"

  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 4.0"
    }
  }

  # Remote state. Bootstrap the storage account once (manually or via a
  # separate one-off config), then uncomment. Until then state is local —
  # do NOT commit terraform.tfstate (see .gitignore).
  #
  # backend "azurerm" {
  #   resource_group_name  = "rg-tfstate"
  #   storage_account_name = "stjoeblogstfstate"
  #   container_name       = "tfstate"
  #   key                  = "joeblogs.tfstate"
  # }
}

provider "azurerm" {
  features {}
}
