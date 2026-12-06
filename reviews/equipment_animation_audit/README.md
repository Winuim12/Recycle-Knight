# Equipment & Armor Visual and Animation Audit

**Task 12 · Hai nhân vật chơi được · Chờ duyệt**

Mở [index.html](index.html) trực tiếp trong trình duyệt để so sánh nam và nữ. Chọn tổ hợp, trạng thái và hướng. Bấm vào khung để mở PNG nguyên kích thước. Phần điểm gắn hiển thị các lớp sprite đang vẽ và thông số lấy từ Unity.

| Nội dung | Vị trí |
| --- | --- |
| Danh mục, ID, bậc, kích thước, PPU và nguồn | [EQUIPMENT_INVENTORY.md](EQUIPMENT_INVENTORY.md) |
| Trạng thái, thời lượng và phương pháp chụp | [ANIMATION_INVENTORY.md](ANIMATION_INVENTORY.md) |
| Nhận xét, bằng chứng và điều chỉnh đề xuất | [VISUAL_REVIEW.md](VISUAL_REVIEW.md) |
| Sheet nguồn nguyên bản, sprite rời và icon | [assets](assets/) |
| Contact sheet bậc trang bị, tổ hợp và animation | [contact_sheets](contact_sheets/) |
| PNG Unity riêng theo mẫu và khung | [Nam](animation_frames/male/) · [Nữ](animation_frames/female/) |
| GIF tham chiếu | [Nam](animated_previews/male/) · [Nữ](animated_previews/female/) |
| Dữ liệu vị trí, scale, rotation, pivot và sorting | [runtime_captures](runtime_captures/) |

Gói review gồm 5.024 khung PNG từ Unity, 768 chuỗi GIF theo mẫu/hướng/tổ hợp/trạng thái, 335 mục sprite xuất theo tọa độ Unity và 32 sheet nguồn sao chép nguyên bản. Có 12 tổ hợp cho mỗi nhân vật, gồm đồng phục, từng vũ khí, từng giáp và bốn tổ hợp đại diện. Các nguồn dùng chung có ký hiệu riêng.

Grabber, túi và tay bón phân được đưa vào vì chúng hiển thị trên người chơi. Vật phẩm hồi máu trong túi và thiết bị đặt tại trạm không có lớp trang bị gắn lên hai mẫu trong bộ rig này.

Giữ nguyên cấu trúc thư mục khi chuyển gói để các liên kết HTML tương đối hoạt động. Gói nằm ngoài Unity Assets. Map 2 chỉ cung cấp phiên Play Mode có player thật để chạy bộ render, và camera kiểm tra chỉ vẽ player cùng đạo cụ của động tác đang xét.
