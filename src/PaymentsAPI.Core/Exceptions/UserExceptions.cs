namespace PaymentsAPI.Core.Exceptions;

public class UserAlreadyExistsException : Exception
{
    public UserAlreadyExistsException(string field, string value)
        : base($"A user with {field} '{value}' already exists.") { }
}

public class InvalidCredentialsException : Exception
{
    public InvalidCredentialsException()
        : base("Invalid username or password.") { }
}
