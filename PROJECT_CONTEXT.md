# BizNext Manager — Project Context

> Living handoff: cập nhật tài liệu này khi kiến trúc, hành vi hoặc trạng thái
> dự án thay đổi. Lần đối chiếu mã nguồn gần nhất: **2026-11-29**.

## Architectural direction — Mở rộng bằng gói cài đặt (ADR-001, 2026-11-29)

- Chỉ chủ dự án phát triển module/widget/theme, nhưng mỗi thứ phải là project độc lập, đóng gói thành gói (.bizpkg),
  cài vào Dashboard từ file hoặc tải từ Store của Dashboard (Store làm sau khi có server).
- Hợp đồng công khai, có version: BizNext.Contracts (không WPF), semantic resource keys của DesignSystem, schema manifest.
  Mọi thứ khác là nội bộ.
- Module/widget chỉ tham chiếu Contracts và resource key. Host cung cấp DesignSystem, theme, dịch vụ DI.
- Module/widget có sẵn là gói đi kèm (bundled), dùng cùng cơ chế manifest.
- Theme pack là dữ liệu (token), không chứa mã.
- Chỉ nạp gói đã ký bằng khóa của dự án. Nạp khi khởi động. Cài/gỡ/cập nhật áp dụng sau khi khởi động lại.
- Dữ liệu người dùng của module tách khỏi gói: gỡ gói không xóa dữ liệu.
- Chưa làm: loader, installer, Store. Làm sau Chặng A theo lộ trình: spike -> loader -> installer -> theme pack -> SDK -> Store.

<!-- ## Important architectural direction — tách UI/design khỏi phần mềm

Đây là nguyên tắc quan trọng, áp dụng cho các bước phát triển sau:

- **Tách hoàn toàn visual design/UI khỏi functional logic.** Module và widget
  không được phụ thuộc trực tiếp vào WPF, DesignSystem, Shell hay skin cụ thể.
- **Module** chỉ implement contract (`IBizNextModule`, lifecycle optional) và
  cung cấp behavior/service; Shell lo composition, navigation, theme/skin.
- **Widget** chỉ implement `IWidget` + manifest XML; `BizNext.Widgets`/DesignSystem
  lo `WidgetCard`, lưới, resize, theme và visual state.
- **Third-party developer** phải có thể thêm module/widget bằng cách drop-in
  assembly + manifest, không sửa `MainWindow`, `ShellComposition` hay style.
- **Không hardcode token/style trong module/widget.** Dùng contract/resource do
  host cấp; mọi skin (Fluent/Modern/Compact/Glass) là resource pack riêng.
- Code hiện tại là trạng thái chuyển tiếp: QuickScan và một số view còn tham
  chiếu `BizNext.DesignSystem`/`Fluent.*`. Hướng refactor là loại phụ thuộc này
  dần, không phá vỡ hành vi hiện tại. -->

## Đã hoàn tất — 2026-11-29

- **Widget:** bỏ hoàn toàn kéo góc resize; chỉ còn 2 chế độ **Min/Max** bằng nút
  `⤢` kế nút `✕`. Kéo di chuyển chỉ khi nắm `HeaderPanel`; thân/lưới không kéo.
- **WidgetHost/Dashboard:** lưới 12 cột responsive, ô gần vuông (rộng = bề ngang/12,
  cao 104 DIP); bọc `ScrollViewer` dọc để nội dung dài vẫn cuộn.
- **Bỏ status bar:** xóa `Border` status ở đáy Shell.
- **Module settings button:** chuyển lên header module, góc trên phải, icon 26×24.
- **Header thu gọn:** chiều cao 64, margin 20, title 16, subtitle 12.
- Manifest đơn giản: chỉ `<default>` (mặc định = min) và `<max>`; không còn
  `<min>`/`<presets>`. Clock 3×2→4×3, Greeting 3×2→4×5, Shortcuts 2×3→3×4.
- Nút Min/Max đổi qua lại default↔max; `WidgetTile` được cập nhật instance sau
  mỗi lần render để lần bấm thứ hai thu nhỏ đúng.
- Tách project `BizNext.Widgets`: registry/manifest/layout/host/built-in widgets;
  Shell chỉ composition. `IWidget.View` đổi sang `object` để contract không dính WPF.
- Module đăng ký widget qua `IBizNextModule.WidgetDescriptors`/`CreateWidgetProvider`;
  Notes có `widget.notes.note`; `WidgetHost` khóa widget module khi module không sẵn sàng.
