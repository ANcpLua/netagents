namespace NetAgents.Mcp.Generator.Models;

internal readonly record struct
    ServerModel(
        string Namespace,
        string ClassName,
        string ServerName,
        string Description,
        string? Version,
        EquatableArray<TypeDeclarationModel> DeclarationChain,
        EquatableArray<ToolModel> Tools,
        EquatableArray<ResourceModel> Resources,
        EquatableArray<PromptModel> Prompts);
