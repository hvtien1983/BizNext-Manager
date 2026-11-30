# BizNext Manager — Project Summary

> **Kiểm kê mã nguồn ngày 2026-11-30.** Đây là mô tả implementation đang có
> trong repo, không phải thiết kế đích. Các mục “planned/deferred” được tách
> khỏi phần đã triển khai. Bỏ qua `bin/`, `obj/` và file build sinh tự động.
> HEAD hiện tại: `8b79253`. Build Release 0 warning/0 error; test 63/63; OS smoke pass.
>
> **Trạng thái hiện tại:** Notes/Weather đã có view thật; Dashboard có widget
> host/lưới 12 cột; widget manager 4 cột; 4 skin Fluent/Modern/Compact/Glass;
> HighContrast theme; plugin loader + Generic Host; `ModuleViewHost` nằm ở Shell.
> Đã có widget built-in (Clock, Greeting, Shortcuts) và module widget (Notes).
> Chưa có account, cloud sync, Store, installer hay package `.bizpkg` hoàn chỉnh.
>
> **Tiếp theo:** P0 — rà repo công khai, đồng bộ tài liệu, CI, xóa theme chết; P1 — IAppPaths nối vào Shell; QuickScan ghi đè được thư mục dữ liệu; test đặc tả file PDF; logging; P2 — IModuleStorage; Notes MVP + widget; thử publish; thăng cấp service file; Contracts trung tính; P3 — sidebar tối thiểu; spike package loader; chốt tên key Fluent.*; Chặng B (tài khoản, quyền lợi, server) sau khi phát hành bản Free.
>
> **NGUYÊN TẮC QUAN TRỌNG — tách UI/design khỏi phần mềm.** Module/widget không
> được phụ thuộc WPF/DesignSystem/Shell; third-party chỉ cần drop-in assembly +
> manifest. Module lo behavior/contract, widget lo `IWidget` + manifest, Shell/
> DesignSystem lo composition/theme/skin/visual. Không hardcode token/style trong
> module/widget. Đây là mục tiêu refactor xuyên suốt, không phải trạng thái đã
> hoàn tất.

## 1. Tổng quan

BizNext Manager là ứng dụng Windows WPF, các project giao diện nhắm
`net10.0-windows`; `ScanCore` nhắm `net10.0`. `BizNext.Shell` là executable
host Dashboard và các module. QuickScan là module có nghiệp vụ thực tế;
Notes và Weather/Calendar đã có view thật. Đã có widget host/dashboard, plugin
loader, Generic Host, HighContrast theme và 4 skin. Chưa có account, cloud sync,
Store, installer hay package `.bizpkg` hoàn chỉnh.

Kiến trúc hiện tại là modular host với composition root dùng
`Microsoft.Extensions.DependencyInjection` và Generic Host. Contracts và
Infrastructure không còn WPF; `ModuleViewHost` nằm ở Shell. QuickScan vẫn là
module WPF nhưng không reference DesignSystem/Shell; dùng `DynamicResource` cho
resource host. Lộ trình phương án B, quyết định và phần việc chưa được duyệt nằm
trong [PROJECT_TAICAUTRUC.md](./PROJECT_TAICAUTRUC.md).

## 2. Cây project và file nguồn

### Root và tài liệu

```text
BizNext-Manager.sln
README.md
PROJECT_CONTEXT.md
PROJECT_SUMMARY.md
PROJECT_TAICAUTRUC.md
docs/
├── architecture.md
├── baseline.md
└── smoke-test.md
```

### `src/`

```text
src/
├── BizNext.Contracts/
│   ├── IBizNextModule.cs
│   ├── IBizNextModuleLifecycle.cs
│   ├── Widgets/
│   │   ├── DashboardLayout.cs
│   │   ├── IWidget.cs
│   │   ├── IWidgetProvider.cs
│   │   ├── WidgetDescriptor.cs
│   │   ├── WidgetInstance.cs
│   │   └── WidgetParam.cs
│   └── Models/
│       ├── BizNextModuleMetadata.cs
│       └── ThemePreference.cs
├── BizNext.DesignSystem/
│   ├── Components/SvgIcon.cs
│   ├── Converters/
│   │   ├── ComboBoxSelectedItemTextConverter.cs
│   │   ├── EnumToStringConverter.cs
│   │   └── MaterialIconKindConverter.cs
│   ├── Utils/
│   │   ├── MaterialIconKindMapper.cs
│   │   ├── SkinManager.cs
│   │   └── ThemeManager.cs
│   └── Themes/
│       ├── App.xaml
│       ├── DesignTokens.xaml
│       ├── LightTheme.xaml
│       ├── DarkTheme.xaml
│       ├── HighContrastTheme.xaml
│       ├── Skins/
│       │   ├── Fluent.xaml
│       │   ├── Modern.xaml
│       │   ├── Compact.xaml
│       │   └── Glass.xaml
│       └── Shared/
│           ├── ButtonStyles.xaml
│           ├── ButtonVariantStyles.xaml
│           ├── CardStyles.xaml
│           ├── CheckBoxRadioStyles.xaml
│           ├── DataGridStyles.xaml
│           ├── DialogStyles.xaml
│           ├── InputStyles.xaml
│           ├── NavigationMenuStyles.xaml
│           ├── PasswordBoxStyles.xaml
│           ├── SelectionStyles.xaml
│           ├── StatusIndicatorStyles.xaml
│           ├── TabControlStyles.xaml
│           ├── ToggleSwitchStyles.xaml
│           ├── TooltipProgressStyles.xaml
│           └── VisibilityStyles.xaml
├── BizNext.Infrastructure/
│   ├── Modules/ModuleCatalog.cs
│   ├── Modules/ModuleNavigationService.cs
│   ├── Settings/ShellSettings.cs
│   ├── Settings/ShellSettingsStore.cs
│   └── Storage/JsonFileStorage.cs
├── BizNext.Modules.Notes/
│   └── NotesModule.cs
├── BizNext.Modules.QuickScan/
│   ├── AppSettingsWindow.xaml(.cs)
│   ├── CreatePdfFolderWindow.xaml(.cs)
│   ├── PdfViewerWindow.xaml(.cs)
│   ├── QuickScanModule.cs
│   ├── QuickScanView.xaml(.cs)
│   ├── RenamePdfWindow.xaml(.cs)
│   ├── ScannerProfileWindow.xaml(.cs)
│   ├── AssemblyInfo.cs
│   ├── Commands/
│   │   ├── AsyncRelayCommand.cs
│   │   ├── RelayCommand.cs
│   │   └── RelayCommandOfT.cs
│   ├── Models/
│   │   ├── ApplicationSettings.cs
│   │   ├── PdfLibraryEntry.cs
│   │   ├── PdfLibraryFolder.cs
│   │   └── PdfLibraryLoadResult.cs
│   ├── Services/
│   │   ├── JsonApplicationSettingsStore.cs
│   │   ├── PdfLibraryBrowserService.cs
│   │   └── ScannedPdfExportService.cs
│   ├── ViewModels/
│   │   ├── ScannerOption.cs
│   │   ├── ScannerSettingsViewModel.cs
│   │   ├── ScanPageViewModel.cs
│   │   └── StatusMessageType.cs
│   ├── Assets/
│   │   ├── app-icon.ico
│   │   ├── icon.ico
│   │   ├── cartoon-file-scan.svg
│   │   ├── files.svg
│   │   ├── geometric-reading-scan.svg
│   │   ├── geometric-settings.svg
│   │   ├── image-up.svg
│   │   └── sequential-scan.svg
│   └── storage/library.json
├── BizNext.Modules.WeatherCalendar/
│   └── WeatherCalendarModule.cs
├── BizNext.Shell/
│   ├── App.xaml(.cs)
│   ├── MainWindow.xaml(.cs)
│   ├── DashboardSettingsWindow.xaml(.cs)
│   ├── ModuleSettingsWindow.xaml(.cs)
│   ├── ModuleViewHost.cs
│   ├── ShellComposition.cs
│   └── Themes/
│       ├── ControlStyles.xaml
│       └── ShellSpecific.xaml
├── BizNext.Widgets/
│   ├── BuiltInWidgets.cs
│   ├── DashboardLayoutService.cs
│   ├── DashboardLayoutStore.cs
│   ├── DashboardView.xaml(.cs)
│   ├── GreetingWidget.cs
│   ├── ModuleShortcutsWidget.cs
│   ├── WidgetHost.cs
│   ├── WidgetInstanceSettingsWindow.xaml(.cs)
│   ├── WidgetManagerWindow.xaml(.cs)
│   ├── WidgetManifestReader.cs
│   ├── WidgetRegistry.cs
│   ├── WidgetTile.cs
│   └── Widgets/
│       ├── Clock/widget.xml
│       ├── Greeting/widget.xml
│       └── Shortcuts/widget.xml
├── ScanCore/
│   ├── Models/DocumentItem.cs
│   └── Services/
│       ├── JsonLibraryService.cs
│       └── PdfService.cs
└── ScanDevice/
    ├── Models/
    │   ├── ScannerConfig.cs
    │   ├── ScannerDevice.cs
    │   └── ScannerProfile.cs
    └── Services/
        ├── FakeScannerService.cs
        ├── IScannerConfigStore.cs
        ├── IScannerService.cs
        ├── JsonScannerConfigStore.cs
        └── WiaScannerService.cs
```

