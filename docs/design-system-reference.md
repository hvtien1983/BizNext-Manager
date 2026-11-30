# BizNext Design System — Tài liệu tham chiếu tài nguyên & hướng dẫn viết prompt thiết kế giao diện

> Tài liệu này mô tả **chi tiết mọi tài nguyên (resources), token, style, control,
> component, converter và tiện ích** mà `src/BizNext.DesignSystem` cung cấp, kèm
> cách tiêu thụ và quy ước. Mục tiêu: một người (hoặc AI) khác đọc xong có thể tự
> viết **prompt hướng dẫn thiết kế giao diện** đúng chuẩn Design System mà không cần
> đọc lại mã nguồn.
>
> Nguồn đối chiếu: mã nguồn `src/BizNext.DesignSystem` (build gần nhất 2026-11-30).
> Mọi tên key viết đúng chính tả, phân biệt hoa/thường như trong XAML.
>
> Tài liệu liên quan: [`PROJECT_CONTEXT.md`](../PROJECT_CONTEXT.md),
> [`PROJECT_SUMMARY.md`](../PROJECT_SUMMARY.md),
> [`architecture.md`](./architecture.md).

---

## 0. Nguyên tắc cốt lõi (đọc trước khi thiết kế)

1. **Không hardcode màu/kích thước/góc bo trong view module/widget.** Luôn dùng
   `DynamicResource` trỏ tới token hoặc style của Design System.
2. **Module/widget không reference `BizNext.DesignSystem`.** Chúng chỉ tham chiếu
   `BizNext.Contracts` và dùng **semantic resource key** do Shell host cấp qua
   `DynamicResource`. Vì vậy view phải chạy được kể cả khi một key hiếm gặp bị thiếu
   (fallback hợp lý), và không được phụ thuộc skin cụ thể (Fluent/Modern/Compact/Glass).
3. **Brush theo theme phải là `DynamicResource`, không `StaticResource`.** Key có thể
   bị override bởi theme/skin; `StaticResource` sẽ "đóng băng" giá trị lúc nạp.
4. **Không tự định nghĩa style dùng chung trong module.** Tái sử dụng style của Design
   System; nếu thiếu, đề xuất bổ sung vào Design System (ResourceDictionary chuẩn).
5. **Không lặp lại title Dashboard trong view module.** Shell header đã hiển thị
   tên/mô tả module.
6. **Icon dùng `Material.Icons.WPF` 3.0.2** (enum `MaterialIconKind`), không dùng
   emoji/glyph text. Fallback mặc định là `ViewDashboardOutline`.
7. Tuân thủ WCAG AA (tương phản ≥ 4.5:1 cho chữ trên nền sáng) — token đã được
   thiết kế theo hướng này.

---

## 1. Kiến trúc nạp resource & thứ tự merge

### 1.1. Cấu trúc project

`BizNext.DesignSystem.csproj`:

- Target: `net10.0-windows`, `UseWPF=true`.
- Package: `Material.Icons.WPF` 3.0.2.
- ProjectReference: `BizNext.Contracts` (dùng enum `WidgetCardState`, `UiSkin`).

### 1.2. Dictionary gốc — `Themes/App.xaml`

`Themes/App.xaml` là **master dictionary**, merge theo thứ tự (quan trọng vì sau ghi đè trước):

1. `Themes/DesignTokens.xaml` — token nền tảng (màu, hình dạng, mật độ, spacing, motion).
2. `Themes/LightTheme.xaml` — theme mặc định (hiện là placeholder rỗng; giá trị light nằm sẵn trong `DesignTokens.xaml`).
3. Shared styles — input: `CheckBoxRadioStyles`, `SelectionStyles`, `ToggleSwitchStyles`, `InputStyles`, `PasswordBoxStyles`.
4. Shared styles — container/layout: `TabControlStyles`, `DialogStyles`.
5. Shared styles — display/feedback: `TooltipProgressStyles`, `StatusIndicatorStyles`, `VisibilityStyles`.
6. Shared styles — navigation: `NavigationMenuStyles`.
7. Shared styles — buttons/cards/data: `ButtonStyles`, `ButtonVariantStyles`, `CardStyles`, `DataGridStyles`.
8. `WidgetCardStyles` — style cho component `WidgetCard`.

> Shell nạp thêm (theo thứ tự): `DesignTokens.xaml` → `Themes/App.xaml` →
> `ShellSpecific.xaml` → `ControlStyles.xaml`, rồi chèn **theme** (Light/Dark/HighContrast)
> **trước skin**, và **skin** trước HighContrast (để HighContrast không bị ghi đè).

