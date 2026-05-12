using CheckpointResume.Models;
using Microsoft.Agents.AI.Workflows;

namespace CheckpointResume.Executors;

/// <summary>
/// Superstep 3 — Consolida o resultado do onboarding.
/// </summary>
[YieldsOutput(typeof(OnboardingResult))]
internal sealed class OnboardingSummaryExecutor()
    : Executor<OnboardingSummaryRequest>("OnboardingSummary")
{
    private const string StateKey = "OnboardingSummary.State";
    private OnboardingResult? _result;

    public override async ValueTask HandleAsync(
        OnboardingSummaryRequest message, IWorkflowContext context,
        CancellationToken cancellationToken = new())
    {
        var hire = message.AccessProvisionResult.Employee;
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n[OnboardingSummary] Finalizando onboarding de {hire.FullName}...");
        Console.ResetColor();

        await Task.Delay(200, cancellationToken);

        var summary =
            $"{hire.FullName} ({hire.Role} / {hire.Department}) integrado com sucesso. " +
            $"Sistemas: {string.Join(", ", message.AccessProvisionResult.GrantedSystems)}. " +
            $"E-mail e Slack enviados.";

        _result = new OnboardingResult(hire.EmployeeId, hire.FullName, Completed: true, summary);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\n╔══════════════════════════════════════════╗");
        Console.WriteLine($"║     🎉  ONBOARDING CONCLUÍDO              ║");
        Console.WriteLine($"╚══════════════════════════════════════════╝");
        Console.WriteLine($"  {summary}");
        Console.ResetColor();

        await context.SendMessageAsync(_result, cancellationToken: cancellationToken);
    }

    protected override ValueTask OnCheckpointingAsync(
        IWorkflowContext context, CancellationToken cancellation = default)
        => context.QueueStateUpdateAsync(StateKey, _result, cancellationToken: cancellation);

    protected override async ValueTask OnCheckpointRestoredAsync(
        IWorkflowContext context, CancellationToken cancellation = default)
    {
        _result = await context.ReadStateAsync<OnboardingResult>(StateKey, cancellationToken: cancellation);
    }
}
