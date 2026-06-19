using EduKitob.Application.DTOs.Auth;
using EduKitob.Infrastructure.Services;
using EduKitob.Tests.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace EduKitob.Tests.Services;

public class AuthServiceTests
{
    private static AuthService CreateService()
    {
        var db = TestDbContextFactory.Create();
        var inMemoryConfig = new Dictionary<string, string?>
        {
            ["Jwt:Secret"] = "TestSecretKey_MustBe32CharactersOrMoreLong_2025!",
            ["Jwt:Issuer"] = "test",
            ["Jwt:Audience"] = "test-users",
            ["Jwt:AccessExpireMinutes"] = "60",
            ["Jwt:RefreshExpireDays"] = "30",
        };
        var config = new ConfigurationBuilder().AddInMemoryCollection(inMemoryConfig).Build();
        var jwt = new JwtService(config);
        return new AuthService(db, jwt, new FakeAuditService());
    }

    [Fact]
    public async Task RegisterAsync_ShouldCreateUser_WithRepetitorProfile()
    {
        var service = CreateService();
        var dto = new RegisterDto("Test User", "+998901234500", "TestPass123",
            Domain.Enums.UserRole.Repetitor);

        var result = await service.RegisterAsync(dto);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.AccessToken.Should().NotBeNullOrEmpty();
        result.Data.RefreshToken.Should().NotBeNullOrEmpty();
        result.Data.User.FullName.Should().Be("Test User");
        result.Data.User.Role.Should().Be(Domain.Enums.UserRole.Repetitor);
    }

    [Fact]
    public async Task RegisterAsync_ShouldFail_WhenPhoneExists()
    {
        var service = CreateService();
        var dto = new RegisterDto("Test User", "+998901234501", "TestPass123");
        await service.RegisterAsync(dto);

        var result = await service.RegisterAsync(dto);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("allaqachon");
    }

    [Fact]
    public async Task LoginAsync_ShouldSucceed_WithCorrectCredentials()
    {
        var service = CreateService();
        await service.RegisterAsync(new RegisterDto("Login User", "+998901234502", "MyPass123"));

        var result = await service.LoginAsync(new LoginDto("+998901234502", "MyPass123"));

        result.IsSuccess.Should().BeTrue();
        result.Data!.AccessToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task LoginAsync_ShouldFail_WithWrongPassword()
    {
        var service = CreateService();
        await service.RegisterAsync(new RegisterDto("Login User", "+998901234503", "MyPass123"));

        var result = await service.LoginAsync(new LoginDto("+998901234503", "WrongPass"));

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(401);
    }
}
