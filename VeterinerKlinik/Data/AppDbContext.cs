using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

// IdentityDbContext: Identity'nin kullanıcı/rol tablolarını (AspNetUsers, AspNetRoles...) da içerir.
// Kendi tablolarımızı DbSet olarak ekliyoruz. Code First: tablolar bu sınıftan, migration ile üretilir.
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity tablolarının ayarları için base çağrısı şart.
        base.OnModelCreating(modelBuilder);

        // SQLite decimal türünü doğal desteklemez; double olarak saklayınca
        // LINQ'daki Sum / OrderBy gibi işlemler veritabanında çalışabilir.
        modelBuilder.Entity<Hizmet>().Property(h => h.Ucret).HasConversion<double>();
        modelBuilder.Entity<Randevu>().Property(r => r.Ucret).HasConversion<double>();

        // Çoka-çok: Veteriner <-> UzmanlikAlani ve Veteriner <-> Hizmet
        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Uzmanliklar)
            .WithMany(u => u.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));

        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        // Hekimin Identity kullanıcısı silinirse hekim kaydı kalsın, bağlantı boşalsın.
        modelBuilder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithMany()
            .HasForeignKey(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Musaitlik>()
            .HasOne(m => m.Veteriner)
            .WithMany(v => v.Musaitlikler)
            .HasForeignKey(m => m.VeterinerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip)
            .WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(e => e.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        // Geçmiş randevusu olan hizmet veya hekim silinemesin (Restrict).
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Bire-bir: her randevunun en fazla bir muayene notu olur.
        modelBuilder.Entity<MuayeneNotu>()
            .HasOne(m => m.Randevu)
            .WithOne(r => r.MuayeneNotu)
            .HasForeignKey<MuayeneNotu>(m => m.RandevuId)
            .OnDelete(DeleteBehavior.Cascade);

        // Çakışma sorgusu hızlı çalışsın diye indeks
        modelBuilder.Entity<Randevu>()
            .HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });

        modelBuilder.Entity<ApplicationUser>()
            .HasIndex(u => u.McpToken)
            .IsUnique();
    }
}
