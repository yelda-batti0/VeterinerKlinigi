using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Context
{
    // Geliştirme ortamında test hesaplarının giriş yapabilmesini sağlar
    public static class DemoHesapSeeder
    {
        public const string DemoSifre = "Demo123!";

        public static async Task CalistirAsync(IServiceProvider servisler)
        {
            var userManager = servisler.GetRequiredService<UserManager<AppUser>>();
            var context = servisler.GetRequiredService<VeterinerContext>();
            var logger = servisler.GetRequiredService<ILogger<VeterinerContext>>();

            // 1) Şifresi olmayan kullanıcılara demo şifre ver (SQL ile eklenen üyeler)
            var sifresizler = await userManager.Users
                .Where(u => u.PasswordHash == null)
                .ToListAsync();

            foreach (var kullanici in sifresizler)
            {
                if (string.IsNullOrEmpty(kullanici.SecurityStamp))
                    kullanici.SecurityStamp = Guid.NewGuid().ToString();

                var sonuc = await userManager.AddPasswordAsync(kullanici, DemoSifre);
                if (!sonuc.Succeeded)
                    logger.LogWarning("{Email} için şifre verilemedi: {Hata}", kullanici.Email,
                        string.Join(", ", sonuc.Errors.Select(e => e.Description)));
            }

            // 2) Hesabı olmayan hekimlere hesap aç (SQL ile eklenen hekimler)
            var hesapsizHekimler = await context.Veterinerler
                .Where(v => v.AppUserId == null || v.AppUserId == "")
                .ToListAsync();

            foreach (var hekim in hesapsizHekimler)
            {
                var email = $"hekim{hekim.VeterinerId}@vetklinik.com";

                var kullanici = await userManager.FindByEmailAsync(email);
                if (kullanici == null)
                {
                    kullanici = new AppUser
                    {
                        UserName = email,
                        Email = email,
                        EmailConfirmed = true,
                        Ad = hekim.Ad,
                        Soyad = hekim.Soyad
                    };

                    var sonuc = await userManager.CreateAsync(kullanici, DemoSifre);
                    if (!sonuc.Succeeded)
                    {
                        logger.LogWarning("{Email} hesabı açılamadı: {Hata}", email,
                            string.Join(", ", sonuc.Errors.Select(e => e.Description)));
                        continue;
                    }
                }

                if (!await userManager.IsInRoleAsync(kullanici, Roller.Veteriner))
                    await userManager.AddToRoleAsync(kullanici, Roller.Veteriner);

                hekim.AppUserId = kullanici.Id;
            }

            await context.SaveChangesAsync();

            if (sifresizler.Any() || hesapsizHekimler.Any())
                logger.LogInformation("Demo hesaplar hazır: {Uye} kullanıcıya şifre verildi, {Hekim} hekime hesap açıldı. Şifre: {Sifre}",
                    sifresizler.Count, hesapsizHekimler.Count, DemoSifre);
        }
    }
}