### `tests/`

```text
tests/
├── BizNext.Tests/
│   ├── ArchitectureTests.cs
│   ├── Infrastructure/JsonFileStorageTests.cs
│   ├── Integration/WpfCompositionTests.cs
│   ├── Modules/PluginDropInTests.cs
│   ├── Modules/QuickScanTests.cs
│   ├── Shell/ModuleNavigationTests.cs
│   ├── TestSupport/
│   │   ├── TemporaryDirectory.cs
│   │   └── TestModule.cs
│   └── xunit.runner.json
├── BizNext.PluginSample/
│   ├── SampleModule.cs
│   └── BizNext.PluginSample.csproj
└── BizNext.TestHost/
    ├── App.xaml(.cs)
    ├── MainWindow.xaml(.cs)
    ├── ComponentCatalog.cs
    └── AssemblyInfo.cs
```

Tại thời điểm kiểm kê, dưới `src/` và `tests/` có 13 project `.csproj`, gồm
`BizNext.Widgets`, `BizNext.PluginSample` và các file widget contract/params/thumb.
Đây là thống kê cấu trúc, không bao gồm output build và không phải API cố định.

Danh sách project: `src/BizNext.Contracts`, `src/BizNext.DesignSystem`,
`src/BizNext.Infrastructure`, `src/BizNext.Modules.Notes`,
`src/BizNext.Modules.QuickScan`, `src/BizNext.Modules.WeatherCalendar`,
`src/BizNext.Shell`, `src/BizNext.Widgets`, `src/ScanCore`, `src/ScanDevice`,
`tests/BizNext.PluginSample`, `tests/BizNext.TestHost`, `tests/BizNext.Tests`.

## 3. Project references, framework và packages

| Project | Target | Vai trò / dependency đáng chú ý |
|---|---|---|
| `BizNext.Contracts` | `net10.0-windows` | Module/widget contract, metadata, `IAppPaths`; không `UseWPF` |
| `BizNext.DesignSystem` | `net10.0-windows` | Resource dictionaries, style, component WPF; `Material.Icons.WPF` 3.0.2; 4 skin + HighContrast |
| `BizNext.Infrastructure` | `net10.0-windows` | Tham chiếu Contracts; catalog, navigation, settings, JSON storage, plugin loader; không WPF |
| `BizNext.Modules.QuickScan` | `net10.0-windows` | Tham chiếu Contracts, Infrastructure, ScanCore, ScanDevice; `PDFtoImage` 5.4.0, `Material.Icons.WPF` 3.0.2; dùng `IAppPaths`; không còn DesignSystem |
| `BizNext.Modules.Notes` | `net10.0-windows` | Tham chiếu Contracts; không còn DesignSystem |
| `BizNext.Modules.WeatherCalendar` | `net10.0-windows` | Tham chiếu Contracts; không còn DesignSystem |
| `BizNext.Shell` | `net10.0-windows`, WinExe | Composition root Generic Host; `ModuleViewHost`, navigation, theme/skin; tham chiếu UI/modules/Infrastructure |
| `ScanCore` | `net10.0` | PDF và metadata tài liệu |
| `ScanDevice` | `net10.0-windows` | Thiết bị WIA/fake; tham chiếu ScanCore |
| `BizNext.Tests` | `net10.0-windows` | xUnit 2.9.3, VSTest SDK 17.14.1, xUnit VS runner 3.1.4; WPF test serial |
| `BizNext.PluginSample` | `net10.0-windows` | Plugin mẫu chỉ reference Contracts; dùng cho drop-in test |
| `BizNext.TestHost` | `net10.0-windows`, WinExe | Ứng dụng preview độc lập cho một số view/resources |

`BizNext.Shell` đóng vai trò composition root Generic Host, đăng ký module tĩnh
và nạp plugin từ `Plugins/modules.json`. Không có Store/installer hay package
`.bizpkg` hoàn chỉnh.

## 4. Module contract, catalog, điều hướng và DI

### Contracts

- [`IBizNextModule`](./src/BizNext.Contracts/IBizNextModule.cs): `Metadata` và
  `object CreateView()`; contract không phụ thuộc WPF.
- [`BizNextModuleMetadata`](./src/BizNext.Contracts/Models/BizNextModuleMetadata.cs):
  record gồm `Id`, `Name`, `Description`, `Category`.
- [`ThemePreference`](./src/BizNext.Contracts/Models/ThemePreference.cs):
  `Light`, `Dark`, `HighContrast`, `System`.

### Infrastructure

