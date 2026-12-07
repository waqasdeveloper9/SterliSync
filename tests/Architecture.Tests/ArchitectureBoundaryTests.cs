using System.Xml.Linq;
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
                "Host.WebApp",
                "Microsoft.VisualStudio.TestTools")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void CoreDomain_CompiledReferences_MustOnlyIncludeSystemRuntime()
    {
        var nonSystemRefs = typeof(BaseEntity).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => !name.StartsWith("System.", StringComparison.Ordinal) &&
                           !string.Equals(name, "netstandard", StringComparison.Ordinal) &&
                           !string.Equals(name, "mscorlib", StringComparison.Ordinal))
            .ToList();

        Assert.True(
            nonSystemRefs.Count == 0,
            $"Core.Domain must only reference System.* assemblies. Found: {string.Join(", ", nonSystemRefs)}");
    }

    [Fact]
    public void CoreDomain_Csproj_MustHaveZeroNuGetOrProjectReferences()
    {
        var repoRoot = FindRepoRoot();
        var csprojPath = Path.Combine(repoRoot, "src", "Core", "Core.Domain", "Core.Domain.csproj");
        var doc = XDocument.Load(csprojPath);

        var forbiddenPackages = doc.Descendants("PackageReference")
            .Select(e => e.Attribute("Include")?.Value ?? "(unknown)")
            .ToList();

        var forbiddenProjects = doc.Descendants("ProjectReference")
            .Select(e => e.Attribute("Include")?.Value ?? "(unknown)")
            .ToList();

        Assert.True(
            forbiddenPackages.Count == 0 && forbiddenProjects.Count == 0,
            $"Core.Domain.csproj must stay pure (0 NuGet/Project refs). Packages: [{string.Join(", ", forbiddenPackages)}], Projects: [{string.Join(", ", forbiddenProjects)}]");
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

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "EbayAutomation.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repository root containing EbayAutomation.slnx.");
    }
}
