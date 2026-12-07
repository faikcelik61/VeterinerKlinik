using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

// Uygulama ilk açıldığında: bekleyen migration'ları uygular, rolleri, admin hesabını
// ve deneme verilerini (hizmetler, hekimler, örnek üye ve hayvan) oluşturur.
// Veri zaten varsa tekrar eklemez.
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.MigrateAsync();

        // 1) Roller
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        // 2) Admin hesabı (e-posta appsettings.json -> Seed:AdminEmail)
        var adminEmail = config["Seed:AdminEmail"] ?? "ogrencinumarasi@sakarya.edu.tr";
        var adminSifre = config["Seed:AdminPassword"] ?? "sau";
        await KullaniciOlustur(userManager, adminEmail, adminSifre, "Sistem Yöneticisi", Roller.Admin);

        // 3) Klinik
        if (!await db.Klinikler.AnyAsync())
        {
            db.Klinikler.Add(new Klinik
            {
                Ad = "Sakarya Pati Veteriner Kliniği",
                Adres = "Serdivan / Sakarya",
                Telefon = "02640000000",
                AcilisSaati = new TimeOnly(9, 0),
                KapanisSaati = new TimeOnly(18, 0),
                HaftaSonuAcik = false
            });
            await db.SaveChangesAsync();
        }

        // 4) Hizmetler ve uzmanlıklar
        if (!await db.Hizmetler.AnyAsync())
        {
            db.Hizmetler.AddRange(
                new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 500, Aciklama = "Genel sağlık kontrolü" },
                new Hizmet { Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 350, Aciklama = "Karma, kuduz, iç-dış parazit vb." },
                new Hizmet { Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 4000, Aciklama = "Ameliyat; öncesinde aç bırakılmalıdır" },
                new Hizmet { Ad = "Diş Temizliği", SureDakika = 60, Ucret = 1500 },
                new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 700 });
            await db.SaveChangesAsync();
        }

        if (!await db.UzmanlikAlanlari.AnyAsync())
        {
            db.UzmanlikAlanlari.AddRange(
                new UzmanlikAlani { Ad = "Küçük Hayvan" },
                new UzmanlikAlani { Ad = "Egzotik Hayvan" },
                new UzmanlikAlani { Ad = "Cerrahi" },
                new UzmanlikAlani { Ad = "Dermatoloji" });
            await db.SaveChangesAsync();
        }

        // 5) Hekimler (her biri "Veteriner" rolünde bir kullanıcıya bağlı)
        if (!await db.Veterinerler.AnyAsync())
        {
            var hizmetler = await db.Hizmetler.ToListAsync();
            var uzmanliklar = await db.UzmanlikAlanlari.ToListAsync();

            var vet1User = await KullaniciOlustur(userManager, "ayse.vet@klinik.com", "sau", "Vet. Hek. Ayşe Yılmaz", Roller.Veteriner);
            var vet2User = await KullaniciOlustur(userManager, "mehmet.vet@klinik.com", "sau", "Vet. Hek. Mehmet Demir", Roller.Veteriner);

            var vet1 = new Veteriner
            {
                AdSoyad = "Ayşe Yılmaz",
                Unvan = "Vet. Hek.",
                KullaniciId = vet1User?.Id,
                Uzmanliklar = uzmanliklar.Where(u => u.Ad is "Küçük Hayvan" or "Dermatoloji").ToList(),
                Hizmetler = hizmetler.Where(h => h.Ad != "Kısırlaştırma").ToList()
            };
            var vet2 = new Veteriner
            {
                AdSoyad = "Mehmet Demir",
                Unvan = "Op. Dr.",
                KullaniciId = vet2User?.Id,
                Uzmanliklar = uzmanliklar.Where(u => u.Ad is "Cerrahi" or "Egzotik Hayvan").ToList(),
                Hizmetler = hizmetler.Where(h => h.Ad is "Kısırlaştırma" or "Genel Muayene" or "Aşı Uygulaması").ToList()
            };

            // Hafta içi müsaitlikler
            for (var gun = DayOfWeek.Monday; gun <= DayOfWeek.Friday; gun++)
            {
                vet1.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new(9, 0), BitisSaati = new(13, 0) });
                vet1.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new(14, 0), BitisSaati = new(17, 0) });
                vet2.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new(10, 0), BitisSaati = new(18, 0) });
            }

            db.Veterinerler.AddRange(vet1, vet2);
            await db.SaveChangesAsync();
        }

        // 6) Örnek üye ve evcil hayvanı (sunumda hızlı deneme için)
        var uye = await KullaniciOlustur(userManager, "uye@ornek.com", "sau", "Örnek Üye", Roller.Uye);
        if (uye != null && !await db.EvcilHayvanlar.AnyAsync(e => e.SahipId == uye.Id))
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            var pamuk = new EvcilHayvan
            {
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "Van Kedisi",
                DogumTarihi = bugun.AddYears(-2),
                Kilo = 4.2,
                SahipId = uye.Id,
                AsiKayitlari =
                {
                    new AsiKaydi { AsiAdi = "Karma Aşı", YapildigiTarih = bugun.AddMonths(-11), SonrakiDozTarihi = bugun.AddMonths(1) },
                    new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddMonths(-3), SonrakiDozTarihi = bugun.AddMonths(9) }
                }
            };
            db.EvcilHayvanlar.Add(pamuk);
            await db.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser?> KullaniciOlustur(
        UserManager<ApplicationUser> userManager, string email, string sifre, string adSoyad, string rol)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, AdSoyad = adSoyad };
            var sonuc = await userManager.CreateAsync(user, sifre);
            if (!sonuc.Succeeded) return null;
        }

        if (!await userManager.IsInRoleAsync(user, rol))
            await userManager.AddToRoleAsync(user, rol);

        return user;
    }
}