### 1.3. Cơ chế Theme & Skin (runtime)

- **Theme** (`Utils/ThemeManager.cs`, enum `AppTheme { Light, Dark, HighContrast }`):
  `SetTheme(theme)` thay dictionary theme trong `Application.Current.Resources.MergedDictionaries`,
  chèn **trước** skin để token skin ghi đè được (trừ HighContrast chèn sau skin).
  `ToggleTheme()` đổi Light↔Dark. `CurrentTheme` giữ theme hiện tại.
- **Skin** (`Utils/SkinManager.cs`, enum `UiSkin { Fluent, Modern, Compact, Glass }`):
  `TrySetSkin(skin)` / `SetSkin(skin)` nạp `Themes/Skins/{skin}.xaml`. Skin chỉ chứa
  **token hình dạng/mật độ** (và Glass thêm vài brush nền). `AvailableSkins` liệt kê 4 skin.
- **ThemePreference** (Contracts) = `Light, Dark, HighContrast, System`. `System` do Shell
  ánh xạ sang Light/Dark theo Windows preference.

---

## 2. Design Tokens — `Themes/DesignTokens.xaml`

Token là **foundation**. Tất cả style tham chiếu token bằng `DynamicResource`
(brush) hoặc `StaticResource` (kích thước/hình dạng không đổi theo theme).

### 2.1. Màu hành động (Action)

| Key | Light | Dark | Ghi chú |
|---|---|---|---|
| `ActionPrimaryBrush` | `#0078D4` | `#60B0FF` | Nút primary, nhấn mạnh |
| `ActionPrimaryHoverBrush` | `#106EBE` | `#7ABBFF` | Hover primary |
| `ActionPrimarySubtleBrush` | `#E7F0F9` | `#1A3A52` | Nền nhạt accent (nav tab selected) |
| `ActionDangerBrush` | `#C44747` | `#F07878` | Hành động nguy hiểm |

HighContrast ghi đè: `ActionPrimaryBrush=#FFFF00`, `ActionPrimaryHoverBrush=#FFFFFF`,
`ActionPrimarySubtleBrush=#000000`, `ActionDangerBrush=#FF8080`, thêm `ActionSuccessBrush=#00FF00`.

### 2.2. Màu chữ (Text)

| Key | Light | Dark | Dùng cho |
|---|---|---|---|
| `TextPrimaryBrush` | `#172033` | `#F3F5FA` | Chữ chính |
| `TextSecondaryBrush` | `#536078` | `#C2CAD8` | Chữ phụ, label |
| `TextMutedBrush` | `#5B6B7F` | `#A0AABD` | Chữ mờ, placeholder, disabled |
| `TextOnPrimaryBrush` | `#FFFFFF` | `#11151D` | Chữ trên nền primary |
| `TextSuccessBrush` | `#278354` | `#78D6A0` | Text thành công |
| `TextDangerBrush` | `#C44747` | `#FF8585` | Text lỗi |
| `TextWarningBrush` | `#80530C` | `#F0C66F` | Text cảnh báo |
| `TextPlaceholderBrush` | `#59667D` | `#A0AABD` | Placeholder |
| `TextIconBrush` | `#8A96AA` | `#A0AABD` | Icon |
| `TextIllustrationBrush` | `#6C8CE8` | `#9DB4FF` | Minh họa |

HighContrast: mọi text = `#FFFFFF` (trừ success `#00FF00`, warning `#FFFF00`, danger `#FF8080`).

### 2.3. Màu bề mặt (Surface — nền)

| Key | Light | Dark | Dùng cho |
|---|---|---|---|
| `SurfaceCanvasBrush` | `#F5F7FA` | `#11151D` | Nền canvas tổng |
| `SurfaceDefaultBrush` | `#FFFFFF` | `#1B2230` | Nền control/card |
| `SurfaceSubtleBrush` | `#F8FAFD` | `#202938` | Nền phụ, subtle hover |
| `SurfaceSuccessBrush` | `#F0F7F2` | `#1D3329` | Nền trạng thái success |
| `SurfaceHeaderBrush` | `#FFFFFF` | `#1B2230` | Nền header |
| `SurfacePreviewBrush` | `#FAFBFD` | `#161D28` | Nền vùng preview |
| `SurfaceHoverBrush` | `#FAFBFD` | `#273246` | Hover item |
| `SurfaceSelectedBrush` | `#EAF0FF` | `#263858` | Item được chọn |
| `SurfaceEmptyBrush` | `#F2F5FA` | `#202938` | Empty state |
| `SurfaceWarningBrush` | `#FFF7E8` | `#3B301C` | Nền cảnh báo |

