namespace SchoolPortal.Api.Dtos;

public class RegisterRequest
{
    public string FullName { get; set; } = "";
    public DateTime DateOfBirth { get; set; }
    public string Designation { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

public class LoginRequest
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

public class AuthResponse
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Designation { get; set; } = "";
}

//Holds both tokens

public class AuthTokens
{
    public AuthResponse User { get; set; } = new();
    public string AccessToken { get; set; } = "";
    public DateTime AccessExpiresAt { get; set; }
    public string RefreshToken { get; set; } = "";
    public DateTime RefreshExpiresAt { get; set; }
}

//Holds only the access token.
public class TokenResponse
{
    public string AccessToken { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public AuthResponse User { get; set; } = new();
}