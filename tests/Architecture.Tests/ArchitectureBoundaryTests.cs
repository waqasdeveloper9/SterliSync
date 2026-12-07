using Core.Domain.Common;
using NetArchTest.Rules;

namespace Architecture.Tests;

public sealed class LayerBoundaryTests
{
    [Fact]
    public void CoreDomain_MustNotDependOn_InfrastructureOrAspNetOrEfCore()
    {
        var result = Types.InAssembly(typeof(BaseEntity).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore",
                "Npgsql",
                "Microsoft.AspNetCore",
                "Infrastructure.Persistence",
                "Host.WebApp")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void CoreContracts_MustNotDependOn_InfrastructureOrHost()
    {
        var result = Types.InAssembly(typeof(Core.Contracts.Interfaces.ISupplierAdapter).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Infrastructure.Persistence",
                "Host.WebApp",
                "Microsoft.EntityFrameworkCore")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void HostServicesAndUi_MustNotDirectlyDependOn_NpgsqlDriverInternals()
    {
        var result = Types.InAssembly(typeof(Host.WebApp.Services.HttpTenantContext).Assembly)
            .ShouldNot()
            .HaveDependencyOn("Npgsql")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }
}
