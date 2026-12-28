# WallpaperDesk v1.1.2 User Guide

[한국어](README.md) · **English** · [Azərbaycan dili](README.az-Latn-AZ.md) · [Türkçe](README.tr-TR.md)

WallpaperDesk rotates your local photos as desktop wallpapers and displays the date, clock, and monthly calendar on Windows 11 x64. Both editions include .NET 10 and run offline. Checking for updates requires an internet connection.

## Download and install

- **Installed edition.** Run `WallpaperDesk-Setup-v1.1.2-x64.exe`. **Install for me only** uses `%LOCALAPPDATA%\Programs\WallpaperDesk` by default. **Install for all users** requires administrator permission and defaults to `%ProgramFiles%\WallpaperDesk`. Choose a different folder during a new installation if needed. Setup adds an entry to the Start menu. The desktop shortcut and Windows sign-in startup are optional.
- **Portable edition.** Open `WallpaperDesk-Portable-v1.1.2-x64.exe` directly. Exit the app from the system tray before moving or replacing the file. If you move it, reconfigure sign-in startup in **General** if you use that option.

[Download WallpaperDesk v1.1.2](https://github.com/dk64839701/WallpaperDesk/releases/tag/v1.1.2)

The executables are unsigned, so Windows SmartScreen may display a publisher warning. Use the files from the official release page.

## Set up wallpaper rotation

1. Open **Photo folders** and add one or more folders. Select **Include subfolders** if needed.
2. Under **Wallpaper**, set the rotation interval, order, and fit. The default interval is five minutes. You can choose random or sequential rotation.
3. In **Home**, change the wallpaper immediately, go back to the previous photo, pause or resume rotation, or open the photo’s file location.

WallpaperDesk supports JPG, JPEG, PNG, BMP, and WebP. If WebP photos cannot be opened, check whether the Windows WebP Image Extension is installed.

## Set up desktop widgets

In v1.2.0, open **Calendar → Choose year and month** or click the year or month on the unlocked calendar widget. The arrows move one month back or forward. Use **Date and clock → Manage alarms** or click the bell on the unlocked clock widget. The bell turns amber when an alarm is enabled or snoozed. Alarms also work while WallpaperDesk runs in the tray. The alert offers **Stop** and **Snooze 5 minutes**.

The date, clock, and calendar start turned off. WallpaperDesk restores visibility, appearance, lock state, and each monitor’s positions when it restarts.

- In **Date and clock**, turn on the date and clock separately. When both are enabled, the time appears above the date and weekday. Choose a date format, 12- or 24-hour time, and whether to display seconds.
- In **Calendar**, enable the monthly calendar and choose the first day of the week. Today is highlighted. Use the previous and next month controls or select **This month** to return.
- Customize the font, text size, text color, widget scale, background, and opacity. Enter colors as `#RRGGBB`. The date and clock share one background, position, scale, and lock. The calendar moves separately.
- Clear **Lock position** and drag the widget on the monitor you want to adjust. Positions are saved separately for each monitor. To restore a position, select the monitor and choose **Reset position on selected monitor**. A locked widget lets mouse clicks pass through to the desktop.

## Language, theme, and the system tray

In **General**, select 한국어, English, Azərbaycan dili, or Türkçe. The app and widgets update immediately and your choice is saved. Choose the installer language separately when you start Setup. You can also choose a light, dark, or Windows-matched theme, enable Windows sign-in startup, and start in the system tray.

Closing Settings leaves the app running in the tray. Use the tray menu to reopen Settings, change the wallpaper, pause or resume rotation, or show or hide the widgets. Select **Exit** to close the app completely.

## Check for updates, upgrade, or uninstall

Open **About → User manuals** to view or save the PDFs in all four languages. [English PDF user guide](https://github.com/dk64839701/WallpaperDesk/blob/main/docs/manuals/WallpaperDesk_Manual_EN_Illustrated.pdf)

- In **General**, choose **Check now**, or turn on **Check for updates automatically**. Automatic checks are off by default. When enabled, the app checks about 30 seconds after starting and then once a day while it runs. If an update is found, the tray notification and Settings button open the GitHub download page. Download and run the file yourself.
- To upgrade the installed edition from v1.1.1, exit the app from the tray and run the v1.1.2 installer using the same installation scope and folder. If you want to change the scope or folder, uninstall the existing copy first. To upgrade the portable edition, exit the app and replace the old EXE.
- To uninstall the installed edition, go to **Windows Settings → Apps → Installed apps → WallpaperDesk → Uninstall**. For the portable edition, exit the app before deleting its EXE.

Both editions share the same settings for your Windows account at `%LOCALAPPDATA%\WallpaperDesk\settings.json`. Upgrading or uninstalling preserves these settings.

WallpaperDesk is free and open source under the MIT License. Developer and publisher D. Kim. Copyright © 2026 D. Kim.
