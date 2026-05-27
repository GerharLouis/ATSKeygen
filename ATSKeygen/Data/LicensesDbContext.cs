using ATSKeygen.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Text;

namespace ATSKeygen.Data
{
    public class LicensesDbContext : DbContext
    {
        public DbSet<Client> Clients { get; set; }
        public DbSet<License> Licenses { get; set; }
        public DbSet<Product> Products { get; set; }

        private readonly string _dbPath;

        public LicensesDbContext(string dbPath = "licenses.db")
        {
            _dbPath = dbPath;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite($"Data Source={_dbPath}");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Client>(entity =>
            {
                entity.Property(e => e.Email).HasDefaultValueSql("''");
                entity.Property(e => e.Phone).HasDefaultValueSql("''");
                entity.Property(e => e.Notes).HasDefaultValueSql("''");
                entity.Property(e => e.ContactPerson).HasDefaultValueSql("''");
                entity.Property(e => e.Country).HasDefaultValueSql("''");
                entity.Property(e => e.IsActive).HasDefaultValue(1);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("''");
            });

            modelBuilder.Entity<Product>(entity =>
            {
                entity.Property(e => e.Version).HasDefaultValueSql("''");
                entity.Property(e => e.Description).HasDefaultValueSql("''");
                entity.Property(e => e.Sku).HasDefaultValueSql("''");
                entity.Property(e => e.LicenseType).HasDefaultValueSql("'perpetual'");
                entity.Property(e => e.MaxUsersDefault).HasDefaultValue(1);
                entity.Property(e => e.GraceDays).HasDefaultValue(7);
                entity.Property(e => e.IsActive).HasDefaultValue(1);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("''");
            });

            modelBuilder.Entity<License>(entity =>
            {
                entity.HasOne(l => l.Client)
                      .WithMany(c => c.Licenses)
                      .HasForeignKey(l => l.ClientId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(l => l.ProductRef)
                      .WithMany(p => p.Licenses)
                      .HasForeignKey(l => l.ProductId)
                      .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}
