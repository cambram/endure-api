namespace Endure.Application.Common.Contracts;

public interface IStravaStateProtector
{
    string Protect(Guid appUserId);
    bool IsValid(string state, Guid appUserId);
}
