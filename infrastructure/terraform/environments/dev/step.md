# DevOpsInsiderTrust — Infrastructure Deployment Runbook (DEV Environment)

This document provides the complete, step-by-step runbook for deploying the **DevOpsInsiderTrust** infrastructure and application services to Azure in the **Central India** region (`centralindia`) for the Development (`dev`) environment.

---

## Prerequisites

1. **Azure CLI** installed and authenticated:
   ```bash
   az login
   az account set --subscription "c092c13a-d7af-4793-ae05-23cec0a01cf9"
   az account show
   ```
2. **Terraform** (v1.6.0+) installed.
3. **Docker** installed and running.
4. **Helm** (v3+) installed.
5. **kubectl** installed.

---

## Step 1: Bootstrap Terraform Remote State Storage (One-Time)

Before initializing Terraform with the remote backend, create the Azure Resource Group and Storage Account that will hold the Terraform state (`dev.tfstate`).

```bash
# 1. Create Resource Group for Terraform State
az group create --name devopsinsidertrust-tfstate --location centralindia

# 2. Create Storage Account for Remote State
az storage account create --name devopsinsidertrus --resource-group devopsinsidertrust-tfstate --location centralindia --sku Standard_LRS --encryption-services blob --min-tls-version TLS1_2 --allow-blob-public-access false  

# 3. Create Blob Container for State Files
az storage container create --name tfstate --account-name devopsinsidertrus
```

---

## Step 2: Initialize & Plan Terraform

Navigate to the dev environment directory:

```bash
cd infrastructure/terraform/environments/dev
```

1. **Format and Validate Configurations**:
   ```bash
   terraform fmt -check
   terraform validate
   ```

2. **Initialize Terraform** (connects to remote Azure Blob backend):
   ```bash
   terraform init
   ```

3. **Generate Terraform Execution Plan**:
   ```bash
   terraform plan -out=tfplan
   terraform plan -var-file="terraform.tfvars"
   ```


4. **Apply Infrastructure** (creates Resource Group, VNet, Subnets, ACR `ditacrhddev`, AKS `aks-devopsinsidertrust-dev`, MySQL Flexible Server, Key Vault `kv-dit-dev-dev`, Storage Account `stgditdev01`, and Log Analytics Workspace):
   ```bash
   terraform apply tfplan
   ```

---

## Step 3: Configure Azure Key Vault Secrets

Store sensitive configuration values in Azure Key Vault (`kv-dit-dev-dev`):

```bash
# Example secret setting
az keyvault secret set --vault-name kv-dit-dev-dev --name "jwt-signing-key" --value "YOUR_SECURE_JWT_SIGNING_KEY_MIN_256_BITS"
az keyvault secret set --vault-name kv-dit-dev-dev --name "stripe-secret-key" --value "sk_test_..."
az keyvault secret set --vault-name kv-dit-dev-dev --name "stripe-webhook-secret" --value "whsec_..."
az keyvault secret set --vault-name kv-dit-dev-dev --name "mysql-admin-password" --value "YourSecureDBPassword123!"
```

---

## Step 4: Build & Push Container Images to ACR

1. **Log in to Azure Container Registry (`ditacrhddev`)**:
   ```bash
   az acr login --name ditacrhddev
   ```

2. **Build and Push Services**:
   ```bash
   # From repository root
   
   # API Gateway
   docker build -t ditacrhddev.azurecr.io/api-gateway:latest -f api-gateway/Dockerfile .
   docker push ditacrhddev.azurecr.io/api-gateway:latest

   # User Service
   docker build -t ditacrhddev.azurecr.io/user-service:latest -f services/user-service/Dockerfile .
   docker push ditacrhddev.azurecr.io/user-service:latest

   # Fundraising Service
   docker build -t ditacrhddev.azurecr.io/fundraising-service:latest -f services/fundraising-service/Dockerfile .
   docker push ditacrhddev.azurecr.io/fundraising-service:latest

   # Voting Service
   docker build -t ditacrhddev.azurecr.io/voting-service:latest -f services/voting-service/Dockerfile .
   docker push ditacrhddev.azurecr.io/voting-service:latest

   # Blood Donation Service
   docker build -t ditacrhddev.azurecr.io/blood-donation-service:latest -f services/blood-donation-service/Dockerfile .
   docker push ditacrhddev.azurecr.io/blood-donation-service:latest

   # Assistance Service
   docker build -t ditacrhddev.azurecr.io/assistance-service:latest -f services/assistance-service/Dockerfile .
   docker push ditacrhddev.azurecr.io/assistance-service:latest

   # Notification Service
   docker build -t ditacrhddev.azurecr.io/notification-service:latest -f services/notification-service/Dockerfile .
   docker push ditacrhddev.azurecr.io/notification-service:latest
   ```

---

## Step 5: Connect to AKS & Deploy via Helm

1. **Get AKS Credentials**:
   ```bash
   az aks get-credentials --resource-group rg-devopsinsidertrust-dev --name aks-devopsinsidertrust-dev --overwrite-existing
   ```

2. **Verify Cluster Connection**:
   ```bash
   kubectl get nodes
   ```

3. **Deploy Helm Charts**:
   ```bash
   helm upgrade --install devopsinsidertrust-app ./infrastructure/helm/devopsinsidertrust \
     --namespace dev \
     --create-namespace \
     --set global.environment=dev \
     --set global.acrRegistry=ditacrhddev.azurecr.io
   ```

---

## Step 6: Verify Deployment

1. Check running pods:
   ```bash
   kubectl get pods -n dev
   ```
2. Check services and Ingress/LoadBalancer:
   ```bash
   kubectl get svc -n dev
   ```
3. Test health endpoints via API Gateway public IP or port-forwarding.
