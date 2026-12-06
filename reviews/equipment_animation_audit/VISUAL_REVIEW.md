# Visual review — two playable students

Mức độ phản ánh khả năng đọc hình trong gameplay. Đề xuất ở đây là phương án để duyệt.

| Mức | Trang bị và khung | Quan sát | Nguyên nhân và đề xuất |
| --- | --- | --- | --- |
| Cao | Air gun W4 + Energy armor A3, bắn phải, 03 / 120 ms. [Nam](animation_frames/male/air-gun-energy/fire/right/03.png) · [Nữ](animation_frames/female/air-gun-energy/fire/right/03.png) | Nòng chĩa sang phải nhưng vệt khí xanh trắng xuất hiện ở ngang eo và kéo về phía sau. Điểm phát hình ảnh khó nối với nòng. | **Đã xác minh:** LineRenderer sinh từ gốc player, còn nòng nằm trong sprite tay–súng ở phía trước. Ưu tiên duyệt một điểm phát VFX theo nòng, giữ điểm bắt đầu truy vết va chạm hiện có. |
| Vừa | Mighty sword W3 + Energy armor A3, vung phải, 02 / 75 ms. [Nam](animation_frames/male/sword-energy/swing/right/02.png) · [Nữ](animation_frames/female/sword-energy/swing/right/02.png) | Lưỡi kiếm nhìn như mọc từ viền mũ khi giương. Cạnh sáng của kiếm và mũ chồng nhau ngay trước nhịp chém. | **Đã xác minh:** tay và kiếm là cùng một sprite, lớp 7 nằm trên mũ ở lớp 6 hướng ngang. **Cần thử:** tách đường bao lưỡi ra khỏi mũ bằng khoảng hở nhỏ hoặc chỉnh riêng pose giương trước khi đổi phối màu hay toàn bộ sheet. |
| Vừa | Energy armor A3, đứng hướng sau, 00 / 0 ms. [Nam](animation_frames/male/energy-armor/idle/up/00.png) · [Nữ](animation_frames/female/energy-armor/idle/up/00.png) | Hai mẫu có silhouette gần như giống nhau khi đội mũ. So ở cùng canvas, đồng phục hướng sau có 1.168 pixel khác nhau giữa hai mẫu, còn với Energy armor có 69 pixel khác nhau. | **Đã xác minh:** mũ thay lớp tóc và dùng chung sprite cho cả hai. Nếu cần nhận ra nhân vật từ sau, ưu tiên một đặc điểm nhỏ ở dáng mũ hoặc viền tóc thay vì thêm nhiều chi tiết vào ngực giáp. |
| Thấp | Recycle broom W2 + Metal armor A2, vung hướng sau, 04 / 200 ms. [Nam](animation_frames/male/broom-metal/swing/up/04.png) · [Nữ](animation_frames/female/broom-metal/swing/up/04.png) | Phần đầu chổi khó nhận ra ở pose hồi. Thân và mũ lớn hơn đường nét vũ khí tại khung này. | **Đã xác minh:** tay cầm sau thuộc lớp 3, mũ 6, và chổi nằm trong sprite tay. **Cần thử:** giữ ưu tiên che đúng bề sâu, tăng độ rõ của silhouette đầu chổi ở pose hồi. |
| Thấp | Plastic tube W1, đứng hướng sau, 00 / 0 ms. [Nam](animation_frames/male/tube/idle/up/00.png) · [Nữ](animation_frames/female/tube/idle/up/00.png) | Phần ống lộ cạnh tay khá nhỏ khi xem ở tỷ lệ gameplay. Icon profile cho silhouette rõ hơn. | **Đã xác minh:** icon lấy sprite vũ khí theo profile, còn pose sau lấy cụm sprite tay–ống. Nếu cần tăng phân biệt bậc từ xa, thử thêm nét sáng lớn ở đầu ống trong tư thế cầm. |

## So sánh tổng thể

- **Tỷ lệ.** Hai nhân vật có cùng vai, thân và chân. Tóc búi tạo khác biệt rõ ở góc ngang khi mặc đồng phục. Các vị trí gắn tương đương theo hướng và pose giữa hai mẫu. Ảnh [combo](contact_sheets/combinations/right.png) cho thấy chổi mang silhouette rộng, kiếm có lưỡi dài, súng có khối ngang. Ống nhựa là bậc nhỏ nhất và dễ lẫn với cẳng tay hơn khi nhìn sau.
- **Bậc giáp.** [Sheet mặt trước](contact_sheets/armor/down.png) phân biệt được ba bậc qua hình và màu của mũ, ngực. Energy armor dùng nhiều viền vàng và tương phản xanh hơn. Phần chi tiết gần sát tay vũ khí làm giảm khoảng trống dẫn mắt trong một số pose hướng ngang, đặc biệt lúc giương kiếm. Icon giáp chỉ dùng ngực giáp nên hình dáng mũ chỉ thấy khi mặc.
- **Chuyển động và lớp vẽ.** Các lớp thân, chân, mũ và vũ khí dùng cùng group sorting theo player. Hướng sau đưa tay vũ khí xuống dưới đầu/mũ. Trái và phải giữ các thông số gắn đối xứng theo flip X. Tư thế gục xoay cả group, giữ giáp và cất vũ khí theo nhánh action override. Khi nhặt, dọn cây và bón phân, đạo cụ thay vũ khí trong tay.
- **Kết hợp.** Đã đối chiếu đồng phục, từng vũ khí, từng giáp, ống + Plastic, chổi + Metal, kiếm + Energy và súng + Energy. Dữ liệu chụp cho thấy các thay đổi theo pose và hướng, chưa xác nhận các tổ hợp chéo còn lại. Trong phạm vi mẫu đã chụp, không thấy bàn tay hoặc giáp bị cắt bởi rìa camera.

## Thứ tự đề xuất sau khi duyệt

1. Duyệt vị trí phát vệt khí Air gun ở lúc khai hỏa.
2. Duyệt pose giương kiếm hướng ngang với Energy armor.
3. Quyết định có cần duy trì nét nhận diện hai nhân vật khi đội mũ hay không.
4. Nếu cần, tăng độ đọc của chổi và ống nhựa ở góc sau.
