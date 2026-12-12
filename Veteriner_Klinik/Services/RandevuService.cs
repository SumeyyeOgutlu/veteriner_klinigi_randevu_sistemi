using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using static Veteriner_Klinik.Services.RandevuModelleri;
namespace Veteriner_Klinik.Services
{
    public class RandevuService : IRandevuService
    {
        /*private const int SlotAdimiDakika = 15;   // saatler 15 dakikalık adımlarla listelenir

        //private static int Ebob(int a, int b) => b == 0 ? a : Ebob(b, a % b);//bunu ekledim
        private readonly AppDbContext _db;

        public RandevuService(AppDbContext db)
        {
            _db = db;
        }

        // ---------- UYGUN SAATLER ----------
        //public async Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
        public async Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null, int? haricRandevuId = null)
        {
            var sonuc = new List<UygunSaat>();
            var simdi = DateTime.Now;

            // Geçmiş günlere randevu alınamaz
            if (tarih < DateOnly.FromDateTime(simdi)) return sonuc;

            var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
            var klinik = await _db.Klinikler.FirstOrDefaultAsync();
            if (hizmet == null || klinik == null) return sonuc;
            // Saat adımı: aktif hizmet sürelerinin EBOB'u (en az 5 dakika).
            // Yeni hizmet eklenince ya da bir hizmet pasife alınınca adım kendiliğinden güncellenir.
            //var aktifSureler = await _db.Hizmetler.Where(h => h.Aktif).Select(h => h.Sure).ToListAsync();//bunlar ekledim
            //int adim = aktifSureler.Count == 0 ? 15 : Math.Max(5, aktifSureler.Aggregate(Ebob));//bunları ekledim

            // Bu hizmeti veren AKTİF hekimler ve müsaitlikleri
            IQueryable<Veteriner> hekimSorgu = _db.Veterinerler
                .Include(v => v.Musaitlikler)
                .Where(v => v.Aktif && v.Hizmetler.Any(h => h.Id == hizmetId));

            if (veterinerId.HasValue)
                hekimSorgu = hekimSorgu.Where(v => v.Id == veterinerId.Value);

            var hekimler = await hekimSorgu.OrderBy(v => v.Ad).ThenBy(v => v.Soyad).ToListAsync();
            if (hekimler.Count == 0) return sonuc;

            // O gün bu hekimlerin dolu randevuları (iptal ve reddedilenler sayılmaz)
            var gunBas = tarih.ToDateTime(TimeOnly.MinValue);
            var gunSon = gunBas.AddDays(1);
            var hekimIds = hekimler.Select(v => v.Id).ToList();

            var doluRandevular = await _db.Randevular
                .Where(r => hekimIds.Contains(r.VeterinerId)
                         && r.Durum != RandevuDurumu.Reddedildi
                         && r.Durum != RandevuDurumu.IptalEdildi
                         && r.BaslangicZamani < gunSon
                         && r.BitisZamani > gunBas)
                .ToListAsync();

            foreach (var hekim in hekimler)
            {
                // Hekimin o güne ait müsaitlik aralıkları
                var aralıklar = hekim.Musaitlikler.Where(m => m.Gun == tarih.DayOfWeek).OrderBy(m => m.BaslangicSaati);

                foreach (var m in aralıklar)
                {
                    // Aralık, klinik çalışma saatlerinin dışına taşmasın
                    var aralikBas = m.BaslangicSaati > klinik.AcilisSaati ? m.BaslangicSaati : klinik.AcilisSaati;
                    var aralikSon = m.BitisSaati < klinik.KapanisSaati ? m.BitisSaati : klinik.KapanisSaati;
                    var sonSinir = tarih.ToDateTime(aralikSon);

                    // Aralık içinde 15 dakikalık adımlarla, hizmetin sığdığı her başlangıç saatini dene
                    for (var bas = tarih.ToDateTime(aralikBas);
                         bas.AddMinutes(hizmet.Sure) <= sonSinir;
                         bas = bas.AddMinutes(SlotAdimiDakika))//burayı değiştirdim.
                    {
                        var bit = bas.AddMinutes(hizmet.Sure);

                        if (bas <= simdi) continue;   // geçmiş saatleri gösterme

                        // Hekimin başka bir randevusuyla çakışıyor mu?
                        bool cakisiyor = doluRandevular.Any(r =>
                            r.VeterinerId == hekim.Id && bas < r.BitisZamani && bit > r.BaslangicZamani);

                        if (!cakisiyor)
                        {
                            sonuc.Add(new UygunSaat
                            {
                                VeterinerId = hekim.Id,
                                VeterinerAdSoyad = hekim.AdSoyad,
                                Baslangic = bas,
                                Bitis = bit
                            });
                        }
                    }
                }
            }

            return sonuc;
        }

        // ---------- RANDEVU OLUŞTURMA ----------
        public async Task<RandevuSonuc> RandevuOlusturAsync(string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic)
        {
            // 1) SAHİPLİK: hayvan, randevuyu alan kullanıcıya ait olmalı
            var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == kullaniciId);
            if (hayvan == null) return RandevuSonuc.Hata("Seçilen evcil hayvan bulunamadı.");

            // 2) Hizmet ve hekim geçerli mi?
            var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId);
            if (hizmet == null || !hizmet.Aktif) return RandevuSonuc.Hata("Seçilen hizmet şu anda sunulmuyor.");

            var hekim = await _db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == veterinerId);
            if (hekim == null || !hekim.Aktif) return RandevuSonuc.Hata("Seçilen hekim şu anda randevu alamıyor.");
            if (!hekim.Hizmetler.Any(h => h.Id == hizmetId)) return RandevuSonuc.Hata("Seçilen hekim bu hizmeti vermiyor.");

            // 3) Saat, uygun saatler listesinde mi? (tek doğruluk kaynağı: UygunSaatleriGetirAsync)
            var bitis = baslangic.AddMinutes(hizmet.Sure);
            var tarih = DateOnly.FromDateTime(baslangic);
            var uygunlar = await UygunSaatleriGetirAsync(hizmetId, tarih, veterinerId);

            if (!uygunlar.Any(s => s.Baslangic == baslangic))
                return RandevuSonuc.Hata(await UygunsuzlukNedeniAsync(veterinerId, baslangic, bitis));

            // 4) Aynı hayvanın aynı saatte başka randevusu olmasın
            bool hayvanMesgul = await _db.Randevular.AnyAsync(r =>
                r.EvcilHayvanId == hayvan.Id
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.IptalEdildi
                && baslangic < r.BitisZamani && bitis > r.BaslangicZamani);
            if (hayvanMesgul)
                return RandevuSonuc.Hata($"{hayvan.Ad} için bu saatte başka bir randevu zaten var.");

            // 5) Kaydet. Süre ve ücret, randevu anındaki değerlerle saklanır.
            var randevu = new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                HizmetId = hizmet.Id,
                VeterinerId = hekim.Id,
                BaslangicZamani = baslangic,
                BitisZamani = bitis,
                Sure = hizmet.Sure,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor
            };
            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari("Randevunuz oluşturuldu ve onay bekliyor.", randevu);
        }

        // ---------- ÜYE İPTALİ ----------
        public async Task<RandevuSonuc> UyeIptalAsync(string kullaniciId, int randevuId)
        {
            // Sahiplik filtresi: randevu, hayvanı bu üyeye ait olmalı
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == kullaniciId);

            if (randevu == null) return RandevuSonuc.Hata("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
                return RandevuSonuc.Hata("Bu randevu iptal edilemez.");

            if (randevu.BaslangicZamani <= DateTime.Now)
                return RandevuSonuc.Hata("Geçmiş bir randevu iptal edilemez.");

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari("Randevu iptal edildi.", randevu);
        }
        private async Task<Randevu?> YonetilebilirRandevuGetirAsync(int randevuId, string kullaniciId, bool adminMi)
        {
            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Where(r => r.Id == randevuId);

            if (!adminMi)
                sorgu = sorgu.Where(r => r.Veteriner!.UserId == kullaniciId);

            return await sorgu.FirstOrDefaultAsync();
        }

        public async Task<RandevuSonuc> OnaylaAsync(int randevuId, string kullaniciId, bool adminMi)
        {
            var randevu = await YonetilebilirRandevuGetirAsync(randevuId, kullaniciId, adminMi);
            if (randevu == null) return RandevuSonuc.Hata("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return RandevuSonuc.Hata("Yalnızca onay bekleyen randevular onaylanabilir.");

            if (randevu.BaslangicZamani <= DateTime.Now)
                return RandevuSonuc.Hata("Saati geçmiş bir randevu onaylanamaz. Reddedebilirsiniz.");

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari($"{randevu.EvcilHayvan!.Ad} için randevu onaylandı.", randevu);
        }

        public async Task<RandevuSonuc> ReddetAsync(int randevuId, string kullaniciId, bool adminMi)
        {
            var randevu = await YonetilebilirRandevuGetirAsync(randevuId, kullaniciId, adminMi);
            if (randevu == null) return RandevuSonuc.Hata("Randevu bulunamadı.");

            // Bekleyen randevu her zaman reddedilebilir; onaylı randevu yalnızca saati gelmediyse
            bool reddedilebilir =
                randevu.Durum == RandevuDurumu.Bekliyor ||
                (randevu.Durum == RandevuDurumu.Onaylandi && randevu.BaslangicZamani > DateTime.Now);

            if (!reddedilebilir)
                return RandevuSonuc.Hata("Bu randevu reddedilemez.");

            randevu.Durum = RandevuDurumu.Reddedildi;
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari($"{randevu.EvcilHayvan!.Ad} için randevu reddedildi.", randevu);
        }

        public async Task<RandevuSonuc> TamamlaAsync(int randevuId, string kullaniciId, string? muayeneNotu)
        {
            // adminMi: false -> yalnızca randevunun kendi hekimi tamamlayabilir
            var randevu = await YonetilebilirRandevuGetirAsync(randevuId, kullaniciId, adminMi: false);
            if (randevu == null) return RandevuSonuc.Hata("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Onaylandi)
                return RandevuSonuc.Hata("Yalnızca onaylanmış randevular tamamlanabilir.");

            if (randevu.BaslangicZamani > DateTime.Now)
                return RandevuSonuc.Hata("Randevu saati henüz gelmedi, tamamlanamaz.");

            // Muayene notu isteğe bağlıdır; girildiyse uzunluğu sınırlıdır
            var not = string.IsNullOrWhiteSpace(muayeneNotu) ? null : muayeneNotu.Trim();
            if (not != null && not.Length > 1000)
                return RandevuSonuc.Hata("Muayene notu en fazla 1000 karakter olabilir.");

            randevu.Durum = RandevuDurumu.Tamamlandi;
            randevu.MuayeneNotu = not;
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari($"{randevu.EvcilHayvan!.Ad} için randevu tamamlandı.", randevu);
        }

        public async Task<RandevuSonuc> NotKaydetAsync(int randevuId, string kullaniciId, string? muayeneNotu)
        {
            var randevu = await YonetilebilirRandevuGetirAsync(randevuId, kullaniciId, adminMi: false);
            if (randevu == null) return RandevuSonuc.Hata("Randevu bulunamadı.");


            if (randevu.Durum != RandevuDurumu.Tamamlandi)
                return RandevuSonuc.Hata("Muayene notu yalnızca tamamlanmış randevulara girilebilir.");

            var not = string.IsNullOrWhiteSpace(muayeneNotu) ? null : muayeneNotu.Trim();
            if (not != null && not.Length > 1000)
                return RandevuSonuc.Hata("Muayene notu en fazla 1000 karakter olabilir.");

            randevu.MuayeneNotu = not;
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari("Muayene notu kaydedildi.", randevu);
        }

        // ---------- SİLME (admin) ----------
        public async Task<RandevuSonuc> SilAsync(int randevuId)
        {
            var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
            if (randevu == null) return RandevuSonuc.Hata("Randevu bulunamadı.");

            // Geçmiş kayıtlar ve ciro korunur: yalnızca reddedilmiş veya iptal edilmiş randevu silinebilir
            if (randevu.Durum != RandevuDurumu.Reddedildi && randevu.Durum != RandevuDurumu.IptalEdildi)
                return RandevuSonuc.Hata("Yalnızca reddedilmiş veya iptal edilmiş randevular silinebilir. Bekleyen ve onaylı randevuları önce reddedin; tamamlanmış randevular geçmiş ve ciro kayıtları için silinemez.");

            _db.Randevular.Remove(randevu);
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari("Randevu silindi.", randevu);
        }

        // Seçilen saat neden uygun değil? Kullanıcıya anlaşılır bir mesaj üretir.
        private async Task<string> UygunsuzlukNedeniAsync(int veterinerId, DateTime baslangic, DateTime bitis)
        {
            if (baslangic <= DateTime.Now)
                return "Geçmiş bir saate randevu alınamaz.";

            bool ayniGun = bitis.Date == baslangic.Date;
            var bas = TimeOnly.FromDateTime(baslangic);
            var son = TimeOnly.FromDateTime(bitis);

            var klinik = await _db.Klinikler.FirstOrDefaultAsync();
            if (klinik != null && (!ayniGun || bas < klinik.AcilisSaati || son > klinik.KapanisSaati))
                return "Seçilen saat klinik çalışma saatleri dışında kalıyor.";

            var musaitlikler = await _db.Musaitlikler
                .Where(m => m.VeterinerId == veterinerId && m.Gun == baslangic.DayOfWeek)
                .ToListAsync();
            if (!ayniGun || !musaitlikler.Any(m => bas >= m.BaslangicSaati && son <= m.BitisSaati))
                return "Hekim seçilen gün ve saatte müsait değil.";

            bool hekimDolu = await _db.Randevular.AnyAsync(r =>
                r.VeterinerId == veterinerId
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.IptalEdildi
                && baslangic < r.BitisZamani && bitis > r.BaslangicZamani);
            if (hekimDolu)
                return "Hekimin bu saatte başka bir randevusu var. Lütfen başka bir saat seçiniz.";

            return "Seçilen saat uygun değil. Lütfen listedeki saatlerden birini seçiniz.";
        }*/