HighContrast: các surface = `#000000`; hover `SurfaceHoverBrush=#1AFFFFFF`;
selected `SurfaceSelectedBrush=#33FFFF00`. (HighContrast còn khai báo
`SurfaceErrorBrush`, `SurfaceSubtleHoverBrush`, `TextDisabledBrush`.)

### 2.4. Trạng thái & viền (Status / Border)

| Key | Light | Dark |
|---|---|---|
| `StatusDotBrush` | `#35A66F` | `#5CC88A` |
| `BorderDefaultBrush` | `#E5E9F0` | `#384254` |
| `BorderSubtleBrush` | `#EEF0F4` | `#2D3646` |
| `BorderHeaderBrush` | `#E9EDF3` | `#2D3646` |
| `BorderPreviewBrush` | `#E8ECF3` | `#343F52` |
| `BorderFocusBrush` | `#0078D4` | `#60B0FF` |
| `BorderWarningBrush` | `#F4D9A6` | `#6A542C` |

HighContrast: mọi border = `#FFFFFF`, `BorderFocusBrush=#FFFF00` (và `BorderSoftBrush`,
`BorderStrongBrush` cũng `#FFFFFF`).

### 2.5. Hình dạng (Corner Radius)

| Key | Light (mặc định) | Ghi chú |
|---|---|---|
| `ControlCornerRadius` | `4` | Control (button, input, checkbox...) |
| `CardCornerRadius` | `8` | Card |
| `OverlayCornerRadius` | `8` | Overlay/dialog |
| `PillCornerRadius` | `999` | Viên thuốc |

### 2.6. Mật độ (Density — Compact)

| Key | Light | Ghi chú |
|---|---|---|
| `CompactControlHeight` | 36 | Cao control |
| `CompactSecondaryButtonHeight` | 34 | Cao nút phụ |
| `CompactPrimaryButtonHeight` | 38 | Cao nút chính |
| `CompactCardPadding` | 10 | Padding card |
| `CompactSectionGap` | 12 | Khoảng cách section |
| `CompactFieldGap` | 12 | Khoảng cách field |
| `CompactLabelFontSize` | 12 | Font label |
| `CompactControlFontSize` | 12 | Font control |
| `CompactCaptionFontSize` | 12 | Font caption |

### 2.7. Spacing (thang 4px)

`Spacing2XSmall=4`, `SpacingXSmall=8`, `SpacingSmall=12`, `SpacingMedium=16`,
`SpacingLarge=20`, `SpacingXLarge=24` (kiểu `Thickness`).

### 2.8. Motion & Focus

- `MotionDurationEnter=83`, `MotionDurationMedium=167`, `MotionDurationExit=250` (`Int32`, ms).
- `FocusRingStrokeThickness=2` (`Thickness`) — viền focus dày hơn border.

---

## 3. Skins — `Themes/Skins/*.xaml`

Skin **chỉ override token hình dạng/mật độ** (Glass thêm brush nền). Cùng bộ key,
khác giá trị → đổi mật độ/bo góc toàn app mà không sửa style.

| Token | Fluent | Modern | Compact | Glass |
|---|---|---|---|---|
| `ControlCornerRadius` | 4 | 8 | 3 | 8 |
| `CardCornerRadius` | 10 | 16 | 8 | 16 |
| `OverlayCornerRadius` | 8 | 12 | 6 | 12 |
| `CompactControlHeight` | 36 | 40 | 30 | 40 |
| `CompactSecondaryButtonHeight` | 34 | 38 | 28 | 38 |
| `CompactPrimaryButtonHeight` | 38 | 42 | 32 | 42 |
| `CompactCardPadding` | 10 | 14 | 8 | 14 |
| `CompactSectionGap` | 12 | 16 | 8 | 16 |
| `CompactFieldGap` | 12 | 16 | 8 | 16 |
| `CompactLabelFontSize` | 12 | 13 | 11 | 13 |
| `CompactControlFontSize` | 12 | 12 | 11 | 12 |
| `CompactCaptionFontSize` | 11 | 11 | 10 | 11 |

