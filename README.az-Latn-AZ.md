# WallpaperDesk v1.1.2 istifadəçi təlimatı

[한국어](README.md) · [English](README.en-US.md) · **Azərbaycan dili** · [Türkçe](README.tr-TR.md)

WallpaperDesk Windows 11 x64-də kompüterinizdəki fotolardan istifadə edərək divar kağızını dəyişir və iş masasında tarix, saat və aylıq təqvim göstərir. Hər iki versiyaya .NET 10 daxildir və onlar internet olmadan işləyir. Yeniləmələri yoxlamaq üçün internet bağlantısı tələb olunur.

## Endirmə və quraşdırma

- **Quraşdırılan versiya.** `WallpaperDesk-Setup-v1.1.2-x64.exe` faylını işə salın. Yalnız cari istifadəçi üçün quraşdırmanın standart qovluğu `%LOCALAPPDATA%\Programs\WallpaperDesk` yoludur. Bütün istifadəçilər üçün quraşdırma inzibatçı icazəsi tələb edir və standart olaraq `%ProgramFiles%\WallpaperDesk` qovluğundan istifadə edir. İlk quraşdırmada qovluğu dəyişə bilərsiniz. Proqram Başlat menyusuna əlavə olunur. İş masasında qısayol yaratmaq və Windows-a girişdə avtomatik başlatmaq seçimə bağlıdır.
- **Quraşdırılmadan işləyən versiya.** `WallpaperDesk-Portable-v1.1.2-x64.exe` faylını birbaşa açın. Faylı köçürməzdən və ya əvəz etməzdən əvvəl bildiriş sahəsindəki menyudan proqramı bağlayın. Faylın yerini dəyişsəniz və girişdə avtomatik başlatmadan istifadə edirsinizsə, **Ümumi ayarlar** bölməsində bu seçimi yenidən qurun.

