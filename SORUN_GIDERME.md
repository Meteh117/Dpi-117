# Meto Dpi — Sorun Giderme ve Hata Notları

Bu dosya, programı kullanırken karşılaşabileceğin yaygın ağ/tarayıcı sorunlarının nedenlerini ve kesin çözümlerini açıklar. Program ayrıca yaşadığı teknik aksaklıkları otomatik olarak aynı klasördeki `sorun_gunlugu.log` dosyasına Türkçe not eder.

---

## 1. "Masaüstü uygulaması açılıyor ama tarayıcıda bir site açılmıyor"

Özellikle `DPIAraci.exe`'yi kapatıp yeniden açtıktan sonra bu durum sık yaşanır. **Sebebi programın çalışmaması değil, tarayıcının kendi önbelleğidir:**

1. **Tarayıcının Eski Soket / DNS Önbelleği (En Yaygın Neden):**
   - `DPIAraci` kapalıyken tarayıcı siteye ulaşmayı denediğinde, Türk Telekom/ISS'nin sahte engelli IP'sini (`195.175.254.2`) veya kopmuş bağlantıyı kendi hafızasına alır.
   - `DPIAraci`'yi sonradan açsan bile Chrome/Edge/Brave/Opera eski soketi veya eski DNS kaydını kullanmaya devam eder; yeni açılan masaüstü uygulamaları ise temiz bağlantı kurduğu için hemen açılır.
   - **Çözüm:**
     - Tarayıcıyı **tamamen kapatıp yeniden aç** (sağ üstteki çarpı yetmeyebilir, görev çubuğundaki arka plan sekmesi/simgesi dahil kapat) **VEYA**
     - Chrome/Edge adres çubuğuna şunu yazıp önbelleği temizle:
       - `chrome://net-internals/#dns` -> **Clear host cache**
       - `chrome://net-internals/#sockets` -> **Flush socket pools**
     - Ardından sekmeyi `Ctrl + F5` ile yenile.

2. **Tarayıcı İçi Güvenli DNS (DoH) veya QUIC (`Alt-Svc`) Önbelleği:**
   - Tarayıcılar bazen siteyi bir kez QUIC (HTTP/3 - UDP 443) ile açmayı dener ve başarısızlığı önbellekte tutar.
   - Uygulamadaki **`QUIC (UDP 443) kapat`** kutucuğunun işaretli olduğundan emin ol ve tarayıcıyı yeniden başlat.
   - Sorun devam ederse tarayıcı ayarlarından **"Güvenli DNS (Secure DNS)"** seçeneğini kapatıp Windows'un sistem DNS'ini (yani `DPIAraci`'nin yönlendirdiği sansürsüz DNS'i) kullanmasını sağla.

3. **Tarayıcının Modern Şifreleme Paketi (Post-Quantum / Büyük ClientHello):**
   - Yeni Chrome/Edge sürümleri `X25519MLKEM768` nedeniyle normal uygulamalardan daha büyük TLS başlığı gönderir.
   - Masaüstü uygulamaları açıldığı halde sadece tarayıcıda site sıfırlanıyorsa, uygulamadan **DURDUR** deyip **`Agresif — Çift Parçalama (2-Byte + SNI)`** veya **`Mod -9`** seçeneğine geçip tekrar **BAŞLAT**.

---

## 2. İlk Açılışta Otomatik Mod Bulma Çalışmazsa / Başarısız Olursa

- İlk açılışta internet bağlantın geçici olarak yoksa veya Windows güvenlik duvarı engellediyse, sağ alttaki **`Otomatik Mod Bul`** butonuna basarak testi dilediğin zaman yeniden başlatabilirsin.
- Her internet sağlayıcısında (İSS) farklı mod daha iyi sonuç verir:
  - **Türk Telekom:** Genelde `Türkiye Varsayılan — Mod -5 + TTL 5` veya `Mod -9`.
  - **Turkcell Superonline / Vodafone:** Genelde `Mod -9 (TTL Yok, Yanlış Checksum + Seq)` veya `Superonline / Vodafone — TTL 3`.
  - **Hiçbiri geçmezse:** `Agresif — Çift Parçalama`.

---

## 3. "WinDivert Başlatılamadı" veya Antivirüs Uyarısı

- **Yönetici İzni (Hata 5):** `DPIAraci.exe` yönetici olarak çalışmak zorundadır. Açılışta çıkan Windows onayına **Evet** deyin.
- **Sürücü Bulunamadı (Hata 2):** `WinDivert.dll` ve `WinDivert64.sys` dosyaları `DPIAraci.exe` ile aynı klasörde olmalıdır. ZIP'ten çıkarırken tek başına `.exe` dosyasını masaüstüne kopyalamayın; klasördeki 3 dosyayı birlikte tutun.
- **Antivirüs / Defender Engeli (Hata 577 / 1275):** `WinDivert64.sys` ağ trafiğini yakalayan bir çekirdek sürücüsü olduğu için bazı antivirüsler yanlışlıkla engelleyebilir. Bu klasörü Windows Defender / antivirüs istisnalarına ekleyebilirsiniz.

---

## 4. `sorun_gunlugu.log` Dosyası Nedir?

Uygulama çalışırken karşılaştığı tüm önemli olayları ve hataları (ör. BTK sahte IP tespiti, bağlantı sıfırlanması, otomatik mod test sonuçları, sürücü hataları) olası nedeni ve çözüm önerisiyle birlikte aynı klasördeki `sorun_gunlugu.log` dosyasına yazar. Dosya büyürse uygulama kendiliğinden eski satırları temizler. Bir sorun yaşadığında bu dosyayı açıp en alttaki satırlara bakabilirsin.