- Dashboard có nút **Quản lý widget** mở `WidgetManagerWindow` riêng: danh sách
  dạng thẻ 4 cột (thumb, tên, nút Cài/Thêm-Xoá), tìm kiếm; `WidgetInstanceSettingsWindow`
  sinh input theo `params` manifest (text/textarea/num/list/logical), không còn JSON
  hay cấu hình Notes. `DashboardLayoutService.UpdateSettings` cập nhật instance và
  lưu atomic schema v2.
- Thumb widget đọc từ thuộc tính `thumb` trong manifest; đường dẫn tương đối được
  chuẩn hóa theo thư mục widget. Chưa có thumb hoặc lỗi ảnh → ô xám.
- `tests/BizNext.TestHost` có preview Dashboard dùng layout tạm trong `%Temp%`.
- `SkinManager` chuẩn hóa 4 skin `Fluent/Modern/Compact/Glass`; Shell lưu lựa chọn
  trong `ShellSettings.Skin`; theme được chèn trước skin để token skin không bị ghi đè.
- `ModuleManifestCatalog`/`PluginModuleLoader` đọc `Plugins/modules.json` và nạp
  assembly plugin qua `IBizNextModule`; lỗi plugin bị cô lập, không chặn Shell.
- ShellComposition dùng `Microsoft.Extensions.Hosting` Generic Host; MainWindow gọi
  `IBizNextModuleLifecycle.Deactivate/Dispose` khi đóng.
- `ShellNavigation` thay sidebar: Expanded/Collapsed/Hidden, auto-responsive
  (1200/800), hamburger; `LayoutMode`/`IsOverlay` có DP nhưng TopBar/Overlay/nested
  chưa hoàn thiện.
- Theme có `HighContrast`; `SkinManager` chèn skin trước HighContrast để không ghi đè;
  đã xoá `Shell/Themes/DesignTokens.xaml` và `DarkTheme.xaml` trùng.
- Build Release 0/0; test 63/63; OS smoke pass.

## Next — 2026-11-30

1. P8.1: hoàn thiện `ShellNavigation` TopBar/Hybrid, Overlay/backdrop, nested submenu/flyout.
2. P8.2: auto-responsive 1200/800 và smoke mới.
3. Kiểm tra kéo-thả bằng chuột thật cho widget sau khi đổi vùng kéo.

## Project overview

BizNext Manager là ứng dụng Windows WPF trên .NET 10, với Dashboard host các
module tiện ích. `BizNext.Shell` là executable; QuickScan đang có nghiệp vụ
quét/tạo PDF/thư viện. Notes và Weather/Calendar đã có view thật.
`ScanCore` và `ScanDevice` là project hỗ trợ QuickScan, không phải module
Dashboard. Đã có widget host/dashboard với manifest XML và kích thước ô động;
đã có plugin loader + Generic Host; chưa có account, cloud sync.

## Current architecture

- `BizNext.Contracts`: `IBizNextModule`, `IBizNextModuleLifecycle` (tùy chọn),
  `BizNextModuleMetadata` (có `Icon`, `Order`), `ThemePreference`.
- `BizNext.Infrastructure`: `ModuleCatalog` (sort theo `Order`), `ModuleNavigationService`,
  `ShellSettingsStore`, `JsonFileStorage`; không còn WPF.
- `BizNext.Shell`: `ModuleViewHost` (tạo/cache/lifecycle view, cô lập lỗi),
  composition, navigation, theme/skin.
- `BizNext.DesignSystem`: WPF semantic tokens, Light/Dark themes, shared styles,
  SVG component và converters; `Material.Icons.WPF` 3.0.2 dùng cho icon module,
  widget, nút toolbar và trạng thái.
- `BizNext.Modules.QuickScan`: view, viewmodel, scanner/PDF/library behavior; không
  còn ProjectReference tới DesignSystem, dùng trực tiếp `Material.Icons.WPF`; vẫn
  dùng resource `Fluent.*` từ Shell host. `IAppPaths` được inject từ Shell; không
  còn hardcode LocalAppData trong QuickScan.
- `BizNext.Modules.Notes`, `BizNext.Modules.WeatherCalendar`: view thật cơ bản;
  Notes đọc/ghi `notes.txt` qua `IAppPaths`, Weather hiển thị đồng hồ/`TimeProvider`;
  không còn ProjectReference DesignSystem.
- `ScanCore`: `DocumentItem`, JSON library, PDF storage helper.
- `ScanDevice`: scanner contract, WIA/fake implementation, scanner profile store.
- `BizNext.Shell`: startup, DI composition, Dashboard, navigation, theme.

