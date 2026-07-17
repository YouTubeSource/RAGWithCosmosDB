resource foundry 'Microsoft.CognitiveServices/accounts@2024-10-01' = {
  name: 'shervinfoundryexample'
  location: 'westeurope'
  kind: 'AIServices'
  sku: { name: 'S0' }
  identity: { type: 'SystemAssigned' }
  properties: {
    //restore: true
    customSubDomainName: 'shervinfoundryexample'
    disableLocalAuth: true // managed identity only
  }
}

resource embeddingDeployment 'Microsoft.CognitiveServices/accounts/deployments@2024-10-01' = {
  parent: foundry
  name: 'text-embedding-3-small'
  properties: {
    model: {
      format: 'OpenAI'
      name: 'text-embedding-3-small'
      version: '1'
    }
  }
  sku: { name: 'GlobalStandard', capacity: 20 }
}