        private const int SlotAdimiDakika = 15;   // saatler 15 dakikalık adımlarla listelenir

        private readonly AppDbContext _db;

        public RandevuService(AppDbContext db)
        {
            _db = db;
        }

        // ---------- UYGUN SAATLER ----------
        // GÜNCELLENDİ: haricRandevuId parametresi eklendi
        public async Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null, int? haricRandevuId = null)
        {
            var sonuc = new List<UygunSaat>();
            var simdi = DateTime.Now;

            // Geçmiş günlere randevu alınamaz
            if (tarih < DateOnly.FromDateTime(simdi)) return sonuc;

            var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
            var klinik = await _db.Klinikler.FirstOrDefaultAsync();
            if (hizmet == null || klinik == null) return sonuc;

            // Bu hizmeti veren AKTİF hekimler ve müsaitlikleri
            IQueryable<Veteriner> hekimSorgu = _db.Veterinerler
                .Include(v => v.Musaitlikler)
                .Where(v => v.Aktif && v.Hizmetler.Any(h => h.Id == hizmetId));

            if (veterinerId.HasValue)
                hekimSorgu = hekimSorgu.Where(v => v.Id == veterinerId.Value);

            var hekimler = await hekimSorgu.OrderBy(v => v.Ad).ThenBy(v => v.Soyad).ToListAsync();
            if (hekimler.Count == 0) return sonuc;

            // O gün bu hekimlerin dolu randevuları (düzenlenen randevu varsa hariç tutulur)
            var gunBas = tarih.ToDateTime(TimeOnly.MinValue);
            var gunSon = gunBas.AddDays(1);
            var hekimIds = hekimler.Select(v => v.Id).ToList();

            var doluRandevular = await _db.Randevular
                .Where(r => hekimIds.Contains(r.VeterinerId)
                         && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value) // GÜNCELLENDİ
                         && r.Durum != RandevuDurumu.Reddedildi
                         && r.Durum != RandevuDurumu.IptalEdildi
                         && r.BaslangicZamani < gunSon
                         && r.BitisZamani > gunBas)
                .ToListAsync();

