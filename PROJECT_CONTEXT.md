# BizNext Manager — Project Context

> Living handoff: cập nhật tài liệu này khi kiến trúc, hành vi hoặc trạng thái
> dự án thay đổi. Lần đối chiếu mã nguồn gần nhất: **2026-11-30**.

## Architectural direction — Mở rộng bằng gói cài đặt (ADR-001, 2026-11-29)

- Chỉ chủ dự án phát triển module/widget/theme, nhưng mỗi thứ phải là project độc lập, đóng gói (.bizpkg), cài vào Dashboard từ file hoặc tải từ Store của Dashboard (Store làm sau khi có server).
- Hợp đồng công khai, có version: `BizNext.Contracts` (không WPF), semantic resource keys của DesignSystem, schema manifest. Mọi thứ khác là nội bộ.
- Module/widget chỉ tham chiếu Contracts và resource key. Host cung cấp DesignSystem, theme, dịch vụ DI.
- Module/widget có sẵn là gói đi kèm (bundled), dùng cùng cơ chế manifest.
- Theme pack là dữ liệu (token), không chứa mã.
- Chỉ nạp gói đã ký bằng khóa của dự án. Nạp khi khởi động. Cài/gỡ/cập nhật áp dụng sau khi khởi động lại.
- Dữ liệu người dùng của module tách khỏi gói: gỡ gói không xóa dữ liệu.
- Chưa làm: loader, installer, Store. Thứ tự sau Chặng A: spike -> loader -> installer -> theme pack -> SDK -> Store.

