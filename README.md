# Veteriner Kliniği Randevu ve Hasta Takip Sistemi
B241210021 - Sümeyye Öğütlü  
1/B grubu
## Proje Hakkında
Bu proje, **ASP.NET Core MVC (.NET 10)** kullanılarak geliştirilen kapsamlı bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemidir**. Sistem; veteriner kliniklerinin çalışma saatleri ve hizmetlerini, veteriner hekimlerin uzmanlık alanları ile müsaitlik durumlarını, hayvan sahiplerinin evcil hayvan kayıtlarını, muayene notlarını, aşı takvimlerini ve randevu süreçlerini uçtan uca yönetmeyi amaçlamaktadır.  


https://github.com/SumeyyeOgutlu/veteriner_klinigi_randevu_sistemi

İçindekiler
1. Projenin Tanıtımı
2. Veritabanı Modeli (ER Diyagramı)
3. Ekran Görüntüleri
4. REST API
5. MCP Sunucusu

## 1. Projenin Tanıtımı
Sistem, tek bir veteriner kliniğinin hizmetlerini, hekimlerini, hasta (evcil hayvan) kayıtlarını ve randevularını yönetir. Hayvan sahipleri sisteme üye olup evcil hayvanlarını kaydeder, hekimlerin müsait saatlerine göre randevu alır ve aşı geçmişlerini takip eder. Uygulama ayrıca, bir yapay zekâ asistanının çağırabileceği araçları bir MCP sunucusu olarak sunar (örneğin "Pamuk'un bir sonraki aşısı ne zaman?").

##Roller
Sistemde üç rol vardır. Roller sunucu tarafında atanır, kayıt formundan rol seçilemez
| Rol | Nasıl oluşur | Yapabildikleri |
| --- | --- | --- |
| **Admin** | Hazır hesap (seed) | Klinik bilgileri, hizmetler, veteriner hekimler ve hekim müsaitlikleri yönetimi; tüm randevuları görme, onaylama, reddetme ve silme; hizmet bazlı ciro raporu |
| **Veteriner** | Admin tarafından oluşturulur | Yalnızca kendi randevularını görme, onaylama, reddetme, tamamlama ve muayene notu girme; randevusu olan hastaların aşı kayıtlarını ekleme, düzenleme ve silme |
| **Üye (hayvan sahibi)** | Kayıt sayfasından kendisi kayıt olur | Kendi evcil hayvanlarını yönetme (fotoğraf dahil); kendi hayvanlarının aşı kayıtlarını görme; randevu alma, yeniden planlama ve iptal etme |

## 2. Veri Tabanı Modeli (ER Diyagramı)

<img width="1176" height="812" alt="Ekran görüntüsü 2026-12-18 085240" src="https://github.com/user-attachments/assets/37ee5097-0dac-49a3-a18d-337e3268ab5c" />

## 3. Ekran Görüntüleri

<img width="1917" height="1017" alt="Ekran görüntüsü 2026-12-18 085817" src="https://github.com/user-attachments/assets/9ce1f56b-934c-4295-93c1-8551b2960cc5" />

<img width="1917" height="1020" alt="Ekran görüntüsü 2026-12-18 085830" src="https://github.com/user-attachments/assets/7cb55048-917e-41bc-908a-2930f3a734da" />

<img width="1917" height="1020" alt="Ekran görüntüsü 2026-12-18 085838" src="https://github.com/user-attachments/assets/20bb2b46-9c8b-407e-8138-382c4c147530" />

<img width="1915" height="1015" alt="Ekran görüntüsü 2026-12-18 090029" src="https://github.com/user-attachments/assets/a2996b77-8352-4cac-ace3-ff54c361c0f4" />

<img width="1917" height="1015" alt="Ekran görüntüsü 2026-12-18 085905" src="https://github.com/user-attachments/assets/8237c9c8-3e2d-44b8-b998-b6b3052d581f" />

<img width="1917" height="1017" alt="Ekran görüntüsü 2026-12-18 090230" src="https://github.com/user-attachments/assets/0f2401aa-a466-4c75-84d1-58ddbfd5a9f4" />

