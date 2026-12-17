using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace YMH219_Chatbot
{
    public sealed class SohbetMesaji
    {
        public string Rol { get; }
        public string Icerik { get; }
        public DateTime Zaman { get; }

        public SohbetMesaji(string rol, string icerik, DateTime? zaman = null)
        {
            Rol = rol;
            Icerik = icerik;
            Zaman = zaman ?? DateTime.Now;
        }
    }

    public sealed class ChatServisi : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly List<SohbetMesaji> _gecmis = new();
        private string _model;
        private string _sistemTalimati;
        private string? _apiKey;

        public string Model
        {
            get => _model;
            set => _model = string.IsNullOrWhiteSpace(value) ? "gemini-2.5-flash" : value.Trim();
        }

        public string SistemTalimati
        {
            get => _sistemTalimati;
            set => _sistemTalimati = string.IsNullOrWhiteSpace(value)
                ? "Sen YMH219 Nesne Tabanlı Programlama dersi için yardımcı, net ve Türkçe yanıt veren bir sohbet asistanısın."
                : value.Trim();
        }

        public IReadOnlyList<SohbetMesaji> Gecmis => _gecmis.AsReadOnly();

        public ChatServisi(
            string model = "gemini-2.5-flash",
            string? sistemTalimati = null,
            string? apiKey = null,
            TimeSpan? timeout = null)
        {
            _model = string.IsNullOrWhiteSpace(model) ? "gemini-2.5-flash" : model.Trim();
            _sistemTalimati = string.IsNullOrWhiteSpace(sistemTalimati)
                ? "Sen YMH219 Nesne Tabanlı Programlama dersi için yardımcı, net ve Türkçe yanıt veren bir sohbet asistanısın."
                : sistemTalimati.Trim();

            _httpClient = new HttpClient
            {
                Timeout = timeout ?? TimeSpan.FromSeconds(30)
            };

            _apiKey = !string.IsNullOrWhiteSpace(apiKey) ? apiKey.Trim() : ApiAnahtariniYukle();
        }

        public void GecmisTemizle()
        {
            _gecmis.Clear();
        }

        public async Task<string> MesajGonderAsync(string kullaniciMesaji, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(kullaniciMesaji))
            {
                return "Lütfen boş olmayan bir mesaj yazın.";
            }

            string? anahtar = !string.IsNullOrWhiteSpace(_apiKey) ? _apiKey : ApiAnahtariniYukle();
            if (string.IsNullOrWhiteSpace(anahtar) || anahtar.Contains("BURAYA_GEMINI_API_ANAHTARINI_YAZ", StringComparison.OrdinalIgnoreCase))
            {
                return "API anahtarı bulunamadı. Lütfen GEMINI_API_KEY ortam değişkenini ayarlayın veya yerel appsettings.local.json dosyasına anahtarınızı girin.";
            }

            string temizMesaj = kullaniciMesaji.Trim();
            _gecmis.Add(new SohbetMesaji("user", temizMesaj));

            try
            {
                string endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(_model)}:generateContent";
                string jsonGovde = IstekGovdesiOlustur();

                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
                request.Headers.Add("x-goog-api-key", anahtar);
                request.Content = new StringContent(jsonGovde, Encoding.UTF8, "application/json");

                using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
                string yanitMetni = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    // Başarısız istekte son eklenen kullanıcı mesajını geri al ki geçmiş bozulmasın
                    if (_gecmis.Count > 0 && _gecmis[^1].Rol == "user" && _gecmis[^1].Icerik == temizMesaj)
                    {
                        _gecmis.RemoveAt(_gecmis.Count - 1);
                    }

                    string apiHataMesaji = HataMesajiniAyikla(yanitMetni);
                    return $"API isteği başarısız oldu ({(int)response.StatusCode} {response.ReasonPhrase}). {apiHataMesaji}";
                }

                string? modelYaniti = YanitMetniniCozumle(yanitMetni);
                if (string.IsNullOrWhiteSpace(modelYaniti))
                {
                    if (_gecmis.Count > 0 && _gecmis[^1].Rol == "user" && _gecmis[^1].Icerik == temizMesaj)
                    {
                        _gecmis.RemoveAt(_gecmis.Count - 1);
                    }
                    return "Modelden boş veya okunamayan bir yanıt döndü.";
                }

                _gecmis.Add(new SohbetMesaji("model", modelYaniti));
                return modelYaniti;
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                if (_gecmis.Count > 0 && _gecmis[^1].Rol == "user" && _gecmis[^1].Icerik == temizMesaj)
                {
                    _gecmis.RemoveAt(_gecmis.Count - 1);
                }
                return "İstek zaman aşımına uğradı. İnternet bağlantınızı veya servis yanıt süresini kontrol edin.";
            }
            catch (HttpRequestException ex)
            {
                if (_gecmis.Count > 0 && _gecmis[^1].Rol == "user" && _gecmis[^1].Icerik == temizMesaj)
                {
                    _gecmis.RemoveAt(_gecmis.Count - 1);
                }
                return $"Servise erişilemedi (Ağ hatası): {ex.Message}";
            }
            catch (JsonException ex)
            {
                if (_gecmis.Count > 0 && _gecmis[^1].Rol == "user" && _gecmis[^1].Icerik == temizMesaj)
                {
                    _gecmis.RemoveAt(_gecmis.Count - 1);
                }
                return $"Yanıt JSON verisi çözümlenirken hata oluştu: {ex.Message}";
            }
            catch (OperationCanceledException)
    when (cancellationToken.IsCancellationRequested)
            {
                if (_gecmis.Count > 0 &&
                    _gecmis[^1].Rol == "user" &&
                    _gecmis[^1].Icerik == temizMesaj)
                {
                    _gecmis.RemoveAt(_gecmis.Count - 1);
                }

                throw;
            }
            catch (Exception ex)
            {
                if (_gecmis.Count > 0 && _gecmis[^1].Rol == "user" && _gecmis[^1].Icerik == temizMesaj)
                {
                    _gecmis.RemoveAt(_gecmis.Count - 1);
                }
                return $"Beklenmeyen bir hata oluştu: {ex.Message}";
            }
        }

        private string IstekGovdesiOlustur()
        {
            var contentsList = new List<object>(_gecmis.Count);
            foreach (var item in _gecmis)
            {
                string geminiRole = item.Rol == "model" ? "model" : "user";
                contentsList.Add(new
                {
                    role = geminiRole,
                    parts = new[] { new { text = item.Icerik } }
                });
            }

            var payload = new
            {
                system_instruction = new
                {
                    parts = new[] { new { text = _sistemTalimati } }
                },
                contents = contentsList
            };

            return JsonSerializer.Serialize(payload);
        }

        private static string? YanitMetniniCozumle(string json)
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;

            if (!root.TryGetProperty("candidates", out JsonElement candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0)
            {
                return null;
            }

            JsonElement firstCandidate = candidates[0];
            if (!firstCandidate.TryGetProperty("content", out JsonElement content) ||
                !content.TryGetProperty("parts", out JsonElement parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var sb = new StringBuilder();
            foreach (JsonElement part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out JsonElement textElement) &&
                    textElement.ValueKind == JsonValueKind.String)
                {
                    sb.Append(textElement.GetString());
                }
            }

            return sb.Length > 0 ? sb.ToString().Trim() : null;
        }

        private static string HataMesajiniAyikla(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return "Detaylı hata bilgisi dönmedi.";
            }

            try
            {
                using JsonDocument doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("error", out JsonElement errorElem) &&
                    errorElem.TryGetProperty("message", out JsonElement msgElem) &&
                    msgElem.ValueKind == JsonValueKind.String)
                {
                    return msgElem.GetString() ?? "Bilinmeyen API hatası.";
                }
            }
            catch
            {
                // JSON değilse ham metnin kısa bir kısmını döndür
            }

            return json.Length > 200 ? json[..200] + "..." : json;
        }

        private static string? ApiAnahtariniYukle()
        {
            string? envKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            if (!string.IsNullOrWhiteSpace(envKey))
            {
                return envKey.Trim();
            }

            string[] adayDosyalar =
            {
                Path.Combine(AppContext.BaseDirectory, "appsettings.local.json"),
                Path.Combine(Directory.GetCurrentDirectory(), "appsettings.local.json")
            };

            foreach (string dosya in adayDosyalar)
            {
                if (!File.Exists(dosya))
                {
                    continue;
                }

                try
                {
                    string icerik = File.ReadAllText(dosya);
                    using JsonDocument doc = JsonDocument.Parse(icerik);
                    if (doc.RootElement.TryGetProperty("GeminiApiKey", out JsonElement keyElem) &&
                        keyElem.ValueKind == JsonValueKind.String)
                    {
                        string? val = keyElem.GetString();
                        if (!string.IsNullOrWhiteSpace(val))
                        {
                            return val.Trim();
                        }
                    }
                }
                catch
                {
                    // Bozuk JSON varsa yok sayıp diğer kaynağa geç
                }
            }

            return null;
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}
