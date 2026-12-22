using System.Net;

namespace RoomBooking.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public class WebUiTests(ApiFactory factory)
{
    [Theory]
    [InlineData("/", "text/html")]
    [InlineData("/app.js", "text/javascript")]
    [InlineData("/style.css", "text/css")]
    public async Task Web_ui_files_are_served(string path, string expectedType)
    {
        var response = await factory.CreateClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expectedType, response.Content.Headers.ContentType?.MediaType);
    }
}
