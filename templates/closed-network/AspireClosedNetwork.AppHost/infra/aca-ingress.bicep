param location string
param environmentId string
param defaultDomain string
param vnetId string
param subnetId string

var environmentLabel = split(defaultDomain, '.')[0]
var idSuffix = uniqueString(environmentId)

resource endpoint 'Microsoft.Network/privateEndpoints@2024-05-01' = {
  name: 'aca-ingress-${idSuffix}'
  location: location
  properties: {
    subnet: {
      id: subnetId
    }
    privateLinkServiceConnections: [
      {
        name: 'aca-ingress'
        properties: {
          privateLinkServiceId: environmentId
          groupIds: ['managedEnvironments']
        }
      }
    ]
  }
}

resource zone 'Microsoft.Network/privateDnsZones@2024-06-01' = {
  name: 'privatelink.${location}.azurecontainerapps.io'
  location: 'global'
}

resource link 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2024-06-01' = {
  parent: zone
  name: 'aca-vnet-${idSuffix}'
  location: 'global'
  properties: {
    registrationEnabled: false
    virtualNetwork: {
      id: vnetId
    }
  }
}

// The public app hostname aliases the environment label in this private zone.
resource address 'Microsoft.Network/privateDnsZones/A@2024-06-01' = {
  parent: zone
  name: environmentLabel
  properties: {
    ttl: 60
    aRecords: [
      {
        ipv4Address: endpoint.properties.customDnsConfigs[0].ipAddresses[0]
      }
    ]
  }
}
