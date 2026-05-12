using CheckpointResume.Models;
using Microsoft.Agents.AI.Workflows;

namespace CheckpointResume.Executors;

/// <summary>
/// Superstep 2 — Envia e-mail de boas-vindas e convite do Slack.
/// </summary>
[SendsMessage(typeof(OnboardingSummaryRequest))]
internal sealed class WelcomeKitExecutor(bool failOnce = true) : Executor<AccessProvisionResult>("WelcomeKit")
{
    private const string StateKey = "WelcomeKit.State";
    private OnboardingSummaryRequest? _result;
    private bool _failureInjected;
    private int _attempt;

    public override async ValueTask HandleAsync(
        AccessProvisionResult message, IWorkflowContext context,
        CancellationToken cancellationToken = new())
    {
        _attempt++;
        var hire = message.Employee;
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n[WelcomeKit] Tentativa {_attempt}: preparando kit de boas-vindas para {hire.FullName}...");
        Console.ResetColor();


        await Task.Delay(300, cancellationToken);

        // Falha transitória controlada para demonstrar retry/resume sem repetir passos anteriores.
        if (failOnce && !_failureInjected)
        {
            _failureInjected = true;
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  ⚠️ Falha simulada no WelcomeKit (apenas uma vez).");
            Console.ResetColor();
            throw new InvalidOperationException("Simulated transient failure at WelcomeKit.");
        }

        Console.WriteLine($"  📧 E-mail de boas-vindas enviado → {hire.FullName.ToLower().Replace(' ', '.')}@empresa.com");
        Console.WriteLine($"  💬 Convite Slack enviado → #{hire.Department.ToLower()}-geral");

        _result = new OnboardingSummaryRequest(message,
            new WelcomeKitResult(hire.EmployeeId, EmailSent: true, SlackInviteSent: true));
        await context.SendMessageAsync(_result, cancellationToken: cancellationToken);
    }
    
    protected override ValueTask OnCheckpointingAsync(
        IWorkflowContext context, CancellationToken cancellation = default)
        => context.QueueStateUpdateAsync(StateKey, _result, cancellationToken: cancellation);

    protected override async ValueTask OnCheckpointRestoredAsync(
        IWorkflowContext context, CancellationToken cancellation = default)
    {
        _result = await context.ReadStateAsync<OnboardingSummaryRequest>(StateKey, cancellationToken: cancellation);
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine("[WelcomeKit] ♻️  Estado restaurado do checkpoint.");
        Console.ResetColor();
    }

    
}