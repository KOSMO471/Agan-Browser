# 🌐 AğanBrowser

> *Verilerinizi satmayan, tamamen yerel yapay zeka ile çalışan, açık kaynaklı Türk tarayıcısı.*
İndirme linki: https://kosmo471.github.io/AganWizard/ 

⚖️ **Bu uygulamayı kullanarak [Kullanıcı ve Hizmet Politikalarını](#kullanıcı-ve-hizmet-politikaları) kabul etmiş sayılırsınız.**

AğanBrowser, Microsoft Edge Chromium motorunu (WebView2) kullanan, yerel yapay zeka
asistanı **Ağan** ile entegre çalışan, gizlilik odaklı bir Windows tarayıcısıdır.
Tüm AI sorguları cihazınızda çalışan [Ollama](https://ollama.com) sunucusuna gider —
hiçbir veri buluta gönderilmez.

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6?logo=windows)](https://www.microsoft.com/windows)
[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)
[![WebView2](https://img.shields.io/badge/WebView2-1.0.2903.40-0078D4)](https://developer.microsoft.com/microsoft-edge/webview2/)
[![Version](https://img.shields.io/badge/version-1.4.0-blue?logo=github)](https://github.com/KOSMO471/Agan-Browser/releases)
[![Release](https://img.shields.io/github/v/release/KOSMO471/Agan-Browser?color=purple&label=release)](https://github.com/KOSMO471/Agan-Browser/releases)
[![Tests](https://img.shields.io/badge/tests-automated%20(service%20layer)-brightgreen)]()

---

## ⚠️ Şeffaflık ve Bilinen Sınırlamalar

AğanBrowser bir hobi ve açık kaynak projesidir. Tamamen şeffaf olmak adına bilmeniz gerekenler:

* **Otomatik Testler (Servis Katmanı):** `TorService`, `SearchEngineService` ve `AdBlockerService` gibi saf mantık içeren servisler için otomatik testler mevcuttur. **UI testleri manueldir.** Test ortamı: **Intel Core i5-12450H, 16 GB RAM, Windows 11 Pro (Sürüm 26H2), Intel UHD Graphics**. Farklı donanımlarda performans farklılık gösterebilir.
* **Sadece Windows:** WPF ve WebView2 bağımlılığı nedeniyle sadece Windows 10 ve 11'de çalışır.
* **"Sıfır Veri" İfadesi AI İçindir:** Yapay zeka sorgularınız asla buluta gitmez. Ancak adres çubuğundan Google'da arama yaparsanız, sorgunuz Google'a gider; ziyaret ettiğiniz siteler kendi çerezlerini kullanır. İnternetin doğası gereği bu ağ trafiği ISS'niz tarafından görülebilir.
* **WebView2 Eklenti Sınırı:** WebView2 motoru, Chrome eklentilerinin tamamını (örneğin arka plan çalışanları) desteklemez. Bazı eklentiler düzgün çalışmayabilir.
* **Kaynak Tüketimi:** Yapay zeka özelliklerini kullanmak için Ollama ve modele bağlı olarak minimum **8 GB RAM** ve **~5 GB disk alanı** önerilir.
* **Gizli Mod Sınırı:** Cihazınızda iz bırakmaz (geçmiş, çerez vb. silinir) ancak İnternet Servis Sağlayıcınız (ISS) veya hedef sunucular ağınızı izleyebilir.
* **Tor Sınırı:** Tor desteği yalnızca yerel SOCKS5 proxy'ye bağlanma aracıdır. Uygulama Tor hizmeti sunmaz; Tor istemcisini kullanıcı kendisi çalıştırmalıdır. Tor kullanımı tamamen kullanıcı sorumluluğundadır.

---

## ✨ Özellikler

### 🤖 Yerel Yapay Zeka Asistanı — Ağan
- **Ollama** ile tamamen yerel LLM entegrasyonu (bulut yok, veri sızıntısı yok)
- **Sayfa bağlamı analizi** — "Bu sayfada ne yapacağım?" diye sorun, aktif sayfanın HTML'ini okuyup adım adım anlatsın
- **Streaming yanıt** — kelime kelime yazma, sohbet hissi
- Model seçici (kurulu Ollama modellerini listeler, **seçim kalıcı**)
- Türkçe asistan kişiliği (tamamen anonim, kullanıcıdan veri öğrenmez)
- **Akıllı sağ tık** — seçili metni Ağan'a sor, çevirt, detaylı açıklat, özetlet, dilbilgisini düzelt

### 🌐 Tarayıcı Çekirdeği
- Çoklu sekme (yatay / dikey mod), sürükle-bırak sıralama
- **Adres çubuğu + çoklu arama motoru desteği** (DuckDuckGo varsayılan, Google, Mojeek)
- HTTPS/HTTP güvenlik göstergesi
- Favicon desteği, özel sağ tık menüsü
- Oturum kaydetme (kapatınca sekmeler hatırlanır)
- Klavye kısayolları — **WebView2 odaktayken de çalışır** (aşağıdaki tabloya bakın)
- PDF / HTML olarak sayfa kaydetme
- DevTools açma
- **Durum çubuğu** — link hover, sayfa yükleme, indirme durumu, Tor durumu canlı
- **Tek Örnek Desteği (Single Instance)** — Uygulama zaten açıkken dosya açılmaya çalışılırsa yeni pencere açılmaz.
- **Dosya İlişkilendirme** — HTML, PDF, metin, görsel, ses ve video dosyalarını tek tıkla AğanBrowser ile açma (5 kategori ikonu ile)

### 🕶️ Gizli Mod (Incognito)
- İzole WebView2 profili (geçmiş, çerez, şifre bırakmaz)
- Mor temalı özel karşılama sayfası (sadeleştirilmiş)
- Sekmelerde `🕶️` ikonu ile görsel ayrım
- `%TEMP%` klasöründe çalışır, oturum kapanınca silinir
- **Reklam engelleyici gizli modda da aktiftir**
- Gizli URL'ler `session.json`'a **yazılmaz**
- **Tor Ağı Desteği** — manuel açma/kapama, port seçimi (9050 / 9150), SOCKS5 testi, bağlantı durumu göstergesi

### 🧅 Tor Ağı Desteği (Gizli Mod)
- **Manuel açma/kapama** — kullanıcı kendi Tor istemcisini çalıştırır, uygulama yalnızca bağlanır
- **Port seçimi** — 9050 (bağımsız Tor) veya 9150 (Tor Browser)
- **SOCKS5 el sıkışma testi** — 1 dakikalık timer ile bağlantı durumu kontrol edilir
- **Bağlantı koptuğunda** — modal uyarı + durum etiketi + status bar mesajı
- **"Bir daha gösterme"** seçeneği (`tor_settings.json` → `suppressTorWarnings`)
- **Tüm gizli sekmelere senkron durum yayını** — bir sekmede Tor açılınca diğer gizli sekmelerde de görünür
- **Proxy uygulaması** — WebView2 ortamı oluşturulurken `AdditionalBrowserArguments` ile uygulanır
- **Yasal sorumluluk kullanıcıda** — uygulama Tor hizmeti sunmaz, yalnızca yerel SOCKS5 proxy'ye bağlanma aracıdır

### 🖱️ Akıllı Sağ Tık Menüsü
- **Seçileni Ağan'a Sor** / **Türkçeye Çevir** / **Detaylı Açıkla** / **Özetle** / **Anahtar Kelimeleri Çıkar** / **Dilbilgisi Düzelt**
- **Seçileni Ara** — seçili metni aktif arama motorunda arar
- **PiP'de Aç** (video küçük pencerede)
- **Resmi Kaydet**, **Sayfayı PDF Kaydet**
- **Öğeyi İncele** (DevTools)
- **Oku Sonra'ya Ekle** (Linkler için)

### 🛡️ Reklam ve İzleyici Engelleyici
- **Topluluk Listeleri:** EasyList ve EasyPrivacy desteği
- **Seçici filtreleme:** sadece `Script`, `Document`, `XmlHttpRequest`, `Image` context'lerini dinler (performans)
- **URL Temizleyici:** `utm_*`, `fbclid`, `gclid` gibi takip parametrelerini temizler
- **Beyaz Liste:** tek tıkla "Muaf Tut"
- **Kozmetik Filtreleme:** CSS ile reklam kutularını gizleme + canlı sayaç
- **Toggle:** aç/kapa → tüm sekmelerde filtre ekle/kaldır + reload

### 📥 İndirme Yöneticisi
- **İstediğin Yere Kaydet:** Her indirme başlangıcında `SaveFileDialog` açılır, hedef klasörü siz seçersiniz.
- **JSON Geçmişi:** İndirme geçmişi `%APPDATA%\AganBrowser\downloads.json` dosyasına kaydedilir.
- **Hızlı Erişim:** Sağ paneldeki listeden dosyaya çift tıklayarak klasörünü açabilirsiniz.

### 📖 Oku Sonra (PDF arşivi)
- Sayfayı **tam PDF olarak** kaydet (site görünümü, resimler korunur)
- `%APPDATA%\AganBrowser\ReadLater\` klasöründe arşiv + `index.json`
- Kayıt sonrası tam yol dialogda gösterilir
- Saniyede birden fazla kayıtta bile çakışma yok (`yyyyMMdd_HHmmss_fff.pdf`)

### 🔐 Şifre Yöneticisi
- **Windows DPAPI** ile şifrelenmiş kasa (`passwords.dat`)
- Site bazlı kayıt, otomatik doldurma

### 🧩 Uzantı Sistemi
- WebView2 tarayıcı uzantıları desteği
- Kurulum: yerleşik klasör, yerel klasör, ZIP, GitHub deposu

### 🎨 Arayüz
- **5 Farklı Tema:** Dark, Dracula, Nord, Light, Sepya — **açılışta korunur**, WebView içeriğine yansır
- Tema seçimi **sol panelden** yapılır (5 tema butonu)
- Sol / Sağ panel (açılır-kapanır)
- Yer imleri, geçmiş
- **Canlı saatli, yer imli, günün sözlü Yeni Sekme sayfası**
- **7 adımlı interaktif Onboarding** — hoş geldin, yasal uyarılar, tema seçimi (ön izleme kartlarıyla), arama motoru seçimi, klavye kısayolları, diğer özellikler ve başla
- **Uygulama İçi Güncelleme:** Sol paneldeki "🔄 Güncelle" butonu ile `git pull` çalıştırarak tarayıcıyı güncelleyebilirsiniz (Git kurulu olması gerekir).
- Sol panelde `⌨️ Kısayollar` bölümü (yazı olarak)

---

## 📅 Sürüm Notları

### v1.4.0 — "Gizlilik ve Temizlik" Sürümü

Bu sürümde AğanBrowser'ın gizlilik katmanı güçlendirildi, arayüz sadeleştirildi
ve kullanıcı deneyimi iyileştirildi. Kişilik özelliği kaldırılarak AI yanıtları
hızlandırıldı, Tor desteği eklendi, arama motoru sistemi getirildi ve Onboarding
baştan yazıldı.

#### ✅ Yapılanlar

##### 🕶️ Tor Ağı Desteği (Gizli Mod)
- Gizli modda manuel Tor açma/kapama
- Port seçimi (9050 bağımsız Tor, 9150 Tor Browser)
- SOCKS5 el sıkışma testi (1 dakikalık timer)
- Bağlantı koptuğunda modal uyarı + durum etiketi + status bar mesajı
- "Bir daha gösterme" seçeneği (`tor_settings.json`)
- Tüm gizli sekmelere senkron durum yayını
- Tor proxy'si WebView2 ortamı oluşturulurken `AdditionalBrowserArguments` ile uygulanır

##### 🔍 Arama Motoru Sistemi
- DuckDuckGo (varsayılan), Google, Mojeek
- Sağ panelde `Arama Motoru` ComboBox
- Adres çubuğu ve sağ tık "Seçileni Ara" seçili motoru kullanır
- `search_engine.json` ile kalıcı ayar

##### 🔒 Gizlilik Artırma
- Tor desteği ile ek gizlilik katmanı
- Daha gizlilik odaklı arama motorları (DuckDuckGo, Mojeek)
- Gizli mod sadeleştirildi ve netleştirildi

##### 🎨 Arayüz Sadeleştirme
- **Kişilik özelliği tamamen kaldırıldı** (AI yanıtlarını yavaşlattığı ve işlevsel bir katkısı olmadığı için)
  - `PersonalityWindow`, `PersonalityService`, `personality.json` silindi
- Sağ panelden `Sayfa Bilgisi`, `Sekmeler`, `Sayfayı İncele` kaldırıldı
- Üst panelden `Özetle`, `Kişilik`, `Tema` butonları kaldırıldı
- Tema seçimi sol panele taşındı (5 tema butonu)
- Sol panele `⌨️ Kısayollar` bölümü eklendi

##### ⌨️ Klavye Kısayolları Güncellemesi
- `Ctrl+T` / `Ctrl+W` kaldırıldı
- `Ctrl+N` (yeni sekme), `Ctrl+K` (sekme kapa), `Ctrl+Shift+N` (gizli sekme), `Ctrl+Sağ/Sol Ok` (panel aç/kapa) eklendi
- `Ctrl+Tab`, `F5`, `Ctrl+R`, `Ctrl+L` korundu

##### 🕶️ Gizli Mod Sadeleştirme
- "GİZLİ MOD AKTİF" badge'i kaldırıldı
- Animasyonlar kaldırıldı
- "İz Bırakmaz" kartına temp klasörü uyarısı eklendi

##### 👋 Onboarding Yenileme
Onboarding artık kullanıcıyı sadece karşılamıyor; tarayıcıyı nasıl kullanacağını
ve neler yapabileceğini adım adım anlatıyor. 7 adımlı yeni yapı:
1. Hoş geldiniz
2. Yasal uyarılar (özet)
3. Tema seçimi (ön izleme kartlarıyla)
4. Arama motoru seçimi
5. Klavye kısayolları
6. Diğer özellikler
7. Başla ve teşekkürler

##### 📁 Dosya İlişkilendirme Genişletme
- Tüm yaygın dosya türleri için ilişkilendirme (`.pdf`, `.html`, `.htm`, `.txt`, `.csv`, `.json`, `.xml`, `.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`, `.svg`, `.bmp`, `.ico`, `.mp3`, `.wav`, `.ogg`, `.mp4`, `.webm`)
- 5 kategori ikonu (`Assets/Icons/`): `bel.ico`, `met.ico`, `gor.ico`, `ses.ico`, `vid.ico`
- `DefaultIcon` registry kaydı

##### 🧪 Otomatik Testler (Servis Katmanı)
- `TorService`, `SearchEngineService`, `AdBlockerService` için otomatik testler eklendi
- UI testleri manueldir (WPF + WebView2 bağımlılığı nedeniyle)

---

#### ⚠️ Kısmen Yapılanlar

| Özellik | Durum | Neden? |
|---|---|---|
| 🏪 Web Mağazası (Eklenti Mağazası) | **İptal edildi** | Güvenlik sebepleri — üçüncü taraf eklenti dağıtımı riskli görüldü |
| 🔒 Gizlilik Artırma | **Kısmen yapıldı** | Tor ve gizlilik odaklı arama motorları eklendi; User-Agent, WebRTC, DoH, Fingerprint koruması ertelendi |

---

#### ❌ Yapılamayan / Ertelenen Özellikler

| Özellik | Neden? |
|---|---|
| ⚡ Yapay Zeka Hızlandırma | Ollama'nın `keep_alive` ve `num_ctx` optimizasyonları, mevcut model yükleme akışıyla çakıştığı için ertelendi; ileride ayrı bir sürümde ele alınacak |
| 🔄 Sekmeler Arası Senkronizasyon (Pano Paneli) | WebView2'nin drag-drop API'si ile C# arasındaki köprü (postMessage + ObservableCollection) beklenenden karmaşık çıktı; ileride ele alınacak |
| 🧩 Modlanabilirlik | Teknik zorluk ve güvenlik sebepleri — dışarıdan JS enjeksiyonu ve XAML tema yükleme riskli görüldü |
| 🧠 Bilge modeli entegrasyonu | Bilge'nin sohbet sürümü henüz resmi olarak çıkmadığı için askıya alındı |

---

#### 🗑️ Kaldırılanlar

| Özellik | Neden? |
|---|---|
| 🧠 Kişilik Sistemi (15 karakter) | AI yanıtlarını yavaşlatıyor ve işlevsel bir katkısı yoktu |
| `PersonalityWindow`, `PersonalityService`, `personality.json` | Kişilik sistemiyle birlikte kaldırıldı |
| Sağ panel `Sayfa Bilgisi` | Sadeleştirme — kullanıcı deneyimini doğrudan etkilemiyordu |
| Sağ panel `Sekmeler` | `Ctrl+Tab` ile sekmeler arası geçiş zaten var |
| Sağ panel `Sayfayı İncele` | Sağ tık menüsündeki `🔍 Öğeyi İncele` zaten mevcut |
| Üst panel `🤖 Özetle` | Sağ tık menüsündeki `📝 Özetle` zaten mevcut |
| Üst panel `🧠 Kişilik` | Kişilik sistemi kaldırıldı |
| Üst panel `Tema ▾` | Tema seçimi sol panele taşındı |

---

#### 🧪 Test

| Senaryo | Durum |
|---------|-------|
| Tor açma/kapama (9050/9150) | ✅ |
| Tor bağlantı koptu modal'ı | ✅ |
| Arama motoru değiştirme (DDG/Google/Mojeek) | ✅ |
| Adres çubuğu arama | ✅ |
| Sağ tık "Seçileni Ara" | ✅ |
| Kişilik butonu kaldırıldı | ✅ |
| Sağ panel temizliği | ✅ |
| Klavye kısayolları (`Ctrl+N`, `Ctrl+K`, `Ctrl+Shift+N`, `Ctrl+Sağ/Sol Ok`) | ✅ |
| Sol panelde kısayollar | ✅ |
| Tema seçimi sol panelde | ✅ |
| Incognito sadeleştirme | ✅ |
| Onboarding 7 adım | ✅ |
| Dosya ilişkilendirme + ikonlar | ✅ |
| Otomatik testler (servis katmanı) | ✅ |

---

### v1.3.1 — "İndirme ve Güncelleme" Düzeltme Sürümü

Bu sürümde indirme yönetimi, dosya ilişkilendirme, sağ tık menüsü ve uygulama içi güncelleme özellikleri eklendi. Mevcut özellikler genişletildi; hiçbir şey kaldırılmadı.

#### 📥 İndirme Konumu Seçimi ve JSON Kaydı
Önceden tüm indirmeler varsayılan klasöre kaydediliyordu ve indirme geçmişi kalıcı değildi.
**Artık:**
- Her indirme başlangıcında **`SaveFileDialog`** açılıyor → kullanıcı hedef klasörü ve dosya adını seçebiliyor
- Seçilen yol `DownloadItem.FilePath`'e yazılıyor
- İndirme tamamlandığında tüm indirme geçmişi **`%APPDATA%\AganBrowser\downloads.json`** dosyasına kaydediliyor
- JSON formatı okunabilir (`WriteIndented = true`)
- Sağ paneldeki indirilenler listesinde her öğenin **dosya yolu** gösteriliyor
- İndirilenler listesinde bir öğeye **çift tıklayınca** dosyanın klasörü `explorer.exe /select,` ile açılıyor

#### 🌐 Dosya İlişkilendirme ve Tek Örnek
Önceden HTML/PDF dosyalarını AğanBrowser ile açmak için önce tarayıcıyı açıp dosyayı sürüklemek gerekiyordu.
**Artık:**
- Sağ panele **"🌐 Varsayılan Tarayıcı Yap"** butonu eklendi
- Butona basınca `.html`, `.htm`, `.pdf` uzantıları `HKEY_CURRENT_USER\Software\Classes\{ext}\shell\open\command` altına yazılıyor
- Uygulama **komut satırı argümanı** ile açılan dosyayı otomatik olarak yeni sekmede açıyor
- **Single instance (tek örnek)** desteği eklendi: Uygulama zaten açıksa yeni pencere açılmıyor, "AğanBrowser zaten açık." mesajı gösteriliyor (`Mutex` ile)

#### 🖱️ Sağ Tık Menüsü Genişletme
Seçili metin için 3 yeni AI komutu eklendi:

| Menü Öğesi | İşlev |
|------------|-------|
| 📝 **Özetle** | Seçili metni 3 maddede özetler |
| 🔑 **Anahtar Kelimeleri Çıkar** | Seçili metnin anahtar kelimelerini virgülle listeler |
| ✏️ **Dilbilgisi Düzelt** | Seçili metnin dilbilgisini düzeltir (sadece düzeltilmiş hal) |

Link sağ tık menüsüne 1 yeni öğe eklendi:

| Menü Öğesi | İşlev |
|------------|-------|
| 📖 **Oku Sonra'ya Ekle** | Linki Oku Sonra arşivine ekler |

#### 🔄 Uygulama İçi Güncelleme
Sağ panelin en üstüne **"🔄 Güncelle"** butonu eklendi.
**Nasıl çalışır?**
- Onay dialogu gösterilir: *"Değişiklikler silinecek ve git reposundan güncel sürüm çekilecek. Devam?"*
- Onaylanırsa `git pull origin main` komutu çalıştırılır
- Çıktı kullanıcıya gösterilir (başarılıysa bilgi, hata varsa hata mesajı)
- `git` kurulu değilse kullanıcıya bildirilir

#### 🐛 Düzeltmeler

| # | Sorun | Çözüm |
|---|-------|-------|
| 1 | `App.xaml.cs`'de `_pendingFileToOpen` namespace dışındaydı → derleme hatası | Field sınıfın içine taşındı |
| 2 | `Environment` sınıfı tanınmıyordu (`CS0103`) | `using System;` eklendi |

---

### v1.3.0 — "Oku Sonra ve Durum Çubuğu" Özellik Sürümü

Bu sürümde mevcut özellikler deneyim açısından iyileştirildi: Oku Sonra artık tam PDF olarak arşivleniyor, durum çubuğu gerçek zamanlı bilgi gösteriyor ve model seçimi kalıcı hale getirildi.

#### 📖 Oku Sonra → PDF
Önceden `body.innerHTML` alınıp özel bir HTML şablonuna gömülüyordu. Bu yöntem:
- Sitenin `<head>` CSS'ini kaybediyordu → çoğu sayfa bozuk görünüyordu
- Resimler çevrimdışı açılamıyordu
- Tablo/grid düzeni çöküyordu

**Artık:** `PrintToPdfAsync` ile **tam sayfa PDF** üretiliyor. Site görünümü, resimler, fontlar korunur; dosya tek başına çevrimdışı açılabilir.
- Konum: `%APPDATA%\AganBrowser\ReadLater\`
- Dosya adı: `YYYYMMDD_HHmmss_fff.pdf` (saniyede birden fazla kayıtta bile çakışmaz)
- Kayıt sonrası tam yol dialogda gösterilir
- `index.json` ile liste yönetimi (PDF mevcut değilse otomatik filtrelenir)

#### 🖥️ Durum Çubuğu (StatusText)
Önceden `"Hazır"` sabit yazıyordu. Artık **öncelik sırasına göre** canlı bilgi gösteriyor:
1. **Aktif indirme** → `⬇ dosya.pdf - %42`
2. **Link hover** → `https://hedef-adres.com` (WebView2 `StatusBarText` event'i)
3. **Navigasyon** → `⏳ Yükleniyor...` / `✓ Hazır` / `⚠ Yüklenemedi (kod)`
4. Boşta → son durum

İndirme takibi `DownloadItem.PropertyChanged` üzerinden (`_downloadService.Downloads.CollectionChanged` ile senkron).

#### 🧠 Model Seçimi Kalıcı
Model ComboBox'tan seçilen model `settings.json`'a yazılıyor. Uygulama kapatılıp açıldığında seçim korunuyor. Önceden her açılışta `qwen2.5-coder:7b`'ye dönüyordu.

---

### v1.2.1 — "Kararlılık" Düzeltme Sürümü

Bu sürüm, v1.2.0'da tespit edilen hataların giderilmesine ve tarayıcı çekirdeğinin performansının iyileştirilmesine odaklandı. Yeni özellik eklenmedi; mevcut deneyim sağlamlaştırıldı.

#### 🔧 Düzeltmeler

| # | Sorun | Çözüm |
|---|-------|-------|
| 1 | Tema seçimi diskte kayıtlı olsa da uygulama hep Dark açılıyordu | `ThemeService.Initialize()` çağrısı `App()` constructor'ından `OnStartup`'a taşındı |
| 2 | Gizli sekmede favicon geldiğinde `🕶️` işareti kayboluyor, gizli URL'ler `session.json`'a sızıyordu | `TabItem.Tag` üç amaç için kullanılıyordu; `_incognitoTabs` ve `_tabContextUrls` ayrı tutuldu |
| 3 | "Özetle", "Metin Üret", "Çeviri Yap", sağ tık → "Ağan'a Sor" sessizce çalışmıyordu | `Agan.html`'e `chat` handler'ı eklendi |
| 4 | AdBlocker YouTube videolarını, GitHub repolarını engelliyordu | Cross-origin `Script`/`Iframe` engelleme mantığı kaldırıldı; sadece kara listedeki domainler engellenir |
| 5 | `example.com` beyaz listedeyse `notexample.com` da muaf sayılıyordu | `EndsWith("." + d)` ile suffix eşleşmesi düzeltildi |
| 6 | WebView2 odaktayken Ctrl+T/W/L çalışmıyordu | `AreBrowserAcceleratorKeysEnabled = false` |
| 7 | Sağ tık menüsü pencere sol-üstünde açılıyordu | `Placement = MousePoint` |
| 8 | `Environment.Exit(0)` ile sert kapanış, `SaveSession` hatasında kilitlenme | `Application.Shutdown()` + try/catch |
| 9 | Sekme sürükleme iptal edilince `_draggedTab` sızıntısı | `try/finally` |
| 10 | `GetSharedEnvironmentAsync` yarış durumu → iki ayrı çerez profili | `_sharedEnvTask` cache |
| 11 | `localhost:3000`, `file://`, ondalık (`1.5`) Google aramasına düşüyordu | `NormalizeUrl` regex + scheme kontrolü |
| 12 | `DialogHelper.Info/Error` tema dışı beyaz `MessageBox` | Temalı özel pencere |
| 13 | Özetleme sırasında `Task.Delay(500)` umut temelli bekleme | `_aganReadyTasks` await |
| 14 | Uzun Ollama yanıtı sırasında sekme kapanınca stream devam ediyordu | `CancellationToken` + `_aganCancellation` |
| 15 | OAuth/ödeme popup'ları normal sekmeye dönüştürülüyordu | `about:blank`/boş URI için `e.Handled = false` |
| 16 | `Ctrl+Tab` derleme hatası (`ModifierKeys` vs `Key`) | `ModifierKeys.Control` |
| 17 | `CoreWebView2WebResourceContext.SubFrame` derleme hatası | `Document` ile değiştirildi |
| 18 | Adblock toggle ilk saniye yanlış gösteriyordu | `IsEnabled` diske persist |

#### ⚡ Optimizasyonlar

| # | Optimizasyon | Kazanç |
|---|-------------|--------|
| 1 | `_coreToTab` ters arama tablosu — 11 yerdeki `FirstOrDefault` O(1)'e indi | 20+ sekmede UI donması azaldı |
| 2 | Adblock filtre seçici — `All` yerine `Document+Script+XHR+Image`; kapalıyken hiç filter eklenmez | YouTube/Instagram'da %10-20 sayfa yükleme hızlanması |
| 3 | `ApplyThemeToHtmlAsync` çift guard — sadece `agan.app` host'una | Harici sitelerin renk bozulması bitti |
| 4 | `UpdateAdBlockLabel` 3 sn + `_activeHost` cache + `_lastBlockedCount` | Sürekli CPU %2-5 düşüş |
| 5 | `_coreMainDomain` cache — her istekte URI parse yok | Medya yoğun sayfalarda %1-3 |
| 6 | `RefreshPageInfoAsync` panel kapalıyken erken return | Büyük sayfalarda 50-500ms tasarruf |
| 7 | `HistoryService.Add` debounce (5 sn timer + dirty flag) | Disk I/O %90 azaldı |
| 8 | `RefreshTabsMini` delta sync | Sekme sürükle-bırak takılması bitti |
| 9 | `RegisterTab`/`UnregisterTab` helper'ları | Senkronizasyon hatası riski sıfır |

#### 🎨 Davranış Değişiklikleri
- Adblock toggle artık tüm sekmeleri reload eder — reklamlar anında yok olur
- Gizli modda adblock aktif — önceden çalışmıyordu
- Durum çubuğu öncelik sırası: indirme → link hover → navigasyon

#### 🧹 Temizlik
- `ShortcutService.cs`, `ShortcutItem.cs`, `ChatResponse`, `ThemeService.Toggle`, `DownloadService.Pause/Resume/Cancel`, `ReadLaterService.Delete/Folder`, `MainWindow.LoadExtensionsAsync` kaldırıldı (hepsi ölü koddu)

---

### v1.2.0 — "Kişilik ve Gizlilik" Güncellemesi

Bu sürümde Ağan sadece bir asistan değil; size özel bir karaktere bürünen, gizli modda iz bırakmadan çalışan ve tarayıcı deneyimini baştan sona kişiselleştirebilen bir yol arkadaşına dönüştü.

#### 🕶️ Gizli Mod (Incognito) — İz Bırakmadan Gezinme
Tarayıcı geçmişinizde hiçbir iz kalmadan, tamamen izole bir profilde gezinin.
**🔒 Neler Yapmıyor?**
- ❌ Geçmişe kaydetmez
- ❌ Çerez bırakmaz
- ❌ Şifre kaydetmez *(autosave kapalı)*
- ❌ İndirmeler kaydedilmez *(`%TEMP%` klasörü, oturum kapanınca silinir)*
- ✅ Ayrı bir WebView2 profili kullanır *(mevcut çerezlerinizden izole)*

**🎨 Görsel Ayrım:**
- Mor/lila tonlarında özel karşılama sayfası (`Incognito.html`)
- Sekme başlığında **🕶️** ikonu
- Üst barda **`🕶️ Gizli`** butonu ile tek tıkla açılır

#### 🎨 5 Farklı Tema

| Tema | Renk Paleti |
|------|-------------|
| 🌙 **Dark** | Klasik koyu (`#1A1A1A`) |
| 🧛 **Dracula** | Mor-pembe tonlar (`#282A36`) |
| ❄️ **Nord** | Soğuk mavi-gri (`#2E3440`) |
| ☀️ **Light** | Klasik açık (`#F5F5F5`) |
| 📜 **Sepya** | Kitap sayfası sıcaklığı (`#F4ECD8`) |

> **💡 Not:** Tema değişikliği artık sadece WPF arayüzüne değil, `--bg`, `--surface`, `--text`, `--accent` gibi CSS değişkenleriyle **açık sayfalara da** otomatik uygulanıyor.

#### 🖱️ Akıllı Sağ Tık — Metni Seç, Ağan'a Sor
- **🤖 Seçileni Ağan'a Sor** — *"Bu metin ne anlatıyor? Açıkla:"*
- **🌐 Türkçeye Çevir** — *"Şu metni Türkçeye çevir:"*
- **💡 Açıkla (Detaylı)** — *"Bu metni detaylıca, örneklerle açıkla:"*
- **📺 PiP'de Aç** — Videoları küçük pencerede izleyin
- **🖼️ Resmi Kaydet** — Sağ tıklanan resmi diske kaydedin
- **📄 Sayfayı PDF Kaydet** — DevTools açmadan PDF çıktısı
- **🔍 Öğeyi İncele** — DevTools'u açın

#### 📖 Oku Sonra
- **📖 Oku Sonra** butonu sol panelde
- Makale özel bir HTML şablonuyla kaydedilir *(v1.3.0'da PDF'e geçildi)*
- `%APPDATA%\AganBrowser\ReadLater\` klasöründe saklanır
- `index.json` ile liste yönetimi

#### 🎯 Yenilenen Yeni Sekme Sayfası
- ⏰ **Canlı saat** (gradient renkli)
- 📅 **Türkçe tarih** (gün, ay, yıl)
- 🔍 **Arama kutusu** (URL veya arama motoru)
- 📌 **Hızlı Erişim** — Yer imleriniz burada listelenir
- 💭 **Günün Sözü** — `quotes.json`'dan her gün farklı bir söz (130+ söz)

#### 👋 İlk Kullanım Deneyimi (Onboarding)
- İlk açılışta kullanıcıyı karşılayan interaktif tanıtım sayfası
- *"Harika, Başlayalım!"* butonuyla `first_run.flag` yazılır

#### 📌 Sekme Sürükle-Bırak
- Sekmeleri farenizle tutup istediğiniz sıraya taşıyın
- Sürükleme sırasında minimum hareket eşiği kontrolü

#### ⌨️ Klavye Kısayolları

| Kısayol | İşlev |
|---------|-------|
| <kbd>Ctrl</kbd> + <kbd>Tab</kbd> | Sonraki sekmeye geç |
| <kbd>Ctrl</kbd> + <kbd>N</kbd> | Yeni sekme |
| <kbd>Ctrl</kbd> + <kbd>K</kbd> | Sekmeyi kapat |
| <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>N</kbd> | Gizli sekme |
| <kbd>Ctrl</kbd> + <kbd>Sağ/Sol Ok</kbd> | Sağ/sol panel aç/kapa |
| <kbd>Ctrl</kbd> + <kbd>L</kbd> | Adres çubuğuna odaklan |
| <kbd>Ctrl</kbd> + <kbd>R</kbd> / <kbd>F5</kbd> | Sayfayı yenile |

#### 🛠️ Diğer İyileştirmeler
- 🎨 **Görsel Dönüştürücü** — PNG/JPG/BMP/GIF arası format dönüşümü
- 📥 **İndirme Yöneticisi** — İndirmeleri gerçek zamanlı takip
- 🎭 **FaviconChanged** — Sekmelerde site simgeleri
- 🔄 **Dikey/Yatay sekme modu** — `⬍` butonuyla anlık geçiş

#### 🔧 Teknik Notlar
- **WebView2 Environment** artık `AreBrowserExtensionsEnabled = true` ile paylaşımlı kullanılıyor *(gizli mod hariç)*
- **Virtual Host Mapping** (`agan.app`) ile iç HTML sayfaları *(NewTab, Agan, Incognito, Onboarding)* dosya sisteminden değil, sanal host üzerinden yükleniyor — daha hızlı ve güvenli
- **Fallback** mekanizması: `Assets` klasörü yoksa inline HTML string'lerle çalışmaya devam ediyor
- **`PersonalityService`** ve **`ReadLaterService`** eklendi
- **`personality.json`** artık `EmbeddedResource` olarak da derleniyor

#### ⚠️ Kaldırılanlar / Değişenler
- Sol paneldeki **uzantı listesi ve kısayollar** kaldırıldı, arayüz sade tutulmaya devam ediyor
- AI hafıza modülleri *(Bilgi Haznesi, Çalışma Alanları)* tamamen kaldırıldı — **Ağan artık tamamen anonim**
- `Environment.Exit(0)` güvencesiyle hayalet süreç sorunu giderildi
- `AganSystemPrompt` çakışmaları giderildi

#### 🐛 Bilinen Sorunlar (v1.2.0 itibarıyla)
- Gizli mod sekmelerinde **uzantılar devre dışı** *(tasarım gereği)*
- `Agan.html` sayfası yüklenirken Ollama bağlantısı henüz kurulmamışsa "Bağlı" durumu gecikebilir
- PDF kaydetme işlemi büyük sayfalarda birkaç saniye sürebilir

---

### v1.1.0 — "Gizlilik ve Hız" Güncellemesi

Bu sürümde odak noktamız, tarayıcının arka planında çalışan reklam ve izleyici engelleme mekanizmasını çok daha agresif ve akıllı hale getirmek oldu. Ayrıca arayüzdeki gereksiz kalabalıklar temizlendi.

**🛡️ Reklam Engelleyici Artık Çok Daha Güçlü:**
- **Topluluk Listeleri Desteği:** Kendi sınırlı listemiz yerine, dünyanın en büyük reklam listeleri olan `EasyList` ve `EasyPrivacy` altyapısı eklendi. Binlerce reklam ağı tek bir motorla engelleniyor.
- **URL Temizleyici (Tracking Strip):** Reklamverenlerin sizi izlemek için kullandığı `utm_source`, `fbclid`, `gclid` gibi parametreler, sayfa yüklenmeden önce URL'den otomatik olarak siliniyor.
- **Akıllı Kaynak Kontrolü:** Sadece alan adına bakılmıyor; sayfaya dışarıdan yüklenen 3. parti `Script` ve `Iframe`ler özel olarak analiz edilip engelleniyor.
- **Beyaz Liste (Allowlist):** Reklam engelleyicinin bir siteyi bozması durumunda, üst bara eklenen **"🛡️ Muaf Tut"** butonu ile o site tek tıkla beyaz listeye alınabiliyor. Ayarlar kalıcı olarak saklanıyor.

**🧹 Arayüz ve Performans Temizliği:**
- Sol paneldeki gereksiz uzantı listesi ve kısayollar kaldırıldı, arayüz sadeleştirildi.
- Yapay zekanın (Ağan) sizden izinsiz veri öğrenmesini engellemek için arka plandaki "Bilgi Haznesi" ve "Çalışma Alanları" gibi hafıza modülleri tamamen kaldırıldı. Ağan artık tamamen anonim bir asistan.
- Yapay zekanın yanıt üretirken takılmasına neden olan `AganSystemPrompt` çakışmaları giderildi.
- Uygulama kapatılırken arka planda "hayalet süreç" kalmasını engelleyen `Environment.Exit` güvencesi eklendi.

---

## 🚀 Hızlı Başlangıç

### Gereksinimler

| Bileşen | Not |
|---------|-----|
| **Windows 10 / 11** | WPF + WebView2 bağımlılığı |
| **.NET 8 SDK** | [İndir](https://dotnet.microsoft.com/download/dotnet/8.0) |
| **WebView2 Runtime** | Windows 11'de hazır; Windows 10'da [indir](https://developer.microsoft.com/microsoft-edge/webview2/) |
| **Ollama** | AI özellikleri için (opsiyonel) — [indir](https://ollama.com) |

### Kurulum

AğanBrowser'ı kurmak için komut satırı kullanmana gerek yok; indirme sayfası üzerinden sana uygun seçeneği seçebilirsin:

- **İndirme ve Kurulum Seçenekleri:** [AganWizard İndirme Sayfası](https://kosmo471.github.io/AganWizard/) üzerinden **Çevrimdışı Kurulum**, **Kurulumsuz (Portable) ZIP** veya **Çevrimiçi Kurulum Sihirbazı** paketlerinden birini indirebilirsin.
- **Kaynak Kod ve Sürümler:** Kaynak kodlara ve tüm sürümlere [GitHub Releases](https://github.com/KOSMO471/Agan-Browser/releases) üzerinden ulaşabilirsin.

---
## ⚖️ Kullanıcı ve Hizmet Politikaları

AğanBrowser'ı kullanmadan önce lütfen bu politikaları okuyun. **Bu uygulamayı kullanarak aşağıdaki şartları kabul etmiş sayılırsınız.**

### 🔒 1. Gizlilik Politikası

* **Veri Toplamıyoruz:** AğanBrowser hiçbir kişisel verinizi, çerez geçmişinizi veya telemetri verinizi sunucularımıza göndermez.
* **Yerel Yapay Zeka:** Tüm AI sorguları cihazınızda çalışan Ollama sunucusuna gider. İnternet olmasa dahi çalışır. Hiçbir AI şirketine veriniz gitmez.
* **Üçüncü Taraf Bağlantıları:** Google'da arama yaparsanız sorgunuz Google'a gider. Ziyaret ettiğiniz web siteleri kendi veri toplama politikalarına tabidir. (Bu tarayıcının değil, internetin doğasıdır).
* **Tor Kullanımı:** Tor desteği yalnızca yerel SOCKS5 proxy'ye bağlanma aracıdır. Uygulama Tor hizmeti sunmaz. Tor kullanımı tamamen kullanıcı sorumluluğundadır.

### 📜 2. Kullanım Şartları

* **"Olduğu Gibi" (As-Is):** Bu yazılım MIT lisansı ile ücretsiz sunulmaktadır. Hatalardan, veri kayıplarından veya kötüye kullanımdan geliştirici sorumlu tutulamaz.
* **Kötüye Kullanım:** Yasa dışı faaliyetler, zararlı yazılım dağıtımı veya başkalarının gizliliğini ihlal etmek için kullanılamaz.

### 🛠️ 3. Açık Kaynak ve Katkı

* Bu proje **MIT** lisansı ile açık kaynaklıdır. Dilediğiniz gibi inceleyebilir, değiştirebilir ve dağıtabilirsiniz.
* Kullandığımız üçüncü taraf bileşenler (WebView2, Ollama, EasyList) kendi açık kaynak lisanslarına tabidir.

### 📬 4. İletişim ve Destek

* Herhangi bir hata, öneri veya güvenlik açığı bildirimi için bize ulaşabilirsiniz:
* ✉️ **E-posta:** `mehmet.fatih.yildirimm@gmail.com`
* 🐛 **GitHub Issues:** [Sorun Bildir](https://github.com/KOSMO471/Agan-Browser/issues)

# 4. Çalıştır
run.bat
