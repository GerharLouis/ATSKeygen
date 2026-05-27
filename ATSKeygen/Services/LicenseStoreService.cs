using ATSKeygen.Data;
using ATSKeygen.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;

namespace ATSKeygen.Services
{
    public record LicenseRow(
    int Id,
    string ClientName,
    string Product,
    string? LicenseKey,
    string? ExpiryDate,
    int? MaxUsers,
    string? Hwid,
    string? DateGenerated,
    string? ClientEmail = null);

    public class LicenseStoreService
    {
        private readonly LicensesDbContext _db;

        public LicenseStoreService(LicensesDbContext db)
        {
            _db = db;
        }

        // ── Licenses ─────────────────────────────────────────────────────────────

        public async Task SaveLicenseAsync(string client, string product, string licenseKey,
            string expiry, int users, string hwid, int? clientId = null, int? productId = null)
        {
            _db.Licenses.Add(new License
            {
                ClientName = client,
                Product = product,
                LicenseKey = licenseKey,
                ExpiryDate = expiry,
                MaxUsers = users,
                Hwid = hwid,
                DateGenerated = DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd"),
                ClientId = clientId,
                ProductId = productId
            });
            await _db.SaveChangesAsync();
        }

        public async Task<List<LicenseRow>> FetchAllAsync(bool orderDesc = true)
        {
            var query = _db.Licenses
                .Include(l => l.Client)
                .Include(l => l.ProductRef);

            var ordered = orderDesc
                ? query.OrderByDescending(l => l.Id)
                : query.OrderBy(l => l.Id);

            return await ordered.Select(l => new LicenseRow(
                l.Id,
                l.Client != null ? l.Client.Name : (l.ClientName ?? string.Empty),
                l.ProductRef != null ? l.ProductRef.Name : (l.Product ?? string.Empty),
                l.LicenseKey,
                l.ExpiryDate,
                l.MaxUsers,
                l.Hwid,
                l.DateGenerated,
                l.Client != null ? l.Client.Email : null
            )).ToListAsync();
        }

        public async Task<List<LicenseRow>> SearchAsync(string term)
        {
            var pattern = $"%{term}%";

            return await _db.Licenses
                .Include(l => l.Client)
                .Include(l => l.ProductRef)
                .Where(l =>
                    EF.Functions.Like(l.ClientName ?? string.Empty, pattern) ||
                    EF.Functions.Like(l.Product ?? string.Empty, pattern) ||
                    EF.Functions.Like(l.Hwid ?? string.Empty, pattern) ||
                    EF.Functions.Like(l.LicenseKey ?? string.Empty, pattern) ||
                    (l.Client != null && EF.Functions.Like(l.Client.Name, pattern)) ||
                    (l.ProductRef != null && EF.Functions.Like(l.ProductRef.Name, pattern)))
                .OrderByDescending(l => l.Id)
                .Select(l => new LicenseRow(
                    l.Id,
                    l.Client != null ? l.Client.Name : (l.ClientName ?? string.Empty),
                    l.ProductRef != null ? l.ProductRef.Name : (l.Product ?? string.Empty),
                    l.LicenseKey,
                    l.ExpiryDate,
                    l.MaxUsers,
                    l.Hwid,
                    l.DateGenerated,
                    l.Client != null ? l.Client.Email : null
                )).ToListAsync();
        }

        public async Task UpdateLicenseAsync(int licenseId, string licenseKey, string expiryDate, int maxUsers)
        {
            var license = await _db.Licenses.FindAsync(licenseId);
            if (license is null) return;
            license.LicenseKey = licenseKey;
            license.ExpiryDate = expiryDate;
            license.MaxUsers = maxUsers;
            await _db.SaveChangesAsync();
        }

        public async Task DeleteLicenseAsync(int licenseId)
        {
            var license = await _db.Licenses.FindAsync(licenseId);
            if (license is null) return;
            _db.Licenses.Remove(license);
            await _db.SaveChangesAsync();
        }

        // ── Clients ──────────────────────────────────────────────────────────────

        public async Task<List<Client>> FetchClientsAsync() =>
            await _db.Clients.OrderBy(c => c.Name).ToListAsync();