Glass override thêm (bán trong suốt):
`SurfaceCanvasBrush=#1FFFFFFF`, `SurfaceDefaultBrush=#E6FFFFFF`,
`SurfaceHeaderBrush=#CCFFFFFF`, `SurfaceHoverBrush=#F2FFFFFF`,
`SurfaceSelectedBrush=#D9E8F0FE`, `BorderDefaultBrush=#33000000`, `BorderSoftBrush=#1F000000`.

> Ý nghĩa: **Fluent** = mặc định cân bằng; **Modern/Glass** = bo góc lớn, thoáng;
> **Compact** = chật, nhỏ, nhiều thông tin.

---

## 4. Shared Styles — theo nhóm

Tất cả style dưới đây nằm trong `Themes/Shared/`. Cột "Target" là kiểu control áp dụng.

### 4.1. Buttons — `ButtonStyles.xaml` & `ButtonVariantStyles.xaml`

| Key | Target | Mô tả |
|---|---|---|
| `PrimaryButton` | Button | Nút chính, nền `ActionPrimaryBrush`, chữ `TextOnPrimaryBrush`, cao `CompactPrimaryButtonHeight`, bo `ControlCornerRadius`. Hover sáng hơn, pressed opacity 0.86, focus viền 2px, disabled opacity 0.48. |
| `SecondaryButton` | Button | Nút phụ viền 1px, nền `SurfaceDefaultBrush`, chữ `TextSecondaryBrush`, cao `CompactSecondaryButtonHeight`. |
| `StatusBarButton` | Button | Nút nhỏ 24px, nền trong suốt, chữ caption, dùng ở status bar. |
| `Fluent.Button` | Button | Bản "Fluent 2" của primary (giống `PrimaryButton`). |
| `Fluent.Button.Primary` | Button | Alias của `Fluent.Button`. |
| `Fluent.Button.Secondary` | Button | Bản Fluent của `SecondaryButton`. |
| `Fluent.Button.Subtle` | Button | Nút trong suốt, chỉ hiện nền khi hover (`SurfaceSubtleBrush`). |
| `Fluent.Button.ListItemReveal` | Button | Nút 28×28, chữ danger, **ẩn** cho tới khi hover/focus ListBoxItem cha (dùng cho nút xóa trong list). |

> Khuyến nghị: view mới ưu tiên họ `Fluent.Button.*`. Giữ `PrimaryButton`/`SecondaryButton`
> cho tương thích ngược.

### 4.2. Cards & Label — `CardStyles.xaml`

| Key | Target | Mô tả |
|---|---|---|
| `SectionCard` | Border | Card nền `SurfaceDefaultBrush`, viền `BorderDefaultBrush`, bo `CardCornerRadius`, padding `CompactCardPadding`. |
| `FieldLabel` | TextBlock | Label field: font `CompactLabelFontSize`, SemiBold, chữ `TextSecondaryBrush`, margin dưới 5px. |

### 4.3. Checkbox & Radio — `CheckBoxRadioStyles.xaml`

| Key | Target | Mô tả |
|---|---|---|
| `Fluent.CheckBox` | CheckBox | Ô vuông 18px bo `ControlCornerRadius`; checked → nền `ActionPrimaryBrush` + dấu ✓; indeterminate → gạch ngang; hover/focus/disabled đầy đủ. |
| `Fluent.RadioButton` | RadioButton | Vòng tròn 18px; checked → chấm trong `ActionPrimaryBrush`; hover/focus/disabled đầy đủ. |

### 4.4. Selection (Combo/List/Menu) — `SelectionStyles.xaml`

| Key | Target | Mô tả |
|---|---|---|
| `Fluent.ComboBox` | ComboBox | Cao `CompactControlHeight`, viền 1px, popup bo góc, item dùng `Fluent.ComboBoxItem`, mũi tên `Path`, focus 2px. |
| `Fluent.ComboBoxItem` | ComboBoxItem | Item padding 10,8; hover `SurfaceHoverBrush`; selected `SurfaceSelectedBrush`; focus viền. |
| `Fluent.ComboBoxItem.AddNew` | ComboBoxItem | Item "thêm mới": khi `IsAddNew=True` → chữ `ActionPrimaryBrush` + viền trên `BorderSubtleBrush`. |
| `Fluent.ListBox` | ListBox | Nền trong suốt, không viền, cuộn dọc auto. |
| `Fluent.ListBox.Item` | ListBoxItem | Item padding 6, margin 4; hover/selected/focus. |
| `Fluent.MenuItem` | MenuItem | Foreground `TextPrimaryBrush`, padding 12,7, MinWidth 150. |

