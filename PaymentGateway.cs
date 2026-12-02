using System;

namespace NexaMartPOS;

public enum PaymentTxStatus { Pending, Authorized, Captured, Failed, Refunded, Voided }

public sealed class PaymentGatewayResult
{
    public bool Success { get; set; }
    public PaymentTxStatus Status { get; set; }
    public string ExternalRef { get; set; } = string.Empty;
    public string AuthCode { get; set; } = string.Empty;
    public string Last4 { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public interface IPaymentGateway
{
    string Provider { get; }
    PaymentGatewayResult Capture(PaymentLine line, string idempotencyKey);
    PaymentGatewayResult Refund(PaymentLine line, string originalExternalRef, string idempotencyKey);
}

public sealed class InternalPaymentGateway : IPaymentGateway
{
    public string Provider => "Internal";
    public PaymentGatewayResult Capture(PaymentLine line, string idempotencyKey)
    {
        return new PaymentGatewayResult
        {
            Success = true,
            Status = PaymentTxStatus.Captured,
            ExternalRef = "INT-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant(),
            AuthCode = "LOCAL",
            Message = "Captured locally"
        };
    }

    public PaymentGatewayResult Refund(PaymentLine line, string originalExternalRef, string idempotencyKey)
    {
        return new PaymentGatewayResult
        {
            Success = true,
            Status = PaymentTxStatus.Refunded,
            ExternalRef = "RF-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant(),
            AuthCode = "LOCAL",
            Message = "Refunded locally"
        };
    }
}