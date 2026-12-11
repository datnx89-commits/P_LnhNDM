namespace ExamFlow.Application.Interfaces.IServices;

public interface IEmailSenderService
{
    Task SendOtpEmailAsync(string toEmail, string subject, string otp, string purposeText, CancellationToken cancellationToken = default);
}
