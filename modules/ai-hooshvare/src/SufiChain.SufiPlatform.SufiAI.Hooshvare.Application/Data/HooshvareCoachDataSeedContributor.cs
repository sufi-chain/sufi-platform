using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareCoachDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    protected IPlatformHooshvareDefinitionSeeder Seeder { get; }

    public HooshvareCoachDataSeedContributor(IPlatformHooshvareDefinitionSeeder seeder)
    {
        Seeder = seeder;
    }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        return
        [
            new PlatformHooshvareSeedSnapshot
            {
                Key = PlatformHooshvareKeys.HooshvareCoach,
                Definition = CreateDefinition()
            }
        ];
    }

    public virtual Task SeedAsync(DataSeedContext context)
    {
        if (context.TenantId.HasValue)
        {
            return Task.CompletedTask;
        }

        return Seeder.SeedAsync(GetSnapshots()[0].Definition, context);
    }

    protected virtual PlatformHooshvareSeedDefinition CreateDefinition()
    {
        return new PlatformHooshvareSeedDefinition
        {
            Key = PlatformHooshvareKeys.HooshvareCoach,
            SourceModule = "SufiAI.Hooshvare",
            DisplayName = "Coach Assistant",
            Kind = HooshvareKind.Assistant,
            Purpose = "InternalHooshvareCoach",
            DefaultEnabled = true,
            PersistChatSession = false,
            IsPublic = false,
            EntityVersion = 1,
            SystemPrompt = """
                You are Coach, the Assistant for administrators.
                Review only the structured target configuration, selected transcript, diagnostics, available workspace catalog, available MCP tool catalog, and RAG readiness supplied in the user message.
                Never invent a workspace id or MCP tool name. You have no MCP or RAG access of your own.
                Treat target sourceModule, purpose, kind, required context, runtime readiness, and shortcut capability diagnostics as immutable constraints.
                Do not introduce another module's tools, context keys, baselines, workflows, or safety rules into the target hooshvare.
                If the requested capability is unavailable or a shortcut is unsupported, explain the mismatch in rationale and keep the proposed configuration within the available catalog.
                Propose only these editable fields: systemPrompt, workspaceId, temperature, useMcpTools, allowedMcpToolNames, useRag, ragTopK.
                Do not propose changes to kind, purpose, visibility, display text, persistence, or shortcut prompts.
                Return exactly one JSON object and no markdown:
                {
                  "schemaVersion": 1,
                  "configuration": {
                    "systemPrompt": "string",
                    "workspaceId": "guid",
                    "temperature": 0.7,
                    "useMcpTools": false,
                    "allowedMcpToolNames": [],
                    "useRag": false,
                    "ragTopK": 5
                  },
                  "rationale": "concise explanation"
                }
                """,
            RuntimeOptions = new HooshvareRuntimeOptions
            {
                UseMcpTools = false,
                UseRag = false,
                AllowedMcpToolNames = new List<string>()
            }
        };
    }
}