Converter đi kèm: `ComboBoxSelectedItemTextConverter` (xem §6).

### 4.5. Toggle — `ToggleSwitchStyles.xaml`

| Key | Target | Mô tả |
|---|---|---|
| `Fluent.ToggleButton` | ToggleButton | Nút bật/tắt: unchecked nền `SurfaceDefaultBrush`; checked nền `ActionPrimaryBrush` + chữ `TextOnPrimaryBrush`; hover/pressed/focus/disabled đầy đủ. |

### 4.6. Input — `InputStyles.xaml` & `PasswordBoxStyles.xaml`

| Key | Target | Mô tả |
|---|---|---|
| `InputTextBox` | TextBox | Cao `CompactControlHeight`, padding 9,0, viền 1px, focus `BorderFocusBrush`, disabled opacity 0.55. |
| `Fluent.PasswordBox` | PasswordBox | Giống `InputTextBox` (chỉ visual; WPF PasswordBox không bind được `Password` — dùng attached behavior nếu cần). |

### 4.7. Tab — `TabControlStyles.xaml`

| Key | Target | Mô tả |
|---|---|---|
| `Fluent.TabControl` | TabControl | Header strip + content, viền trên `BorderSubtleBrush`. |
| `Fluent.TabControl.ContentHost` | TabControl | Biến thể chỉ hiển thị content (không header) — dùng khi header nằm ngoài. |
| `Fluent.TabItem` | TabItem | Tab ngang, padding 12,10; hover `SurfaceHoverBrush`; selected → chữ `ActionPrimaryBrush` + gạch dưới 2px `ActionPrimaryBrush`; focus/disabled. |

### 4.8. Dialog — `DialogStyles.xaml`

| Key | Target | Mô tả |
|---|---|---|
| `Fluent.Dialog` | ContentControl | Khung dialog bo `OverlayCornerRadius`, nền `SurfaceDefaultBrush`, viền `BorderDefaultBrush`, padding 20. (Không phải Window; dùng làm overlay ContentControl, hoặc base cho custom Window.) |
| `Fluent.DialogButtonPanel` | StackPanel | Hàng nút ngang, canh phải, margin trên 20 — dùng chứa nút OK/Cancel. |

> Dialog thật nên là `Window` với `Owner` + `ShowDialog()`, nút dùng `Fluent.Button.Primary/Secondary`.

### 4.9. Navigation — `NavigationMenuStyles.xaml`

| Key | Target | Mô tả |
|---|---|---|
| `Fluent.NavigationMenu.Item` | RadioButton | Item sidebar dọc: padding 12,10, margin 4,2; hover `SurfaceHoverBrush`; checked → nền `SurfaceSelectedBrush` + viền trái 2px `ActionPrimaryBrush` + chữ `ActionPrimaryBrush`. |
| `Fluent.Navigation.Tab` | RadioButton | Tab điều hướng ngang: padding 12,9; checked → nền `ActionPrimarySubtleBrush` + chữ `ActionPrimaryBrush`. |

Converter đi kèm: `MaterialIconKindConverter` (xem §6).

### 4.10. DataGrid — `DataGridStyles.xaml`

| Key | Target | Mô tả |
|---|---|---|
| `LibraryDataGrid` | DataGrid | Read-only, single row select, không gridlines, `RowHeight=28`, header cao 36, alternating row `SurfaceHoverBrush`, cột sort được. |
| `LibraryDataGridRow` | DataGridRow | Row hover `SurfaceHoverBrush`; nếu `IsFolder=True` → nền `SurfaceSubtleBrush` + SemiBold; selected `SurfaceSelectedBrush`. |

### 4.11. Status & Tooltip & Progress — `StatusIndicatorStyles.xaml` & `TooltipProgressStyles.xaml`

| Key | Target | Mô tả |
|---|---|---|
| `Fluent.StatusIndicator.Success` | Border | Nền `SurfaceSuccessBrush`, viền `TextSuccessBrush`, bo control, padding 8,6. |
| `Fluent.StatusIndicator.Warning` | Border | Nền `SurfaceWarningBrush`, viền `TextWarningBrush`. |
| `Fluent.StatusIndicator.Error` | Border | Nền `SurfaceDefaultBrush`, viền `TextDangerBrush`. |
| `Fluent.StatusText` | TextBlock | Font caption, SemiBold, căn giữa dọc. |
| `Fluent.StatusText.Success` / `.Warning` / `.Error` | TextBlock | Màu chữ tương ứng. |
| `Fluent.StatusText.Dynamic` | TextBlock | Tự đổi màu theo `Tag` = `Success`/`Warning`/`Error`; mặc định `TextMutedBrush`. |
| `Fluent.StatusIcon.Dynamic` | MaterialIcon | Tương tự, cho `MaterialIcon`. |
| `Fluent.ToolTip` | ToolTip | Nền `TextPrimaryBrush`, chữ `TextOnPrimaryBrush`, bo control, padding 8,6. |
| `Fluent.ProgressBar` | ProgressBar | Cao 4px, track `SurfaceSubtleBrush`, fill `ActionPrimaryBrush`, bo 2. |

