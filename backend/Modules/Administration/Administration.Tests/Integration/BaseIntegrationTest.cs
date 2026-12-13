using System.Text.Json;
using System.Text.Json.Serialization;
using Shared.Tests;
using Xunit;

namespace Administration.Tests.Integration;

public sealed class AdministrationApiFactory : ExplorerApiFactory;

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<AdministrationApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly AdministrationApiFactory Factory;

    protected BaseIntegrationTest(AdministrationApiFactory factory)
    {
        Factory = factory;
    }
}
