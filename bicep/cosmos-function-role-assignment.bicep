@description('The name of the existing Cosmos DB account.')
param cosmosAccountName string

@description('The Microsoft Entra Object ID (Principal ID) of the user, group, or managed identity.')
param principalId string

// Reference the existing Cosmos DB account
resource cosmosAccount 'Microsoft.DocumentDB/databaseAccounts@2024-05-15' existing = {
  name: cosmosAccountName
}

// FIX: Generate a fully-qualified path that includes the Resource Group
var dataContributorRoleId = '${cosmosAccount.id}/sqlRoleDefinitions/00000000-0000-0000-0000-000000000002'

resource roleAssignment 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2024-05-15' = {
  name: guid(cosmosAccount.id, principalId, dataContributorRoleId)
  parent: cosmosAccount
  properties: {
    // Defines the data plane scope (use '/' or cosmosAccount.id, but cosmosAccount.id is safest in Bicep)
    scope: cosmosAccount.id
    roleDefinitionId: dataContributorRoleId
    principalId: principalId
  }
}