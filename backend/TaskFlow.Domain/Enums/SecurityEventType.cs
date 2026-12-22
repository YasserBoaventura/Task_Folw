namespace TaskFlow.Domain.Enums;

public enum SecurityEventType{ 
    AccountRegistered = 1,
    LoginSucceeded = 2,
    LoginFailed = 3,
    Logout = 4,
    RefreshTokenRotated = 5,
    EmailConfirmed = 6,
    ConfirmationEmailResent = 7,
    PasswordResetRequested = 8,
    PasswordResetCompleted = 9

}
