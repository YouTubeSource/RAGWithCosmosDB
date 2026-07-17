resource cosmos 'Microsoft.DocumentDB/databaseAccounts@2024-11-15' = {
  name: 'shervincatalogdb'
  location: 'westeurope'
  kind: 'GlobalDocumentDB'
  properties: {
    databaseAccountOfferType: 'Standard'
    consistencyPolicy: { defaultConsistencyLevel: 'Session' }
    locations: [ { locationName: 'westeurope', failoverPriority: 0 } ]
    capabilities: [ { name: 'EnableNoSQLVectorSearch' } ]
    disableLocalAuth: false // managed identity only, no primary keys
  }
}

resource db 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases@2024-11-15' = {
  parent: cosmos
  name: 'catalog'
  properties: { resource: { id: 'catalog' } }
}

resource products 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2024-11-15' = {
  parent: db
  name: 'products'
  properties: {
    resource: {
      id: 'products'
      partitionKey: { paths: [ '/category' ], kind: 'Hash' }
      vectorEmbeddingPolicy: {
        vectorEmbeddings: [
          {
            path: '/embedding'
            dataType: 'float32'
            dimensions: 1536
            distanceFunction: 'cosine'
          }
        ]
      }
      indexingPolicy: {
        vectorIndexes: [
          { path: '/embedding', type: 'diskANN' }
        ]
      }
    }
  }
}

// Lease container for the change feed trigger — required, holds no product data
resource leases 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2024-11-15' = {
  parent: db
  name: 'products-leases'
  properties: {
    resource: {
      id: 'products-leases'
      partitionKey: { paths: [ '/id' ], kind: 'Hash' }
    }
  }
}