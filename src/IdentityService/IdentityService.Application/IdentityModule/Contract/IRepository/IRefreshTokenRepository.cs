

using Shared.Common.Domain.Model;

namespace IdentityService.Application.IdentityModule.Contract.IRepository;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash);
    Task AddAsync(RefreshToken token);
    Task RevokeAsync(RefreshToken token, string? replacedByTokenHash);
}