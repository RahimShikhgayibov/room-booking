using RoomBooking.Modules.Users.Contracts;
using RoomBooking.Modules.Users.Domain;
using RoomBooking.SharedKernel;

namespace RoomBooking.UnitTests.Users;

public class UserTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Email_is_normalized_to_lower_case()
    {
        var user = User.Create("Aysel Məmmədova", "  Aysel@UNI.az ", UserRole.Student, Now);

        Assert.Equal("aysel@uni.az", user.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Invalid_email_is_rejected(string? email)
    {
        var ex = Assert.Throws<ValidationException>(() => User.Create("Aysel", email, UserRole.Student, Now));

        Assert.Equal("user.email_invalid", ex.Code);
    }

    [Fact]
    public void Unknown_role_is_rejected()
    {
        var ex = Assert.Throws<ValidationException>(() => User.Create("Aysel", "a@uni.az", (UserRole)99, Now));

        Assert.Equal("user.role_invalid", ex.Code);
    }
}