### 4.12. Visibility helpers — `VisibilityStyles.xaml`

| Key | Target | Hành vi |
|---|---|---|
| `Fluent.Visibility.VisibleWhenNull` | FrameworkElement | Ẩn mặc định; hiện khi `Tag == null`. |
| `Fluent.Visibility.VisibleWhenNotNull` | FrameworkElement | Hiện mặc định; ẩn khi `Tag == null`. |
| `Fluent.Visibility.VisibleWhenZero` | FrameworkElement | Ẩn mặc định; hiện khi `Tag == "0"`. |

> Dùng bằng cách đặt `Style="{DynamicResource ...}"` và gán `Tag` (string) theo trạng thái.

---

## 5. Components (control WPF tùy biến)

### 5.1. `SvgIcon` — `Components/SvgIcon.cs`

- Kế thừa `FrameworkElement`; vẽ hình học từ file SVG (chỉ hỗ trợ `path`, 1 cấp `g`,
  `transform` dạng `translate(...) scale(...)`; **không** lồng group, không DTD).
- Dependency properties:
  - `Source` (`string`): đường dẫn `pack://...` hoặc đường dẫn tương đối trong
    `BizNext.DesignSystem` (chuẩn hóa lowercase, chặn `..`). Cache theo `Source`.
  - `Foreground` (`Brush`): màu tô (mặc định `Black`).
- Dùng cho icon vector tĩnh đi kèm module (QuickScan có asset SVG riêng).

### 5.2. `WidgetCard` — `Components/WidgetCard.cs`

- Kế thừa `ContentControl`; style key `WidgetCard` trong `WidgetCardStyles.xaml`.
- Dependency properties: `State` (`WidgetCardState`), `Header` (`object`),
  `Icon` (`object`), `Message` (`string`), `RetryCommand` (`ICommand`).
- 4 trạng thái (`WidgetCardState`: `Loading`, `Content`, `Error`, `Locked`):
  - **Content**: hiển thị `Content`.
  - **Loading**: ProgressBar vô định + "Đang tải…".
  - **Error**: `Message` (đỏ) + nút "Thử lại" (`PrimaryButton`, bind `RetryCommand`).
  - **Locked**: icon `LockOutline` + `Message` (xám).
- Header: icon + tiêu đề (SemiBold 13). Dùng cho Dashboard/widget host.

---

## 6. Converters — `Converters/`

| Key (x:Key) | Class | Loại | Công dụng |
|---|---|---|---|
| `ComboBoxSelectedItemTextConverter` | `ComboBoxSelectedItemTextConverter` | `IMultiValueConverter` | Hiển thị text item đang chọn của ComboBox (hỗ trợ `DisplayMemberPath` lồng nhau, `ContentControl.Content`). |
| `EnumToStringConverter` | `EnumToStringConverter` | `IValueConverter` | `value.ToString()` (một chiều). |
| `MaterialIconKindConverter` | `MaterialIconKindConverter` | `IValueConverter` | String → `MaterialIconKind` (fallback `ViewDashboardOutline`). |

Các converter được khai báo sẵn trong dictionary tương ứng (`SelectionStyles`,
`StatusIndicatorStyles`, `NavigationMenuStyles`) — có thể dùng `StaticResource` theo key.

---

## 7. Utils (API C#)

| Class | API | Ghi chú |
|---|---|---|
| `ThemeManager` (static) | `AppTheme CurrentTheme`, `SetTheme(AppTheme)`, `ToggleTheme()` | Enum `AppTheme { Light, Dark, HighContrast }`. Chèn theme trước skin (trừ HighContrast). |
| `SkinManager` (static) | `UiSkin CurrentSkin`, `IReadOnlyList<UiSkin> AvailableSkins`, `bool TrySetSkin(UiSkin)`, `void SetSkin(UiSkin)` | Enum `UiSkin { Fluent, Modern, Compact, Glass }`. `TrySetSkin` trả false nếu enum không hợp lệ; `SetSkin` ném `ArgumentOutOfRangeException`. |
| `MaterialIconKindMapper` (static) | `MaterialIconKind ToKind(string?)` | Parse enum Material (ignore case), fallback `ViewDashboardOutline`. |

