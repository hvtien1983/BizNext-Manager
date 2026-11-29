# Prompt chuẩn hoá — Nâng cấp Sidebar/Navigation cho BizNext Manager

> Trạng thái: **lưu để triển khai sau**. Không tự động thực hiện khi chưa được duyệt.
> Mục tiêu: nâng cấp Shell/Navigation hiện đại, giữ nguyên 100% logic nghiệp vụ.

## 1. Context bắt buộc đọc trước

- IDE/Agent: VS Code + Kilo Code.
- Framework: .NET 10 (`net10.0-windows`), WPF thuần, không thêm thư viện UI ngoài.
- Kiến trúc hiện tại:
  - `src/BizNext.DesignSystem`: tokens, theme Light/Dark, styles, components.
  - `src/BizNext.Shell`: `MainWindow`, navigation, module host, settings.
  - `src/BizNext.Widgets`: widget host/layout/manifest/registry đã tách riêng.
  - `src/BizNext.Modules.*`: module nghiệp vụ; không được sửa logic lõi.
- Shell hiện dùng code-behind, không MVVM:
  - `MainWindow.xaml`: sidebar trái 236px, `ListBox` module data-driven, header 64px, `ContentControl`.
  - `MainWindow.xaml.cs`: `ModuleCatalog`, `ModuleNavigationService`, `SidebarModuleList_SelectionChanged`, `OpenDashboardSettings_Click`, `OpenModuleSettings_Click`.
  - `MinWidth=1200` hiện tại.
- Module hiện phẳng, chưa có cha/con.
- Icon sidebar hiện là ký tự text; DesignSystem chưa có bộ icon vector riêng cho navigation.

## 2. Nguyên tắc không được vi phạm

1. Không thay đổi logic nghiệp vụ, binding/command hiện có của module.
2. Không phá `ModuleCatalog`, `ModuleNavigationService`, `ContentHost`, `ModuleSettingsButton`.
3. Không sửa `BizNext.Widgets` và các module trừ khi bắt buộc.
4. Ưu tiên mở rộng DesignSystem bằng ResourceDictionary chuẩn.
5. Giữ code-behind hiện tại; không refactor sang MVVM trong lần này.
6. Mọi thay đổi phải build sạch và không làm hồi quy test hiện có.

## 3. Yêu cầu chức năng

### 3.1. NavigationDisplayMode

- `Expanded` 240px: icon + title + badge.
- `Collapsed` 64px: chỉ icon căn giữa, ẩn title, hiện ToolTip.
- `Hidden` 0px: ẩn sidebar, mở bằng Hamburger trên Top Bar.
- `IsAutoResponsive`:
  - Width >= 1200: Expanded.
  - 800 <= Width < 1200: Collapsed.
  - Width < 800: Hidden + Overlay.

### 3.2. NavigationLayoutMode

- `LeftSidebar`: sidebar dọc trái.
- `TopBar`: navigation ngang trên cùng.
- `Hybrid` mặc định: Top Bar + Left Sidebar.

### 3.3. IsOverlay

- `false` Push: sidebar co giãn Grid, đẩy nội dung.
- `true` Overlay: sidebar trượt đè, backdrop đen 40%, bấm backdrop để đóng.

### 3.4. Nested sub-menu

- Expanded: Accordion, icon mũi tên xoay 90 độ.
- Collapsed: Flyout Popup bên phải khi hover/bấm.
- Repo hiện module phẳng: giai đoạn 1 chỉ cần cấu trúc UI; dữ liệu con để trống.
- Giai đoạn 2 mới thêm `NavigationParentId`/`Group` vào metadata module.

### 3.5. Fixed behavior

- Top Bar và Sidebar cố định khi nội dung bên phải cuộn.
- Danh sách menu sidebar có ScrollViewer mảnh riêng.

## 4. DesignSystem integration

- Tái sử dụng token hiện có: màu, font, radius, spacing.
- Bổ sung gọn vào DesignSystem:
  - `Themes/Shared/NavigationStyles.xaml`
  - `Themes/Shared/Icons.xaml`
  - Đăng ký trong `Themes/App.xaml`.
- Token cần có:
  - `SidebarBackground`
  - `NavItemHoverBrush`
  - `NavItemSelectedBrush`
  - `NavIndicatorBrush`
  - `SidebarCollapsedWidth`
  - `SidebarExpandedWidth`
  - `NavigationCornerRadius`
  - `NavigationScrollViewerStyle`
- Icon dùng `StreamGeometry`; giữ glyph text làm fallback.
- Animation: `DoubleAnimation`, `CubicEase`, 200ms cho width/mũi tên.

## 5. Điều chỉnh bắt buộc cho repo hiện tại

1. Hạ `MinWidth` từ 1200 xuống 800 hoặc 900 để auto-responsive hoạt động.
2. Thay sidebar trong `MainWindow` bằng `ShellNavigation` UserControl, không viết lại toàn bộ MainWindow.
3. `ShellNavigation` dùng DependencyProperty:
   - `DisplayMode`
   - `LayoutMode`
   - `IsOverlay`
   - `IsAutoResponsive`
   - `ItemsSource`
   - `SelectedItem`
   - `HeaderContent`
4. `MainWindow` chỉ giữ:
   - `ModuleCatalog`
   - `ModuleNavigationService`
   - `ContentHost`
   - `ModuleSettingsButton`
   - `SizeChanged`
   - Hamburger/backdrop.
5. Preview toolbar đặt ở header, mặc định ẩn; không đưa vào Settings.
6. Không dùng `StaticResource` cho key có thể override; ưu tiên `DynamicResource`.
7. Kiểm tra automation name của nút Sidebar/Settings để smoke hiện tại không vỡ.

## 6. Execution plan

1. Discovery: đọc `MainWindow.xaml(.cs)`, `ShellComposition`, DesignSystem App.
2. Thêm enum + `NavigationStyles.xaml` + `Icons.xaml`.
3. Tạo `ShellNavigation` với Expanded/Collapsed/Hidden + Push/Overlay.
4. Thay sidebar MainWindow, giữ binding/command.
5. Thêm auto-responsive + preview toolbar.
6. Thêm TopBar/Hybrid.
7. Nested submenu/flyout giai đoạn 2.
8. Build, test, OS smoke.

## 7. Acceptance

- `dotnet build` 0 warning/0 error.
- `dotnet test` không hồi quy.
- OS smoke mở Dashboard/QuickScan/Settings vẫn chạy.
- Chuyển Expanded/Collapsed/Hidden/Overlay bằng preview toolbar.
- Không thay đổi logic module.

## 8. Out of scope

- Không refactor MVVM.
- Không đổi module metadata trong giai đoạn 1.
- Không sửa widget/layout.
- Không thêm thư viện UI ngoài.
- Không làm nested submenu dữ liệu thật trước khi được duyệt.