            foreach (var hekim in hekimler)
            {
                // Hekimin o güne ait müsaitlik aralıkları
                var aralıklar = hekim.Musaitlikler.Where(m => m.Gun == tarih.DayOfWeek).OrderBy(m => m.BaslangicSaati);

                foreach (var m in aralıklar)
                {
                    // Aralık, klinik çalışma saatlerinin dışına taşmasın
                    var aralikBas = m.BaslangicSaati > klinik.AcilisSaati ? m.BaslangicSaati : klinik.AcilisSaati;
                    var aralikSon = m.BitisSaati < klinik.KapanisSaati ? m.BitisSaati : klinik.KapanisSaati;
                    var sonSinir = tarih.ToDateTime(aralikSon);

                    // Aralık içinde 15 dakikalık adımlarla, hizmetin sığdığı her başlangıç saatini dene
                    for (var bas = tarih.ToDateTime(aralikBas);
                         bas.AddMinutes(hizmet.Sure) <= sonSinir;
                         bas = bas.AddMinutes(SlotAdimiDakika))
                    {
                        var bit = bas.AddMinutes(hizmet.Sure);

                        if (bas <= simdi) continue;   // geçmiş saatleri gösterme

                        // Hekimin başka bir randevusuyla çakışıyor mu?
                        bool cakisiyor = doluRandevular.Any(r =>
                            r.VeterinerId == hekim.Id && bas < r.BitisZamani && bit > r.BaslangicZamani);

                        if (!cakisiyor)
                        {
                            sonuc.Add(new UygunSaat
                            {
                                VeterinerId = hekim.Id,
                                VeterinerAdSoyad = hekim.AdSoyad,
                                Baslangic = bas,
                                Bitis = bit
                            });
                        }
                    }
                }
            }

