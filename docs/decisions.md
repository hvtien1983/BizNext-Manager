# Architecture Decision Records

## ADR-001: Mở rộng bằng gói cài đặt (.bizpkg) — 2026-11-29

**Status:** Accepted

**Context:** Cần cho phép mở rộng Dashboard bằng module/widget/theme do chủ dự án phát hành và sau này bên thứ ba qua Store. Phải tách hợp đồng công khai khỏi triển khai nội bộ.

**Decision:**

- Chỉ chủ dự án phát triển module/widget/theme, nhưng mỗi thứ phải có thể là project độc lập, đóng gói (.bizpkg), cài vào Dashboard từ file hoặc tải từ Store của Dashboard (Store làm sau khi có server).
- Hợp đồng công khai, có version: `BizNext.Contracts` (không WPF), semantic resource keys của DesignSystem, schema manifest. Mọi thứ khác là nội bộ.
- Module/widget chỉ tham chiếu Contracts và resource key. Host cung cấp DesignSystem, theme, dịch vụ DI.
- Module/widget có sẵn là gói đi kèm (bundled), dùng cùng cơ chế manifest.
- Theme pack là dữ liệu (token), không chứa mã.
- Chỉ nạp gói đã ký bằng khóa của dự án. Nạp khi khởi động. Cài/gỡ/cập nhật áp dụng sau khi khởi động lại.
- Dữ liệu người dùng của module tách khỏi gói: gỡ gói không xóa dữ liệu.
- Chưa làm: loader, installer, Store. Thứ tự sau Chặng A: spike -> loader -> installer -> theme pack -> SDK -> Store.

**Consequences:**
- Module/widget không được reference `BizNext.DesignSystem`, `BizNext.Shell`, `BizNext.Infrastructure` (trừ Contracts).
- Host chịu trách nhiệm cung cấp theme, DI, resource dictionary.
- Cần thiết kế signature verification, manifest schema versioning, dependency resolution cho loader/installer.

---

## ADR-002: Notes dùng DesignSystem — 2026-11-29

**Status:** Accepted

**Context:** Nhánh `feature/notes` từng dùng WPF-UI cho Notes redesign. Cần quyết định hướng đi cho Notes trên `main`.

**Decision:**

- Notes dùng `BizNext.DesignSystem` như mọi module khác. Không dùng WPF-UI.
- Nhánh `feature/notes` được lưu bằng tag `archive/feature-notes` rồi bỏ.

**Consequences:**
- Cần tạo tag `archive/feature-notes` từ commit `32a1d59` trước khi xóa nhánh `feature/notes`.
- Notes module trên `main` sẽ implement view dùng DesignSystem resource keys (DynamicResource) và Material.Icons.WPF.