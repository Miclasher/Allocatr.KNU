using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database;

internal static class EntityTypeBuilderExtensions
{
    /// <summary>Maps an id to a foreign key without a navigation. Deleting the referenced row is blocked.</summary>
    public static void References<TEntity, TPrincipal>(
        this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, object?>> foreignKey)
        where TEntity : class
        where TPrincipal : class =>
        builder.HasOne<TPrincipal>()
            .WithMany()
            .HasForeignKey(foreignKey)
            .OnDelete(DeleteBehavior.Restrict);

    /// <summary>Maps a many-to-many collection to a join table. Deleting the linked row is blocked.</summary>
    public static void HasLinks<TEntity, TLinked>(
        this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, IEnumerable<TLinked>?>> collection,
        string table,
        string schema)
        where TEntity : class
        where TLinked : class
    {
        string ownerKey = $"{typeof(TEntity).Name}Id";
        string linkedKey = $"{typeof(TLinked).Name}Id";

        builder.HasMany(collection)
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                table,
                join => LinkTo<TLinked>(join, linkedKey, DeleteBehavior.Restrict),
                join => LinkTo<TEntity>(join, ownerKey, DeleteBehavior.Cascade),
                join =>
                {
                    join.ToTable(table, schema);
                    join.HasKey(ownerKey, linkedKey);
                });
    }

    /// <summary>Makes concurrent updates of the same row fail, using the Postgres system column <c>xmin</c>.</summary>
    public static void HasRowVersion<TEntity>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : class =>
        builder.Property<uint>("RowVersion").HasColumnName("xmin").IsRowVersion();

    // The key type is explicit because the linked entity's own key may not be configured yet.
    private static ReferenceCollectionBuilder<TPrincipal, Dictionary<string, object>> LinkTo<TPrincipal>(
        EntityTypeBuilder<Dictionary<string, object>> join,
        string foreignKey,
        DeleteBehavior deleteBehavior)
        where TPrincipal : class
    {
        join.IndexerProperty<Guid>(foreignKey);

        return join.HasOne<TPrincipal>().WithMany().HasForeignKey(foreignKey).OnDelete(deleteBehavior);
    }
}
