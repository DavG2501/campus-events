targetScope = 'resourceGroup'

@description('Azure region for CEMS resources.')
param location string = resourceGroup().location

@description('Globally unique App Service name.')
param appName string

@description('Globally unique Azure SQL logical server name.')
param sqlServerName string

@description('SQL server administrator login.')
param sqlAdminLogin string

@secure()
@description('SQL server administrator password used only for approved provisioning/migration.')
param sqlAdminPassword string

@secure()
@description('Limited runtime SQL connection string stored as an App Service connection string.')
param runtimeConnectionString string

param databaseName string = 'CampusEvents'

resource sqlServer 'Microsoft.Sql/servers@2022-05-01-preview' = {
  name: sqlServerName
  location: location
  properties: {
    administratorLogin: sqlAdminLogin
    administratorLoginPassword: sqlAdminPassword
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
  }
}

resource database 'Microsoft.Sql/servers/databases@2022-05-01-preview' = {
  parent: sqlServer
  name: databaseName
  location: location
  sku: {
    name: 'Basic'
    tier: 'Basic'
  }
  properties: {
    collation: 'SQL_Latin1_General_CP1_CI_AS'
  }
}

resource azureServicesFirewall 'Microsoft.Sql/servers/firewallRules@2022-05-01-preview' = {
  parent: sqlServer
  name: 'AllowAzureServices'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource appPlan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: '${appName}-plan'
  location: location
  sku: {
    name: 'F1'
    tier: 'Free'
  }
  kind: 'app'
  properties: {
    reserved: false
  }
}

resource webApp 'Microsoft.Web/sites@2023-12-01' = {
  name: appName
  location: location
  kind: 'app'
  properties: {
    serverFarmId: appPlan.id
    httpsOnly: true
    siteConfig: {
      netFrameworkVersion: 'v10.0'
      alwaysOn: false
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
    }
  }
}

resource appConnectionString 'Microsoft.Web/sites/config@2023-12-01' = {
  parent: webApp
  name: 'connectionstrings'
  properties: {
    DefaultConnection: {
      value: runtimeConnectionString
      type: 'SQLAzure'
    }
  }
}

output appUrl string = 'https://${webApp.properties.defaultHostName}'
output databaseId string = database.id
