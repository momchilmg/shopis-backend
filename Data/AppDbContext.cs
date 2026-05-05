using Microsoft.EntityFrameworkCore;
using ShopIS.Entities;

namespace ShopIS.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(category => category.Name)
                .IsRequired()
                .HasMaxLength(Category.NameMaxLength);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(product => product.Name)
                .IsRequired()
                .HasMaxLength(Product.NameMaxLength);

            entity.Property(product => product.Description)
                .IsRequired()
                .HasMaxLength(Product.DescriptionMaxLength);

            entity.Property(product => product.Price)
                .HasColumnType("decimal(18,2)");

            entity.Property(product => product.StockQuantity)
                .IsRequired();

            entity.Property(product => product.IsDeleted)
                .IsRequired();

            entity.HasOne(product => product.Category)
                .WithMany()
                .HasForeignKey(product => product.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.Property(order => order.OrderNumber)
                .IsRequired()
                .HasMaxLength(Order.OrderNumberMaxLength);

            entity.Property(order => order.CustomerName)
                .IsRequired()
                .HasMaxLength(Order.CustomerNameMaxLength);

            entity.Property(order => order.CustomerEmail)
                .IsRequired()
                .HasMaxLength(Order.CustomerEmailMaxLength);

            entity.Property(order => order.CustomerPhone)
                .IsRequired()
                .HasMaxLength(Order.CustomerPhoneMaxLength);

            entity.Property(order => order.ShippingAddress)
                .IsRequired()
                .HasMaxLength(Order.ShippingAddressMaxLength);

            entity.Property(order => order.TotalAmount)
                .HasColumnType("decimal(18,2)");

            entity.HasIndex(order => order.OrderNumber)
                .IsUnique();
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.Property(orderItem => orderItem.ProductNameSnapshot)
                .IsRequired()
                .HasMaxLength(OrderItem.ProductNameSnapshotMaxLength);

            entity.Property(orderItem => orderItem.UnitPriceSnapshot)
                .HasColumnType("decimal(18,2)");

            entity.Property(orderItem => orderItem.LineTotalSnapshot)
                .HasColumnType("decimal(18,2)");

            entity.HasOne(orderItem => orderItem.Order)
                .WithMany(order => order.OrderItems)
                .HasForeignKey(orderItem => orderItem.OrderId);

            entity.HasOne(orderItem => orderItem.Product)
                .WithMany()
                .HasForeignKey(orderItem => orderItem.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
