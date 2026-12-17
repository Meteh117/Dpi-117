# Meto Dpi (Windows)

Türkiye'deki internet servis sağlayıcılarının uyguladığı DNS ve DPI (Derin Paket İnceleme) engellemelerini aşmak için geliştirilmiş, tek tıkla çalışan açık kaynaklı Windows uygulamasıdır.

Windows ağ/proxy ayarlarını değiştirmez; **WinDivert 2.2.2** çekirdek sürücüsü üzerinden sistem genelinde çalışır. Oyun ve sesli sohbet UDP portlarına dokunmadığı için ekstra gecikme (ping) oluşturmaz.

## Hızlı İndirme (Kodlama Gerekmez)
1. [Releases](https://github.com/Meteh117/Meto-Dpi/releases/latest) sayfasından `Meto-Dpi-v2.0.0-win-x64.zip` paketini indirin ve bir klasöre çıkartın.
2. `DPIAraci.exe`, `WinDivert.dll` ve `WinDivert64.sys` dosyalarının aynı klasörde olduğundan emin olun. (Gereksinim: x64 Windows 10/11 ve .NET 8.0 Desktop Runtime.)
3. `DPIAraci.exe` dosyasına çift tıklayıp yönetici iznine **Evet** deyin. İlk açılışta en uygun mod otomatik bulunur; sonrasında **BAŞLAT** / **DURDUR** ile kontrol edebilirsiniz.

> Açık olan bir web sitesi hemen açılmazsa [SORUN_GIDERME.md](SORUN_GIDERME.md) rehberine göz atın.

## Öne Çıkan Özellikler
- **2 Bölümlü Fluent 2.0 Arayüzü:**
  - **Genel:** Günlük kullanıcılar için tek tıkla `BAŞLAT` / `DURDUR`, otomatik ayar bulma ve bağlantı kontrolü.
  - **Gelişmiş:** Canlı `TLS / DNS / RST / QUIC` sayaçları, DPI mod seçimi, DNS sağlayıcı, tema seçimi, anahtarlar ve etkinlik günlüğü.
- **CSS Tabanlı Hafif Tema Motoru (`themes/*.css`):**
  - Hazır temalar: **Fluent 2 Koyu**, **Fluent 2 Açık**, **Frutiger Aero**, **Vaporwave**, **Matrix**.
  - `themes\` klasörüne kendi `.css` tema dosyanızı koyarak uygulamayı özelleştirebilirsiniz.
- **İlk Açılışta Otomatik Mod Seçimi:** Uygulama ilk açılışta internet hattına en uygun modu otomatik test edip seçer ve `ayarlar.json` içine kaydeder.
- **IPv4 + IPv6 Çift Yığın DNS NAT Yönlendirmesi:** Sistem DNS isteklerini şeffaf biçimde sansürsüz alternatif porta (`77.88.8.8:1253` / `2a02:6b8::feed:0ff:1253`) yönlendirir; kapatıldığında tüm ayarlar anında normale döner.
- **Otomatik Sorun Günlüğü (`sorun_gunlugu.log`):** Karşılaşılan ağ/DNS/DPI sorunlarını olası nedeni ve çözümüyle birlikte Türkçe olarak kaydeder.

## Kaynak Koddan Derleme
```powershell
dotnet test src/DPIAraci.Tests/DPIAraci.Tests.csproj
dotnet publish src/DPIAraci/DPIAraci.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -o dist
```
Ardından `WinDivert.dll`, `WinDivert64.sys` (WinDivert 2.2.2-A x64) ve `themes/` klasörünü `dist` içine kopyalayın.

## Lisans
Bu proje **GNU Affero General Public License v3.0 (AGPL-3.0)** ile lisanslanmıştır. Tam metin için [LICENSE](LICENSE) dosyasına bakın.
Üçüncü parti sürücü bileşeni **WinDivert 2.2.2** hakkındaki lisans bilgileri [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt) dosyasındadır.
