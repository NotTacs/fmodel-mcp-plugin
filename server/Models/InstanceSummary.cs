namespace FModelMcpServer.Models;

/// <summary>Result shape for list_instances / set_active_instance / get_active_instance.</summary>
public sealed class InstanceSummary
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string GamePath { get; init; }
    public required string EngineVersion { get; init; }
    public bool IsManual { get; init; }
    public bool HasAesKey { get; init; }
    public bool IsLive { get; init; }
    public bool DirectoryExists { get; init; }
}

public sealed class ActiveInstanceDetails
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string GamePath { get; init; }
    public required string EngineVersion { get; init; }
    public required int MountedArchiveCount { get; init; }
    public required int TotalArchiveCount { get; init; }
    public required int SubmittedAesKeyCount { get; init; }
    public required int RequiredAesKeyCount { get; init; }
    public required int FileCount { get; init; }
    public string? MappingsPath { get; init; }
    public bool HasMappings { get; init; }
}
