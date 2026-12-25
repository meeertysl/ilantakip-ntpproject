#define HATA_AYIKLAMA
using System;
using System.IO;

namespace Hafta11_Dosya
{
    class Program
    {
        static void Main(string[] args)
        {
            string klasor = "Kayitlar";
            string dosya = Path.Combine(klasor, "gunluk.txt");

            // Klasör yoksa oluştur
            if (!Directory.Exists(klasor))
                Directory.CreateDirectory(klasor);

#if HATA_AYIKLAMA
            Console.WriteLine($"[DEBUG] Dosya yolu: {dosya}");
#endif

            // Görev 1: Dosya daha önce var mı?
            if (!File.Exists(dosya))
                Console.WriteLine("İlk çalıştırma");

            // Dosyaya ekleyerek yaz (true = sonuna ekle)
            using (StreamWriter yazici = new StreamWriter(dosya, true))
            {
                yazici.WriteLine($"{DateTime.Now}: Program çalıştı.");
            }
            Console.WriteLine("Kayıt eklendi.");

            // Görev 2: Toplam satır sayısı (program kaç kez çalışmış)
            int satirSayisi = File.ReadAllLines(dosya).Length;
            Console.WriteLine($"Toplam satır sayısı: {satirSayisi}");

#if HATA_AYIKLAMA
            // Görev 3: Satır sayısını gösteren ikinci DEBUG satırı
            Console.WriteLine($"[DEBUG] Toplam satır sayısı: {satirSayisi}");
#endif

            // Dosyadan satır satır oku
            Console.WriteLine("--- Günlük İçeriği ---");
            using (StreamReader okuyucu = new StreamReader(dosya))
            {
                string satir;
                while ((satir = okuyucu.ReadLine()) != null)
                    Console.WriteLine(satir);
            }

            // Bonus: unsafe takas
            Bonus();
        }

        static void Bonus()
        {
            int a = 5, b = 10;
            Console.WriteLine($"--- Bonus (unsafe) ---\nÖnce: a={a}, b={b}");
            unsafe
            {
                Takas(&a, &b);
            }
            Console.WriteLine($"Sonra: a={a}, b={b}");
        }

        static unsafe void Takas(int* x, int* y)
        {
            int gecici = *x;
            *x = *y;
            *y = gecici;
        }
    }
}
