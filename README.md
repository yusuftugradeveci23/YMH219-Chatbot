# YMH219-Chatbot

YMH219 Nesne Tabanlı Programlama dersi için geliştirilmiş C# Windows Forms (.NET 10.0) sohbet uygulamasıdır. Gemini API (gemini-2.5-flash) ile HttpClient ve System.Text.Json kullanarak konuşma geçmişi (bağlam) desteğiyle çalışır.

## Özellikler
- Bağlamlı sohbet geçmişi ve geçmiş temizleme
- async/await ile donmayan arayüz, durum bilgisi ve hata yönetimi
- Sistem talimatı / rol değiştirme desteği
- Konuşmayı .txt dosyasına kaydetme
- API anahtarını .gitignore ile hariç tutulan appsettings.local.json veya GEMINI_API_KEY üzerinden okuma

## Proje Dosyaları
- Program.cs
- Form1.cs / Form1.Designer.cs
- ChatServisi.cs
- .gitignore

## Kurulum ve Çalıştırma
1. Depoyu klonlayın: git clone https://github.com/yusuftugradeveci23/YMH219-Chatbot.git
2. GEMINI_API_KEY ortam değişkenini ayarlayın veya proje kökünde appsettings.local.json oluşturun.
3. Visual Studio'da F5 veya dizinde dotnet run ile çalıştırın.

## Ekran Görüntüleri
![Sohbet Ekranı ve Arayüz](Screenshots/01-sohbet.png)

![Konuşma Akışı ve Kaydetme Durumu](Screenshots/02-sohbet.png)

Ad Soyad: Yusuf Tuğra Deveci  
Öğrenci Numarası: 250541095

## Bilinen Sınırlamalar / Geliştirme Notları
- Uygulamanın çalışması için internet bağlantısı gereklidir.
- Gemini API anahtarı kullanıcı tarafından tanımlanmalıdır.
- API kullanım limitleri ve servis erişilebilirliği Google tarafından belirlenir.
- Konuşma geçmişi uygulama açık olduğu sürece bellekte tutulur.

### NuGet Paketleri
Harici NuGet paketi kullanılmamıştır. HttpClient ve System.Text.Json, .NET 10 ile birlikte gelen kütüphanelerdir.
