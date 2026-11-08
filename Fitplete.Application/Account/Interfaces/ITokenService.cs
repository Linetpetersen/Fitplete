
namespace Fitplete.Application.Account.Interfaces;

public interface ITokenService
{
    string CreateAccessToken(Guid userId);
}