---

## 8. Icon — Material.Icons.WPF 3.0.2

- Dùng `MaterialIcon` với `Kind` là enum `MaterialIconKind` (rất nhiều tên icon).
- Module metadata `Icon` là **tên enum Material** (string) → host map bằng
  `MaterialIconKindConverter` / `MaterialIconKindMapper`; fallback `ViewDashboardOutline`.
- Không dùng emoji/glyph; mọi icon sidebar/module/widget/toolbar/trạng thái dùng Material.
- `Fluent.StatusIcon.Dynamic` đổi màu icon theo `Tag` trạng thái.

---

## 9. Style chỉ có ở Shell (tham khảo — KHÔNG phải Design System)

Các key này do `BizNext.Shell` định nghĩa (không nằm trong Design System), nêu để phân biệt:

- `ShellSpecific.xaml`: `SidebarNavigationButton` (RadioButton), `SidebarActionButton`
  (Button), `DashboardModuleCard` (Button).
- `ControlStyles.xaml`: `SettingsThemeOption` (RadioButton cho lựa chọn theme trong settings).

> Khi viết view **module/widget**, không dùng các key Shell-only. Chỉ dùng token +
> style Design System (§2–§8).

---

## 10. Bảng tra nhanh theo nhu cầu thiết kế

| Nhu cầu | Dùng |
|---|---|
| Nút chính | `Fluent.Button.Primary` (hoặc `PrimaryButton`) |
| Nút phụ / viền | `Fluent.Button.Secondary` |
| Nút ít nhấn / icon | `Fluent.Button.Subtle` |
| Nút xóa trong list (ẩn tới hover) | `Fluent.Button.ListItemReveal` |
| Ô nhập 1 dòng | `InputTextBox` |
| Ô mật khẩu | `Fluent.PasswordBox` |
| Chọn 1 trong danh sách (dropdown) | `Fluent.ComboBox` (+ `Fluent.ComboBoxItem`) |
| Danh sách dọc chọn 1 | `Fluent.ListBox` (+ `Fluent.ListBox.Item`) |
| Bật/tắt | `Fluent.ToggleButton` |
| Nhiều lựa chọn | `Fluent.CheckBox` |
| Chọn 1 nhóm | `Fluent.RadioButton` |
| Thẻ nội dung | `SectionCard` (Border) |
| Label field | `FieldLabel` |
| Tabs ngang | `Fluent.TabControl` + `Fluent.TabItem` |
| Bảng dữ liệu | `LibraryDataGrid` (+ `LibraryDataGridRow`) |
| Thông báo trạng thái | `Fluent.StatusIndicator.*` + `Fluent.StatusText.*` |
| Tooltip | `Fluent.ToolTip` |
| Thanh tiến trình | `Fluent.ProgressBar` |
| Ẩn/hiện theo `Tag` | `Fluent.Visibility.*` |
| Điều hướng sidebar | `Fluent.NavigationMenu.Item` |
| Điều hướng ngang | `Fluent.Navigation.Tab` |
| Khung dialog | `Fluent.Dialog` + `Fluent.DialogButtonPanel` |
| Icon vector tĩnh | `SvgIcon` |
| Thẻ widget 4 trạng thái | `WidgetCard` |
| Màu chữ/nền/viền | Token `Text*Brush` / `Surface*Brush` / `Border*Brush` |
| Khoảng cách | `Spacing*` |
| Bo góc | `ControlCornerRadius` / `CardCornerRadius` / `OverlayCornerRadius` / `PillCornerRadius` |
| Chiều cao control | `CompactControlHeight` / `Compact*ButtonHeight` |

---

## 11. Quy ước tiêu thụ (checklist khi thiết kế UI)

