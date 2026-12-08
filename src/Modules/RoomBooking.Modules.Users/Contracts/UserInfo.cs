namespace RoomBooking.Modules.Users.Contracts;

public enum UserRole
{
    Student = 0,
    Staff = 1,
    Admin = 2,
}

/// <summary>Digər modulların istifadəçi haqqında görə biləcəyi yeganə məlumat.</summary>
public sealed record UserInfo(Guid Id, string FullName, string Email, UserRole Role)
{
    public bool IsAdmin => Role == UserRole.Admin;
}
