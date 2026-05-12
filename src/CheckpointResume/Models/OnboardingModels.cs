namespace CheckpointResume.Models;

// Novo funcionário entrando na empresa
public record NewHireRequest(
    string EmployeeId,
    string FullName,
    string Department,
    string Role,
    DateTime StartDate
);

// Resultado do provisionamento de acesso
public record AccessProvisionResult(
    NewHireRequest Employee,
    List<string> GrantedSystems,
    bool Success,
    string? ErrorMessage = null
);

// Resultado do envio do kit de boas-vindas
public record WelcomeKitResult(
    string EmployeeId,
    bool EmailSent,
    bool SlackInviteSent
);

public record OnboardingSummaryRequest(
    AccessProvisionResult AccessProvisionResult,
    WelcomeKitResult WelcomeKitResult
);

// Resultado final do onboarding
public record OnboardingResult(
    string EmployeeId,
    string FullName,
    bool Completed,
    string Summary
);