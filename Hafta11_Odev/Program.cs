using System;
using System.IO;

namespace Hafta11_Odev
{
    class Program
    {
        static void Main(string[] args)
        {
            string klasor = "Kayitlar";
            string dosya = Path.Combine(klasor, "gunluk.txt");
            if (!Directory.Exists(klasor))
                Directory.CreateDirectory(klasor);

            bool devam = true;
            while (devam)
            {
                Console.WriteLine("\n1) Yeni kayıt ekle\n2) Tüm kayıtları listele\n3) Çıkış");
                Console.Write("Seçiminiz: ");
                string secim = Console.ReadLine();
                if (secim == null) break; // girdi bitti

                switch (secim.Trim())
                {
                    case "1":
                        Console.Write("Kayıt metni: ");
                        string metin = Console.ReadLine();
                        using (StreamWriter yazici = new StreamWriter(dosya, true))
                        {
                            yazici.WriteLine($"{DateTime.Now}: {metin}");
                        }
                        Console.WriteLine("Kayıt eklendi.");
                        break;
                    case "2":
                        Console.WriteLine("--- Günlük İçeriği ---");
                        if (!File.Exists(dosya))
                        {
                            Console.WriteLine("(Henüz kayıt yok)");
                            break;
                        }
                        using (StreamReader okuyucu = new StreamReader(dosya))
                        {
                            string satir;
                            while ((satir = okuyucu.ReadLine()) != null)
                                Console.WriteLine(satir);
                        }
                        break;
                    case "3":
                        devam = false;
                        break;
                    default:
                        Console.WriteLine("Geçersiz seçim.");
                        break;
                }
            }
            Console.WriteLine("Çıkılıyor.");
        }
    }
}
