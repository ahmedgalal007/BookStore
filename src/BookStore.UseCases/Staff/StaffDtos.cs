namespace BookStore.UseCases.Staff;

public record StaffMemberDto(int Id, string Name, string Email, IReadOnlyList<string> Roles, bool IsActive);

/// <summary>The signed-in person. While they must change their password they have no permissions.</summary>
public record CurrentStaffDto(int Id, string Name, string Email, bool MustChangePassword, IReadOnlyList<string> Roles,
  IReadOnlyList<string> Permissions);

public record StaffSessionDto(int Id, CurrentStaffDto Staff);

public record SignedInDto(Secret Token, CurrentStaffDto Staff);
