namespace DevHangar.Core.Auth;

/// <param name="Required">False when authentication is turned off.</param>
/// <param name="PasswordSet">False on a fresh install, where the setup token creates the password.</param>
/// <param name="Authenticated">True when the request has a valid session, or authentication is off.</param>
public record AuthStatus(bool Required, bool PasswordSet, bool Authenticated);
