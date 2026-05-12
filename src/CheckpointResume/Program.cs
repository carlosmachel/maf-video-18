// ═══════════════════════════════════════════════════════════════════════
//  Cenário: onboarding de novo funcionário com falha transitória simulada
//           no WelcomeKit para demonstrar Resume após checkpoint.
//
//  FASE 1: Falha controlada no WelcomeKit (uma única vez).
//  FASE 2: Resume do último checkpoint (step 1 não é re-executado).
//
//  Ponto-chave: Resume opera na MESMA instância de run.
//               É o padrão para retry local, não para cross-process.
// ═══════════════════════════════════════════════════════════════════════

using CheckpointResume.Executors;
using CheckpointResume.Models;
using Microsoft.Agents.AI.Workflows;

Print("══════════════════════════════════════════════════════");
Print("  Checkpoint e Resume");
Print("  Cenário: Onboarding de Novo Funcionário");
Print("══════════════════════════════════════════════════════");

var hire = new NewHireRequest(
    EmployeeId: "EMP-0412",
    FullName:   "Fernanda Oliveira Costa",
    Department: "Engenharia",
    Role:       "Software Engineer",
    StartDate:  new DateTime(2025, 6, 2)
);

// ── Workflow ─────────────────────────────────────────────────────────
//  NewHireRequest
//       │
//  [AccessProvision]  → checkpoint #1 após conclusão
//       │ AccessProvisionResult
//  [WelcomeKit]       → checkpoint #2 após conclusão
//       │ (AccessProvisionResult, WelcomeKitResult)
//  [OnboardingSummary]
//       │ OnboardingResult

var checkpointManager = CheckpointManager.CreateInMemory();
var checkpoints = new List<CheckpointInfo>();

var workflow = BuildWorkflow(failWelcomeKitOnce: true);

// ── FASE 1 — Execução com falha simulada no WelcomeKit ────────────────
Print("\n▶ FASE 1 — Executando workflow (com falha simulada no WelcomeKit)...\n",
    ConsoleColor.DarkCyan);

var run = await InProcessExecution.RunStreamingAsync(workflow, hire, checkpointManager);
var failedInPhase1 = false;

try
{
    await foreach (var evt in run.WatchStreamAsync())
    {
        if (evt.GetType().Name.Contains("Failed", StringComparison.OrdinalIgnoreCase))
        {
            failedInPhase1 = true;
            Print($"\n  ❌ FASE 1 registrou evento de falha: {evt.GetType().Name}", ConsoleColor.Red);
        }

        if (evt is SuperStepCompletedEvent ss)
        {
            var cp = ss.CompletionInfo?.Checkpoint;
            if (cp is not null)
            {
                checkpoints.Add(cp);
                Print($"  💾 Checkpoint #{checkpoints.Count} salvo — {cp.CheckpointId[..8]}...",
                    ConsoleColor.DarkGreen);
            }
        }
        if (evt is WorkflowOutputEvent)
            Print("\n  ✅ Workflow concluído sem falha (não esperado neste demo).", ConsoleColor.Green);
    }
}
catch (Exception ex)
{
    failedInPhase1 = true;
    Print($"\n  ❌ FASE 1 interrompida por falha simulada: {ex.Message}", ConsoleColor.Red);
}

// ── FASE 2 — Resume do último checkpoint (mesmo run) ─────────────────
//
//  Restauramos o checkpoint mais recente na MESMA instância de run.
//  O step já concluído (AccessProvision) NÃO é re-executado —
//  seu estado é carregado do checkpoint via OnCheckpointRestoredAsync.
//  A execução retoma a partir do próximo passo pendente.

Print("\n▶ FASE 2 — Resume do último checkpoint após falha (step 1 não re-executado)...\n",
    ConsoleColor.DarkCyan);

if (failedInPhase1 && checkpoints.Count > 0)
{
    var resumedWorkflow = BuildWorkflow(failWelcomeKitOnce: false);
    var resumedRun = await InProcessExecution.ResumeStreamingAsync(resumedWorkflow, checkpoints[^1], checkpointManager);

    await foreach (var evt in resumedRun.WatchStreamAsync())
    {
        if (evt is SuperStepCompletedEvent ss)
        {
            var cp = ss.CompletionInfo?.Checkpoint;
            if (cp is not null)
            {
                checkpoints.Add(cp);
                Print($"  💾 Checkpoint #{checkpoints.Count} salvo — {cp.CheckpointId[..8]}...",
                    ConsoleColor.DarkGreen);
            }
        }
        if (evt is WorkflowOutputEvent)
            Print("\n  ✅ Resume concluído — AccessProvision ficou no checkpoint; WelcomeKit + Summary foram reprocessados.", ConsoleColor.Green);
    }
}
else if (!failedInPhase1)
{
    Print("  ℹ️ Nenhuma falha ocorreu na FASE 1; nada para retomar.", ConsoleColor.DarkYellow);
}
else
{
    Print("  ⚠️ Falhou antes de qualquer checkpoint estar disponível.", ConsoleColor.DarkYellow);
}

Print("\n══════════════════════════════════════════════════════\n");
return;

Workflow BuildWorkflow(bool failWelcomeKitOnce)
{
    var accessProvisionExecutor = new AccessProvisionExecutor();
    var welcomeKitExecutor = new WelcomeKitExecutor(failWelcomeKitOnce);
    var onboardingSummaryExecutor = new OnboardingSummaryExecutor();

    return new WorkflowBuilder(accessProvisionExecutor)
        .AddEdge(accessProvisionExecutor, welcomeKitExecutor)
        .AddEdge(welcomeKitExecutor, onboardingSummaryExecutor)
        .Build();
}

static void Print(string msg, ConsoleColor color = ConsoleColor.Gray)
{
    Console.ForegroundColor = color;
    Console.WriteLine(msg);
    Console.ResetColor();
}