            return sonuc;
        }

        // ---------- RANDEVU OLUŞTURMA ----------
        public async Task<RandevuSonuc> RandevuOlusturAsync(string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic)
        {
            // 1) SAHİPLİK: hayvan, randevuyu alan kullanıcıya ait olmalı
            var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == kullaniciId);
            if (hayvan == null) return RandevuSonuc.Hata("Seçilen evcil hayvan bulunamadı.");

            // 2) Hizmet ve hekim geçerli mi?
            var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId);
            if (hizmet == null || !hizmet.Aktif) return RandevuSonuc.Hata("Seçilen hizmet şu anda sunulmuyor.");

            var hekim = await _db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == veterinerId);
            if (hekim == null || !hekim.Aktif) return RandevuSonuc.Hata("Seçilen hekim şu anda randevu alamıyor.");
            if (!hekim.Hizmetler.Any(h => h.Id == hizmetId)) return RandevuSonuc.Hata("Seçilen hekim bu hizmeti vermiyor.");

            // 3) Saat, uygun saatler listesinde mi?
            var bitis = baslangic.AddMinutes(hizmet.Sure);
            var tarih = DateOnly.FromDateTime(baslangic);
            var uygunlar = await UygunSaatleriGetirAsync(hizmetId, tarih, veterinerId);

            if (!uygunlar.Any(s => s.Baslangic == baslangic))
                return RandevuSonuc.Hata(await UygunsuzlukNedeniAsync(veterinerId, baslangic, bitis));

            // 4) Aynı hayvanın aynı saatte başka randevusu olmasın
            bool hayvanMesgul = await _db.Randevular.AnyAsync(r =>
                r.EvcilHayvanId == hayvan.Id
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.IptalEdildi
                && baslangic < r.BitisZamani && bitis > r.BaslangicZamani);
            if (hayvanMesgul)
                return RandevuSonuc.Hata($"{hayvan.Ad} için bu saatte başka bir randevu zaten var.");

            // 5) Kaydet
            var randevu = new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                HizmetId = hizmet.Id,
                VeterinerId = hekim.Id,
                BaslangicZamani = baslangic,
                BitisZamani = bitis,
                Sure = hizmet.Sure,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor
            };
            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari("Randevunuz oluşturuldu ve onay bekliyor.", randevu);
        }

        // ---------- YENİ EKLENDİ: RANDEVU YENİDEN PLANLAMA (UPDATE) ----------
        /*public async Task<RandevuSonuc> RandevuYenidenPlanlaAsync(int randevuId, string kullaniciId, bool adminMi, int yeniVeterinerId, DateTime yeniBaslangic)
        {
            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Where(r => r.Id == randevuId);

            // IDOR / Yetki kontrolü: Üye sadece kendi hayvanının randevusuna erişebilir
            if (!adminMi)
                sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);

            var randevu = await sorgu.FirstOrDefaultAsync();
            if (randevu == null)
                return RandevuSonuc.Hata("Randevu bulunamadı.");

            // Durum kontrolü
            bool duzenlenebilir = adminMi
                ? (randevu.Durum == RandevuDurumu.Bekliyor || randevu.Durum == RandevuDurumu.Onaylandi)
                : (randevu.Durum == RandevuDurumu.Bekliyor);

            if (!duzenlenebilir || randevu.BaslangicZamani <= DateTime.Now)
                return RandevuSonuc.Hata("Bu randevu artık yeniden planlanamaz.");

            // Yeni hekim geçerli ve bu hizmeti veriyor mu?
            var hekim = await _db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == yeniVeterinerId);
            if (hekim == null || !hekim.Aktif)
                return RandevuSonuc.Hata("Seçilen hekim şu anda randevu alamıyor.");
            if (!hekim.Hizmetler.Any(h => h.Id == randevu.HizmetId))
                return RandevuSonuc.Hata("Seçilen hekim bu hizmeti vermiyor.");

            // Yeni saat uygun mu? (kendisi hariç tutulur)
            var yeniBitis = yeniBaslangic.AddMinutes(randevu.Sure);
            var tarih = DateOnly.FromDateTime(yeniBaslangic);
            var uygunlar = await UygunSaatleriGetirAsync(randevu.HizmetId, tarih, yeniVeterinerId, haricRandevuId: randevu.Id);

            if (!uygunlar.Any(s => s.Baslangic == yeniBaslangic))
                return RandevuSonuc.Hata(await UygunsuzlukNedeniAsync(yeniVeterinerId, yeniBaslangic, yeniBitis, haricRandevuId: randevu.Id));

            // Aynı hayvanın başka bir randevusuyla çakışıyor mu?
            bool hayvanMesgul = await _db.Randevular.AnyAsync(r =>
                r.Id != randevu.Id
                && r.EvcilHayvanId == randevu.EvcilHayvanId
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.IptalEdildi
                && yeniBaslangic < r.BitisZamani && yeniBitis > r.BaslangicZamani);

            if (hayvanMesgul)
                return RandevuSonuc.Hata($"{randevu.EvcilHayvan!.Ad} için seçilen saatte başka bir randevu zaten var.");

            randevu.VeterinerId = hekim.Id;
            randevu.BaslangicZamani = yeniBaslangic;
            randevu.BitisZamani = yeniBitis;
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari("Randevu tarih, saat ve hekim bilgileri güncellendi.", randevu);
        }*/

        public async Task<RandevuSonuc> RandevuYenidenPlanlaAsync(int randevuId, string kullaniciId, bool adminMi, int yeniVeterinerId, DateTime yeniBaslangic)
        {
            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Where(r => r.Id == randevuId);

            // IDOR / Yetki kontrolü: Üye sadece kendi hayvanının randevusuna erişebilir
            if (!adminMi)
                sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);

            var randevu = await sorgu.FirstOrDefaultAsync();
            if (randevu == null)
                return RandevuSonuc.Hata("Randevu bulunamadı.");

            // GÜNCELLENDİ: Hem üye hem admin "Bekliyor" veya "Onaylandi" durumundaki gelecek randevuyu değiştirebilir
            bool duzenlenebilir = randevu.Durum == RandevuDurumu.Bekliyor || randevu.Durum == RandevuDurumu.Onaylandi;

            if (!duzenlenebilir || randevu.BaslangicZamani <= DateTime.Now)
                return RandevuSonuc.Hata("Bu randevu artık yeniden planlanamaz.");

            // Yeni hekim geçerli ve bu hizmeti veriyor mu?
            var hekim = await _db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == yeniVeterinerId);
            if (hekim == null || !hekim.Aktif)
                return RandevuSonuc.Hata("Seçilen hekim şu anda randevu alamıyor.");
            if (!hekim.Hizmetler.Any(h => h.Id == randevu.HizmetId))
                return RandevuSonuc.Hata("Seçilen hekim bu hizmeti vermiyor.");

            // Yeni saat uygun mu? (kendisi hariç tutulur)
            var yeniBitis = yeniBaslangic.AddMinutes(randevu.Sure);
            var tarih = DateOnly.FromDateTime(yeniBaslangic);
            var uygunlar = await UygunSaatleriGetirAsync(randevu.HizmetId, tarih, yeniVeterinerId, haricRandevuId: randevu.Id);

            if (!uygunlar.Any(s => s.Baslangic == yeniBaslangic))
                return RandevuSonuc.Hata(await UygunsuzlukNedeniAsync(yeniVeterinerId, yeniBaslangic, yeniBitis, haricRandevuId: randevu.Id));

            // Aynı hayvanın başka bir randevusuyla çakışıyor mu?
            bool hayvanMesgul = await _db.Randevular.AnyAsync(r =>
                r.Id != randevu.Id
                && r.EvcilHayvanId == randevu.EvcilHayvanId
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.IptalEdildi
                && yeniBaslangic < r.BitisZamani && yeniBitis > r.BaslangicZamani);

            if (hayvanMesgul)
                return RandevuSonuc.Hata($"{randevu.EvcilHayvan!.Ad} için seçilen saatte başka bir randevu zaten var.");

            randevu.VeterinerId = hekim.Id;
            randevu.BaslangicZamani = yeniBaslangic;
            randevu.BitisZamani = yeniBitis;
            randevu.Durum = RandevuDurumu.Bekliyor; // GÜNCELLENDİ: Hekimin yeni saati tekrar onaylaması için Bekliyor olur
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari("Randevu güncellendi ve tekrar hekim onayına sunuldu.", randevu);
        }

        // ---------- ÜYE İPTALİ ----------
        public async Task<RandevuSonuc> UyeIptalAsync(string kullaniciId, int randevuId)
        {
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == kullaniciId);

            if (randevu == null) return RandevuSonuc.Hata("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
                return RandevuSonuc.Hata("Bu randevu iptal edilemez.");

            if (randevu.BaslangicZamani <= DateTime.Now)
                return RandevuSonuc.Hata("Geçmiş bir randevu iptal edilemez.");

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari("Randevu iptal edildi.", randevu);
        }

        private async Task<Randevu?> YonetilebilirRandevuGetirAsync(int randevuId, string kullaniciId, bool adminMi)
        {
            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Where(r => r.Id == randevuId);

            if (!adminMi)
                sorgu = sorgu.Where(r => r.Veteriner!.UserId == kullaniciId);

            return await sorgu.FirstOrDefaultAsync();
        }

        public async Task<RandevuSonuc> OnaylaAsync(int randevuId, string kullaniciId, bool adminMi)
        {
            var randevu = await YonetilebilirRandevuGetirAsync(randevuId, kullaniciId, adminMi);
            if (randevu == null) return RandevuSonuc.Hata("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return RandevuSonuc.Hata("Yalnızca onay bekleyen randevular onaylanabilir.");

            if (randevu.BaslangicZamani <= DateTime.Now)
                return RandevuSonuc.Hata("Saati geçmiş bir randevu onaylanamaz. Reddedebilirsiniz.");

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari($"{randevu.EvcilHayvan!.Ad} için randevu onaylandı.", randevu);
        }

        public async Task<RandevuSonuc> ReddetAsync(int randevuId, string kullaniciId, bool adminMi)
        {
            var randevu = await YonetilebilirRandevuGetirAsync(randevuId, kullaniciId, adminMi);
            if (randevu == null) return RandevuSonuc.Hata("Randevu bulunamadı.");

            bool reddedilebilir =
                randevu.Durum == RandevuDurumu.Bekliyor ||
                (randevu.Durum == RandevuDurumu.Onaylandi && randevu.BaslangicZamani > DateTime.Now);

            if (!reddedilebilir)
                return RandevuSonuc.Hata("Bu randevu reddedilemez.");

            randevu.Durum = RandevuDurumu.Reddedildi;
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari($"{randevu.EvcilHayvan!.Ad} için randevu reddedildi.", randevu);
        }

        public async Task<RandevuSonuc> TamamlaAsync(int randevuId, string kullaniciId, string? muayeneNotu)
        {
            var randevu = await YonetilebilirRandevuGetirAsync(randevuId, kullaniciId, adminMi: false);
            if (randevu == null) return RandevuSonuc.Hata("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Onaylandi)
                return RandevuSonuc.Hata("Yalnızca onaylanmış randevular tamamlanabilir.");

            if (randevu.BaslangicZamani > DateTime.Now)
                return RandevuSonuc.Hata("Randevu saati henüz gelmedi, tamamlanamaz.");

            var not = string.IsNullOrWhiteSpace(muayeneNotu) ? null : muayeneNotu.Trim();
            if (not != null && not.Length > 1000)
                return RandevuSonuc.Hata("Muayene notu en fazla 1000 karakter olabilir.");

            randevu.Durum = RandevuDurumu.Tamamlandi;
            randevu.MuayeneNotu = not;
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari($"{randevu.EvcilHayvan!.Ad} için randevu tamamlandı.", randevu);
        }

        public async Task<RandevuSonuc> NotKaydetAsync(int randevuId, string kullaniciId, string? muayeneNotu)
        {
            var randevu = await YonetilebilirRandevuGetirAsync(randevuId, kullaniciId, adminMi: false);
            if (randevu == null) return RandevuSonuc.Hata("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Tamamlandi)
                return RandevuSonuc.Hata("Muayene notu yalnızca tamamlanmış randevulara girilebilir.");

            var not = string.IsNullOrWhiteSpace(muayeneNotu) ? null : muayeneNotu.Trim();
            if (not != null && not.Length > 1000)
                return RandevuSonuc.Hata("Muayene notu en fazla 1000 karakter olabilir.");

            randevu.MuayeneNotu = not;
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari("Muayene notu kaydedildi.", randevu);
        }

        // ---------- SİLME (admin) ----------
        public async Task<RandevuSonuc> SilAsync(int randevuId)
        {
            var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
            if (randevu == null) return RandevuSonuc.Hata("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Reddedildi && randevu.Durum != RandevuDurumu.IptalEdildi)
                return RandevuSonuc.Hata("Yalnızca reddedilmiş veya iptal edilmiş randevular silinebilir. Bekleyen ve onaylı randevuları önce reddedin; tamamlanmış randevular geçmiş ve ciro kayıtları için silinemez.");

            _db.Randevular.Remove(randevu);
            await _db.SaveChangesAsync();

            return RandevuSonuc.Basari("Randevu silindi.", randevu);
        }

        // Seçilen saat neden uygun değil?
        // GÜNCELLENDİ: haricRandevuId parametresi eklendi
        private async Task<string> UygunsuzlukNedeniAsync(int veterinerId, DateTime baslangic, DateTime bitis, int? haricRandevuId = null)
        {
            if (baslangic <= DateTime.Now)
                return "Geçmiş bir saate randevu alınamaz.";

            bool ayniGun = bitis.Date == baslangic.Date;
            var bas = TimeOnly.FromDateTime(baslangic);
            var son = TimeOnly.FromDateTime(bitis);

            var klinik = await _db.Klinikler.FirstOrDefaultAsync();
            if (klinik != null && (!ayniGun || bas < klinik.AcilisSaati || son > klinik.KapanisSaati))
                return "Seçilen saat klinik çalışma saatleri dışında kalıyor.";

            var musaitlikler = await _db.Musaitlikler
                .Where(m => m.VeterinerId == veterinerId && m.Gun == baslangic.DayOfWeek)
                .ToListAsync();
            if (!ayniGun || !musaitlikler.Any(m => bas >= m.BaslangicSaati && son <= m.BitisSaati))
                return "Hekim seçilen gün ve saatte müsait değil.";

            bool hekimDolu = await _db.Randevular.AnyAsync(r =>
                r.VeterinerId == veterinerId
                && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value) // GÜNCELLENDİ
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.IptalEdildi
                && baslangic < r.BitisZamani && bitis > r.BaslangicZamani);
            if (hekimDolu)
                return "Hekimin bu saatte başka bir randevusu var. Lütfen başka bir saat seçiniz.";

            return "Seçilen saat uygun değil. Lütfen listedeki saatlerden birini seçiniz.";
        }
    }
}

