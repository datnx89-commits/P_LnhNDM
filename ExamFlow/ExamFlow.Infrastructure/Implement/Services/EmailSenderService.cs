using System.Net;
using System.Net.Mail;
using ExamFlow.Application.Common;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.Extensions.Configuration;

namespace ExamFlow.Infrastructure.Implement.Services;

public class EmailSenderService : IEmailSenderService
{
    private readonly IConfiguration _configuration;

    public EmailSenderService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendOtpEmailAsync(
        string toEmail,
        string subject,
        string otp,
        string purposeText,
        CancellationToken cancellationToken = default)
    {
        string? host = _configuration["Smtp:Host"];
        string? fromEmail = _configuration["Smtp:FromEmail"];
        string? username = _configuration["Smtp:Username"];
        string? password = _configuration["Smtp:Password"];

        if (string.IsNullOrWhiteSpace(host)
            || string.IsNullOrWhiteSpace(fromEmail)
            || string.IsNullOrWhiteSpace(username)
            || string.IsNullOrWhiteSpace(password))
        {
            throw new AppException(500, "Hệ thống chưa cấu hình máy chủ gửi email (SMTP).");
        }

        int port = int.TryParse(_configuration["Smtp:Port"], out int p) ? p : 587;

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = true,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(username, password)
        };

        using var mail = new MailMessage(new MailAddress(fromEmail, "ExamFlow"), new MailAddress(toEmail))
        {
            Subject = subject,
            IsBodyHtml = true,
            Body = $"""
                <div style="font-family: Arial, sans-serif; max-width: 480px; margin: 0 auto; padding: 20px; border: 1px solid #e5e7eb; border-radius: 8px;">
                  <h2 style="color: #0f172a; margin-top: 0;">ExamFlow</h2>
                  <p>Xin chào,</p>
                  <p>Mã OTP <strong>{purposeText}</strong> của bạn là:</p>
                  <div style="font-size: 32px; font-weight: bold; letter-spacing: 6px; color: #0284c7; padding: 12px 0;">{otp}</div>
                  <p style="color: #475569; font-size: 13px;">Mã có hiệu lực trong <strong>15 phút</strong> và chỉ sử dụng được <strong>1 lần duy nhất</strong>.</p>
                </div>
                """
        };

        await client.SendMailAsync(mail, cancellationToken);
    }
}