- [`ModuleCatalog`](./src/BizNext.Infrastructure/Modules/ModuleCatalog.cs)
  nhận `IEnumerable<IBizNextModule>` trong constructor, xác thực module,
  từ chối ID rỗng/trùng (không phân biệt hoa thường); `Modules` trả danh sách
  **đã sort theo `Metadata.Order`** (ổn định, giữ thứ tự đăng ký khi bằng nhau).
  API: `Modules`, `TryGetModule(string, out ...)`,
  `GetRequiredModule(string)`. Không có `Register`.
- [`ModuleNavigationService`](./src/BizNext.Infrastructure/Modules/ModuleNavigationService.cs)
  có `SelectedModuleId`, event `SelectedModuleChanged` và
  `SelectModule(string?)`. ID không hợp lệ bị từ chối; event chỉ phát khi
  lựa chọn thay đổi.
- [`ModuleViewHost`](./src/BizNext.Shell/ModuleViewHost.cs)
  (IDisposable, WPF ở Shell): `TryGetView(id, out view, out error)` tạo + cache
  view theo ID; `CreateView()` trả `object` và host cast sang `FrameworkElement`;
  lỗi khi tạo view trả `false` + `error` (không cache, không ném); gọi
  `IBizNextModuleLifecycle.Activate/Deactivate/Dispose` khi module hỗ trợ;
  `DeactivateCurrent`; `Dispose` dọn view + lifecycle.
- [`ShellComposition`](./src/BizNext.Shell/ShellComposition.cs) đăng ký
  `ShellSettingsStore`, `ShellSettings`, QuickScan/Notes/Weather modules,
  catalog, navigation, `ModuleViewHost` và `MainWindow` singleton; bật
  `ValidateOnBuild` và `ValidateScopes`.
- [`App`](./src/BizNext.Shell/App.xaml.cs) đọc settings khi startup, chọn
  scanner thật/giả theo `QUICKSCAN_USE_FAKE_SCANNER=1`, áp dụng theme, tạo
  ServiceProvider và hiển thị MainWindow; Dispose provider khi thoát.
- [`MainWindow`](./src/BizNext.Shell/MainWindow.xaml.cs) điều hướng đến module,
  khôi phục module cuối, **sidebar/Dashboard sinh từ catalog** (data-driven),
  dùng `ModuleViewHost` để tạo/cache view; lỗi hiển thị thẻ lỗi + nút Thử lại;
  chỉ lưu `LastSelectedModuleId` khi tạo view thành công.
- Các method chính ở Shell: `App.OnStartup`, `App.OnExit`, `App.ApplyTheme`,
  `App.IsSystemUsingDarkTheme`; `MainWindow.MainWindow_Loaded`,
  `OpenDashboardSettings_Click`, `NavigationButton_Click`,
  `SidebarModuleList_SelectionChanged`, `ModuleCard_Click`, `SaveSettingsAsync`,
  `NavigateToModule`, `ShowModule`, `ShowDashboard`, `ShowModuleError`,
  `SetNavigationSelection`, `ShowSettingsSaveError`.

State fields chính của Shell: `App._services`; `MainWindow._moduleCatalog`,
`_navigation`, `_viewHost`, `_settingsStore`, `_settings`, `_settingsLoadError`,
`_suppressSelection`, `_lastNavigationSucceeded`. MainWindow subscribe
`SelectedModuleChanged`; view cache + lifecycle do `ModuleViewHost` quản lý.

Đã có Generic Host, `IAppPaths`, module manifest/plugin loader và widget manifest.
`IBizNextModuleLifecycle` là lifecycle tùy chọn, không ép module cũ. `ModuleViewHost`
nằm ở Shell; Contracts/Infrastructure không còn WPF.

## 5. Settings và lưu trữ dữ liệu

### API và định dạng

- [`JsonFileStorage`](./src/BizNext.Infrastructure/Storage/JsonFileStorage.cs)
  cung cấp `ReadAsync<T>(path, defaultValue, options, cancellationToken)` và
  `WriteAtomicallyAsync<T>(path, value, options, cancellationToken)`. File
  không tồn tại trả default; JSON rỗng/null bị báo `InvalidDataException`;
  ghi dùng file tạm cùng thư mục rồi thay thế file đích, và dọn file tạm.
- [`ShellSettings`](./src/BizNext.Infrastructure/Settings/ShellSettings.cs):
  `LastSelectedModuleId`, `Theme`, `Skin`.
- [`ShellSettingsStore`](./src/BizNext.Infrastructure/Settings/ShellSettingsStore.cs):
  `LoadAsync`, `SaveAsync`, dùng `JsonFileStorage`.
- [`ApplicationSettings`](./src/BizNext.Modules.QuickScan/Models/ApplicationSettings.cs):
  `DefaultPdfDirectory`, `DefaultScannerDeviceId`,
  `AppendTimestampToPdfName`, `Theme?` cũ được đọc để migrate một lần và
  không được ghi trở lại.
- [`JsonApplicationSettingsStore`](./src/BizNext.Modules.QuickScan/Services/JsonApplicationSettingsStore.cs):
  `LoadAsync`, `SaveAsync`; dùng chung atomic JSON storage và chuyển JSON sai
  thành lỗi dữ liệu rõ ràng.
- [`ScannerConfig`](./src/ScanDevice/Models/ScannerConfig.cs):
  `Version`, `LastUsedDeviceId`, `Profiles`.
  [`ScannerProfile`](./src/ScanDevice/Models/ScannerProfile.cs):
  `DeviceId`, `Alias`, `ColorMode`, `ResolutionDpi`, `Source`.
  `IScannerConfigStore` có `LoadAsync`, `SaveAsync`; JSON store xác thực
  version/profile và ghi qua file tạm.

### Runtime data locations

- Shell: `%LocalAppData%\BizNext-Manager\shell-settings.json`.
- QuickScan app settings: `%LocalAppData%\QuickScanManager\app-settings.json`;
  fake scanner dùng `app-settings.fake.json`.
- Scanner profiles: `%LocalAppData%\QuickScanManager\scanner-config.json`;
  QuickScan fake mode dùng `scanner-config.fake.json`.
- Scan images tạm: `%LocalAppData%\QuickScanManager\scans`.
- Metadata thư viện: `%LocalAppData%\QuickScanManager\storage\library.json`.
- PDF mặc định trong thư viện: `%LocalAppData%\QuickScanManager\storage\pdfs`;
  người dùng có thể chọn thư mục PDF khác trong QuickScan settings.

File `src/BizNext.Modules.QuickScan/storage/library.json` có trong source tree;
runtime service đang tạo `library.json` dưới LocalAppData như trên. Không coi
file source đó là thư viện dữ liệu người dùng runtime.

Shell hiện có migration một lần: nếu Shell chưa có theme, đọc lựa chọn theme
cũ từ QuickScan settings và lưu vào Shell settings. Không có migration dữ liệu
PDF, scanner profile hay thư viện.

## 6. QuickScan: models, services và luồng nghiệp vụ

### Models và command helpers

- [`DocumentItem`](./src/ScanCore/Models/DocumentItem.cs): `Id`, `Name`,
  `FilePath`, `Category`, `PageCount`, `Tags`, `CreatedAtUtc`.
