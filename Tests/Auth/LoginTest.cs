using Microsoft.AspNetCore.Identity;
using Moq;
using Dto.Auth;
using Services;
using Shared;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Tests.Auth;

public class LoginTest
{
    [Fact]
    public async Task Login_ShouldReturnValidToken_WithClaims_WhenCredentialsValid()
    {
        // Arrange
        var userManagerMock = IdentityMockHelper.MockUserManager();
        var signInManagerMock = IdentityMockHelper.MockSignInManager(userManagerMock);
        var roleManagerMock = IdentityMockHelper.MockRoleManager();

        var user = new IdentityUser { UserName = "test", Id = "123" };

        userManagerMock.Setup(x => x.FindByNameAsync("test")).ReturnsAsync(user);

        signInManagerMock
            .Setup(x => x.CheckPasswordSignInAsync(user, "Password123!", true))
            .ReturnsAsync(SignInResult.Success);

        userManagerMock
            .Setup(x => x.GetRolesAsync(user))
            .ReturnsAsync(new List<string> { Role.User.ToString(), Role.Admin.ToString() });

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
            { "Jwt:Secret", "bOJ3mlFet0amgxIhFYAmGnWphYq5M1UvjsCdlRVrNqY" },
            { "Jwt:ExpireMinutes", "60" }
            })
            .Build();

        var authService = new AuthService(
            signInManagerMock.Object,
            roleManagerMock.Object,
            configuration
        );

        // Act
        var tokenString = await authService.LoginAsync(new LoginDto
        {
            Username = "test",
            Password = "Password123!"
        });

        // Assert
        tokenString.Should().NotBeNullOrEmpty();

        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(tokenString!);

        token.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value.Should().Be("test");
        token.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value.Should().Be("123");
        token.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value)
            .Should().Contain(new[] { Role.User.ToString(), Role.Admin.ToString() });

        token.ValidTo.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(60), precision: TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Login_ShouldReturnNull_WhenUserDoesNotExist()
    {
        var userManagerMock = IdentityMockHelper.MockUserManager();
        var signInManagerMock = IdentityMockHelper.MockSignInManager(userManagerMock);
        var roleManagerMock = IdentityMockHelper.MockRoleManager();

        userManagerMock.Setup(x => x.FindByNameAsync("unknown")).ReturnsAsync((IdentityUser?)null);

        var authService = new AuthService(
            signInManagerMock.Object,
            roleManagerMock.Object,
            new ConfigurationBuilder().Build()
        );

        var token = await authService.LoginAsync(new LoginDto { Username = "unknown", Password = "pwd" });
        token.Should().BeNull();
    }

    [Fact]
    public async Task Login_ShouldReturnNull_WhenPasswordInvalid()
    {
        var userManagerMock = IdentityMockHelper.MockUserManager();
        var signInManagerMock = IdentityMockHelper.MockSignInManager(userManagerMock);
        var roleManagerMock = IdentityMockHelper.MockRoleManager();

        var user = new IdentityUser { UserName = "test", Id = "123" };
        userManagerMock.Setup(x => x.FindByNameAsync("test")).ReturnsAsync(user);

        signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, "WrongPassword", true))
                         .ReturnsAsync(SignInResult.Failed);

        var authService = new AuthService(
            signInManagerMock.Object,
            roleManagerMock.Object,
            new ConfigurationBuilder().Build()
        );

        var token = await authService.LoginAsync(new LoginDto { Username = "test", Password = "WrongPassword" });
        token.Should().BeNull();
    }
}