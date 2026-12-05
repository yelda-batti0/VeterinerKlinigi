namespace VeterinerKlinigi.Services
{
    // Servis metotlarının "başarılı mı, değilse neden" bilgisini taşıyan sonuç tipi.
    // MVC, API ve MCP aynı hata mesajlarını kullanıcıya gösterebilsin diye.
    public class ServisSonucu<T>
    {
        public bool Basarili { get; private set; }
        public string? Hata { get; private set; }
        public T? Veri { get; private set; }

        public static ServisSonucu<T> Tamam(T veri) => new() { Basarili = true, Veri = veri };
        public static ServisSonucu<T> Basarisiz(string hata) => new() { Basarili = false, Hata = hata };
    }
}