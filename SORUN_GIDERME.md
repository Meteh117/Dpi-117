# Dpi-117 — Sorun Giderme ve Hata Notları

Bu dosya, programı kullanırken karşılaşabileceğin yaygın ağ, tarayıcı ve anti-hile sorunlarının nedenlerini ve kesin çözümlerini açıklar. Program ayrıca yaşadığı teknik aksaklıkları otomatik olarak aynı klasördeki `sorun_gunlugu.log` dosyasına Türkçe not eder.

---

## 1. "Masaüstü uygulaması açılıyor ama tarayıcıda bir site açılmıyor"

Özellikle `Dpi-117.exe`'yi kapatıp yeniden açtıktan sonra bu durum sık yaşanır. **Sebebi programın çalışmaması değil, tarayıcının kendi önbelleğidir:**

1. **Tarayıcının Eski Soket / DNS Önbelleği (En Yaygın Neden):**
   - `Dpi-117` kapalıyken tarayıcı siteye ulaşmayı denediğinde, Türk Telekom/ISS'nin sahte engelli IP'sini (`195.175.254.2`) veya kopmuş bağlantıyı kendi hafızasına alır.
   - `Dpi-117`'yi sonradan açsan bile Chrome/Edge/Brave/Opera eski soketi veya eski DNS kaydını kullanmaya devam eder; yeni açılan masaüstü uygulamaları ise temiz bağlantı kurduğu için hemen açılır.
   - **Çözüm:**
     - Tarayıcıyı **tamamen kapatıp yeniden aç** (sağ üstteki çarpı yetmeyebilir, görev çubuğundaki arka plan sekmesi/simgesi dahil kapat) **VEYA**
     - Chrome/Edge adres çubuğuna şunu yazıp önbelleği temizle:
       - `chrome://net-internals/#dns` -> **Clear host cache**
       - `chrome://net-internals/#sockets` -> **Flush socket pools**
     - Ardından sekmeyi `Ctrl + F5` ile yenile.

2. **Tarayıcı İçi Güvenli DNS (DoH) veya QUIC (`Alt-Svc`) Önbelleği:**
   - Tarayıcılar bazen siteyi bir kez QUIC (HTTP/3 - UDP 443) ile açmayı dener ve başarısızlığı önbellekte tutar.
   - **Gelişmiş** sekmesindeki **`QUIC (UDP 443) Kapat`** anahtarının açık olduğundan emin ol ve tarayıcıyı yeniden başlat.
   - Sorun devam ederse tarayıcı ayarlarından **"Güvenli DNS (Secure DNS)"** seçeneğini kapatıp Windows'un sistem DNS'ini (yani `Dpi-117`'nin yönlendirdiği sansürsüz DNS'i) kullanmasını sağla.

3. **Tarayıcının Modern Şifreleme Paketi (Post-Quantum / Büyük ClientHello):**
   - Yeni Chrome/Edge sürümleri `X25519MLKEM768` nedeniyle normal uygulamalardan daha büyük TLS başlığı gönderir.
   - Masaüstü uygulamaları açıldığı halde sadece tarayıcıda site sıfırlanıyorsa, uygulamadan **DURDUR** deyip **`Agresif — Çift Parçalama (2-Byte + SNI)`** veya **`Mod -9`** seçeneğine geçip tekrar **BAŞLAT**.

---

## 2. Anti-Hile Uyarıları (FACEIT AC / EAC / Vanguard / BattlEye)

- **Ban Atar mı?** Hayır. `Dpi-117` oyun belleğine veya dosyalarına müdahale etmez; yalnızca resmi imzalı `WinDivert64.sys` ağ paket sürücüsünü kullanır.
- **Battlefield 1, Squad, Steam, Valorant vb.:** Bu oyun platformlarının alan adları hem DNS yönlendirmesinden hem de TLS parçalamadan muaf tutulduğu için sunucu tarayıcıları normal Avrupa sunucularını listeler ve ping artmaz.
- **FACEIT Anti-Cheat (CS2) ve Çok Katı EAC Oyunları:**
  - FACEIT AC sistemde `WinDivert` sürücüsünü gördüğünde oyunu başlatmayı engelleyebilir. Programı **DURDUR**up kapatsan bile Windows'ta arka plan servis kaydı kaldığı için yeniden başlatma isteyebilir.
  - **Hızlı Çözüm (Restart Yok):** Oyuna girmeden önce `Dpi-117` içinde **Gelişmiş -> `Sürücüyü Temizle (FACEIT)`** butonuna bas. Bu işlem motoru durdurur ve `WinDivert` servis kaydını Windows'tan temizler; bilgisayarı yeniden başlatmadan FACEIT'e girebilirsin. Maç bitince tekrar **BAŞLAT** diyebilirsin.
  - **Aynı Anda Hem Sesli Sohbet Hem FACEIT:** `WinDivert` tabanlı DPI araçları FACEIT AC ile aynı anda açık kalamaz (çünkü FACEIT sürücünün kapalı olmasını şart koşar). İkisini aynı PC'de eşzamanlı kullanmak için yalnızca ses uygulamasını tünele alan Split-Tunnel destekli bir VPN veya OpenWrt router kullanmalısın.

---

## 3. İlk Açılışta Otomatik Mod Bulma Çalışmazsa / Başarısız Olursa

- İlk açılışta internet bağlantın geçici olarak yoksa veya Windows güvenlik duvarı engellediyse, **`En İyi Ayarı Bul`** butonuna basarak testi dilediğin zaman yeniden başlatabilirsin.
- Her internet sağlayıcısında (İSS) farklı mod daha iyi sonuç verir:
  - **Türk Telekom:** Genelde `Türkiye Varsayılan — Mod -5 + TTL 4 Güvenli` veya `Mod -9`.
  - **Turkcell Superonline / Vodafone:** Genelde `Mod -9 (TTL Yok, Yanlış Checksum + Seq)` veya `Superonline / Vodafone — TTL 3`.
  - **Hiçbiri geçmezse:** `Agresif — Çift Parçalama`.

---

## 4. "WinDivert Başlatılamadı" veya Antivirüs Uyarısı

- **Yönetici İzni (Hata 5):** `Dpi-117.exe` yönetici olarak çalışmak zorundadır. Açılışta çıkan Windows onayına **Evet** deyin.
- **Sürücü Bulunamadı (Hata 2):** `WinDivert.dll` ve `WinDivert64.sys` dosyaları `Dpi-117.exe` ile aynı klasörde olmalıdır. ZIP'ten çıkarırken tek başına `.exe` dosyasını masaüstüne kopyalamayın; klasördeki 3 dosyayı birlikte tutun.
- **Antivirüs / Defender Engeli (Hata 577 / 1275):** `WinDivert64.sys` ağ trafiğini yakalayan bir çekirdek sürücüsü olduğu için bazı antivirüsler yanlışlıkla engelleyebilir. Bu klasörü Windows Defender / antivirüs istisnalarına ekleyebilirsiniz.

---

## 5. `sorun_gunlugu.log` Dosyası Nedir?

Uygulama çalışırken karşılaştığı tüm önemli olayları ve hataları (ör. İSS sahte IP tespiti, bağlantı sıfırlanması, otomatik mod test sonuçları, sürücü hataları) olası nedeni ve çözüm önerisiyle birlikte aynı klasördeki `sorun_gunlugu.log` dosyasına yazar. Dosya büyürse uygulama kendiliğinden eski satırları temizler. Bir sorun yaşadığında bu dosyayı açıp en alttaki satırlara bakabilirsin.
