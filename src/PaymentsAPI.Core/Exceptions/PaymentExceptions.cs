namespace PaymentsAPI.Core.Exceptions;

/// <summary>Thrown when a payment cannot be found.</summary>
public class PaymentNotFoundException : Exception
{
    public PaymentNotFoundException(string referenceId)
        : base($"Payment with ReferenceId '{referenceId}' was not found.") { }

    public PaymentNotFoundException(Guid paymentId)
        : base($"Payment with Id '{paymentId}' was not found.") { }
}

/// <summary>Thrown when the payment request is semantically invalid beyond data annotations.</summary>
public class PaymentValidationException : Exception
{
    public PaymentValidationException(string message) : base(message) { }
}

/// <summary>Thrown when a payment is in a state that does not allow the requested operation.</summary>
public class InvalidPaymentStateException : Exception
{
    public InvalidPaymentStateException(string message) : base(message) { }
}
