// Azure infrastructure for the Event Management System.
// Deploy:  az deployment group create -g <rg> -f infra/main.bicep -p baseName=xyzevents sqlAdminPassword=... jwtKey=... adminSeedPassword=...

@description('Short name used as prefix for all resources (lowercase letters/digits).')
@minLength(3)
@maxLength(12)
param baseName string

param location string = resourceGroup().location

@description('App Service plan SKU. S1 or higher is required for deployment slots.')
param appServiceSku string = 'S1'

param sqlAdminLogin string = 'sqladmin'

@secure()
param sqlAdminPassword string

@secure()
@description('JWT signing key, at least 32 characters.')
param jwtKey string

param adminSeedEmail string = 'admin@xyzevents.com'

@secure()
param adminSeedPassword string

var suffix = uniqueString(resourceGroup().id)
var webAppName = 'app-${baseName}-${suffix}'
var sqlServerName = 'sql-${baseName}-${suffix}'
var dbName = 'sqldb-${baseName}'
var kvName = 'kv-${take(baseName, 10)}-${take(suffix, 6)}'
var publicUrl = 'https://${webAppName}.azurewebsites.net'
var kvSecretsUserRole = '4633458b-17de-408a-b874-0445c86b69e6' // Key Vault Secrets User

// ---------------- Monitoring ----------------
resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: 'law-${baseName}-${suffix}'
  location: location
  properties: {
    sku: { name: 'PerGB2018' }
    retentionInDays: 30
  }
}

resource appInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'appi-${baseName}'
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logs.id
  }
}

// ---------------- Database ----------------
resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: sqlServerName
  location: location
  properties: {
    administratorLogin: sqlAdminLogin
    administratorLoginPassword: sqlAdminPassword
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
  }
}

resource sqlDb 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: dbName
  location: location
  sku: {
    name: 'Basic'
    tier: 'Basic'
  }
  properties: {
    maxSizeBytes: 2147483648
  }
}

// Allows Azure services (the App Service) to reach the server. Tighten with Private Endpoint for production.
resource sqlAllowAzure 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = {
  parent: sqlServer
  name: 'AllowAzureServices'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

// ---------------- Key Vault (secrets live here, never in source control) ----------------
resource kv 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: kvName
  location: location
  properties: {
    tenantId: subscription().tenantId
    sku: {
      family: 'A'
      name: 'standard'
    }
    enableRbacAuthorization: true
    enableSoftDelete: true
  }
}

// "--" in a secret name becomes ":" in .NET configuration.
resource secretConn 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: kv
  name: 'ConnectionStrings--DefaultConnection'
  properties: {
    value: 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Initial Catalog=${dbName};User ID=${sqlAdminLogin};Password=${sqlAdminPassword};Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;'
  }
}

resource secretJwt 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: kv
  name: 'Jwt--Key'
  properties: {
    value: jwtKey
  }
}

resource secretAdmin 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: kv
  name: 'Seed--AdminPassword'
  properties: {
    value: adminSeedPassword
  }
}

// ---------------- App Service ----------------
resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: 'plan-${baseName}'
  location: location
  kind: 'linux'
  sku: {
    name: appServiceSku
  }
  properties: {
    reserved: true
  }
}

var commonSettings = [
  { name: 'KeyVault__Uri', value: kv.properties.vaultUri }
  { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsights.properties.ConnectionString }
  { name: 'ASPNETCORE_FORWARDEDHEADERS_ENABLED', value: 'true' }
  { name: 'Seed__AdminEmail', value: adminSeedEmail }
  { name: 'App__PublicUrl', value: publicUrl }
]

resource webApp 'Microsoft.Web/sites@2023-12-01' = {
  name: webAppName
  location: location
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      alwaysOn: true
      healthCheckPath: '/health'
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      appSettings: concat(commonSettings, [
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
      ])
    }
  }
}

resource stagingSlot 'Microsoft.Web/sites/slots@2023-12-01' = {
  parent: webApp
  name: 'staging'
  location: location
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      alwaysOn: true
      healthCheckPath: '/health'
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      appSettings: concat(commonSettings, [
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Staging' }
      ])
    }
  }
}

// The environment name stays with the slot when swapping.
resource slotConfig 'Microsoft.Web/sites/config@2023-12-01' = {
  parent: webApp
  name: 'slotConfigNames'
  properties: {
    appSettingNames: [
      'ASPNETCORE_ENVIRONMENT'
    ]
  }
}

// ---------------- Managed Identity -> Key Vault access ----------------
resource kvRoleWebApp 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: kv
  name: guid(kv.id, webApp.id, kvSecretsUserRole)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', kvSecretsUserRole)
    principalId: webApp.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

resource kvRoleSlot 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: kv
  name: guid(kv.id, stagingSlot.id, kvSecretsUserRole)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', kvSecretsUserRole)
    principalId: stagingSlot.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

output webAppName string = webApp.name
output webAppUrl string = publicUrl
output stagingUrl string = 'https://${webAppName}-staging.azurewebsites.net'
output keyVaultName string = kv.name
output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
