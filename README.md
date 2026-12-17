# YMH219-Chatbot

YMH219 Nesne Tabanlı Programlama dersi kapsamında geliştirilmiş C# Windows Forms (.NET 10.0) sohbet uygulamasıdır. Gemini API (gemini-2.5-flash) ile HttpClient ve System.Text.Json kullanarak konuşma geçmişi (bağlam) desteğiyle çalışır.

## Özellikler
- Bağlamlı sohbet geçmişi ve geçmiş temizleme
- async/await ile donmayan arayüz ve durum/hata bilgilendirmesi
- Sistem talimatı / rol değiştirme desteği
- Konuşmayı .txt dosyasına kaydetme
- API anahtarını .gitignore ile hariç tutulan appsettings.local.json veya GEMINI_API_KEY üzerinden okuma

## Proje Dosyaları
- Program.cs
- Form1.cs / Form1.Designer.cs
- ChatServisi.cs
- .gitignore

## Kurulum ve Çalıştırma
1. Depoyu klonlayın ve GEMINI_API_KEY ortam değişkenini ayarlayın veya proje kökünde appsettings.local.json dosyası oluşturun.
2. Visual Studio ile açıp çalıştırın (F5) veya dotnet run komutunu kullanın.

## Ekran Görüntüleri
- Sohbet ekranı ve arayüz: Screenshots/01-sohbet.png
- Konuşma akışı ve kaydetme durumu: Screenshots/02-sohbet.png
