using Domain.Structure;
using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Users;

internal sealed class SupervisorRoleRequestConfiguration : IEntityTypeConfiguration<SupervisorRoleRequest>
{
    public void Configure(EntityTypeBuilder<SupervisorRoleRequest> builder)
    {
        builder.ToTable("supervisor_role_requests", Schemas.Users);
        builder.HasKey(request => request.Id);

        builder.Property(request => request.Position).HasMaxLength(ColumnLengths.Name);
        builder.HasRowVersion();

        builder.HasIndex(request => request.Status);

        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(request => request.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.References<SupervisorRoleRequest, Department>(request => request.DepartmentId);
        builder.References<SupervisorRoleRequest, AdminProfile>(request => request.ReviewedById);
    }
}
