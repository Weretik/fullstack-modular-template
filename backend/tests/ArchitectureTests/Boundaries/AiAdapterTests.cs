using System.Xml.Linq;

namespace ArchitectureTests.Boundaries;

/// <summary>
/// AI adapters sit by direction (ADR 0013). An MCP server is an inbound adapter: a module's tools live in its optional
/// sixth project, <c>&lt;Module&gt;.Mcp</c>. Calling a model is an outbound adapter: the client lives in Infrastructure
/// behind a port that Application declares. The rules hold before the first tool exists, so it lands inside them.
/// </summary>
public sealed class AiAdapterTests
{
    private static readonly string[] ModelPackagePrefixes =
    [
        "Microsoft.Extensions.AI",
        "Microsoft.Agents.AI",
        "Microsoft.SemanticKernel",
        "OpenAI",
        "Azure.AI.OpenAI",
        "Anthropic",
        "Google.GenAI",
    ];

    [Fact]
    public void An_McpProject_ReferencesOnly_ItsOwnApplication_AnyContracts_AndBuildingBlocksApi()
    {
        var violations =
            from projectFile in Repository.ProjectFiles("src/Modules")
            let project = Path.GetFileNameWithoutExtension(projectFile)
            where IsMcp(project)
            from reference in Repository.ProjectReferences(projectFile)
            where reference != $"{ModuleOf(project)}.Application"
            where !reference.EndsWith(".Contracts", StringComparison.Ordinal)
            where reference != "BuildingBlocks.Api"
            select $"{project} -> {reference}";

        Assert.Empty(violations);
    }

    [Fact]
    public void An_McpProject_IsReferencedOnly_ByItsOwnModuleApi()
    {
        var violations =
            from projectFile in Repository.ProjectFiles("src")
            let project = Path.GetFileNameWithoutExtension(projectFile)
            from reference in Repository.ProjectReferences(projectFile)
            where IsMcp(reference) && project != $"{ModuleOf(reference)}.Api"
            select $"{project} -> {reference}";

        Assert.Empty(violations);
    }

    [Fact]
    public void The_McpSdk_IsReferencedOnly_ByMcpProjects_AndBuildingBlocksApi()
    {
        var violations =
            from projectFile in Repository.ProjectFiles("src")
            let project = Path.GetFileNameWithoutExtension(projectFile)
            where !IsMcp(project) && project != "BuildingBlocks.Api"
            from package in Packages(projectFile)
            where package.StartsWith("ModelContextProtocol", StringComparison.Ordinal)
            select $"{project} -> {package}";

        Assert.Empty(violations);
    }

    [Fact]
    public void ModelClientPackages_AreReferencedOnly_ByInfrastructureProjects()
    {
        var violations =
            from projectFile in Repository.ProjectFiles("src")
            let project = Path.GetFileNameWithoutExtension(projectFile)
            where !project.EndsWith(".Infrastructure", StringComparison.Ordinal)
            from package in Packages(projectFile)
            where ModelPackagePrefixes.Any(prefix => package.StartsWith(prefix, StringComparison.Ordinal))
            select $"{project} -> {package}";

        Assert.Empty(violations);
    }

    private static bool IsMcp(string project) => project.EndsWith(".Mcp", StringComparison.Ordinal);

    private static string ModuleOf(string project) => project[..project.LastIndexOf('.')];

    private static IEnumerable<string> Packages(string projectFile) =>
        XDocument.Load(projectFile)
            .Descendants("PackageReference")
            .Select(p => p.Attribute("Include")?.Value)
            .OfType<string>();
}