Shell composition dùng `Microsoft.Extensions.DependencyInjection` trong
[`ShellComposition.cs`](./src/BizNext.Shell/ShellComposition.cs). Module đăng ký
tĩnh. `ModuleCatalog` cung cấp `Modules` (đã sort theo `Metadata.Order`),
`TryGetModule`, `GetRequiredModule`; navigation state là `SelectedModuleId` trên
`ModuleNavigationService`. **Sidebar và Dashboard sinh từ catalog** (data-driven,
không hardcode). `MainWindow` dùng `ModuleViewHost` để tạo/cache view module:
lỗi khi tạo view hiển thị thẻ lỗi + nút Thử lại (không sập Shell, không lưu lựa
chọn thất bại); lifecycle `Activate/Deactivate/Dispose` gọi khi module hỗ trợ.

Đây chưa phải kiến trúc ba tầng đích: QuickScan vẫn có một số phụ thuộc trực
tiếp tới WPF và các đường dẫn local. Chưa có `IAppPaths`, module manifest hay
Generic Host; widget đã có manifest XML riêng trong thư mục widget. Xem
[`docs/architecture.md`](./docs/architecture.md) và
[`PROJECT_TAICAUTRUC.md`](./PROJECT_TAICAUTRUC.md).

## Module and UI ownership

- BizNext.DesignSystem sở hữu reusable WPF styles, themes, components và
  tokens. Module compose views và consume shared resources; module không tạo
  local UI infrastructure dùng chung.
- Shell sở hữu Dashboard layout, navigation và lựa chọn theme. Theme setting
  Light/Dark/System nằm trong Dashboard settings và được lưu ở Shell settings.
- Module sở hữu view composition, feature behavior và feature-specific assets.
  QuickScan settings nằm trong QuickScan.
- Không lặp lại title Dashboard trong module root view; Shell header hiển thị
  tên/mô tả module.
- Mọi WPF Window mới dùng `Icon="Assets/icon.ico"` và bảo đảm icon được đưa
  vào project. Dialog của module cần set host window làm owner.
- Brush theo theme phải dùng `DynamicResource`. Tham chiếu
  [`DesignSystem`](./src/BizNext.DesignSystem/) trước khi thêm shared style.
- Shell hiện merge `BizNext.DesignSystem/Themes/DesignTokens.xaml`,
  `BizNext.DesignSystem/Themes/App.xaml`, `ShellSpecific.xaml` và
  `ControlStyles.xaml`. DesignSystem là nguồn token/theme dùng chung; các file
  Shell `Themes/DesignTokens.xaml`, `Themes/DarkTheme.xaml` trùng đã bị xoá.
- Có Light/Dark/HighContrast theme; System được Shell ánh xạ sang Light/Dark theo
  Windows preference. `HighContrastTheme.xaml` được chèn sau skin để không bị ghi đè.
- `IBizNextModule.CreateView()` và `IModuleSettingsProvider.CreateView()` trả
  `object`; Contracts/Infrastructure không còn `UseWPF`; `ModuleViewHost` nằm ở Shell.
- Module không reference DesignSystem/Shell; QuickScan dùng `DynamicResource` cho
  style/token host và converter cục bộ, không còn `StaticResource` dùng chung.

## QuickScan behavior and data safety

QuickScan hiện hỗ trợ WIA scanner/fake scanner; quét trang đơn và ADF batch;
import ảnh/PDF; reorder, delete, rotate và flip trang; export PDF với khổ giấy,
đường dẫn và timestamp; thư viện PDF có folder navigation, search, sort, open,
rename, delete và PDF viewer. Rename/delete đã có xử lý đồng bộ metadata và
rollback best-effort khi có lỗi. Không thấy chức năng chỉnh sửa tags/category
trong thư viện.

Local paths hiện tại:

- Shell settings: `%LocalAppData%\BizNext-Manager\shell-settings.json`.
- QuickScan settings: `%LocalAppData%\QuickScanManager\app-settings.json`;
  fake mode dùng `app-settings.fake.json`.
- Scanner profiles: `%LocalAppData%\QuickScanManager\scanner-config.json`;
  fake mode dùng `scanner-config.fake.json`.
- Scan images tạm: `%LocalAppData%\QuickScanManager\scans`.
- Library metadata/PDF mặc định:
  `%LocalAppData%\QuickScanManager\storage\library.json` và thư mục `pdfs`.
- PDF có thể được cấu hình lưu ở thư mục khác.