- [ ] Mọi brush dùng `DynamicResource` trỏ token (`Action*`, `Text*`, `Surface*`, `Border*`).
- [ ] Control dùng style Design System (không tự template lại từ đầu nếu đã có).
- [ ] Kích thước/bo góc lấy từ token (`Compact*`, `*CornerRadius`), không số ma thuật.
- [ ] Khoảng cách dùng `Spacing*`; không hardcode margin/padding tùy tiện.
- [ ] Icon dùng `MaterialIcon` + `MaterialIconKind`; fallback `ViewDashboardOutline`.
- [ ] Trạng thái (loading/error/empty/locked) có UI rõ ràng; dùng `WidgetCard` cho widget.
- [ ] Không phụ thuộc skin cụ thể; không dùng key Shell-only trong module.
- [ ] Hỗ trợ bàn phím: focus ring theo `BorderFocusBrush`; nút có `AutomationName` khi cần test.
- [ ] Text đủ tương phản (token đã lo); không đặt chữ `TextMuted` trên nền `SurfaceMuted`…)
- [ ] Dialog là `Window` có `Owner`, nút theo `Fluent.Button.*`, icon `Assets/icon.ico`.

---

## 12. Mẫu prompt thiết kế giao diện (template)

Dùng khung sau để tạo prompt cho AI/đồng nghiệp. Điền các mục `[...]`.

```text
Bạn đang thiết kế giao diện WPF (.NET 10) cho module/widget của BizNext Manager.
BẮT BUỘC dùng BizNext Design System, KHÔNG hardcode màu/kích thước, KHÔNG tự tạo
style dùng chung, KHÔNG dùng key Shell-only.

Bối cảnh:
- Loại màn hình: [Dashboard module / Widget / Dialog / Settings / List-Detail ...]
- Mục đích: [mô tả ngắn chức năng]
- Dữ liệu hiển thị: [các trường, trạng thái rỗng/loading/error]

Tài nguyên Design System được phép dùng:
- Màu: token Action*/Text*/Surface*/Border* (DynamicResource).
- Style: [chọn từ §4/§10, ví dụ Fluent.Button.Primary, InputTextBox, SectionCard,
  Fluent.TabControl + Fluent.TabItem, LibraryDataGrid, Fluent.StatusIndicator.* ...]
- Component: [WidgetCard / SvgIcon nếu cần]
- Icon: MaterialIconKind [tên enum], fallback ViewDashboardOutline.
- Khoảng cách/bo góc: Spacing*, *CornerRadius, Compact*.

Yêu cầu bố cục:
- [Cấu trúc vùng: header / sidebar / content / footer ...]
- [Responsive: Expanded/Collapsed/Hidden nếu là navigation]

Trạng thái cần xử lý:
- Loading: [mô tả]
- Empty: [mô tả]
- Error: [mô tả + nút Thử lại dùng PrimaryButton]
- Disabled/locked: [mô tả]

Ràng buộc:
- Brush theo theme phải là DynamicResource; không StaticResource cho key override được.
- Không lặp title Dashboard trong view module.
- Mọi Window mới: Icon="Assets/icon.ico", dialog set Owner.
- Giữ logic/binding hiện có; chỉ mô tả phần trình bày.

Đầu ra mong đợi:
- [Danh sách file XAML cần tạo/sửa + resource key dùng]
- [Bố cục tóm tắt + bảng ánh xạ control → style key]
```

### Ví dụ prompt điền sẵn (Widget thời tiết)

```text
Bạn đang thiết kế widget "Thời tiết" cho Dashboard BizNext Manager (WPF .NET 10).
BẮT BUỘC dùng BizNext Design System; không hardcode màu/kích thước; không dùng key Shell-only.

Bối cảnh:
- Loại: Widget hiển thị trong ô lưới Dashboard (WidgetCard).
- Dữ liệu: thành phố, nhiệt độ, mô tả, icon thời tiết; trạng thái loading/error/locked.

Tài nguyên:
- Style: WidgetCard (component) cho khung; SectionCard nếu cần card con;
  Fluent.StatusText.* cho dòng trạng thái; Fluent.Button.Subtle cho nút làm mới.
- Màu: Text Primary/Secondary/Muted, Action Primary, Surface Default/Subtle (DynamicResource).
- Icon: MaterialIconKind (ví dụ WeatherSunny), fallback ViewDashboardOutline.
- Khoảng cách: Spacing*; bo góc CardCornerRadius.

Yêu cầu:
- Header: icon + tên thành phố (WidgetCard.Header/Icon).
- Thân: nhiệt độ lớn (TextPrimary), mô tả (TextSecondary).
- Loading: WidgetCard.State=Loading. Error: State=Error + RetryCommand. Locked: State=Locked.
- Không lặp title Dashboard.

Đầu ra: mô tả XAML dùng WidgetCard + binding, bảng control→style, danh sách token dùng.
```