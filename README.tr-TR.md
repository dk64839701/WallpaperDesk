# WallpaperDesk v1.1.2 Kullanım Kılavuzu

[한국어](README.md) · [English](README.en-US.md) · [Azərbaycan dili](README.az-Latn-AZ.md) · **Türkçe**

WallpaperDesk, Windows 11 x64’te bilgisayarınızdaki fotoğraflarla duvar kâğıdını değiştirir. Masaüstünde tarih, saat ve aylık takvim gösterir. Her iki sürüm de .NET 10’u içerir ve çevrimdışı çalışır. Güncellemeleri denetlemek için internet bağlantısı gerekir.

## İndirme ve kurulum

- **Kurulumlu sürüm.** `WallpaperDesk-Setup-v1.1.2-x64.exe` dosyasını çalıştırın. Yalnızca geçerli kullanıcı için varsayılan klasör `%LOCALAPPDATA%\Programs\WallpaperDesk` yoludur. Tüm kullanıcılar için kurulum yönetici izni gerektirir ve varsayılan olarak `%ProgramFiles%\WallpaperDesk` klasörünü kullanır. Yeni kurulum sırasında klasörü değiştirebilirsiniz. Başlat menüsü kısayolu eklenir. Masaüstü kısayolu ve Windows’ta oturum açıldığında çalıştırma isteğe bağlıdır.
- **Taşınabilir sürüm.** `WallpaperDesk-Portable-v1.1.2-x64.exe` dosyasını doğrudan açın. Dosyayı taşımadan veya değiştirmeden önce bildirim alanındaki menüden uygulamayı kapatın. Dosyayı taşıdıysanız ve otomatik başlatmayı kullanıyorsanız, **Genel ayarlar** bölümünden bu seçeneği yeniden yapılandırın.

