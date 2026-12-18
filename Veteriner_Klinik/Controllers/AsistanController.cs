using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Veteriner_Klinik.Services;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class AsistanController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHizmetService _hizmetService;
        private readonly IAsiService _asiService;
        private readonly IRandevuService _randevuService;

        public AsistanController(
            IConfiguration config,
            IHttpClientFactory httpClientFactory,
            IHizmetService hizmetService,
            IAsiService asiService,
            IRandevuService randevuService)
        {
            _config = config;
            _httpClientFactory = httpClientFactory;
            _hizmetService = hizmetService;
            _asiService = asiService;
            _randevuService = randevuService;
        }

        [HttpPost("sor")]
        public async Task<IActionResult> Sor([FromBody] AsistanSoruDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto?.Mesaj))
                return BadRequest(new { yanit = "Lütfen bir soru yazın." });

            var apiKey = _config["Gemini:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                return StatusCode(500, new { yanit = "Gemini API anahtarı tanımlanmamış." });

            var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(uyeId))
                return Unauthorized(new { yanit = "Oturum bulunamadı." });

            var client = _httpClientFactory.CreateClient();
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent?key={apiKey}";

            // Gemini'ye mevcut servislerimizi araç (Function Calling) olarak tanıtıyoruz
            var tools = new[]
            {
                new
                {
                    functionDeclarations = new object[]
                    {
                        new
                        {
                            name = "asi_takvimi",
                            description = "Giriş yapan üyeye ait evcil hayvanın geçmiş ve yaklaşan aşı takvimini getirir.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    hayvanAdi = new { type = "STRING", description = "Evcil hayvanın adı (örneğin: Pamuk)" }
                                },
                                required = new[] { "hayvanAdi" }
                            }
                        },
                        new
                        {
                            name = "hizmetleri_listele",
                            description = "Klinikte sunulan aktif hizmetleri, sürelerini ve ücretlerini listeler.",
                            parameters = new { type = "OBJECT", properties = new { } }
                        }
                    }
                }
            };

            var contents = new List<object>
            {
                new
                {
                    role = "user",
                    parts = new object[]
                    {
                        new { text = $"Sen bir Veteriner Kliniği yapay zekâ asistanısın. Kullanıcının evcil hayvanları ve klinik hizmetleriyle ilgili sorularını samimi, kısa ve net Türkçe cümlelerle yanıtla. Bugünün tarihi: {DateTime.Now:yyyy-MM-dd}.\n\nKullanıcı sorusu: {dto.Mesaj}" }
                    }
                }
            };

            // 1. istek: Gemini soruyu analiz eder ve gerekirse araç çağırmak ister
            var ilkIstek = new { contents, tools };
            var response1 = await client.PostAsync(url, new StringContent(JsonSerializer.Serialize(ilkIstek), Encoding.UTF8, "application/json"));
            var json1 = await response1.Content.ReadAsStringAsync();

            //if (!response1.IsSuccessStatusCode)
            //    return StatusCode(500, new { yanit = "Yapay zekâ servisine şu an ulaşılamıyor." });

            if (!response1.IsSuccessStatusCode)
                return StatusCode(500, new { yanit = $"Hata ({(int)response1.StatusCode}): {json1}" });

            using var doc1 = JsonDocument.Parse(json1);
            var candidate = doc1.RootElement.GetProperty("candidates")[0].GetProperty("content");
            var parts = candidate.GetProperty("parts");

            // Gemini doğrudan metin döndüyse yani araç çağırmaya gerek duymadıysa aşağıdaki kod
            if (parts[0].TryGetProperty("text", out var directText))
            {
                return Ok(new { yanit = directText.GetString() });
            }

            // 2. Gemini bir araç çağırmak istediyse ilgili servisi çalıştır
            if (parts[0].TryGetProperty("functionCall", out var funcCall))
            {
                var funcName = funcCall.GetProperty("name").GetString();
                var args = funcCall.GetProperty("args");
                object aracSonucu;

                if (funcName == "asi_takvimi")
                {
                    var hayvanAdi = args.GetProperty("hayvanAdi").GetString() ?? "";
                    var hayvan = await _asiService.UyeHayvaniniAdIleBulAsync(uyeId, hayvanAdi);

                    if (hayvan == null)
                    {
                        aracSonucu = new { hata = $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı." };
                    }
                    else
                    {
                        aracSonucu = await _asiService.HayvanAsiGecmisiGetirAsync(
                            hayvan.Id,
                            uyeId,
                            User.IsInRole("Admin"),
                            User.IsInRole("Veteriner")
                        ) ?? (object)new { hata = "Aşı geçmişi getirilemedi." };
                    }
                }
                else if (funcName == "hizmetleri_listele")
                {
                    aracSonucu = await _hizmetService.AktifHizmetleriGetirAsync();
                }
                else
                {
                    aracSonucu = new { hata = "Bilinmeyen araç." };
                }

                // Gemini'nin functionCall cevabını ve bizim veritabanı sonucumuzu konuşmaya ekliyoruz
                contents.Add(JsonSerializer.Deserialize<object>(candidate.GetRawText())!);
                contents.Add(new
                {
                    role = "user",
                    parts = new object[]
                    {
                        new
                        {
                            functionResponse = new
                            {
                                name = funcName,
                                response = new { result = aracSonucu }
                            }
                        }
                    }
                });

                // 3. istek: Gemini veritabanı sonucunu okuyup doğal Türkçe cümle kurar
                var ikinciIstek = new { contents, tools };
                var response2 = await client.PostAsync(url, new StringContent(JsonSerializer.Serialize(ikinciIstek), Encoding.UTF8, "application/json"));
                var json2 = await response2.Content.ReadAsStringAsync();

                using var doc2 = JsonDocument.Parse(json2);
                var finalYanit = doc2.RootElement
                    .GetProperty("candidates")[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString();

                return Ok(new { yanit = finalYanit });
            }

            return Ok(new { yanit = "Sorunuza şu an yanıt oluşturulamadı." });
        }
    }
    public class AsistanSoruDto
    {
        public string Mesaj { get; set; } = string.Empty;
    }
}