<img width="1916" height="1020" alt="Ekran görüntüsü 2026-12-18 090057" src="https://github.com/user-attachments/assets/833cf65b-10b7-4805-877b-7ac2a6ae01ed" />

<img width="1917" height="1016" alt="Ekran görüntüsü 2026-12-18 090120" src="https://github.com/user-attachments/assets/266fbcde-a3f0-43f1-93bd-1dd96275a4b8" />

<img width="1916" height="1011" alt="Ekran görüntüsü 2026-12-18 090151" src="https://github.com/user-attachments/assets/4b3434ef-9d57-4193-8560-1790dca303f6" />

<img width="1858" height="992" alt="Ekran görüntüsü 2026-12-18 090158" src="https://github.com/user-attachments/assets/58d78633-e37c-4e54-820b-9fe02b47f78a" />


## 4. Rest API

API, ASP.NET Core Web API controller'larıyla (Controllers/Api) sunulur. Tüm uçlar entity yerine DTO döndürür, veritabanı sorgularını LINQ ile yapar ve hata durumlarında uygun HTTP durum kodlarını kullanır. Hata cevapları { "mesaj": "..." } biçimindedir.

### Uç Noktalar

| Uç | Yetki | Parametreler | LINQ ve işlev | Durum kodları |
| --- | --- | --- | --- | --- |
| `GET /api/hekimler/uygun` | Giriş yapmış kullanıcı | `hizmetId`, `tarih` (yyyy-MM-dd) | Seçilen hizmet için tarihe göre uygun hekimleri ve boş saatlerini getirir | 200, 400, 401, 404 |
| `GET /api/hayvanlar/{id}/asilar` | Üye (kendi hayvanı), Veteriner (hastası), Admin | `id` | Hayvanın aşı geçmişini ve yaklaşan aşılarını getirir | 200, 401, 404 |
| `GET /api/raporlar/hizmet-ozet` | Yalnızca Admin | `baslangic`, `bitis` (isteğe bağlı, yyyy-MM-dd) | Hizmete göre randevu sayısı ve ciro (`Where`, `GroupBy`, `Count`, `Sum`) | 200, 400, 401, 403 |
| `POST /api/giris` | Herkes | Gövde: `email`, `sifre` | Bearer token üretir (MCP için) | 200, 400, 401 |


<img width="1917" height="1018" alt="api-uygun-hekimler-400" src="https://github.com/user-attachments/assets/b67a794e-447d-47db-bd13-aea7953d8a36" />

<img width="1917" height="1020" alt="api-uygun-hekimler-200" src="https://github.com/user-attachments/assets/7f21398a-0673-4d0a-ad84-f53d2552a0c2" />

<img width="1916" height="1015" alt="api-asi-gecmisi-idor-404" src="https://github.com/user-attachments/assets/303afadd-6702-4766-9ccd-5ebc06c40ff9" />

<img width="1917" height="1015" alt="admin-ciro-raporu" src="https://github.com/user-attachments/assets/dae254e3-3b09-4d48-a545-5a346ca5cd26" />

## 5. MCP Sunucusu

<img width="1917" height="910" alt="Ekran görüntüsü 2026-12-13 232854" src="https://github.com/user-attachments/assets/31cdf95f-da93-4679-bf1d-4ee2d5c5b8bb" />

<img width="1917" height="911" alt="Ekran görüntüsü 2026-12-13 232756" src="https://github.com/user-attachments/assets/28118f94-2650-4472-976a-9cb22a87e001" />

<img width="1917" height="877" alt="Ekran görüntüsü 2026-12-13 232614" src="https://github.com/user-attachments/assets/95caadca-f4fd-48e8-80af-302ac8b95cbf" />

<img width="1917" height="912" alt="Ekran görüntüsü 2026-12-13 232443" src="https://github.com/user-attachments/assets/681d7d6f-d8ce-401a-8eca-a5378b5bce7c" />

<img width="1631" height="828" alt="Ekran görüntüsü 2026-12-18 095545" src="https://github.com/user-attachments/assets/1f633161-7d92-4e8e-9434-605047333692" />