`QUICKSCAN_USE_FAKE_SCANNER=1` chỉ tách scanner và một số settings/config;
không tự cô lập library, PDF directory hay toàn bộ QuickScan data. Không test
bằng scanner thật hoặc dữ liệu QuickScan thật; chỉ chạy GUI test sau khi xác
minh settings, library, PDF và Shell paths đều thuộc môi trường độc lập.
Không tự di chuyển, xóa hoặc sửa dữ liệu người dùng để thử.

Shell có migration theme một lần từ `ApplicationSettings.Theme` cũ sang
`ShellSettings.Theme` khi Shell chưa có theme. Các file PDF, thư viện và
scanner profiles không được migrate/xóa bởi thay đổi này.

## Design system reference

Các style XAML được merge trong DesignSystem bao gồm buttons, input controls,
cards, DataGrid, dialog, navigation, PasswordBox, ComboBox/ListBox/MenuItem,
status/tooltip/progress, tabs, visibility helpers. `SvgIcon` là component WPF;
converter hiện có là `ComboBoxSelectedItemTextConverter` và
`EnumToStringConverter`.

Các key phổ biến: `Fluent.Button.Primary`, `Fluent.Button.Secondary`,
`Fluent.Button.Subtle`, `Fluent.CheckBox`, `Fluent.RadioButton`,
`Fluent.ComboBox`, `Fluent.ToggleButton`, `InputTextBox`, `SectionCard`,
`FieldLabel`, `Fluent.TabControl`, `Fluent.Dialog`,
`Fluent.NavigationMenu.Item`, `Fluent.StatusIndicator.Success/Warning/Error`,
`Fluent.ProgressBar`, `Fluent.ToolTip`, `LibraryDataGrid`.
Shell-only keys: `SidebarNavigationButton`, `SidebarActionButton`,
`DashboardModuleCard`, `SettingsThemeOption`.

Full file inventory, resource keys, model/API summary và controls có tên được
liệt kê trong [`PROJECT_SUMMARY.md`](./PROJECT_SUMMARY.md).

## Test infrastructure and verification

`tests/BizNext.Tests` là xUnit/VSTest với **63 test** hiện có: JSON storage (4),
module catalog/navigation (4, gồm sort theo `Order`), `ModuleViewHost` (1, STA:
cache/lỗi/lifecycle), QuickScan service/command (5), WPF composition (2), bước 2A
(3: navigation request, theme service, `WidgetCard` STA), bước 2B (5: registry,
owner, layout round-trip/default, schema version, instance không hợp lệ), bước
2C (layout service, `WidgetHost`, `ClockWidget`, automation, manager/settings,
OS smoke), 2D (module settings registry) và widget manifest/kích thước ô động. Test
dùng temporary directories và fake scanner; WPF tests dùng STA. QuickScan
view-construction test không kích hoạt `Loaded` hoặc quét thật.
`tests/BizNext.TestHost` là preview app cho một số component/module placeholder,
Dashboard widget với layout tạm và Shell settings; không phải QuickScan GUI harness.

Baseline lịch sử: 13/13 test trên commit gốc `42860dc`, 14/14 sau test overwrite;
1B/1C (2026-11-28) chạy `dotnet build -c Release` 0 warning/0 error và
`dotnet test` **16/16 pass**; 2A/2B (2026-11-28) **23/23 pass**; 2C (2026-11-28)
**39/39 pass**; 2D (2026-11-28) **40/40 pass**; manifest + kích thước ô động
(2026-11-28) **45/45 pass**; tách `BizNext.Widgets` + module widget (2026-11-29)
**57/57 pass**; P3.3 tách contract/host + architecture guards **61/61 pass**;
P3.4 plugin drop-in **62/62 pass**; P3.5 widget contract **63/63 pass**;
P3.6 skin token **63/63 pass**.
Người dùng xác nhận 15/15 mục checklist smoke đạt
ngày 2026-11-27 (kết quả người dùng báo, không phải tự động xác minh mới nhất).
Chi tiết ở [`docs/baseline.md`](./docs/baseline.md) và
[`docs/smoke-test.md`](./docs/smoke-test.md).

Commands từ repo root:

```powershell
dotnet build .\BizNext-Manager.sln -c Release
dotnet test .\tests\BizNext.Tests\BizNext.Tests.csproj -c Release
dotnet run --project .\src\BizNext.Shell\BizNext.Shell.csproj
```

## Refactor option B — approved scope and current status