[WallpaperDesk v1.1.2’ı indir](https://github.com/dk64839701/WallpaperDesk/releases/tag/v1.1.2)

EXE dosyaları dijital olarak imzalanmamıştır. Windows SmartScreen yayıncıyla ilgili bir uyarı gösterebilir. Dosyaları resmî sürüm sayfasından indirin.

## Duvar kâğıdını ayarlama

1. **Fotoğraf klasörleri** bölümüne bir veya daha fazla klasör ekleyin. Gerekirse **Alt klasörleri dahil et** seçeneğini açın.
2. **Duvar kâğıdı** bölümünde değişim aralığını, sırasını ve ekrana yerleştirme biçimini seçin. Varsayılan aralık 5 dakikadır. Değişim sırası rastgele veya sıralı olabilir.
3. **Ana sayfa** bölümünde duvar kâğıdını hemen değiştirebilir, önceki fotoğrafa dönebilir, değişimi duraklatıp sürdürebilir veya dosyanın konumunu açabilirsiniz.

JPG, JPEG, PNG, BMP ve WebP desteklenir. WebP fotoğrafları açılmıyorsa Windows’ta WebP Görüntü Uzantısı’nın yüklü olup olmadığını kontrol edin.

## Masaüstü bileşenlerini ayarlama

v1.2.0’da **Takvim → Yıl ve ay seç** seçeneğini kullanın veya kilidi açılmış takvim bileşeninde yıla ya da aya tıklayın. Oklar bir önceki veya bir sonraki aya gider. **Tarih ve saat → Alarmları yönet** bölümünü kilidi açılmış saat bileşenindeki zil simgesine tıklayarak da açabilirsiniz. Etkin veya ertelenmiş bir alarm olduğunda zil turuncu görünür. WallpaperDesk bildirim alanında çalışırken alarmlar da çalışır. Bildirim penceresinde **Durdur** veya **5 dakika ertele** seçilebilir.

Tarih, saat ve takvim ilk çalıştırmada kapalıdır. Uygulama yeniden açıldığında görünürlük, görünüm, kilit durumu ve ekranlara göre konumlar geri yüklenir.

- **Tarih ve saat** bölümünde tarih ve saati ayrı ayrı açın. İkisi de açıksa saat üstte, tarih ve haftanın günü altta görünür. Tarih biçimini, 12 veya 24 saat biçimini ve saniyelerin gösterilip gösterilmeyeceğini seçin.
- **Takvim** bölümünde aylık takvimi açın ve haftanın ilk gününü seçin. Bugünün tarihi vurgulanır. Önceki ve sonraki aylar arasında gezinebilir veya **Bu ay** düğmesiyle geçerli aya dönebilirsiniz.
- Yazı tipi, metin boyutu, renk, bileşen ölçeği, arka plan ve opaklığı ayarlayın. Renkleri `#RRGGBB` biçiminde girin. Tarih ve saat aynı arka planı, konumu, ölçeği ve kilidi paylaşır. Takvimi ayrı taşıyabilirsiniz.
- **Konumu kilitle** seçeneğini kapatıp bileşeni istediğiniz ekranda sürükleyin. Konumlar her ekran için ayrı kaydedilir. Geri almak için ekranı seçip **Seçili ekranda varsayılan konuma dön** düğmesine basın. Kilitli bileşen masaüstündeki tıklamaları engellemez.

## Dil, tema ve bildirim alanı

**Genel ayarlar** bölümünde 한국어, English, Azərbaycan dili veya Türkçe arasından seçim yapın. Uygulama ve bileşenler hemen seçilen dile geçer ve tercihiniz kaydedilir. Kurulum dilini kurulum başlarken ayrıca seçin. Açık, koyu veya Windows ayarına uygun tema seçebilir, Windows’ta oturum açınca çalıştırmayı ve bildirim alanında başlatmayı açabilirsiniz.

Ayarlar penceresini kapattığınızda uygulama bildirim alanında çalışmaya devam eder. Menüden ayarları açabilir, duvar kâğıdını değiştirebilir, değişimi duraklatıp sürdürebilir veya bileşenleri gösterip gizleyebilirsiniz. Uygulamayı tamamen kapatmak için **Çıkış**’ı seçin.

## Güncelleme denetimi, yükseltme ve kaldırma

Dört dildeki PDF’leri görüntülemek veya kaydetmek için **Hakkında → Kullanım kılavuzları** bölümünü açın. [Türkçe PDF kullanım kılavuzu](https://github.com/dk64839701/WallpaperDesk/blob/main/docs/manuals/WallpaperDesk_Manual_TR_Illustrated.pdf)

- **Genel ayarlar** bölümünde **Şimdi denetle** düğmesine basın veya **Güncellemeleri otomatik denetle** seçeneğini açın. Otomatik denetim varsayılan olarak kapalıdır. Açıldığında uygulama başlatıldıktan yaklaşık 30 saniye sonra ve çalışırken günde bir kez denetim yapılır. Yeni sürüm bulunursa bildirim veya ayarlardaki düğme GitHub indirme sayfasını açar. Dosyayı kendiniz indirip çalıştırın.
- Kurulumlu v1.1.1 sürümünü yükseltmek için uygulamayı bildirim alanından kapatın. v1.1.2 kurulum dosyasını çalıştırarak aynı kurulum kapsamını ve klasörünü seçin. Kapsamı veya klasörü değiştirmek için önce mevcut kurulumu kaldırın. Taşınabilir sürümü yükseltmek için uygulamayı kapatıp eski EXE dosyasını yenisiyle değiştirin.
- Kurulumlu sürümü kaldırmak için **Windows Ayarları → Uygulamalar → Yüklü uygulamalar → WallpaperDesk → Kaldır** yolunu izleyin. Taşınabilir sürümü kaldırmak için uygulamayı kapatıp EXE dosyasını silin.

Her iki sürüm de Windows hesabınız için `%LOCALAPPDATA%\WallpaperDesk\settings.json` dosyasındaki aynı ayarları kullanır. Güncelleme veya kaldırma sırasında ayarlar korunur.

WallpaperDesk, MIT Lisansı ile yayımlanan ücretsiz, açık kaynaklı bir uygulamadır. Geliştirici ve yayıncı D. Kim. Copyright © 2026 D. Kim.
