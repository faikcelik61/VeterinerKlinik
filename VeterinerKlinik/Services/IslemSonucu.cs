namespace VeterinerKlinik.Services;

// Servis metotlarının ortak dönüş tipi.
// Başarılıysa Veri dolu gelir; başarısızsa Mesaj kullanıcıya gösterilecek hatayı içerir.
// MVC sayfaları, REST API ve MCP araçları aynı sonucu kendi biçimine çevirir.
public record IslemSonucu<T>(bool Basarili, string Mesaj, T? Veri = default)
{
    public static IslemSonucu<T> Ok(T veri, string mesaj = "İşlem başarılı.") => new(true, mesaj, veri);
    public static IslemSonucu<T> Hata(string mesaj) => new(false, mesaj);
}
