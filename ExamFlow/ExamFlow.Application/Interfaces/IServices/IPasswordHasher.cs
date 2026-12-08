namespace ExamFlow.Application.Interfaces.IServices;

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}
