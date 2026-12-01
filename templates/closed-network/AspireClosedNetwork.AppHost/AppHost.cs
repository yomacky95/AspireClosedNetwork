using Aspire.Hosting.Azure;
using Aspire.Hosting.Pipelines;
using Azure.Provisioning.AppContainers;
using Azure.Provisioning.ContainerRegistry;
using Azure.Provisioning.KeyVault;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddAzurePostgresFlexibleServer("postgres").RunAsContainer();
var database = postgres.AddDatabase("appdb");

var server = builder.AddDotnetProject("server", "../AspireClosedNetwork.Server/AspireClosedNetwork.Server.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

var webfrontend = builder.AddViteApp("webfrontend", "../frontend");

if (builder.ExecutionContext.IsRunMode)
{
    webfrontend.WithReference(server).WaitFor(server);
}
else
{
#pragma warning disable ASPIREAZURE003 // Azure Virtual Network integration is experimental in Aspire 17.0.
    var vnet = builder.AddAzureVirtualNetwork("vnet", "10.42.0.0/16");
    var apps = vnet.AddSubnet("container-apps", "10.42.0.0/23");
    var endpoints = vnet.AddSubnet("private-endpoints", "10.42.2.0/27");
    vnet.AddSubnet("management", "10.42.3.0/24");

    var registry = builder.AddAzureContainerRegistry("registry")
        .ConfigureInfrastructure(infra =>
        {
            var acr = infra.GetProvisionableResources().OfType<ContainerRegistryService>().Single();
            acr.NetworkRuleBypassOptions = ContainerRegistryNetworkRuleBypassOption.None;
        });
    var vault = builder.AddAzureKeyVault("vault")
        .ConfigureInfrastructure(infra =>
        {
            var keyVault = infra.GetProvisionableResources().OfType<KeyVaultService>().Single();
            keyVault.Properties.NetworkRuleSet.Bypass = KeyVaultNetworkRuleBypassOption.None;
            keyVault.Properties.NetworkRuleSet.DefaultAction = KeyVaultNetworkRuleAction.Deny;
        });

    endpoints.AddPrivateEndpoint(postgres);
    endpoints.AddPrivateEndpoint(vault);
    var registryEndpoint = endpoints.AddPrivateEndpoint(registry);

    // ACR login otherwise waits only for the registry, which starts with public access disabled.
#pragma warning disable ASPIREPIPELINES003
    registry.WithPipelineConfiguration(context =>
        context.GetSteps(registry.Resource, "acr-login")
            .DependsOn(context.GetSteps(registryEndpoint.Resource, WellKnownPipelineTags.ProvisionInfrastructure)));
#pragma warning restore ASPIREPIPELINES003

    var environment = builder.AddAzureContainerAppEnvironment("aca")
        .WithDelegatedSubnet(apps)
        .WithAzureContainerRegistry(registry)
        .WithDashboard(false)
        .ConfigureInfrastructure(infra =>
        {
            var managedEnvironment = infra.GetProvisionableResources().OfType<ContainerAppManagedEnvironment>().Single();
            managedEnvironment.PublicNetworkAccess = ContainerAppPublicNetworkAccess.Disabled;
        });

    // Aspire 17.0 lacks an AddPrivateEndpoint overload for the ACA environment.
    builder.AddBicepTemplate("aca-ingress", "infra/aca-ingress.bicep")
        .WithParameter("environmentId", environment.GetOutput("AZURE_CONTAINER_APPS_ENVIRONMENT_ID"))
        .WithParameter("defaultDomain", environment.GetOutput("AZURE_CONTAINER_APPS_ENVIRONMENT_DEFAULT_DOMAIN"))
        .WithParameter("vnetId", vnet.Resource.Id)
        .WithParameter("subnetId", endpoints.Resource.Id);
#pragma warning restore ASPIREAZURE003

    server.WithReference(vault);
}

server.PublishWithContainerFiles(webfrontend, "wwwroot");

builder.Build().Run();
