using Microsoft.EntityFrameworkCore;
using SafetyVault.Api.Entities;

namespace SafetyVault.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<Checklist> Checklists => Set<Checklist>();
        public DbSet<Item> Items => Set<Item>();
        public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
        public DbSet<StockBatch> StockBatches => Set<StockBatch>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Document> Documents => Set<Document>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<ChecklistItem>()
                .HasOne(ci => ci.Item)
                .WithMany(i => i.ChecklistItems)
                .HasForeignKey(ci => ci.ItemId)
                .OnDelete(DeleteBehavior.Restrict);
            //Artikel mit Chargen darf nicht gelöscht werden, wenn Chargen existieren, Bestand würde sonst verloren gehen
            modelBuilder.Entity<StockBatch>()
                .HasOne(sb => sb.Item)
                .WithMany(i => i.StockBatches)
                .HasForeignKey(sb => sb.ItemId)
                .OnDelete(DeleteBehavior.Restrict);
            //Checklist- und Item-Name auf 100 Zeichen begrenzen
            modelBuilder.Entity<Checklist>()
                .Property(c => c.Name)
                .HasMaxLength(100);
            modelBuilder.Entity<Item>()
                .Property(i => i.Name)
                .HasMaxLength(100);
            //Artikelname eindeutig?
            modelBuilder.Entity<Item>()
                .HasIndex(i => new { i.UserId, i.Name })
                .IsUnique();
            //Checklistenname eindeutig?
            modelBuilder.Entity<Checklist>()
                .HasIndex(c => new { c.UserId, c.Name })
                .IsUnique();
            //Index auf ItemId und BestBefore in StockBatch, um doppelte Chargen für denselben Artikel und dasselbe Haltbarkeitsdatum zu verhindern, auch ohne MHD nur eine Charge pro Artikel -> kein Filter
            modelBuilder.Entity<StockBatch>()
                .HasIndex(sb => new { sb.ItemId, sb.BestBefore })
                .IsUnique()
                .HasFilter(null);
            //Description auf 500 Zeichen begrenzen
            modelBuilder.Entity<Checklist>()
                .Property(c => c.Description)
                .HasMaxLength(500);
            modelBuilder.Entity<Item>()
                .Property(i => i.Description)
                .HasMaxLength(500);
            //UserName auf 100 Zeichen begrenzen
            modelBuilder.Entity<User>()
                .Property(u => u.UserName)
                .HasMaxLength(100)
                .IsRequired();
            //UserName eindeutig, sonst wäre Login nicht eindeutig
            modelBuilder.Entity<User>()
                .HasIndex(u => u.UserName)
                .IsUnique();
            //UserEmail auf 254 Zeichen begrenzen, da dies die maximale Länge einer E-Mail-Adresse ist
            modelBuilder.Entity<User>()
                .Property(u => u.UserEmail)
                .HasMaxLength(254)
                .IsRequired();
            //UserEmail eindeutig, sonst wäre Login nicht eindeutig
            modelBuilder.Entity<User>()
                .HasIndex(u => u.UserEmail)
                .IsUnique();
            //PasswordHash max 84 Zeichen vom PasswordHasher, plus Puffer für stärkere Verfahren
            modelBuilder.Entity<User>()
                .Property(u => u.PasswordHash)
                .HasMaxLength(254)
                .IsRequired();
            modelBuilder.Entity<Checklist>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Item>()
                .HasOne(i => i.User)
                .WithMany()
                .HasForeignKey(i => i.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            //Dokument-Metadaten: Datei liegt verschlüsselt im Blob-Storage
            modelBuilder.Entity<Document>()
                .HasOne(d => d.User)
                .WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Document>()
                .Property(d => d.FileName)
                .HasMaxLength(255)
                .IsRequired();
            modelBuilder.Entity<Document>()
                .Property(d => d.ContentType)
                .HasMaxLength(100)
                .IsRequired();
            modelBuilder.Entity<Document>()
                .Property(d => d.BlobName)
                .HasMaxLength(100)
                .IsRequired();
            modelBuilder.Entity<Document>()
                .Property(d => d.Nonce)
                .HasMaxLength(12)
                .IsFixedLength()
                .IsRequired();
            modelBuilder.Entity<Document>()
                .Property(d => d.Tag)
                .HasMaxLength(16)
                .IsFixedLength()
                .IsRequired();
            modelBuilder.Entity<Document>()
                .HasIndex(d => d.BlobName)
                .IsUnique();
        }
    }
}
