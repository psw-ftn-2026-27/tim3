using Xunit;

namespace Host.Tests.DependencyTests;

// Another module is reachable only through its Contracts project. Identity is reachable only
// through Identity.Contracts, Maps only through Maps.Contracts, Weather only through
// Weather.Contracts, Notifications only through Notifications.Contracts, Recommendations only
// through Recommendations.Contracts, and Media, Chats and Administration by no module at all.
public class ModuleIsolationTests : BaseArchitectureTests
{
    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_reaches_other_modules_only_through_their_contracts(string module)
    {
        foreach (var other in Modules.Where(other => other != module))
        {
            var forbidden = Layers.Where(layer => layer != "Contracts")
                .Select(layer => $"{other}.{layer}")
                .ToArray();
            foreach (var assembly in Layers.Select(layer => $"{module}.{layer}"))
            {
                AssertNoDependency(assembly, forbidden);
            }
        }
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_does_not_depend_on_identity(string module)
    {
        foreach (var assembly in Layers.Select(layer => $"{module}.{layer}"))
        {
            AssertNoDependency(assembly, "Identity");
        }
    }

    [Fact]
    public void Identity_contracts_depend_on_nothing()
    {
        AssertNoDependency("Identity.Contracts",
            "Identity", "Shared.Domain", "Shared.Api", "Shared.Infrastructure");
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_does_not_depend_on_media(string module)
    {
        foreach (var assembly in Layers.Select(layer => $"{module}.{layer}"))
        {
            AssertNoDependency(assembly, "Media");
        }
    }

    [Fact]
    public void Maps_contracts_depend_on_nothing()
    {
        AssertNoDependency("Maps.Contracts",
            "Maps", "Shared.Domain", "Shared.Api", "Shared.Infrastructure");
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_does_not_depend_on_maps(string module)
    {
        foreach (var assembly in Layers.Select(layer => $"{module}.{layer}"))
        {
            AssertNoDependency(assembly, "Maps");
        }
    }

    [Fact]
    public void Weather_contracts_depend_on_nothing()
    {
        AssertNoDependency("Weather.Contracts",
            "Weather", "Shared.Domain", "Shared.Api", "Shared.Infrastructure");
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_does_not_depend_on_weather(string module)
    {
        foreach (var assembly in Layers.Select(layer => $"{module}.{layer}"))
        {
            AssertNoDependency(assembly, "Weather");
        }
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_does_not_depend_on_chats(string module)
    {
        foreach (var assembly in Layers.Select(layer => $"{module}.{layer}"))
        {
            AssertNoDependency(assembly, "Chats");
        }
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_does_not_depend_on_administration(string module)
    {
        foreach (var assembly in Layers.Select(layer => $"{module}.{layer}"))
        {
            AssertNoDependency(assembly, "Administration");
        }
    }
    [Fact]
    public void Notifications_contracts_depend_on_nothing()
    {
        AssertNoDependency("Notifications.Contracts",
            "Notifications", "Shared.Domain", "Shared.Api", "Shared.Infrastructure");
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_does_not_depend_on_notifications(string module)
    {
        foreach (var assembly in Layers.Select(layer => $"{module}.{layer}"))
        {
            AssertNoDependency(assembly, "Notifications");
        }
    }

    [Fact]
    public void Recommendations_contracts_depend_on_nothing()
    {
        AssertNoDependency("Recommendations.Contracts",
            "Recommendations", "Shared.Domain", "Shared.Api", "Shared.Infrastructure");
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_does_not_depend_on_recommendations(string module)
    {
        foreach (var assembly in Layers.Select(layer => $"{module}.{layer}"))
        {
            AssertNoDependency(assembly, "Recommendations");
        }
    }

    // Recommendations reads these modules to build its graph, so it could reach into them.
    [Theory]
    [InlineData("Social")]
    [InlineData("Exploration")]
    [InlineData("Payment")]
    public void Recommendations_reaches_the_modules_it_reads_only_through_their_contracts(string module)
    {
        AssertNoDependency("Recommendations",
            $"{module}.Domain", $"{module}.Application", $"{module}.Infrastructure", $"{module}.Api");
    }

    [Fact]
    public void Chats_does_not_depend_on_notifications()
    {
        AssertNoDependency("Chats", "Notifications");
    }
}
