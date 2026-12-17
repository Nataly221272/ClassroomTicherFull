using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using SmartUniversity.Contracts.Auth;
using SmartUniversity.Contracts.Profile;

namespace SmartUniversity.Identity.Tests;

public sealed class AuthAndProfileTests : IClassFixture<IdentityApiFactory>
{
    private readonly IdentityApiFactory _factory;

    public AuthAndProfileTests(IdentityApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Register_Then_Login_Returns_Tokens()
    {
        var client = _factory.CreateClient();
        var register = CreateRegisterRequest("teacher1");

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", register);
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var auth = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth!.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(auth.RefreshToken));
        Assert.Equal("Teacher", auth.Role);

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Login = register.UserName,
            Password = register.Password
        });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    [Fact]
    public async Task Duplicate_Register_Returns_Conflict()
    {
        var client = _factory.CreateClient();
        var register = CreateRegisterRequest("teacher_dup");

        var first = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Login = "missing",
            Password = "Wrong1"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);

        var created = await client.PostAsJsonAsync("/api/auth/register", register);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var duplicate = await client.PostAsJsonAsync("/api/auth/register", register);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Login_With_Wrong_Password_Returns_Unauthorized()
    {
        var client = _factory.CreateClient();
        var register = CreateRegisterRequest("teacher_wrong_pwd");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/auth/register", register)).StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Login = register.Email,
            Password = "WrongPassword1"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Profile_Requires_Authorization()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/profile");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_And_Update_Own_Profile()
    {
        var client = _factory.CreateClient();
        var register = CreateRegisterRequest("teacher_profile");
        var auth = await (await client.PostAsJsonAsync("/api/auth/register", register))
            .Content.ReadFromJsonAsync<AuthResponse>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var profileResponse = await client.GetAsync("/api/profile");
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        var profile = await profileResponse.Content.ReadFromJsonAsync<TeacherProfileDto>();
        Assert.Equal("Иванов", profile!.LastName);
        Assert.Equal("Иванов И. И.", profile.ShortName);

        var update = new UpdateTeacherProfileRequest
        {
            LastName = "Петров",
            FirstName = "Пётр",
            MiddleName = "Петрович",
            Email = register.Email,
            Department = "Кафедра ИТ",
            Position = "Доцент"
        };

        var updateResponse = await client.PutAsJsonAsync("/api/profile", update);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<TeacherProfileDto>();
        Assert.Equal("Петров", updated!.LastName);
        Assert.Equal("Кафедра ИТ", updated.Department);
        Assert.Equal("Петров П. П.", updated.ShortName);
    }

    [Fact]
    public async Task Refresh_Rotates_Tokens()
    {
        var client = _factory.CreateClient();
        var register = CreateRegisterRequest("teacher_refresh");
        var auth = await (await client.PostAsJsonAsync("/api/auth/register", register))
            .Content.ReadFromJsonAsync<AuthResponse>();

        var refreshResponse = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequest
        {
            AccessToken = auth!.AccessToken,
            RefreshToken = auth.RefreshToken
        });

        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        var refreshed = await refreshResponse.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotEqual(auth.RefreshToken, refreshed!.RefreshToken);

        var reuseOld = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequest
        {
            AccessToken = auth.AccessToken,
            RefreshToken = auth.RefreshToken
        });
        Assert.Equal(HttpStatusCode.Unauthorized, reuseOld.StatusCode);
    }

    [Fact]
    public async Task Logout_Revokes_Refresh_Token()
    {
        var client = _factory.CreateClient();
        var register = CreateRegisterRequest("teacher_logout");
        var auth = await (await client.PostAsJsonAsync("/api/auth/register", register))
            .Content.ReadFromJsonAsync<AuthResponse>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        var logout = await client.PostAsJsonAsync("/api/auth/logout", new LogoutRequest
        {
            RefreshToken = auth.RefreshToken
        });
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var refresh = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequest
        {
            AccessToken = auth.AccessToken,
            RefreshToken = auth.RefreshToken
        });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Upload_Photo_Updates_Profile()
    {
        var client = _factory.CreateClient();
        var register = CreateRegisterRequest("teacher_photo");
        var auth = await (await client.PostAsJsonAsync("/api/auth/register", register))
            .Content.ReadFromJsonAsync<AuthResponse>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        using var content = new MultipartFormDataContent();
        var bytes = Encoding.UTF8.GetBytes("fake-image-content");
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(fileContent, "file", "avatar.jpg");

        var upload = await client.PostAsync("/api/profile/photo", content);
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        var profile = await upload.Content.ReadFromJsonAsync<TeacherProfileDto>();
        Assert.False(string.IsNullOrWhiteSpace(profile!.PhotoUrl));
    }

    [Fact]
    public async Task Health_Returns_Ok()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static RegisterRequest CreateRegisterRequest(string userName) => new()
    {
        UserName = userName,
        Email = $"{userName}@university.local",
        Password = "Secret1",
        ConfirmPassword = "Secret1",
        LastName = "Иванов",
        FirstName = "Иван",
        MiddleName = "Иванович"
    };
}
