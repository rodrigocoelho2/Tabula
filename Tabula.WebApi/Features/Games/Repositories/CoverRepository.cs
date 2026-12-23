using Tabula.WebApi.Extensions.Data;
using Tabula.WebApi.Features.Games.Models.Entities;

namespace Tabula.WebApi.Features.Games.Repositories;

/// <summary>
/// The games' pictures, kept on the server.
/// </summary>
internal interface ICoverRepository
{
    Task<CoverRow> GetAsync(Guid userId, string url, byte size);

    Task SaveAsync(string url, byte[] original, string originalType);

    Task<bool> SaveSizesAsync(Guid userId, string url, byte[] thumb, string thumbType, byte[] banner, string bannerType);
}

/// <inheritdoc cref="ICoverRepository" />
internal sealed class CoverRepository(ISqlConnectionFactory connectionFactory) : RepositoryBase(connectionFactory), ICoverRepository
{
    public async Task<CoverRow> GetAsync(Guid userId, string url, byte size) =>
        await QuerySingleOrDefaultAsync<CoverRow>("[dbo].[CoverGet]", new { UserUniqueID = userId, SourceUrl = url, Size = size }) ?? new CoverRow();

    public Task SaveAsync(string url, byte[] original, string originalType) =>
        ExecuteAsync("[dbo].[CoverSave]", new { SourceUrl = url, Original = original, OriginalType = originalType });

    public Task<bool> SaveSizesAsync(Guid userId, string url, byte[] thumb, string thumbType, byte[] banner, string bannerType) =>
        ExecuteScalarAsync<bool>("[dbo].[CoverSizesSave]", new { UserUniqueID = userId, SourceUrl = url, Thumb = thumb, ThumbType = thumbType, Banner = banner, BannerType = bannerType });
}
