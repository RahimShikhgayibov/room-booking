using RoomBooking.SharedKernel;

namespace RoomBooking.UnitTests.SharedKernel;

public class DomainExceptionTests
{
    [Fact]
    public void Domain_exception_keeps_code_and_message()
    {
        var ex = new ConflictException("room.name_taken", "Bu adda otaq artıq var.");

        Assert.Equal("room.name_taken", ex.Code);
        Assert.Equal("Bu adda otaq artıq var.", ex.Message);
    }

    [Fact]
    public void All_domain_errors_share_one_base_type()
    {
        DomainException[] errors =
        [
            new ValidationException("a", "a"),
            new NotFoundException("b", "b"),
            new ConflictException("c", "c"),
            new UnauthorizedException("d", "d"),
            new ForbiddenException("e", "e"),
        ];

        Assert.All(errors, e => Assert.IsAssignableFrom<DomainException>(e));
    }
}
