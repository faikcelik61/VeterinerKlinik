using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinik.Data;

// Uygulamanın veritabanı bağlamı (DbContext).
// EF Core "Code First" yaklaşımıyla tabloları buradaki DbSet'lerden üretir.
// 2. adımda modelleri (Hizmet, Veteriner, EvcilHayvan, AsiKaydi, Randevu...) buraya DbSet olarak ekleyeceğiz.
// 3. adımda Identity için bu sınıfı IdentityDbContext'ten türeteceğiz.
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // İlişki ve kısıt ayarları (Fluent API) ileride buraya gelecek.
    }
}