[WallpaperDesk v1.1.2-ı endir](https://github.com/dk64839701/WallpaperDesk/releases/tag/v1.1.2)

EXE faylları rəqəmsal imza ilə imzalanmayıb. Buna görə Windows SmartScreen naşir barədə xəbərdarlıq göstərə bilər. Faylları rəsmi buraxılış səhifəsindən endirin.

## Divar kağızının dəyişmə qaydası

1. **Foto qovluqları** bölməsinə bir və ya bir neçə qovluq əlavə edin. Lazım gələrsə, **Alt qovluqları daxil et** seçimini aktivləşdirin.
2. **Divar kağızı** bölməsində dəyişmə intervalını, sırasını və ekrana yerləşdirmə üsulunu seçin. Standart interval 5 dəqiqədir. Dəyişmə sırası təsadüfi və ya ardıcıl ola bilər.
3. **Ana səhifə** bölməsindən divar kağızını dərhal dəyişə, əvvəlki fotoya qayıda, dəyişməni dayandıra və davam etdirə, yaxud faylın yerini aça bilərsiniz.

JPG, JPEG, PNG, BMP və WebP formatları dəstəklənir. WebP fotoları açılmırsa, Windows-da WebP Şəkil Uzantısının quraşdırıldığını yoxlayın.

## İş masası vidcetləri

v1.2.0-da **Təqvim → İli və ayı seç** bölməsinə keçin və ya kilidi açılmış təqvim vidcetində ili və ya ayı seçin. Oxlar əvvəlki və növbəti aya keçir. **Tarix və saat → Zəngli saat ayarları** bölməsini saat vidcetinin kilidi açıq olduqda zəng nişanına klikləməklə də aça bilərsiniz. Aktiv və ya təxirə salınmış zəng olduqda nişan narıncı rəngdə görünür. Proqram bildiriş sahəsində işləyərkən də zəng çalır. Bildiriş pəncərəsində **Dayandır** və ya **5 dəqiqə sonra yenidən çal** seçin.

İlk işə salmada tarix, saat və təqvim söndürülmüş olur. Proqramı yenidən açdıqda görünüş, göstərilmə və kilid ayarları, eləcə də hər monitor üzrə mövqelər bərpa edilir.

- **Tarix və saat** bölməsində tarixi və saatı ayrı-ayrılıqda aktivləşdirin. Hər ikisi aktivdirsə, saat yuxarıda, tarix və həftənin günü aşağıda göstərilir. Tarix formatını, 12 və ya 24 saatlıq formatı və saniyələrin göstərilməsini seçin.
- **Təqvim** bölməsində aylıq təqvimi aktivləşdirin və həftənin ilk gününü seçin. Cari gün vurğulanır. Aylar arasında keçid edin və ya **Bu ay** düyməsi ilə cari aya qayıdın.
- Şrifti, mətnin ölçüsünü və rəngini, vidcetin miqyasını, fonu və onun qeyri-şəffaflığını tənzimləyin. Rəngləri `#RRGGBB` formatında daxil edin. Tarix və saat eyni fonu, mövqeyi, miqyası və kilidi paylaşır. Təqvimin mövqeyi ayrıdır.
- **Mövqeyi kilidlə** seçimini ləğv edin və vidceti istədiyiniz monitorda sürükləyin. Mövqelər hər monitor üçün ayrıca saxlanılır. Standart mövqeyə qayıtmaq üçün monitoru seçin və **Seçilmiş monitorda standart mövqeyə qaytar** düyməsinə basın. Kilidli vidcet iş masasındakı kliklərə mane olmur.

## Dil, mövzu və bildiriş sahəsi

**Ümumi ayarlar** bölməsində 한국어, English, Azərbaycan dili və ya Türkçe seçin. Proqram və vidcetlər dərhal seçilən dilə keçir və seçim saxlanılır. Quraşdırma dilini quraşdırıcını açanda ayrıca seçin. Həmçinin açıq, tünd və ya Windows ayarına uyğun mövzu seçə, Windows-a girişdə avtomatik başlatmanı və bildiriş sahəsində başlamağı aktivləşdirə bilərsiniz.

Ayarlar pəncərəsini bağladıqda proqram bildiriş sahəsində işləməyə davam edir. Oradakı menyudan ayarları aça, divar kağızını dəyişə, dəyişməni dayandıra və davam etdirə, yaxud vidcetləri göstərə və gizlədə bilərsiniz. Proqramı tam bağlamaq üçün **Çıx** seçin.

## Yeniləməni yoxlama, quraşdırma və silmə

Dörd dildə PDF sənədlərini açmaq və ya saxlamaq üçün **Proqram haqqında → İstifadəçi təlimatları** bölməsinə keçin. [Azərbaycanca PDF təlimatı](https://github.com/dk64839701/WallpaperDesk/blob/main/docs/manuals/WallpaperDesk_Manual_AZ_Illustrated.pdf)

- **Ümumi ayarlar** bölməsində **İndi yoxla** düyməsinə basın və ya **Yeniləmələri avtomatik yoxla** seçimini aktivləşdirin. Avtomatik yoxlama standart olaraq söndürülüb. Aktiv olduqda proqram açıldıqdan təxminən 30 saniyə sonra və işlədiyi müddətdə gündə bir dəfə yoxlama aparılır. Yeni versiya varsa, bildiriş və ayarlar düyməsi GitHub endirmə səhifəsini açır. Faylı özünüz endirib işə salın.
- Quraşdırılmış v1.1.1-ı yeniləmək üçün bildiriş sahəsindən proqramı bağlayın və əvvəlki quraşdırma rejimi ilə eyni qovluğu seçərək v1.1.2 quraşdırıcısını işə salın. Rejimi və ya qovluğu dəyişmək istəyirsinizsə, əvvəlcə mövcud versiyanı silin. Quraşdırılmadan işləyən versiyanı yeniləmək üçün proqramı bağlayıb köhnə EXE faylını yenisi ilə əvəz edin.
- Proqramı silmək üçün **Windows ayarları → Tətbiqlər → Quraşdırılmış tətbiqlər → WallpaperDesk → Sil** yolunu izləyin. Quraşdırılmadan işləyən versiyanı silmək üçün proqramı bağlayıb EXE faylını silin.

Hər iki versiya Windows hesabınız üçün `%LOCALAPPDATA%\WallpaperDesk\settings.json` faylındakı eyni ayarlardan istifadə edir. Yeniləmə və silmə zamanı bu ayarlar saxlanılır.

WallpaperDesk MIT lisenziyası ilə yayımlanan pulsuz, açıq mənbəli proqramdır. Tərtibatçı və naşir D. Kim. Copyright © 2026 D. Kim.