- [`PdfLibraryEntry`](./src/BizNext.Modules.QuickScan/Models/PdfLibraryEntry.cs):
  biểu diễn file/folder/parent row; gồm `Name`, `IsFolder`,
  `IsParentNavigation`, `FullPath`, `PageCount`, `SizeBytes`, `ScannedAt`,
  `SizeDisplay`, `ScannedAtDisplay`, `ErrorMessage`.
- [`PdfLibraryFolder`](./src/BizNext.Modules.QuickScan/Models/PdfLibraryFolder.cs):
  `Name`, `FullPath`, `IsDefault`.
- [`PdfLibraryLoadResult`](./src/BizNext.Modules.QuickScan/Models/PdfLibraryLoadResult.cs):
  `Entries`, `MetadataWarning`.
- [`ScannerDevice`](./src/ScanDevice/Models/ScannerDevice.cs): `Id`, `Name`.
- [`ScannerOption`](./src/BizNext.Modules.QuickScan/ViewModels/ScannerOption.cs):
  ID/label/alias và `IsAddNew`.
- [`ScanPageViewModel`](./src/BizNext.Modules.QuickScan/ViewModels/ScanPageViewModel.cs):
  `Name`, `FilePath`, bitmap `Preview`.
- [`StatusMessageType`](./src/BizNext.Modules.QuickScan/ViewModels/StatusMessageType.cs):
  `Success`, `Warning`, `Error`.
- [`RelayCommand`](./src/BizNext.Modules.QuickScan/Commands/RelayCommand.cs),
  `RelayCommand<T>` và `AsyncRelayCommand`: ICommand helpers có predicate,
  `CanExecuteChanged`; async command quản lý trạng thái thực thi.

### Services

- [`IScannerService`](./src/ScanDevice/Services/IScannerService.cs):
  `GetAvailableScannersAsync`, `ScanToImageAsync`,
  `SupportsAutomaticDocumentFeederAsync`, `ScanBatchToImagesAsync`.
- [`WiaScannerService`](./src/ScanDevice/Services/WiaScannerService.cs):
  scanner Windows WIA qua COM; thao tác WIA chạy trên STA, hỗ trợ liệt kê
  thiết bị, quét đơn/ADF, và giải phóng COM resources.
- [`FakeScannerService`](./src/ScanDevice/Services/FakeScannerService.cs):
  hai scanner giả, sinh BMP mẫu, mô phỏng ADF ba trang; dùng cho phát triển/
  kiểm thử, không phải bộ cô lập hoàn chỉnh cho dữ liệu QuickScan.
- [`JsonScannerConfigStore`](./src/ScanDevice/Services/JsonScannerConfigStore.cs):
  load/save cấu hình, kiểm tra version 1 và profile, atomic replacement.
- [`PdfService`](./src/ScanCore/Services/PdfService.cs):
  `StoreAsync` kiểm tra chữ ký `%PDF-`, sao chép vào storage với GUID filename,
  trả `DocumentItem`.
- [`JsonLibraryService`](./src/ScanCore/Services/JsonLibraryService.cs):
  `LoadAsync`, `SaveAsync` cho metadata `DocumentItem`; save qua file tạm.
- [`PdfLibraryBrowserService`](./src/BizNext.Modules.QuickScan/Services/PdfLibraryBrowserService.cs):
  `GetFoldersAsync` và `LoadFolderAsync`; duyệt thư mục, ghép PDF thật với
  metadata, đọc page count từ PDF khi metadata thiếu, trả warning thay vì ẩn
  PDF khi metadata lỗi.
- [`ScannedPdfExportService`](./src/BizNext.Modules.QuickScan/Services/ScannedPdfExportService.cs):
  `CreateAsync` ghép bitmap thành PDF; hỗ trợ khổ giấy định trước hoặc kích
  thước theo ảnh, ghi file tạm rồi chuyển sang đích.

### `ScannerSettingsViewModel`

[`ScannerSettingsViewModel`](./src/BizNext.Modules.QuickScan/ViewModels/ScannerSettingsViewModel.cs)
là state owner cho thiết bị, cấu hình scan, trang ảnh, export và profile.
Public state/commands gồm:

- Collections: `Scanners`, `ConfiguredScanners`, `ScanPages`, `PdfLocations`,
  `PaperSizes`.
- Trạng thái dẫn xuất: `PdfStorageDirectory`, `AvailableScannerCount`,
  `ScanPageCount`, `CanBatchScan`, `CanChangeScanConfiguration`,
  `BatchScanButtonText`, `BatchScanAvailabilityMessage`,
  `SelectedProfile`, `ProfileButtonText`, `StatusSeverity`.
- Commands: `ScanPageCommand`, `BatchScanCommand`, `SavePdfCommand`,
  `DeleteScanPageCommand`, xoay trái/phải, lật ngang/dọc,
  `OpenWindowsScannerSettingsCommand`, `AddOrEditProfileCommand`,
  `DeleteProfileCommand`.
- API: `ImportFilesAsync`, `InitializeAsync`,
  `GetApplicationSettingsCopy`, `SaveApplicationSettingsAsync`,
  `CreatePdfLocation`, `MoveScanPage`, `SaveProfileAsync`,
  `DeleteSelectedProfileAsync`; phát `PropertyChanged`,
  `ProfileEditRequested`, `ProfileDeleteRequested`.
- Nhóm thao tác nội bộ: quét đơn/ADF, pause/resume ADF, refresh scanner và
  feeder support, import PDF/ảnh, sắp xếp/xóa trang, transform preview,
  kiểm tra filename, lưu PDF + metadata, cập nhật profile/config, phát thông
  báo trạng thái và diễn giải lỗi.

Các private state fields chính: `_scannerService`, `_configStore`,
`_applicationSettingsStore`, `_pdfExportService`, `_libraryService`,
`_configLock`, `_batchContinueSignal`, `_scanOutputDirectory`,
`_pdfStorageDirectory`, `_applicationSettings`, `_settingsLoadError`, `_config`,
`_selectedScanner`, `_selectedScannerId`, `_statusMessage`,
`_statusMessageType`, `_selectedColorMode`, `_selectedResolutionDpi`,
`_selectedSource`, `_selectedPage`, các cờ `_isScanning`,
`_isBatchScanning`, `_isBatchPaused`, `_isCheckingAutomaticFeeder`,
`_hasAutomaticFeeder`, `_isSavingPdf`, `_isImportingFiles`,
`_isLoadingScanners`, `_hasLoadedConfig`, `_configCanBeSaved`, `_pdfFileName`,
`_pdfLocation`, `_selectedPdfPageSize`. Không liệt kê biến cục bộ từng hàm như
API ổn định.

### QuickScan view và dialogs

