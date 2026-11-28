using Microsoft.EntityFrameworkCore;
namespace LoyaltySystem.Database.AppDbContextModels;

public class AdminRole { public string Name { get; set; } = ""; }
public class AdminPermission { public string Name { get; set; } = ""; }
public class AdminRolePermission
{
    public string RoleName { get; set; } = "";
    public string PermissionName { get; set; } = "";
}
public partial class AppDbContext
{
    public DbSet<AdminRole> AdminRoles => Set<AdminRole>();
    public DbSet<AdminPermission> AdminPermissions => Set<AdminPermission>();
    public DbSet<AdminRolePermission> AdminRolePermissions => Set<AdminRolePermission>();
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AdminRole>(e => { e.ToTable("admin_roles"); e.HasKey(x => x.Name); e.Property(x => x.Name).HasColumnName("name").HasMaxLength(20); });
        modelBuilder.Entity<AdminPermission>(e => { e.ToTable("admin_permissions"); e.HasKey(x => x.Name); e.Property(x => x.Name).HasColumnName("name").HasMaxLength(100); });
        modelBuilder.Entity<AdminRolePermission>(e => {
            e.ToTable("admin_role_permissions"); e.HasKey(x => new { x.RoleName, x.PermissionName });
            e.Property(x => x.RoleName).HasColumnName("role_name").HasMaxLength(20);
            e.Property(x => x.PermissionName).HasColumnName("permission_name").HasMaxLength(100);
            e.HasOne<AdminRole>().WithMany().HasForeignKey(x => x.RoleName);
            e.HasOne<AdminPermission>().WithMany().HasForeignKey(x => x.PermissionName);
        });
    }
}
