using System.Net;

namespace IntegrationTests.Ping;

public sealed class PingTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Ping_Should_ReturnPong()
    {
        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("ping");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("Pong");
    }
}
