namespace VeterinerKlinigi.Context
{
    public static class HayvanBilgi
    {
        // Tür adı + Material Symbols ikonu
        public static readonly (string Ad, string Ikon)[] Turler =
        {
            ("Kedi", "pets"),
            ("Köpek", "sound_detection_dog_barking"),
            ("Kuş", "flutter_dash"),
            ("Tavşan", "cruelty_free"),
            ("Kemirgen", "pest_control_rodent"),
            ("Balık", "set_meal"),
            ("Sürüngen", "emoji_nature"),
            ("Diğer", "more_horiz")
        };

        public static string Ikon(string? tur)
        {
            foreach (var t in Turler)
                if (t.Ad == tur) return t.Ikon;
            return "pets";
        }

        // "Yeni doğan", "12 günlük", "5 aylık", "2 yaş", "2 yaş 3 ay"
        public static string Yas(DateTime dogumTarihi)
        {
            var bugun = DateTime.Today;
            var dogum = dogumTarihi.Date;

            int ay = (bugun.Year - dogum.Year) * 12 + bugun.Month - dogum.Month;
            if (bugun.Day < dogum.Day) ay--;

            if (ay < 1)
            {
                int gun = (bugun - dogum).Days;
                return gun <= 0 ? "Yeni doğan" : $"{gun} günlük";
            }

            if (ay < 12) return $"{ay} aylık";

            int yil = ay / 12, kalan = ay % 12;
            return kalan == 0 ? $"{yil} yaş" : $"{yil} yaş {kalan} ay";
        }

        // Aşı ekleme formunda türe göre gösterilecek öneriler
        public static string[] AsiOnerileri(string? tur) => tur switch
        {
            "Kedi" => new[] { "Karma Aşı (FVRCP)", "Kuduz", "Lösemi (FeLV)", "İç Parazit", "Dış Parazit" },
            "Köpek" => new[] { "Karma Aşı (DHPPi+L)", "Kuduz", "Bronşin (Kennel Cough)", "Lyme", "İç Parazit", "Dış Parazit" },
            "Tavşan" => new[] { "Miksomatozis", "RHD (Viral Hemorajik)", "İç Parazit", "Dış Parazit" },
            "Kemirgen" => new[] { "İç Parazit", "Dış Parazit" },
            _ => new[] { "İç Parazit", "Dış Parazit", "Genel Koruyucu Aşı" }
        };
    }
}