        public async Task<int> SaveClientAsync(string name, string contactPerson = "",
            string email = "", string phone = "", string country = "", string notes = "",
            int isActive = 1)
        {
            var client = new Client
            {
                Name = name,
                ContactPerson = contactPerson,
                Email = email,
                Phone = phone,
                Country = country,
                Notes = notes,
                IsActive = isActive,
                CreatedAt = DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd")
            };
            _db.Clients.Add(client);
            await _db.SaveChangesAsync();
            return client.Id;
        }

        public async Task UpdateClientAsync(int clientId, string name, string contactPerson,
            string email, string phone, string country, int isActive, string notes)
        {
            var client = await _db.Clients.FindAsync(clientId);
            if (client is null) return;

            client.Name = name;
            client.ContactPerson = contactPerson;
            client.Email = email;
            client.Phone = phone;
            client.Country = country;
            client.IsActive = isActive;
            client.Notes = notes;
            await _db.SaveChangesAsync();
        }

        public async Task DeleteClientAsync(int clientId)
        {
            var client = await _db.Clients.FindAsync(clientId);
            if (client is null) return;
            _db.Clients.Remove(client);
            await _db.SaveChangesAsync();
        }

        public async Task<int?> GetClientIdByNameAsync(string name) =>
            await _db.Clients
                .Where(c => c.Name == name)
                .Select(c => (int?)c.Id)
                .FirstOrDefaultAsync();

        // ── Products ─────────────────────────────────────────────────────────────

        public async Task<List<Product>> FetchProductsAsync() =>
            await _db.Products.OrderBy(p => p.Name).ToListAsync();

        public async Task<int> SaveProductAsync(string name, string sku = "",
            string licenseType = "perpetual", string version = "",
            int maxUsersDefault = 1, int graceDays = 7, string description = "")
        {
            var product = new Product
            {
                Name = name,
                Sku = sku,
                LicenseType = licenseType,
                Version = version,
                MaxUsersDefault = maxUsersDefault,
                GraceDays = graceDays,
                IsActive = 1,
                Description = description,
                CreatedAt = DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd")
            };
            _db.Products.Add(product);
            await _db.SaveChangesAsync();
            return product.Id;
        }

        public async Task UpdateProductAsync(int productId, string name, string sku,
            string licenseType, string version, int maxUsersDefault,
            int graceDays, int isActive, string description)
        {
            var product = await _db.Products.FindAsync(productId);
            if (product is null) return;

            product.Name = name;
            product.Sku = sku;
            product.LicenseType = licenseType;
            product.Version = version;
            product.MaxUsersDefault = maxUsersDefault;
            product.GraceDays = graceDays;
            product.IsActive = isActive;
            product.Description = description;
            await _db.SaveChangesAsync();
        }

        public async Task DeleteProductAsync(int productId)
        {
            var product = await _db.Products.FindAsync(productId);
            if (product is null) return;
            _db.Products.Remove(product);
            await _db.SaveChangesAsync();
        }

        public async Task<int?> GetProductIdByNameAsync(string name) =>
            await _db.Products
                .Where(p => p.Name == name)
                .Select(p => (int?)p.Id)
                .FirstOrDefaultAsync();

        public async Task<Product?> GetProductByNameAsync(string name) =>
            await _db.Products
                .Where(p => EF.Functions.Collate(p.Name, "NOCASE") == name)
                .FirstOrDefaultAsync();

        // ── Database Maintenance ──────────────────────────────────────────────────

        public async Task BackupDatabaseAsync(string destinationPath)
        {
            // Use a dedicated connection so EF Core's own connection is undisturbed.
            var dbPath = ((SqliteConnection)_db.Database.GetDbConnection()).DataSource;

            await Task.Run(() =>
            {
                using var source = new SqliteConnection($"Data Source={dbPath}");
                source.Open();
                using var dest = new SqliteConnection($"Data Source={destinationPath}");
                dest.Open();
                source.BackupDatabase(dest);
            });
        }

        public Task RestoreDatabaseAsync(string sourcePath)
        {
            var dbPath = ((SqliteConnection)_db.Database.GetDbConnection()).DataSource;

            // Close EF's connection, clear the pool so SQLite releases the file lock,
            // then overwrite the database file.
            _db.Database.CloseConnection();
            _db.ChangeTracker.Clear();
            SqliteConnection.ClearAllPools();

            File.Copy(sourcePath, dbPath, overwrite: true);

            return Task.CompletedTask;
        }
    }

}
