using Microsoft.Extensions.Configuration;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Moq;
using Dto.Auth;
using Services;
using Shared;

namespace Tests.Auth;

public class RegisterTest
{
    [Fact]
    public async Task Register_ShouldFail_WhenUserAlreadyExists()
    {
        var userManagerMock = IdentityMockHelper.MockUserManager();
        var signInManagerMock = IdentityMockHelper.MockSignInManager(userManagerMock);
        var roleManagerMock = IdentityMockHelper.MockRoleManager();

        // Simuler un utilisateur déjà existant
        userManagerMock.Setup(x => x.FindByNameAsync("test"))
                       .ReturnsAsync(new IdentityUser { UserName = "test" });

        var authService = new AuthService(signInManagerMock.Object, roleManagerMock.Object, new ConfigurationBuilder().Build());

        var result = await authService.RegisterAsync(new RegisterDto
        {
            Username = "test",
            Email = "test@test.com",
            Password = "Password123!"
        });

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Description.Contains("already exists"));
    }

    [Fact]
    public async Task Register_ShouldThrow_WhenDefaultRoleMissing()
    {
        var userManagerMock = IdentityMockHelper.MockUserManager();
        var signInManagerMock = IdentityMockHelper.MockSignInManager(userManagerMock);
        var roleManagerMock = IdentityMockHelper.MockRoleManager();

        userManagerMock.Setup(x => x.FindByNameAsync(It.IsAny<string>())).ReturnsAsync((IdentityUser?)null);
        roleManagerMock.Setup(x => x.RoleExistsAsync(Role.User.ToString())).ReturnsAsync(false);

        var authService = new AuthService(signInManagerMock.Object, roleManagerMock.Object, new ConfigurationBuilder().Build());

        await authService.Invoking(s => s.RegisterAsync(new RegisterDto
        {
            Username = "test",
            Email = "test@test.com",
            Password = "Password123!"
        })).Should().ThrowAsync<InvalidOperationException>()
          .WithMessage($"Default role '{Role.User}' does not exist.");
    }

    [Fact]
    public async Task Register_ShouldFail_WhenCreateAsyncFails()
    {
        var userManagerMock = IdentityMockHelper.MockUserManager();
        var signInManagerMock = IdentityMockHelper.MockSignInManager(userManagerMock);
        var roleManagerMock = IdentityMockHelper.MockRoleManager();

        userManagerMock.Setup(x => x.FindByNameAsync(It.IsAny<string>())).ReturnsAsync((IdentityUser?)null);
        roleManagerMock.Setup(x => x.RoleExistsAsync(Role.User.ToString())).ReturnsAsync(true);

        userManagerMock.Setup(x => x.CreateAsync(It.IsAny<IdentityUser>(), It.IsAny<string>()))
                       .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Creation failed" }));

        var authService = new AuthService(signInManagerMock.Object, roleManagerMock.Object, new ConfigurationBuilder().Build());

        var result = await authService.RegisterAsync(new RegisterDto
        {
            Username = "test",
            Email = "test@test.com",
            Password = "Password123!"
        });

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Description == "Creation failed");
    }

    [Fact]
    public async Task Register_ShouldFail_WhenAddToRoleFails()
    {
        var userManagerMock = IdentityMockHelper.MockUserManager();
        var signInManagerMock = IdentityMockHelper.MockSignInManager(userManagerMock);
        var roleManagerMock = IdentityMockHelper.MockRoleManager();

        userManagerMock.Setup(x => x.FindByNameAsync(It.IsAny<string>())).ReturnsAsync((IdentityUser?)null);
        roleManagerMock.Setup(x => x.RoleExistsAsync(Role.User.ToString())).ReturnsAsync(true);

        userManagerMock.Setup(x => x.CreateAsync(It.IsAny<IdentityUser>(), It.IsAny<string>()))
                       .ReturnsAsync(IdentityResult.Success);

        userManagerMock.Setup(x => x.AddToRoleAsync(It.IsAny<IdentityUser>(), Role.User.ToString()))
                       .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Role assignment failed" }));

        var authService = new AuthService(signInManagerMock.Object, roleManagerMock.Object, new ConfigurationBuilder().Build());

        var result = await authService.RegisterAsync(new RegisterDto
        {
            Username = "test",
            Email = "test@test.com",
            Password = "Password123!"
        });

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Description == "Role assignment failed");
    }
}