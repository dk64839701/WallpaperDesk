using System.Globalization;
using System.Windows;

namespace WallpaperDesk;

internal sealed class UiText(AppLanguage language)
{
    private static readonly Dictionary<string, (string Korean, string English, string Azerbaijani, string Turkish)> Strings = new(StringComparer.Ordinal)
    {
        ["CheckUpdatesAutomatically"] = ("업데이트 자동 확인", "Check for updates automatically", "Yeniləmələri avtomatik yoxla", "Güncellemeleri otomatik denetle"),
        ["CheckUpdateNow"] = ("지금 확인", "Check now", "İndi yoxla", "Şimdi denetle"),
        ["CheckingUpdate"] = ("업데이트를 확인하는 중입니다.", "Checking for updates…", "Yeniləmələr yoxlanılır…", "Güncellemeler denetleniyor…"),
        ["NoUpdate"] = ("현재 최신 버전을 사용 중입니다.", "You’re using the latest version.", "Ən son versiyadan istifadə edirsiniz.", "En güncel sürümü kullanıyorsunuz."),
        ["UpdateCheckFailed"] = ("업데이트를 확인할 수 없습니다. 인터넷 연결을 확인하고 나중에 다시 시도하세요.", "Couldn’t check for updates. Check your connection and try again later.", "Yeniləmələri yoxlamaq mümkün olmadı. İnternet bağlantısını yoxlayıb sonra yenidən cəhd edin.", "Güncellemeler denetlenemedi. İnternet bağlantınızı kontrol edip daha sonra tekrar deneyin."),
        ["UpdateAvailable"] = ("WallpaperDesk {0} 버전을 사용할 수 있습니다.", "WallpaperDesk {0} is available.", "WallpaperDesk {0} artıq əlçatandır.", "WallpaperDesk {0} sürümü yayımlandı."),
        ["UpdateNotificationHint"] = ("클릭하여 GitHub 다운로드 페이지를 여세요.", "Click to open the GitHub download page.", "GitHub yükləmə səhifəsini açmaq üçün klikləyin.", "GitHub indirme sayfasını açmak için tıklayın."),
        ["OpenUpdatePage"] = ("GitHub 다운로드 페이지 열기", "Open GitHub download page", "GitHub yükləmə səhifəsini aç", "GitHub indirme sayfasını aç"),
        ["OpenUpdatePageFailed"] = ("GitHub 다운로드 페이지를 열 수 없습니다.", "Couldn’t open the GitHub download page.", "GitHub yükləmə səhifəsini açmaq mümkün olmadı.", "GitHub indirme sayfası açılamadı."),
        ["Home"] = ("홈", "Home", "Ana səhifə", "Ana sayfa"),
        ["Wallpaper"] = ("배경화면", "Wallpaper", "Divar kağızı", "Duvar kâğıdı"),
        ["PhotoFolders"] = ("사진 폴더", "Photo folders", "Foto qovluqları", "Fotoğraf klasörleri"),
        ["DateClock"] = ("날짜 및 시계", "Date and clock", "Tarix və saat", "Tarih ve saat"),
        ["Calendar"] = ("달력", "Calendar", "Təqvim", "Takvim"),
        ["General"] = ("일반 설정", "General", "Ümumi ayarlar", "Genel ayarlar"),
        ["About"] = ("프로그램 정보", "About", "Proqram haqqında", "Hakkında"),
        ["Previous"] = ("이전", "Previous", "Əvvəlki", "Önceki"),
        ["Next"] = ("다음", "Next", "Növbəti", "Sonraki"),
        ["Pause"] = ("일시 중지", "Pause rotation", "Dəyişməni dayandır", "Değişimi duraklat"),
        ["Resume"] = ("자동 변경 재개", "Resume rotation", "Dəyişməni davam etdir", "Değişimi sürdür"),
        ["OpenLocation"] = ("파일 위치 열기", "Open file location", "Faylın yerini aç", "Dosya konumunu aç"),
        ["Interval"] = ("자동 변경 간격", "Rotation interval", "Dəyişmə intervalı", "Değişim aralığı"),
        ["IntervalUnit"] = ("간격 단위", "Interval unit", "Vaxt vahidi", "Zaman birimi"),
        ["Seconds"] = ("초", "Seconds", "Saniyə", "Saniye"),
        ["Minutes"] = ("분", "Minutes", "Dəqiqə", "Dakika"),
        ["Hours"] = ("시간", "Hours", "Saat", "Saat"),
        ["Order"] = ("변경 순서", "Rotation order", "Dəyişmə sırası", "Değişim sırası"),
        ["Random"] = ("무작위", "Random", "Təsadüfi", "Rastgele"),
        ["Sequential"] = ("순차", "Sequential", "Ardıcıl", "Sıralı"),
        ["Position"] = ("표시 방식", "Wallpaper fit", "Ekrana yerləşdirmə", "Ekrana yerleştirme"),
        ["Center"] = ("가운데", "Center", "Mərkəzləşdir", "Ortala"),
        ["Tile"] = ("타일", "Tile", "Döşə", "Döşe"),
        ["Stretch"] = ("늘이기", "Stretch", "Dart", "Esnet"),
        ["Fit"] = ("맞춤", "Fit", "Sığdır", "Sığdır"),
        ["Fill"] = ("채우기", "Fill", "Doldur", "Doldur"),
        ["Span"] = ("여러 화면에 걸치기", "Span displays", "Ekranlara yay", "Ekranlara yay"),
        ["Subfolders"] = ("하위 폴더 포함", "Include subfolders", "Alt qovluqları daxil et", "Alt klasörleri dahil et"),
        ["AddFolder"] = ("폴더 추가", "Add folder", "Qovluq əlavə et", "Klasör ekle"),
        ["ReplaceFolder"] = ("폴더 변경", "Replace folder", "Qovluğu dəyiş", "Klasörü değiştir"),
        ["RemoveFolder"] = ("폴더 제거", "Remove folder", "Qovluğu çıxar", "Klasörü kaldır"),
        ["SelectedFolders"] = ("선택한 사진 폴더", "Selected photo folders", "Seçilmiş foto qovluqları", "Seçili fotoğraf klasörleri"),
        ["ShowDate"] = ("날짜와 요일 표시", "Show date and weekday", "Tarixi və həftənin gününü göstər", "Tarihi ve haftanın gününü göster"),
        ["ShowClock"] = ("시계 표시", "Show clock", "Saatı göstər", "Saati göster"),
        ["24Hour"] = ("24시간제", "24-hour time", "24 saatlıq format", "24 saat biçimi"),
        ["ShowSeconds"] = ("초 표시", "Show seconds", "Saniyələri göstər", "Saniyeleri göster"),
        ["DateFormat"] = ("날짜 표시 형식", "Date format", "Tarix formatı", "Tarih biçimi"),
        ["WidgetAppearance"] = ("위젯 모양과 위치", "Widget appearance and placement", "Vidcetin görünüşü və mövqeyi", "Bileşenin görünümü ve konumu"),
        ["WidgetTarget"] = ("설정할 항목", "Customize", "Fərdiləşdirilən element", "Özelleştirilecek öğe"),
        ["Date"] = ("날짜", "Date", "Tarix", "Tarih"),
        ["Clock"] = ("시계", "Clock", "Saat", "Saat"),
        ["MonitorPosition"] = ("위치를 조정할 모니터", "Monitor for placement", "Mövqeyi tənzimlənəcək monitor", "Konumu ayarlanacak ekran"),
        ["LockPosition"] = ("위치 잠금", "Lock position", "Mövqeyi kilidlə", "Konumu kilitle"),
        ["ResetPosition"] = ("선택한 모니터의 기본 위치로", "Reset position on selected monitor", "Seçilmiş monitorda standart mövqeyə qaytar", "Seçili ekranda varsayılan konuma dön"),
        ["Font"] = ("글꼴", "Font", "Şrift", "Yazı tipi"),
        ["FontSize"] = ("글자 크기 (10~64)", "Font size (10–64)", "Şrift ölçüsü (10–64)", "Yazı boyutu (10–64)"),
        ["WidgetScale"] = ("위젯 크기 (75~175%)", "Widget scale (75–175%)", "Vidcetin miqyası (75–175%)", "Bileşen ölçeği (%75–175)"),
        ["TextColor"] = ("글자 색상 (#RRGGBB)", "Text color (#RRGGBB)", "Mətn rəngi (#RRGGBB)", "Metin rengi (#RRGGBB)"),
        ["Background"] = ("배경 색상 (#RRGGBB)", "Background color (#RRGGBB)", "Fon rəngi (#RRGGBB)", "Arka plan rengi (#RRGGBB)"),
        ["Opacity"] = ("배경 불투명도 (0~100%)", "Background opacity (0–100%)", "Fonun qeyri-şəffaflığı (0–100%)", "Arka plan opaklığı (%0–100)"),
        ["ShowCalendar"] = ("월간 달력 표시", "Show monthly calendar", "Aylıq təqvimi göstər", "Aylık takvimi göster"),
        ["FirstDay"] = ("달력 시작 요일", "First day of the week", "Həftənin ilk günü", "Haftanın ilk günü"),
        ["PreviousMonth"] = ("이전 달", "Previous month", "Əvvəlki ay", "Önceki ay"),
        ["ThisMonth"] = ("이번 달", "This month", "Bu ay", "Bu ay"),
        ["NextMonth"] = ("다음 달", "Next month", "Növbəti ay", "Sonraki ay"),
        ["CalendarAppearance"] = ("달력 모양과 위치 설정", "Calendar appearance and placement", "Təqvimin görünüşü və mövqeyi", "Takvimin görünümü ve konumu"),
        ["TodayCell"] = ("오늘 {0}일", "Today, day {0}", "Bu gün ayın {0}-dir", "Bugün ayın {0}. günü"),
        ["DragWidget"] = ("마우스로 끌어 위젯 이동", "Drag to move the widget", "Vidceti köçürmək üçün sürükləyin", "Bileşeni taşımak için sürükleyin"),
        ["PrimaryDisplay"] = ("{0} (주 모니터)", "{0} (primary monitor)", "{0} (əsas monitor)", "{0} (birincil ekran)"),
        ["DefaultPosition"] = ("기본 위치", "Default position", "Standart mövqe", "Varsayılan konum"),
        ["SavedPosition"] = ("저장된 위치", "Saved position", "Saxlanmış mövqe", "Kayıtlı konum"),
        ["GroupMoves"] = ("날짜와 시계는 함께 이동합니다.", "Date and clock move together.", "Tarix və saat birlikdə köçürülür.", "Tarih ve saat birlikte taşınır."),
        ["CalendarMoves"] = ("달력은 별도로 이동합니다.", "The calendar moves independently.", "Təqvim ayrıca köçürülür.", "Takvim ayrı taşınır."),
        ["UnlockToMove"] = ("잠금 해제 후 바탕화면에서 끌 수 있습니다.", "Unlock the widget to drag it on the desktop.", "Vidceti iş masasında sürükləmək üçün kilidi açın.", "Masaüstünde sürüklemek için bileşenin kilidini açın."),
        ["DragToMove"] = ("바탕화면에서 끌어 옮기세요.", "Drag the widget on the desktop.", "Vidceti iş masasında sürükləyin.", "Bileşeni masaüstünde sürükleyin."),
        ["RunAtLogin"] = ("Windows 로그인 시 실행", "Run when I sign in to Windows", "Windows-a daxil olduqda işə sal", "Windows’ta oturum açınca çalıştır"),
        ["StartInTray"] = ("시작할 때 시스템 트레이에서 실행", "Start in the system tray", "Bildiriş sahəsində başlat", "Bildirim alanında başlat"),
        ["TrayCloseHint"] = ("설정 창을 닫으면 트레이에서 계속 실행됩니다. 완전히 종료하려면 트레이 메뉴에서 종료를 선택하세요.", "Closing Settings keeps WallpaperDesk in the system tray. Select Exit in the tray menu to quit.", "Ayarlar pəncərəsini bağladıqda WallpaperDesk bildiriş sahəsində işləməyə davam edir. Proqramı bağlamaq üçün bildiriş sahəsindəki menyudan Çıx seçin.", "Ayarlar penceresini kapattığınızda WallpaperDesk bildirim alanında çalışmaya devam eder. Uygulamayı kapatmak için bildirim alanındaki menüden Çıkış’ı seçin."),
        ["Language"] = ("언어", "Language", "Dil", "Dil"),
        ["Theme"] = ("테마", "Theme", "Mövzu", "Tema"),
        ["ThemeSystem"] = ("Windows 시스템 설정", "Use Windows setting", "Windows ayarına uyğun", "Windows ayarını kullan"),
        ["ThemeLight"] = ("밝게", "Light", "Açıq", "Açık"),
        ["ThemeDark"] = ("어둡게", "Dark", "Tünd", "Koyu"),
        ["Version"] = ("버전 {0}", "Version {0}", "Versiya {0}", "Sürüm {0}"),
        ["AboutDescription"] = ("사진을 이용하여 배경화면을 자동으로 변경하고 바탕화면에 날짜, 시계 및 월간 달력을 표시하는 무료 오픈소스 프로그램입니다.", "Free, open-source software that automatically rotates photo wallpapers and displays the date, clock, and monthly calendar on the desktop.", "Fotoşəkillərdən ibarət divar kağızlarını avtomatik dəyişən, iş masasında tarix, saat və aylıq təqvim göstərən pulsuz, açıq mənbəli proqramdır.", "Fotoğraflı duvar kâğıtlarını otomatik değiştiren ve masaüstünde tarih, saat ve aylık takvim gösteren ücretsiz, açık kaynaklı bir yazılımdır."),
        ["Developer"] = ("개발자: D. Kim", "Developer: D. Kim", "Tərtibatçı: D. Kim", "Geliştirici: D. Kim"),
        ["License"] = ("MIT License", "MIT License", "MIT lisenziyası", "MIT Lisansı"),
        ["ThirdPartyNotices"] = ("제3자 고지", "Third-party notices", "Üçüncü tərəf bildirişləri", "Üçüncü taraf bildirimleri"),
        ["Close"] = ("닫기", "Close", "Bağla", "Kapat"),
        ["OpenSettings"] = ("설정 열기", "Open settings", "Ayarları aç", "Ayarları aç"),
        ["TrayNext"] = ("다음 배경화면", "Next wallpaper", "Növbəti divar kağızı", "Sonraki duvar kâğıdı"),
        ["TrayPrevious"] = ("이전 배경화면", "Previous wallpaper", "Əvvəlki divar kağızı", "Önceki duvar kâğıdı"),
        ["HideWidgets"] = ("위젯 숨기기", "Hide widgets", "Vidcetləri gizlət", "Bileşenleri gizle"),
        ["ShowWidgets"] = ("위젯 표시", "Show widgets", "Vidcetləri göstər", "Bileşenleri göster"),
        ["Exit"] = ("종료", "Exit", "Çıx", "Çıkış"),
        ["Recovered"] = ("설정 파일을 읽을 수 없어 백업 또는 기본 설정을 불러왔습니다.", "The settings file could not be read. A backup or the defaults were loaded.", "Ayarlar faylı oxunmadı. Ehtiyat nüsxə və ya standart ayarlar yükləndi.", "Ayar dosyası okunamadı. Yedek veya varsayılan ayarlar yüklendi."),
        ["ReadSettingsError"] = ("설정 파일을 열 수 없습니다.\n{0}", "Could not open the settings file.\n{0}", "Ayarlar faylını açmaq mümkün olmadı.\n{0}", "Ayar dosyası açılamadı.\n{0}"),
        ["SaveSettingsError"] = ("설정을 저장할 수 없습니다. {0}", "Could not save settings. {0}", "Ayarları saxlamaq mümkün olmadı. {0}", "Ayarlar kaydedilemedi. {0}"),
        ["StartupError"] = ("Windows 로그인 자동 실행을 변경하지 못했습니다. {0}", "Could not change Windows sign-in startup. {0}", "Windows-a girişdə avtomatik başlatma ayarı dəyişdirilə bilmədi. {0}", "Windows’ta oturum açıldığında otomatik başlatma ayarı değiştirilemedi. {0}"),
        ["StartupRestoreError"] = ("로그인 자동 실행 설정을 복원하지 못했습니다. {0}", "Could not restore the Windows sign-in startup setting. {0}", "Windows-a girişdə avtomatik başlatma ayarı bərpa edilə bilmədi. {0}", "Windows’ta oturum açıldığında otomatik başlatma ayarı geri yüklenemedi. {0}"),
        ["RecentPhoto"] = ("최근 적용한 사진  ·  {0}", "Last applied photo  ·  {0}", "Son tətbiq edilmiş foto  ·  {0}", "Son uygulanan fotoğraf  ·  {0}"),
        ["NoRecentPhoto"] = ("아직 적용한 사진이 없습니다.", "No photo has been applied yet.", "Hələ heç bir foto tətbiq edilməyib.", "Henüz fotoğraf uygulanmadı."),
        ["PhotoReadError"] = ("사진을 읽을 수 없습니다. {0} · {1}", "Could not read the photo. {0} · {1}", "Fotonu oxumaq mümkün olmadı. {0} · {1}", "Fotoğraf okunamadı. {0} · {1}"),
        ["WallpaperError"] = ("Windows에서 배경화면을 적용하지 못했습니다. {0}", "Windows could not apply the wallpaper. {0}", "Windows divar kağızını tətbiq edə bilmədi. {0}", "Windows duvar kâğıdını uygulayamadı. {0}"),
        ["SkippedFolders"] = ("사용할 수 없는 사진 폴더 {0}개를 건너뛰었습니다.", "Skipped {0} unavailable photo folder(s).", "Əlçatan olmayan {0} foto qovluğu ötürüldü.", "Erişilemeyen {0} fotoğraf klasörü atlandı."),
        ["NoPrevious"] = ("사용 가능한 이전 사진이 없습니다.", "No previous photo is available.", "Göstərilə biləcək əvvəlki foto yoxdur.", "Gösterilebilecek önceki fotoğraf yok."),
        ["UnavailableFolders"] = ("사용할 수 없는 사진 폴더가 {0}개 있습니다.", "{0} photo folder(s) are unavailable.", "{0} foto qovluğu əlçatan deyil.", "{0} fotoğraf klasörüne erişilemiyor."),
        ["EmptyFolders"] = ("선택한 폴더에 지원하는 사진이 없습니다.", "The selected folders contain no supported photos.", "Seçilmiş qovluqlarda dəstəklənən foto yoxdur.", "Seçili klasörlerde desteklenen fotoğraf yok."),
        ["NoOtherPhoto"] = ("표시할 다른 사진이 없습니다.", "No other photo is available.", "Göstərmək üçün başqa foto yoxdur.", "Gösterilecek başka fotoğraf yok."),
        ["MovedPhoto"] = ("최근 사진이 이동되었거나 삭제되었습니다.", "The last photo was moved or deleted.", "Son foto köçürülüb və ya silinib.", "Son fotoğraf taşınmış veya silinmiş."),
        ["OpenLocationError"] = ("파일 위치를 열 수 없습니다. {0}", "Could not open the file location. {0}", "Faylın yerini açmaq mümkün olmadı. {0}", "Dosya konumu açılamadı. {0}"),
        ["InvalidInterval"] = ("변경 간격에 1~{0} 사이의 정수를 입력하세요.", "Enter a whole number from 1 to {0} for the rotation interval.", "Dəyişmə intervalı üçün 1 ilə {0} arasında tam ədəd daxil edin.", "Değişim aralığı için 1 ile {0} arasında bir tam sayı girin."),
        ["PositionError"] = ("Windows에서 표시 방식을 적용하지 못했습니다. {0}", "Windows could not apply the wallpaper fit. {0}", "Windows divar kağızının yerləşdirmə üsulunu tətbiq edə bilmədi. {0}", "Windows duvar kâğıdının yerleştirme biçimini uygulayamadı. {0}"),
        ["PickFolder"] = ("사진 폴더 선택", "Select photo folders", "Foto qovluqlarını seçin", "Fotoğraf klasörlerini seçin"),
        ["ChooseReplace"] = ("변경할 폴더를 선택하세요.", "Select a folder to replace.", "Dəyişdiriləcək qovluğu seçin.", "Değiştirilecek klasörü seçin."),
        ["ChooseRemove"] = ("제거할 폴더를 선택하세요.", "Select a folder to remove.", "Çıxarılacaq qovluğu seçin.", "Kaldırılacak klasörü seçin."),
        ["InvalidWidgetValue"] = ("입력값을 확인하세요. 숫자는 표시된 범위, 색상은 #RRGGBB 형식입니다.", "Enter a number in the displayed range or a color in #RRGGBB format.", "Göstərilən aralıqda ədəd və ya #RRGGBB formatında rəng daxil edin.", "Gösterilen aralıkta bir sayı veya #RRGGBB biçiminde bir renk girin."),
        ["TrayUnavailable"] = ("시스템 트레이 아이콘을 표시할 수 없습니다. {0}", "Could not show the system tray icon. {0}", "Bildiriş sahəsində nişanı göstərmək mümkün olmadı. {0}", "Bildirim alanı simgesi gösterilemedi. {0}"),
    };

    internal AppLanguage Language => language;
    internal CultureInfo Culture { get; } = CultureInfo.GetCultureInfo(language switch
    {
        AppLanguage.English => "en-US",
        AppLanguage.Azerbaijani => "az-Latn-AZ",
        AppLanguage.Turkish => "tr-TR",
        _ => "ko-KR"
    });

    internal string this[string key] => language switch
    {
        AppLanguage.English => Strings[key].English,
        AppLanguage.Azerbaijani => Strings[key].Azerbaijani,
        AppLanguage.Turkish => Strings[key].Turkish,
        _ => Strings[key].Korean
    };

    internal string Format(string key, params object[] values) => string.Format(Culture, this[key], values);

    internal void LoadResources(ResourceDictionary resources)
    {
        foreach (var key in Strings.Keys)
            resources["Ui." + key] = this[key];
    }
}
