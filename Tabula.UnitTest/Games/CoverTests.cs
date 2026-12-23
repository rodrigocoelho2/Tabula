using Tabula.WebApi.Features.Games.Services;

namespace Tabula.UnitTest.Games;

/// <summary>
/// The pictures kept on the server are checked by their first bytes, whatever the address or the header says.
/// </summary>
public sealed class CoverTests
{
    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10 }, "image/jpeg")]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A }, "image/png")]
    [InlineData(new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 }, "image/gif")]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x57, 0x45, 0x42, 0x50, 0x56 }, "image/webp")]
    public void KnowsAPictureByItsFirstBytes(byte[] bytes, string expected) =>
        Assert.Equal(expected, CoverService.ImageType(bytes));

    [Theory]
    [InlineData(new byte[] { 0x3C, 0x68, 0x74, 0x6D, 0x6C })]
    [InlineData(new byte[] { 0x25, 0x50, 0x44, 0x46 })]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x41, 0x56, 0x49, 0x20 })]
    [InlineData(new byte[0])]
    public void RefusesWhatIsNotAPicture(byte[] bytes) =>
        Assert.Null(CoverService.ImageType(bytes));
}
