using CheckpointResume.Models;
using Microsoft.Agents.AI.Workflows;

namespace CheckpointResume.Executors;

/// <summary>
/// Superstep 1 — Provisiona acessos nos sistemas internos.
/// Sempre tem sucesso; salva checkpoint ao final para que o Resume possa
/// retomar a partir daqui sem re-executar este passo.
/// </summary>
[SendsMessage(typeof(AccessProvisionResult))]
internal sealed class AccessProvisionExecutor() : Executor<NewHireRequest>("AccessProvision")
{
    private const string StateKey = "AccessProvision.State";
    private AccessProvisionResult? _result;

    private static readonly Dictionary<string, List<string>> SystemsByDept = new()
    {
        ["Engenharia"] = ["GitHub", "AWS Console", "Datadog", "Jira", "Confluence"],
        ["Vendas"]     = ["Salesforce", "HubSpot", "Slack", "Zoom", "Jira"],
        ["Financeiro"] = ["SAP", "Tableau", "Excel Online", "Slack", "Confluence"],
        ["RH"]         = ["Workday", "BambooHR", "Slack", "Teams", "Confluence"],
    };

    public override async ValueTask HandleAsync(NewHireRequest message, IWorkflowContext context,
        CancellationToken cancellationToken = new())
    {
        var systems = SystemsByDept.GetValueOrDefault(message.Department,
            ["Slack", "Teams", "Confluence"]);

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n[AccessProvision] Provisionando acessos para {message.FullName} ({message.Department})...");
        Console.ResetColor();


        await Task.Delay(500, cancellationToken); // simula chamadas às APIs de cada sistema

        Console.ForegroundColor = ConsoleColor.Green;
        foreach (var sys in systems)
            Console.WriteLine($"  ✅ Acesso concedido: {sys}");
        Console.ResetColor();

        _result = new AccessProvisionResult(message, systems, Success: true);
        await context.SendMessageAsync(_result, cancellationToken: cancellationToken);
    }

    protected override ValueTask OnCheckpointingAsync(
        IWorkflowContext context, CancellationToken cancellation = default)
        => context.QueueStateUpdateAsync(StateKey, _result, cancellationToken: cancellation);

    protected override async ValueTask OnCheckpointRestoredAsync(
        IWorkflowContext context, CancellationToken cancellation = default)
    {
        _result = await context.ReadStateAsync<AccessProvisionResult>(StateKey, cancellationToken: cancellation);
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine("[AccessProvision] ♻️  Estado restaurado do checkpoint.");
        Console.ResetColor();
    }
}
