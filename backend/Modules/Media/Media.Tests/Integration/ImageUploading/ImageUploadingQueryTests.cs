using System.Net;
using FluentAssertions;
using SkiaSharp;
using Xunit;

namespace Media.Tests.Integration.ImageUploading;

public class ImageUploadingQueryTests : BaseIntegrationTest
{
    public ImageUploadingQueryTests(MediaApiFactory factory) : base(factory) { }

    private string StoreImage()
    {
        using var bitmap = new SKBitmap(30, 20);
        bitmap.Erase(SKColors.CornflowerBlue);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        var name = $"{Guid.NewGuid():N}.png";
        Directory.CreateDirectory(Factory.StoragePath);
        File.WriteAllBytes(Path.Combine(Factory.StoragePath, name), data.ToArray());
        return name;
    }

    [Fact]
    public async Task Stored_image_tells_the_browser_to_keep_it_for_a_year_without_asking_again()
    {
        var name = StoreImage();
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/media/images/{name}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.ToString().Should().Be("public, max-age=31536000, immutable");
    }

    [Theory]
    [InlineData("0123456789abcdef0123456789abcdef.png")]
    [InlineData("appsettings.json")]
    [InlineData("..%5C..%5Cappsettings.json")]
    public async Task Image_that_does_not_exist_or_has_a_name_the_server_did_not_generate_is_not_found_and_not_kept_by_the_browser(string name)
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/media/images/{name}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Headers.CacheControl.Should().BeNull();
    }
}