- [`QuickScanView`](./src/BizNext.Modules.QuickScan/QuickScanView.xaml):
  hai tab **Quét PDF** và **Thư viện PDF**; khu vực thiết lập scanner và
  scan, import file, preview/reorder/delete/rotate/flip trang, chọn nơi lưu,
  status bar và settings. Thư viện có tìm theo tên, chọn folder, refresh,
  open folder, sort, context menu, empty state và DataGrid.
- [`QuickScanView.xaml.cs`](./src/BizNext.Modules.QuickScan/QuickScanView.xaml.cs):
  khởi tạo settings/config/library services; khởi tạo/refresh library, filter,
  sort, điều hướng folder, mở PDF/location, rename/delete, import file,
  tạo folder, edit/delete scanner profile, drag/drop sắp thứ tự trang.
- Các handler/helper quan trọng của view: `OpenAppSettings_Click`,
  `QuickScanView_Loaded`, `MainTabControl_SelectionChanged`,
  `LibraryFolderComboBox_SelectionChanged`, `RefreshLibrary_Click`,
  `RefreshLibraryAsync`, `CreateLibraryBrowserService`,
  `CreateLibraryMetadataService`, `SearchBox_TextChanged`,
  `ApplyLibraryFilter`, `UpdateLibraryStatus`, `LibraryGrid_Sorting`,
  `CompareLibraryEntries`, `UpdateLibrarySortIndicators`,
  `LibraryGrid_MouseDoubleClick`, `LibraryGridRow_ContextMenuOpening`,
  `LibraryGrid_LoadingRow`, `QuickViewPdf_Click`, `OpenPdfViewer`,
  `OpenPdfLocation_Click`, `RenamePdf_Click`, `DeletePdf_Click`,
  `UpdatePdfMetadataPathAsync`, `PathsEqual`, `MovePdfFile`,
  `IsLibraryFileOperationError`, `ShowLibraryFileOperationError`,
  `OpenLibraryFolder_Click`, `AddFiles_Click`, `CreatePdfFolder_Click`,
  `EditScannerProfile`, `DeleteScannerProfile`,
  `ScanPageList_PreviewMouseLeftButtonDown`,
  `ScanPageList_PreviewMouseMove`, `ScanPageList_DragOver`,
  `ScanPageList_Drop`.
- [`AppSettingsWindow`](./src/BizNext.Modules.QuickScan/AppSettingsWindow.xaml):
  sửa thư mục PDF mặc định, scanner mặc định và tùy chọn timestamp.
- [`CreatePdfFolderWindow`](./src/BizNext.Modules.QuickScan/CreatePdfFolderWindow.xaml):
  nhập tên thư mục PDF.
- [`RenamePdfWindow`](./src/BizNext.Modules.QuickScan/RenamePdfWindow.xaml):
  nhập tên PDF mới.
- [`ScannerProfileWindow`](./src/BizNext.Modules.QuickScan/ScannerProfileWindow.xaml):
  alias scanner, color mode, DPI và source.
- [`PdfViewerWindow`](./src/BizNext.Modules.QuickScan/PdfViewerWindow.xaml):
  xem trang PDF, chuyển trang bằng nút/bàn phím và render theo trang hiện tại.
- Code-behind methods chính: `AppSettingsWindow.BrowsePdfDirectory_Click`,
  `AppSettingsWindow.SaveSettings_Click`, `CreatePdfFolderWindow.Create_Click`,
  `RenamePdfWindow.Rename_Click`, `ScannerProfileWindow.Save_Click`,
  `DashboardSettingsWindow.SaveSettings_Click`, `ModuleSettingsWindow.SaveSettings_Click`,
  `PdfViewerWindow_Loaded`, `PreviousPage_Click`, `NextPage_Click`,
  `PdfViewerWindow_PreviewKeyDown`, `RenderCurrentPageAsync`.

**Đổi tên và xóa PDF đã được triển khai.** Rename chuyển file và cập nhật
metadata; nếu cập nhật metadata lỗi thì thử rollback file rename và báo lỗi.
Delete hỏi xác nhận, loại metadata trước, xóa file, khôi phục metadata nếu
không xóa được file. Thư viện hỗ trợ mở file, xem PDF, folder navigation,
sort/search; không thấy UI/API chỉnh sửa tags/category trong thư viện.

Dialogs lấy owner từ cửa sổ host. Window WPF mới phải dùng application icon
`Assets/icon.ico` và bảo đảm asset có trong project; Shell và QuickScan có
assets tương ứng.

## 7. BizNext.DesignSystem và giao diện

### Nguồn resource đang hoạt động

[`BizNext.DesignSystem/Themes/App.xaml`](./src/BizNext.DesignSystem/Themes/App.xaml)
merge token, theme mặc định và các shared style dictionaries.
[`BizNext.Shell/App.xaml`](./src/BizNext.Shell/App.xaml) nạp DesignSystem
`DesignTokens.xaml`, `Themes/App.xaml`, rồi Shell-specific styles.
Shell chọn Light/Dark/HighContrast và 4 skin Fluent/Modern/Compact/Glass;
`ThemePreference.System` được Shell ánh xạ sang Light/Dark bằng Windows preference.
`ThemeManager` của DesignSystem có `AppTheme.Light/Dark/HighContrast` và
`SetTheme`/`ToggleTheme`; HighContrast được chèn sau skin để skin không ghi đè.

Hai file Shell `src/BizNext.Shell/Themes/DesignTokens.xaml` và `DarkTheme.xaml`
trùng đã bị xoá. Nguồn tokens/styles dùng chung đang hoạt động là
`BizNext.DesignSystem`; Shell giữ một số style bố cục/điều hướng riêng.
`HighContrastTheme.xaml` là dictionary độc lập trong DesignSystem.

### Shared style keys đã có

- Buttons: `PrimaryButton`, `SecondaryButton`, `StatusBarButton`,
  `Fluent.Button`, `Fluent.Button.Primary`, `.Secondary`, `.Subtle`,
  `.ListItemReveal`.
- Inputs: `InputTextBox`, `Fluent.CheckBox`, `Fluent.RadioButton`,
  `Fluent.ComboBox`, `Fluent.ComboBoxItem`, `Fluent.ComboBoxItem.AddNew`,
  `Fluent.PasswordBox`, `Fluent.ToggleButton`.
- Selection/navigation: `Fluent.ListBox`, `Fluent.ListBox.Item`,
  `Fluent.MenuItem`, `Fluent.NavigationMenu.Item`, `Fluent.Navigation.Tab`.
- Containers/layout: `SectionCard`, `FieldLabel`, `Fluent.TabControl`,
  `Fluent.TabControl.ContentHost`, `Fluent.TabItem`, `Fluent.Dialog`,
  `Fluent.DialogButtonPanel`.
- Data/feedback: `LibraryDataGrid`, `LibraryDataGridRow`, `Fluent.ToolTip`,
  `Fluent.ProgressBar`, `Fluent.StatusIndicator.Success/Warning/Error`,
  `Fluent.StatusText`, `.Success`, `.Warning`, `.Error`, `.Dynamic`.
- Visibility helpers: `Fluent.Visibility.VisibleWhenNull`,
  `.VisibleWhenNotNull`, `.VisibleWhenZero`.
