using Microsoft.EntityFrameworkCore;

namespace Capstone.Core.Models;

public sealed class InventoryGroupEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int CreationOrder { get; set; }
    public List<InventoryItemEntity> Items { get; set; } = [];
}

public sealed class InventoryItemEntity
{
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public ItemCategory Category { get; set; }
    public EquipmentSlot? EquipmentSlot { get; set; }
    public int RequiredLevel { get; set; }
    public int Quantity { get; set; } = 1;
    public bool IsEquipped { get; set; }
    public int StoreOrder { get; set; }
    public int? GroupId { get; set; }
    public InventoryGroupEntity? Group { get; set; }
}

public sealed class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options)
        : base(options)
    {
    }

    public DbSet<InventoryItemEntity> Items => Set<InventoryItemEntity>();
    public DbSet<InventoryGroupEntity> Groups => Set<InventoryGroupEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryItemEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).IsRequired();
            entity.Property(e => e.DisplayName).IsRequired();
            entity.Property(e => e.Category).IsRequired();
            entity.Property(e => e.EquipmentSlot);
            entity.Property(e => e.RequiredLevel).IsRequired();
            entity.Property(e => e.Quantity).HasDefaultValue(1).IsRequired();
            entity.Property(e => e.IsEquipped).HasDefaultValue(false).IsRequired();
            entity.Property(e => e.StoreOrder).IsRequired();
            entity.HasIndex(e => e.StoreOrder);
            entity.HasIndex(e => e.Id).IsUnique();
            entity.HasIndex(e => e.EquipmentSlot)
                .IsUnique()
                .HasFilter("\"IsEquipped\" = 1");
            entity.HasOne(e => e.Group)
                .WithMany(g => g.Items)
                .HasForeignKey(e => e.GroupId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<InventoryGroupEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired();
            entity.HasIndex(e => e.Name).IsUnique();
            entity.Property(e => e.CreationOrder).IsRequired();
        });
    }
}