## Đã hoàn tất — 2026-11-30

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
- **IAppPaths & Shell wiring (Task #5):** `IAppPaths` trong `BizNext.Contracts` có
  `Root`, `ShellSettingsFile`, `UsersDirectory`, `PackagesDirectory`,
  `ThemesDirectory`, `CacheDirectory`, `LogsDirectory`, `LegacyQuickScanDirectory`,
  `GetUserDirectory(userKey)`, `GetModuleDirectory(moduleId)`. `AppPaths` trong
  `BizNext.Infrastructure`: ctor mặc định dùng LocalAppData, ctor nhận root để test,
  validation chặt segment (null/empty/./../invalid chars/ends with '.' or space),
  không tạo thư mục trong constructor. `ShellSettingsStore` nhận `IAppPaths` thay vì
  tự ghép path. `ShellComposition` đăng ký `IAppPaths` singleton, modules dùng
  instance chung. `App.xaml.cs` dùng `IAppPaths` cho shell settings lúc khởi động.
  Notes/QuickScan modules dùng `AppPaths.Root` và `LegacyQuickScanDirectory`.
  Tests: `AppPathsTests` (21 test), `ShellSettingsStoreTests` (3 test).
- Build Release 0/0; test 102/102 pass (2 flaky WidgetManagerAutomationTests pre-existing); OS smoke pass.
- **Nhánh `feat/notes-core` (task #10A, merged):** Notes lõi `BizNext.Modules.Notes/Core/` (Notebook, Note, INotesService, NotesService) dùng `IModuleStorage` SQLite (`notes.note` / `notes.notebook`, `PayloadSchemaVersion = 1`), không dùng kiểu WPF, sự kiện .NET `NotesChanged(NotesChangeKind, Guid)`; DI đăng ký ở `ShellComposition`. Test mới 13/13 pass; full suite 131/131 pass (trước #10B).
- **Nhánh `feat/notes-ui` (task #10B):** Notes giao diện `BizNext.Modules.Notes/Views/NotesView.xaml` (3 vùng: danh sách sổ & bộ lọc tag, danh sách ghi chú tìm kiếm/ghim đầu, trình sửa tiêu đề/nội dung/thẻ/ghim/xóa) + `ViewModels/` (CommunityToolkit.Mvvm 8.4.0). Tự lưu debounce 800ms, flush khi chuyển ghi chú và khi `Deactivate`/`Dispose` (`IBizNextModuleLifecycle`). Chế độ thùng rác: xem/khôi phục/xóa vĩnh viễn/dọn (xác nhận ở view). Trạng thái rỗng thân thiện, nạp danh sách bất đồng bộ, không chặn UI. `NotesModule` lazy tạo view, inject `INotesService` qua DI (bỏ TODO). Test `NotesViewModelTests` (4) pass. Shell composition dùng `IBizNextModuleLifecycle.Deactivate/Dispose` khi đóng. Full suite 135 (133 pass; 2 flaky `WidgetManagerAutomationTests` pre-existing khi chạy đầy đủ, pass khi chạy riêng).

## Next — 2026-11-30

1. **P0: rà repo công khai, đồng bộ tài liệu, CI, xóa theme chết.**
2. **P1: QuickScan ghi đè được thư mục dữ liệu; test đặc tả file PDF; logging.**
3. **P2: IModuleStorage; Notes MVP + widget; thử publish; thăng cấp service file; Contracts trung tính.**
4. **P3: sidebar tối thiểu; spike package loader; chốt tên key Fluent.\*.**
5. **Chặng B (tài khoản, quyền lợi, server) sau khi phát hành bản Free.**

## Foundation risks — cần theo dõi

- **Contract `object`:** mất type safety; lỗi view chỉ lộ khi runtime. Cần host
  adapter + contract test.
- **Plugin loader:** `Assembly.LoadFrom` chưa có version/signature/dependency
  resolution/isolation; plugin lỗi có thể ảnh hưởng host.
- **Resource key:** module dùng `DynamicResource`; thiếu key có thể mất style im
  lặng. Cần resource key contract và validation.
- **Theme/skin:** `UiSkin` là enum đóng, khó mở rộng theme pack bên thứ ba; thứ tự
  merge HighContrast/skin dễ vỡ.
- **WPF test serial:** `xunit.runner.json` ổn định nhưng che lỗi parallel và làm
  CI chậm hơn.
- **QuickScan data isolation:** fake scanner không cô lập library/PDF.
- **Docs drift:** Context/Summary/TAICA phải được cập nhật cùng lúc; lịch sử chỉ
  giữ ở TAICA.
- **UI smoke:** chưa cover toàn bộ theme/skin/plugin; cần test matrix P9.4.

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
- `BizNext.DesignSystem`: WPF semantic tokens, Light/Dark/HighContrast themes,
  4 skin Fluent/Modern/Compact/Glass, shared styles, SVG component và converters;
  `Material.Icons.WPF` 3.0.2 dùng cho icon module, widget, nút toolbar và trạng thái.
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

Đây đã có Generic Host, `IAppPaths`, module manifest/plugin loader và widget
manifest; Contracts/Infrastructure không còn WPF; `ModuleViewHost` nằm ở Shell.
QuickScan vẫn là module WPF nhưng không reference DesignSystem/Shell. Xem
[`docs/architecture.md`](./docs/architecture.md) và
[`PROJECT_TAICAUTRUC.md`](./PROJECT_TAICAUTRUC.md).

## Module and UI ownership

- BizNext.DesignSystem sở hữu reusable WPF styles, themes, components và
  tokens. Module compose views và consume shared resources; module không tạo
  local UI infrastructure dùng chung.
- **Module/widget dùng semantic resource key của BizNext.DesignSystem do host cấp
  (DynamicResource); không tự định nghĩa style dùng chung; không phụ thuộc skin
  cụ thể (Fluent/Modern/Compact/Glass).**
- Shell sở hữu Dashboard layout, navigation và lựa chọn theme/skin. Theme setting
  Light/Dark/HighContrast/System và skin Fluent/Modern/Compact/Glass nằm trong
  Dashboard settings và được lưu ở Shell settings.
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
không tự cô lập library, PDF directory hay toàn bộ QuickScan data. Dùng
`BIZNEXT_QUICKSCAN_ROOT=<dir>` để cô lập toàn bộ dữ liệu QuickScan. Không test
bằng scanner thật hay dữ liệu QuickScan thật; chỉ chạy GUI test sau khi xác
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

`tests/BizNext.Tests` là xUnit/VSTest với **105 test** hiện có: JSON storage (4),
module catalog/navigation (4, gồm sort theo `Order`), `ModuleViewHost` (1, STA:
cache/lỗi/lifecycle), QuickScan service/command (5), WPF composition (2), bước 2A
(3: navigation request, theme service, `WidgetCard` STA), bước 2B (5: registry,
owner, layout round-trip/default, schema version, instance không hợp lệ), bước
2C (layout service, `WidgetHost`, `ClockWidget`, automation, manager/settings,
OS smoke), 2D (module settings registry) và widget manifest/kích thước ô động,
**AppPaths (21), ShellSettingsStore (3)**. Test dùng temporary directories và fake
scanner; WPF tests dùng STA. QuickScan view-construction test không kích hoạt
`Loaded` hoặc quét thật.
`tests/BizNext.TestHost` là preview app cho một số component/module placeholder,
Dashboard widget với layout tạm và Shell settings; không phải QuickScan GUI harness.

Baseline lịch sử: 13/13 test trên commit gốc `42860dc`, 14/14 sau test overwrite;
1B/1C (2026-11-28) chạy `dotnet build -c Release` 0 warning/0 error và
`dotnet test` **16/16 pass**; 2A/2B (2026-11-28) **23/23 pass**; 2C (2026-11-28)
**39/39 pass**; 2D (2026-11-28) **40/40 pass**; manifest + kích thước ô động
(2026-11-28) **45/45 pass**; tách `BizNext.Widgets` + module widget (2026-11-29)
**57/57 pass**; P3.3 tách contract/host + architecture guards **61/61 pass**;
P3.4 plugin drop-in **62/62 pass**; P3.5 widget contract **63/63 pass**;
P3.6 skin token **63/63 pass**; **Task #5 IAppPaths 102/102 pass**.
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

## Refactor option B — lịch sử

Đã duyệt phương án B: tái cấu trúc từng bước, offline-first, bảo toàn dữ liệu
và hành vi QuickScan, tái sử dụng BizNext.DesignSystem. Lịch sử chi tiết
Step 0–2D đã được chuyển sang
[`PROJECT_TAICAUTRUC.md`](./PROJECT_TAICAUTRUC.md#lịch-sử-refactor-option-b).
Tại Context chỉ giữ trạng thái hiện tại và mục tiêu kế tiếp.

### Git handoff

Lần kiểm tra ngày 2026-11-30: branch `main`, HEAD đã merge `feat/app-paths` (commit "feat: IAppPaths và nối vào Shell (Task #5)"). Working tree sạch; build 0/0, test 102/102 pass.
Nhánh `feature/notes` (`32a1d59`) chứa Notes redesign + WPF-UI, **không** có trên `main`.
Tag `archive/feature-notes` **chưa tồn tại** → ghi: **bỏ, cần tạo tag archive/feature-notes trước**.
Chạy lệnh để tạo tag và xóa nhánh:
```powershell
git tag archive/feature-notes 32a1d59
git branch -d feature/notes
git push origin :feature/notes  # nếu đã push nhánh
```

## Current documentation map

- [`PROJECT_SUMMARY.md`](./PROJECT_SUMMARY.md): inventory chi tiết files,
  API/state, models/services, controls/styles và test limitations.
- [`PROJECT_TAICAUTRUC.md`](./PROJECT_TAICAUTRUC.md): roadmap và quyết định
  tái cấu trúc.
- [`docs/architecture.md`](./docs/architecture.md): module lifecycle,
  project boundaries và quy ước mở rộng.
- [`README.md`](./README.md): build/run/test quick start.