- Shell-only styles: `SidebarNavigationButton`, `SidebarActionButton`,
  `DashboardModuleCard`, `SettingsThemeOption`.

Các resource được định nghĩa trong 15 file `Themes/Shared/`; danh sách chính
xác file nằm trong cây source ở trên. `SvgIcon` là component WPF custom;
converter gồm `ComboBoxSelectedItemTextConverter` và `EnumToStringConverter`.

### Tokens, controls và màn hình

`DesignTokens.xaml` định nghĩa semantic brushes: action, text, surface,
status và border; cùng `Control/Card/Overlay/PillCornerRadius`, compact
heights/paddings/font sizes, spacing 4–24px, motion duration và focus-ring
thickness. Các key cụ thể gồm:

`ActionPrimaryBrush`, `ActionPrimaryHoverBrush`, `ActionPrimarySubtleBrush`,
`ActionDangerBrush`; `TextPrimaryBrush`, `TextSecondaryBrush`,
`TextMutedBrush`, `TextOnPrimaryBrush`, `TextSuccessBrush`,
`TextDangerBrush`, `TextWarningBrush`, `TextPlaceholderBrush`,
`TextIconBrush`, `TextIllustrationBrush`; `SurfaceCanvasBrush`,
`SurfaceDefaultBrush`, `SurfaceSubtleBrush`, `SurfaceSuccessBrush`,
`SurfaceHeaderBrush`, `SurfacePreviewBrush`, `SurfaceHoverBrush`,
`SurfaceSelectedBrush`, `SurfaceEmptyBrush`, `SurfaceWarningBrush`,
`StatusDotBrush`; `BorderDefaultBrush`, `BorderSubtleBrush`,
`BorderHeaderBrush`, `BorderPreviewBrush`, `BorderFocusBrush`,
`BorderWarningBrush`; `ControlCornerRadius`, `CardCornerRadius`,
`OverlayCornerRadius`, `PillCornerRadius`; `CompactControlHeight`,
`CompactSecondaryButtonHeight`, `CompactPrimaryButtonHeight`,
`CompactCardPadding`, `CompactSectionGap`, `CompactFieldGap`,
`CompactLabelFontSize`, `CompactControlFontSize`, `CompactCaptionFontSize`;
`Spacing2XSmall`, `SpacingXSmall`, `SpacingSmall`, `SpacingMedium`,
`SpacingLarge`, `SpacingXLarge`; `MotionDurationEnter`,
`MotionDurationMedium`, `MotionDurationExit`, `FocusRingStrokeThickness`.

Các view dùng `DynamicResource` cho brush theo theme; module compose view và
consume shared components/styles, không tạo thư viện UI riêng. Shell Dashboard
có sidebar điều hướng, header nội dung, Dashboard cards và cài đặt theme/skin.
Dashboard settings có 4 lựa chọn Sáng/Tối/Tương phản cao/Theo Windows và 4 skin.
QuickScan có tabs, DataGrid, scanner controls, page list và dialogs. Notes/Weather
đã có view thật (Notes đọc/ghi `notes.txt`; Weather dùng `TimeProvider`).

Các control names có ý nghĩa khi kiểm thử/automation:

- Shell: `DashboardNavigation`, `QuickScanNavigation`, `NotesNavigation`,
  `WeatherNavigation`, `ShellPageTitle`, `ShellPageSubtitle`, `ContentHost`,
  `DashboardHome`; theme options `LightThemeOption`, `DarkThemeOption`,
  `SystemThemeOption`.
- QuickScan: `MainTabControl`, `ScanTab`, `LibraryTab`, `ScanPageList`,
  `SearchBox`, `LibraryFolderComboBox`, `LibraryRefreshButton`,
  `OpenLibraryFolderButton`, `LibraryGrid`, `LibraryEmptyState`,
  `LibraryStatusText`; PDF viewer `FileNameText`, `PageStatusText`,
  `PreviousPageButton`, `NextPageButton`, `PageScrollViewer`, `PageImage`,
  `LoadingText`.
- QuickScan settings/dialogs: `PdfDirectoryTextBox`,
  `DefaultScannerComboBox`, `ScannerHelpText`, `AppendTimestampCheckBox`,
  `FolderNameTextBox`, `FileNameTextBox`, `DeviceNameText`, `AliasTextBox`,
  `ColorModeComboBox`, `ResolutionComboBox`, `SourceComboBox`.
- TestHost: `ComponentList`, `ComponentTitle`, `ComponentDescription`,
  `PreviewContent`.

## 8. Test infrastructure và giới hạn

`BizNext.Tests` dùng xUnit/VSTest, gồm **63 test** theo source hiện tại (đối chiếu 2026-11-30);
WPF test chạy serial bằng `xunit.runner.json`:

- `JsonFileStorageTests` (4): missing/default + round-trip, JSON corrupt/null,
  atomic overwrite, lỗi serialization giữ file cũ và dọn file tạm.
- `ModuleNavigationTests` (4): ID invalid/duplicate, lookup/order, sort theo
  `Metadata.Order`, selection event và lựa chọn invalid.
- `ModuleViewHostTests` (1, STA): cache cùng instance, module lỗi trả false +
  không cache, lifecycle Activate/Deactivate/Dispose.
- `QuickScanTests` (5): command predicate/notification, fake scanner ghi trong
  temporary directory, browser ghép file với metadata, metadata corrupt vẫn
  hiển thị file kèm warning, QuickScan settings round-trip giữ thư mục user set.
- `Step2ATests` (3): `Navigate(NavigationRequest)` + từ chối ID sai; `ThemeService`
  áp dụng và phát sự kiện; `WidgetCard` state/message/retry (STA).
- `Step2BTests` (5): registry chặn ID trùng/lookup không phân biệt hoa thường;
  descriptor owner mặc định Module; layout store mặc định khi thiếu file +
  round-trip; từ chối schema version mới; từ chối instance không hợp lệ.
- `DashboardLayoutServiceTests` (8): thêm vào ô trống đầu, từ chối widget/size
  không hợp lệ, resize/move chống va chạm và biên, remove/reset, cập nhật settings,
  giữ provider lạ, size phải nằm trong Min/Max, kích thước ô động 4×5/5×6 và cột động.
- `ModuleWidgetTests` (3): Notes đăng ký widget module, provider dùng `noteId`,
  widget không xác định trả null.
- `WidgetManifestTests` (4): manifest built-in Clock 3×2/4×3, Greeting 3×2/4×5,
  Shortcuts 2×3/3×4, reader từ chối manifest sai, reader đọc widget tùy biến và
  params text/textarea/list/logical, thumb manifest, từ chối type param không hỗ trợ.
- `WidgetHostTests` (6, STA): render + activate Content, render lần hai không
  lỗi reparent, lỗi cô lập + retry, provider thiếu → Locked,
  deactivate/dispose, từ chối view không phải WPF.
- `ClockWidgetTests` (2, STA): activate render giờ + timer chạy/dừng, refresh
  theo `TimeProvider` giả.
