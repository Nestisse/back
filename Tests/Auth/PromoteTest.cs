using Microsoft.AspNetCore.Identity;
using Moq;
using Services;
using Shared;
using Microsoft.Extensions.Options;
using FluentAssertions;

namespace Tests.Auth;

public class PromoteTest
{
    private AuthService CreateAuthService(
        SignInManager<IdentityUser> signInManager,
        RoleManager<IdentityRole> roleManager)
    {
        return new AuthService(signInManager, roleManager, Options.Create(new JwtOptions()));
    }

    [Fact]
    public async Task PromoteToAdmin_ShouldReturnSuccess_AndCallAddToRole_WhenUserExists()
    {
        // Arrange
        var userManagerMock = IdentityMockHelper.MockUserManager();
        var signInManagerMock = IdentityMockHelper.MockSignInManager(userManagerMock);
        var roleManagerMock = IdentityMockHelper.MockRoleManager();

        var user = new IdentityUser { UserName = "test", Id = "123" };

        userManagerMock.Setup(x => x.FindByNameAsync("test")).ReturnsAsync(user);
        userManagerMock.Setup(x => x.AddToRoleAsync(user, Role.Admin.ToString()))
                       .ReturnsAsync(IdentityResult.Success);

        var authService = CreateAuthService(signInManagerMock.Object, roleManagerMock.Object);

        // Act
        var result = await authService.PromoteToAdminAsync("test");

        // Assert
        result.Succeeded.Should().BeTrue();
        userManagerMock.Verify(x => x.AddToRoleAsync(user, Role.Admin.ToString()), Times.Once);
    }

    [Fact]
    public async Task PromoteToAdmin_ShouldFail_WhenUserDoesNotExist()
    {
        // Arrange
        var userManagerMock = IdentityMockHelper.MockUserManager();
        var signInManagerMock = IdentityMockHelper.MockSignInManager(userManagerMock);
        var roleManagerMock = IdentityMockHelper.MockRoleManager();

        userManagerMock.Setup(x => x.FindByNameAsync("unknown")).ReturnsAsync((IdentityUser?)null);

        var authService = CreateAuthService(signInManagerMock.Object, roleManagerMock.Object);

        // Act
        var result = await authService.PromoteToAdminAsync("unknown");

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Description == "User not found.");
        userManagerMock.Verify(x => x.AddToRoleAsync(It.IsAny<IdentityUser>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task PromoteToAdmin_ShouldFail_WhenAddToRoleFails()
    {
        // Arrange
        var userManagerMock = IdentityMockHelper.MockUserManager();
        var signInManagerMock = IdentityMockHelper.MockSignInManager(userManagerMock);
        var roleManagerMock = IdentityMockHelper.MockRoleManager();

        var user = new IdentityUser { UserName = "test", Id = "123" };

        userManagerMock.Setup(x => x.FindByNameAsync("test")).ReturnsAsync(user);
        userManagerMock.Setup(x => x.AddToRoleAsync(user, Role.Admin.ToString()))
                       .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Role assignment failed" }));

        var authService = CreateAuthService(signInManagerMock.Object, roleManagerMock.Object);

        // Act
        var result = await authService.PromoteToAdminAsync("test");

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Description == "Role assignment failed");
    }
}