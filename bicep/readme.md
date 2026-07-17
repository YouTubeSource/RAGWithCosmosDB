# Running FunctionApp with Bicep
```powershell
az deployment group create `
  --resource-group rg-rag `
  --template-file .\bicep\function-flex.bicep `
  --name function-flex-deploy
```

# Running Foundry with Bicep
```powershell
az deployment group create `
  --resource-group rg-rag `
  --template-file .\bicep\foundry.bicep `
  --name foundry-rag-deploy
```

# Running CosmosDB with Bicep
```powershell
az deployment group create `
  --resource-group rg-rag `
  --template-file .\bicep\cosmos.bicep `
  --name cosmos-deploy
```

# Running Cosmos Role Assigment with Bicep
```powershell
az deployment group create `
  --resource-group "rg-rag" `
  --template-file .\bicep\cosmos-function-role-assignment.bicep `
  --parameters `
  cosmosAccountName="your-cosmos-db-account-name" `
  principalId="your-user-or-identity-object-id"
```
