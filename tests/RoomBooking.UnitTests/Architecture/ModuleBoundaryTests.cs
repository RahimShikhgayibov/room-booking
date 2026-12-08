using System.Reflection;
using RoomBooking.Modules.Reservations;
using RoomBooking.Modules.Rooms;
using RoomBooking.Modules.Users;

namespace RoomBooking.UnitTests.Architecture;

/// <summary>
/// Modul monolitin qaydalarını kodla yoxlayır (ADR-0001):
/// 1) modul xaricə yalnız Contracts və giriş sinfini (XxxModule) açır;
/// 2) asılılıq istiqaməti: Reservations -> Rooms -> Users, əksinə yox.
/// </summary>
public class ModuleBoundaryTests
{
    public static TheoryData<string> ModuleAssemblies => new()
    {
        typeof(UsersModule).Assembly.GetName().Name!,
        typeof(RoomsModule).Assembly.GetName().Name!,
        typeof(ReservationsModule).Assembly.GetName().Name!,
    };

    [Theory]
    [MemberData(nameof(ModuleAssemblies))]
    public void Module_exposes_only_contracts_and_entry_point(string assemblyName)
    {
        var assembly = Assembly.Load(assemblyName);

        var leaking = assembly.GetExportedTypes()
            .Where(t => t.Namespace is not null
                        && !t.Namespace.EndsWith(".Contracts", StringComparison.Ordinal)
                        && !t.Namespace.EndsWith(".Data.Migrations", StringComparison.Ordinal) // EF generasiya edir
                        && !t.Name.EndsWith("Module", StringComparison.Ordinal))
            .Select(t => t.FullName)
            .ToList();

        Assert.Empty(leaking);
    }

    [Fact]
    public void Users_module_depends_on_no_other_module()
    {
        var references = ReferencedModules(typeof(UsersModule).Assembly);

        Assert.Empty(references);
    }

    [Fact]
    public void Rooms_module_depends_only_on_users()
    {
        var references = ReferencedModules(typeof(RoomsModule).Assembly);

        Assert.Equal(["RoomBooking.Modules.Users"], references);
    }

    private static List<string> ReferencedModules(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(n => n.StartsWith("RoomBooking.Modules.", StringComparison.Ordinal))
            .Order()
            .ToList();
}