- `DashboardViewAutomationTests` (1, STA): thêm widget qua service rồi render,
  kiểm tra tile/instance và không lỗi reparent; bấm Min/Max.
- `WidgetManagerAutomationTests` (3, STA): manager thêm widget vào service; settings
  sinh text/textarea và lưu giá trị; mỗi instance cùng `WidgetId` là một thẻ riêng.
- `WidgetTileTests` (1, STA): nút Min/Max đổi default↔max.
- `ModuleSettingsRegistryTests` (1): tra cứu provider không phân biệt hoa thường,
  chặn module đăng ký trùng.
- `ModuleManifestTests` (2): đọc manifest plugin enabled, trả rỗng khi thiếu thư mục/file.
- `PluginDropInTests` (1): sample plugin chỉ reference Contracts; copy assembly +
  manifest vào temp và nạp bằng `PluginModuleLoader`; view WPF tạo được.
- `ArchitectureTests` (4): contract không WPF; module không reference
  DesignSystem/Shell; Infrastructure không `UseWPF`; QuickScan không dùng shared
  `StaticResource`; `IWidget.View` là `object`.
- `WpfCompositionTests` (2): icon resource của Shell; khởi tạo module views,
  shared resources/theme/skin trên STA thread.
- `RealUserUiSmokeTests` (1, opt-in `BIZNEXT_UI_SMOKE=1`): chạy app Release thật,
  dùng UI Automation + `SendInput` chuột OS để thêm widget, mở QuickScan và cửa sổ
  cài đặt; kiểm tra `dashboard-layout.json`.

`TemporaryDirectory` hỗ trợ test storage cô lập. Test scanner dùng
`FakeScannerService`; test không gọi thiết bị WIA thật. WPF QuickScan view test
dừng trước `Loaded`, không chạy scan workflow và không đọc dữ liệu user. Không
khẳng định test suite bao phủ toàn bộ thao tác GUI.

`BizNext.TestHost` là preview app riêng, hiện có danh mục thành phần, theme
Sáng/Tối, view placeholder Notes/Weather, preview Shell settings và Dashboard
widget với layout tạm; không phải QuickScan GUI test harness. QuickScan preview
chưa an toàn vì view dùng các đường dẫn LocalAppData hiện hành.

Baseline lịch sử ghi nhận 13/13 test ở commit `42860dc`, 14/14 khi thêm test
overwrite; 1B/1C (2026-11-28) đạt **16/16**, 2A/2B (2026-11-28) đạt **23/23**,
2C (2026-11-28) đạt **39/39**, 2D (2026-11-28) đạt **40/40**, manifest + kích thước
ô động (2026-11-28) đạt **45/45**, tách `BizNext.Widgets` + module widget
(2026-11-29) đạt **57/57**, P3.3 tách contract/host đạt **61/61**, P3.4 plugin
drop-in đạt **62/62**, P3.5 widget contract đạt **63/63**, P3.6 skin token đạt **63/63** với Release
build 0 warning/0 error.
Đây là kết quả lần xác minh trước, không đại diện cho lần build/test mới nhất.
Xem [docs/baseline.md](./docs/baseline.md).

Người dùng xác nhận toàn bộ 15 mục smoke checklist đạt ngày 2026-11-27, kể cả
lượt sau 1A. Đây là kết quả người dùng báo trong môi trường thử; không phải
kết quả tự động do tài liệu này xác minh. Xem
[docs/smoke-test.md](./docs/smoke-test.md).

**Cảnh báo dữ liệu:** `QUICKSCAN_USE_FAKE_SCANNER=1` chỉ thay scanner và một
số settings/config file. Nó không tự cô lập PDF directory, `storage/library.json`
hoặc mọi dữ liệu QuickScan. Không chạy smoke GUI trên dữ liệu thật, không dùng
scanner thật khi test; chỉ chạy khi xác minh cấu hình và toàn bộ thư mục test
độc lập trước.

## 9. Build và test commands

Trên Windows với .NET SDK và Windows Desktop targeting pack phù hợp:

```powershell
dotnet build .\BizNext-Manager.sln -c Release
dotnet test .\tests\BizNext.Tests\BizNext.Tests.csproj -c Release
dotnet run --project .\src\BizNext.Shell\BizNext.Shell.csproj
dotnet run --project .\tests\BizNext.TestHost\BizNext.TestHost.csproj
```

Test theo namespace:

```powershell
dotnet test .\tests\BizNext.Tests\BizNext.Tests.csproj -c Release --filter "FullyQualifiedName~BizNext.Tests.Modules"
```

Chạy fake scanner không đồng nghĩa đã cô lập dữ liệu:

```powershell
$env:QUICKSCAN_USE_FAKE_SCANNER = "1"
dotnet run --project .\src\BizNext.Shell\BizNext.Shell.csproj
```

Chỉ chạy ứng dụng ở trên trong môi trường có dữ liệu test độc lập và sau khi
xác minh đường dẫn settings/library/PDF.

## 10. Trạng thái công việc và ranh giới

- Working branch được kiểm tra: `main`; HEAD hiện tại `8b79253`.
  Working tree sạch; build 0/0, test 63/63, OS smoke pass.
- Bước 0: baseline test bổ sung, `docs/baseline.md`, `docs/smoke-test.md`.
- Bước 1A: Shell DI composition root; giữ module contract, đường dẫn, điều hướng.
- Bước 1B (2026-11-28): sidebar/Dashboard data-driven từ catalog; metadata thêm
  `Icon`/`Order`; bỏ hardcode selection.
- Bước 1C (2026-11-28): `ModuleViewHost` + `IBizNextModuleLifecycle`; lỗi tạo
  view → thẻ lỗi + Thử lại, không sập Shell, không lưu lựa chọn thất bại.
- Bước 2A (2026-11-28): `WidgetCard` (Loading/Content/Error/Locked) trong
  DesignSystem; `IThemeService`/`ThemeService`; `NavigationRequest` +
  `ModuleNavigationService.Navigate`.
- Bước 2B (2026-11-28): `WidgetDescriptor`/`WidgetInstance`/`DashboardLayout`
  (schema version), `IWidget` lifecycle, `WidgetOwnerKind`, `WidgetRegistry`,
  `DashboardLayoutStore` (JSON nguyên tử, giữ provider thiếu).
- Bước 2C (2026-11-28, lịch sử): `DashboardView` (thư viện inline, lưới ô động, kéo-thả di
  chuyển và kéo góc đổi cỡ, xác nhận, khôi phục), `WidgetHost`/`WidgetTile`
  (Loading/Content/Error/Locked, retry, cô lập lỗi, cache `InstanceId`),
  `DashboardLayoutService` (chống va chạm, Min/Max size, cột động), 3 widget chuẩn
  Clock 4×5/Shortcuts 2×2/Greeting 5×6, lưu atomic, file hỏng không ghi đè. Các
  phần thư viện inline/kéo góc/status bar đã được thay ở 2026-11-29.
