using BookStore.Infrastructure.Staff;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Identity;

namespace BookStore.Infrastructure.Data.Config;

public class StaffUserConfiguration : IEntityTypeConfiguration<StaffUser>
{
  public void Configure(EntityTypeBuilder<StaffUser> builder)
  {
    builder.ToTable("StaffUsers");
    builder.Property(user => user.Name).HasMaxLength(StaffUser.NameMaxLength);

    // Identity checks this too, but two requests at once could both pass its check.
    builder.HasIndex(user => user.NormalizedEmail).IsUnique();
  }
}

public class StaffRoleConfiguration : IEntityTypeConfiguration<IdentityRole<int>>
{
  public void Configure(EntityTypeBuilder<IdentityRole<int>> builder)
  {
    builder.ToTable("StaffRoles");
    builder.HasData(StaffRole.All.Select(role => new IdentityRole<int>
    {
      Id = role.Id,
      Name = role.Name,
      NormalizedName = role.Name.ToUpperInvariant(),
      ConcurrencyStamp = role.Name
    }));
  }
}

public class StaffUserRoleConfiguration : IEntityTypeConfiguration<IdentityUserRole<int>>
{
  public void Configure(EntityTypeBuilder<IdentityUserRole<int>> builder) => builder.ToTable("StaffUserRoles");
}

public class StaffUserClaimConfiguration : IEntityTypeConfiguration<IdentityUserClaim<int>>
{
  public void Configure(EntityTypeBuilder<IdentityUserClaim<int>> builder) => builder.ToTable("StaffUserClaims");
}

public class StaffUserLoginConfiguration : IEntityTypeConfiguration<IdentityUserLogin<int>>
{
  public void Configure(EntityTypeBuilder<IdentityUserLogin<int>> builder) => builder.ToTable("StaffUserLogins");
}

public class StaffUserTokenConfiguration : IEntityTypeConfiguration<IdentityUserToken<int>>
{
  public void Configure(EntityTypeBuilder<IdentityUserToken<int>> builder) => builder.ToTable("StaffUserTokens");
}

public class StaffRoleClaimConfiguration : IEntityTypeConfiguration<IdentityRoleClaim<int>>
{
  public void Configure(EntityTypeBuilder<IdentityRoleClaim<int>> builder) => builder.ToTable("StaffRoleClaims");
}

public class StaffSessionConfiguration : IEntityTypeConfiguration<StaffSession>
{
  public void Configure(EntityTypeBuilder<StaffSession> builder)
  {
    builder.Property(session => session.TokenHash).HasMaxLength(64);
    builder.HasIndex(session => session.TokenHash).IsUnique();
    builder.HasOne<StaffUser>().WithMany().HasForeignKey(session => session.StaffUserId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
