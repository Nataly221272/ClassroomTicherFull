using System.Net;

namespace SmartUniversity.Schedule.Tests;

public sealed class HealthTests : IClassFixture<ScheduleApiFactory>
{
    private readonly HttpClient _client;

    public HealthTests(ScheduleApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_Returns_Ok()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