- Bước 2D (2026-11-28): `IModuleSettingsProvider`/`ModuleSettingsRegistry`,
  `DashboardSettingsWindow` cho Shell và `ModuleSettingsWindow` riêng cho module;
  nút cài đặt module nhỏ trong status bar góc dưới phải; QuickScan chuyển sang
  provider/view; widget kéo-thả bằng tiêu đề; manifest XML trong thư mục riêng và
  kéo góc đổi cỡ trong min/max.
- Bước 2D (2026-11-28) đã commit trên `main`; kèm sửa widget kẹt Loading và
  deadlock khi mở cài đặt QuickScan. Nhánh `feature/notes` (`32a1d59`) có Notes
  redesign + WPF-UI, không có trên `main`.
- **Đã hoàn tất (2026-11-29):** tách `BizNext.Widgets`; module đăng ký widget;
  `IWidget.View` là `object`; Notes có module widget; widget chỉ Min/Max; kéo di
  chuyển bằng header; Dashboard lưới 12 cột responsive + scroll dọc; bỏ status
  bar; nút cài đặt module ở header trên phải; header 64px.
- **Quản lý widget (2026-11-29):** `WidgetManagerWindow` (tìm kiếm, thẻ 4 cột,
  thumb fallback xám, thêm/xóa, cấu hình) mở từ Dashboard; `WidgetInstanceSettingsWindow`
  sinh input theo manifest `params` (text/textarea/num/list/logical);
  `DashboardLayoutService.UpdateSettings`; TestHost preview Dashboard; schema v2
  nhất quán; build 0/0, test 57/57, OS smoke pass.
- **P0.2 (2026-11-29):** thêm test manager/settings/widget tile; smoke kéo header
  widget bằng chuột OS; cập nhật size manifest Clock/Shortcuts theo file hiện tại.
- **P1 (2026-11-29):** manager liệt kê từng instance cùng `WidgetId` thành thẻ riêng,
  tránh chỉ quản lý instance đầu; test 57/57.
- **P2 (2026-11-29):** `UiSkin`/`SkinManager` 4 skin Fluent/Modern/Compact/Glass;
  Shell settings lưu `Skin`; theme chèn trước skin; test 57/57.
- **P3.1 (2026-11-29):** QuickScan bỏ ProjectReference DesignSystem, dùng trực tiếp
  Material.Icons.WPF; còn phụ thuộc resource `Fluent.*` lúc runtime.
- **P3.2 (2026-11-29):** Notes/Weather bỏ ProjectReference DesignSystem; view thật
  không dùng type DesignSystem.
- **P4 (2026-11-29):** QuickScan nhận `IAppPaths` từ Shell, bỏ hardcode LocalAppData;
  storage/settings/scans/library dùng path injected; test 57/57.
- **P5.1 (2026-11-29):** `ModuleManifestCatalog`/`PluginModuleLoader` đọc
  `Plugins/modules.json`, nạp plugin `IBizNextModule`; lỗi plugin cô lập; test 57/57.
- **P5.2 (2026-11-29):** ShellComposition chuyển sang Generic Host
  (`Microsoft.Extensions.Hosting`); MainWindow gọi lifecycle module khi đóng; test 57/57.
- **P6.1 (2026-11-29):** Notes có view ghi chú đọc/ghi `notes.txt`; Weather có view
  lịch/đồng hồ dùng `TimeProvider`.
- **P6.2 (2026-11-29):** `ShellNavigation` Expanded/Collapsed/Hidden + auto-responsive
  + hamburger; TopBar/Overlay/nested chưa hoàn thiện; test 57/57.
- **P7 (2026-11-29):** `ThemePreference.HighContrast` + `HighContrastTheme.xaml`;
  skin không ghi đè HighContrast; xoá 2 theme trùng trong Shell; test 57/57.
- **P3.3 (2026-11-29):** `IBizNextModule`/`IModuleSettingsProvider.CreateView()`
  trả `object`; Contracts/Infrastructure bỏ `UseWPF`; `ModuleViewHost` chuyển sang
  Shell; QuickScan dùng `DynamicResource` + converter cục bộ; thêm
  `ArchitectureTests`; test 61/61.
- **P3.4 (2026-11-29):** `BizNext.PluginSample` chỉ reference Contracts; test nạp
  assembly ngoài + manifest bằng `PluginModuleLoader`; view WPF tạo được; test 62/62.
- **P3.5 (2026-11-29):** `IWidget.View` là `object`; `WidgetHost` từ chối view
  không phải `FrameworkElement`; architecture test + smoke chờ settings; test 63/63.
- **P3.6 (2026-11-29):** 4 skin dùng cùng bộ token hình dạng/mật độ;
  `SkinManager.TrySetSkin` validate enum; test token từng skin; test 63/63.
- **P8.0 (2026-11-29):** đồng bộ tài liệu; WPF test serial + sửa đo `Window`; test 63/63.
- **UI polish (2026-11-29):** sidebar collapsed/expanded gọn; toolbar widget không
  nền, Xóa trên phải, Min/Max dưới phải; widget manager 4 cột giới hạn chiều cao.
- **Material.Icons.WPF (2026-11-29):** thay emoji/glyph ở sidebar, module, widget,
  toolbar Min/Max/Xoá, QuickScan, PDF viewer và trạng thái bằng `MaterialIcon`;
  module metadata dùng tên enum Material; fallback `ViewDashboardOutline`.
- **Tiếp theo (2026-11-30):** P0 — rà repo công khai, đồng bộ tài liệu, CI, xóa theme chết;
  P1 — IAppPaths nối vào Shell; QuickScan ghi đè được thư mục dữ liệu; test đặc tả file PDF; logging;
  P2 — IModuleStorage; Notes MVP + widget; thử publish; thăng cấp service file; Contracts trung tính;
  P3 — sidebar tối thiểu; spike package loader; chốt tên key Fluent.*;
  Chặng B (tài khoản, quyền lợi, server) sau khi phát hành bản Free.
- Bước tiếp theo (cache nâng cao) chưa được duyệt; chỉ làm theo phạm vi người dùng
  duyệt. Xem [PROJECT_CONTEXT.md](./PROJECT_CONTEXT.md) và
  [PROJECT_TAICAUTRUC.md](./PROJECT_TAICAUTRUC.md).

## 11. Tài liệu liên quan

- [PROJECT_CONTEXT.md](./PROJECT_CONTEXT.md): handoff ngắn, hiện trạng và
  quy ước quan trọng.
- [PROJECT_TAICAUTRUC.md](./PROJECT_TAICAUTRUC.md): phương án B, cấu trúc đích
  và tiến độ theo từng bước.
- [docs/architecture.md](./docs/architecture.md): dependency/lifecycle module
  và quy ước mở rộng.
- [README.md](./README.md): build, chạy, test và giới hạn test host.
- [docs/baseline.md](./docs/baseline.md): baseline tự động và kết quả có nguồn.
- [docs/smoke-test.md](./docs/smoke-test.md): checklist thủ công cùng điều kiện
  an toàn dữ liệu.