Đã duyệt phương án B: tái cấu trúc từng bước, offline-first, bảo toàn dữ liệu
và hành vi QuickScan, tái sử dụng BizNext.DesignSystem. Không tự chuyển sang
giai đoạn sau nếu chưa được duyệt.

- **Step 0 — baseline/smoke:** đã thêm test overwrite JSON và tài liệu
  `docs/baseline.md`, `docs/smoke-test.md`; người dùng xác nhận checklist đạt.
- **Step 1A — Shell DI composition:** đã thêm composition root DI; giữ module
  contract, user paths, navigation và view caching.
- **Step 1B — Navigation/catalog theo dữ liệu (2026-11-28):** sidebar + Dashboard
  sinh từ `ModuleCatalog`; `BizNextModuleMetadata` thêm `Icon`/`Order`; bỏ
  hardcode selection; build 0/0, test đạt.
- **Step 1C — Vòng đời & lỗi module (2026-11-28):** `ModuleViewHost` +
  `IBizNextModuleLifecycle` (optional); lỗi tạo view → thẻ lỗi + Thử lại, không
  sập Shell, không lưu lựa chọn thất bại; build 0/0, test 16/16.
- **Step 2A — Nền UI/theme/điều hướng (2026-11-28):** `WidgetCard` + trạng thái
  Loading/Content/Error/Locked trong DesignSystem; `IThemeService`
  (`ThemeService` bọc `ThemeManager`, map `System`); `NavigationRequest` +
  `ModuleNavigationService.Navigate` (giữ `SelectModule` cũ). Build 0/0.
- **Step 2B — Hợp đồng/registry/layout (2026-11-28):** `WidgetDescriptor`
  (owner Standalone/Module), `WidgetInstance`, `DashboardLayout` (schema version),
  `IWidget` (Activate/Refresh/Deactivate/Dispose), `WidgetRegistry` (chặn ID
  trùng), `DashboardLayoutStore` (JSON nguyên tử, giữ provider thiếu, từ chối
  version mới). Build 0/0, test 23/23.
- **Step 2C — Home/widget (2026-11-28):** `DashboardView` (thư viện widget
  inline, lưới ô động theo manifest, kéo-thả di chuyển và kéo góc đổi cỡ, toolbar
  đổi cỡ/xóa, xác nhận xóa, khôi phục mặc định); `WidgetHost`/`WidgetTile`
  (Loading/Content/Error/Locked, retry, cô lập lỗi, cache theo `InstanceId`,
  activate/deactivate); `DashboardLayoutService` (chống va chạm, `FindFreeSlot`,
  kích thước ô động); 3 widget chuẩn Clock 4×5, Shortcuts 2×2, Greeting 5×6; lưu
  atomic sau thay đổi, file hỏng không ghi đè. Build 0/0, test 45/45.
- **Step 2D — Cài đặt & kéo-thả (2026-11-28):** `IModuleSettingsProvider` +
  `ModuleSettingsRegistry`; `DashboardSettingsWindow` riêng cho Shell và
  `ModuleSettingsWindow` riêng cho từng module; nút “Cài đặt” module nhỏ trong
  status bar góc dưới phải (status bar sẽ được bỏ ở phiên sau); QuickScan chuyển sang
  `QuickScanSettingsProvider`/`QuickScanSettingsView`; widget kéo-thả bằng tiêu đề,
  manifest XML trong thư mục riêng và kéo góc đổi cỡ trong min/max. Build 0/0, test 45/45.
- **Not yet authorized:** cache nâng cao và các bước sau vẫn là roadmap.

### Git handoff

Lần kiểm tra ngày 2026-11-29: branch `main`, HEAD trước thay đổi này `ead12fd`
(tách `BizNext.Widgets` + module widget). Working tree hiện có quản lý widget,
settings instance, preview Dashboard và Material Icons; các thay đổi này được
đưa vào commit P0. Không reset/checkout/ghi đè các thay đổi này.
Nhánh `feature/notes` (`32a1d59`) chứa Notes redesign + WPF-UI, **không** có
trên `main`.

## Current documentation map

- [`PROJECT_SUMMARY.md`](./PROJECT_SUMMARY.md): inventory chi tiết files,
  API/state, models/services, controls/styles và test limitations.
- [`PROJECT_TAICAUTRUC.md`](./PROJECT_TAICAUTRUC.md): roadmap và quyết định
  tái cấu trúc.
- [`docs/architecture.md`](./docs/architecture.md): module lifecycle,
  project boundaries và quy ước mở rộng.
- [`README.md`](./README.md): build/run/test quick start.
