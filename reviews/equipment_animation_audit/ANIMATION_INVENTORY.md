# Player animation inventory

Mỗi tổ hợp có tám chuỗi và bốn hướng. Trái dùng sprite hướng phải với flip X, được xuất riêng để thấy hướng cầm, độ chồng lớp và bố cục thật. Nam và nữ chia sẻ thân, tay, chân, vũ khí và giáp. Mỗi mẫu có tóc, đầu và đầu nhắm mắt riêng. Giáp thay sprite ngực và tóc bằng ngực giáp và mũ, trong khi tay và chân vẫn dùng bộ phận chung.

| Trạng thái trong báo cáo | Chuỗi và thời điểm | Path thực thi |
| --- | --- | --- |
| Đứng | 12 mẫu trong chu kỳ bob khoảng 3.142 giây | ModularStudentRig2D dùng thân đứng và dịch nhẹ thân trên |
| Đi bộ | Chân tại 0, 125, 250 và 375 ms. Contact sheet có thêm mẫu dao động tay và thân ở 500, 625 và 750 ms | ModularStudentRig2D chạy bốn sprite chân ở 8 fps. Dao động tay/thân dùng đồng hồ riêng. GIF lặp một vòng sprite chân 0,5 giây |
| Đấm | 0, 80, 160, 240 ms | PrototypeVisuals2D đặt bốn nhịp đấm. Rig chọn tay đấm tương ứng 0, 2, 3 và 5 từ sheet gốc. Vệt đấm hụt ở đầu được lấy mẫu, đủ bốn sprite VFX gốc nằm trong assets |
| Vung ống nhựa, chổi, kiếm | 0, 35, 75, 120, 200 và 280 ms, kết thúc sau 320 ms | ModularWeaponRig2D chọn sáu sprite tay–vũ khí riêng của từng vũ khí. Ba vũ khí dùng chung các mốc thời gian |
| Bắn Air gun | Sáu thời điểm giống động tác vung. Vệt khí gần người được lấy mẫu từ thời điểm phát ở 120 ms | Sprite tay–súng riêng và vệt khí do PlayerAirShot2D vẽ bằng LineRenderer |
| Bị thương | 0, 83 và 166 ms trong cửa sổ phản hồi đầu | PlayerHealth2D giữ sprite đang hoạt động và áp dụng phản hồi màu theo đồng hồ bảo vệ. Trạng thái đứng vẫn hiện ở metadata. Khung đỏ và rung camera là phản hồi màn hình nằm ngoài ảnh player riêng |
| Nhặt rác | Sáu khung tại 0–550 ms, mỗi khung 110 ms | PlayerCollect2D cung cấp facing và tiến độ. ModularPlayerAction2D dựng grabber, tay đỡ túi và vị trí rác giữa miệng grabber và túi. Viên rác là đạo cụ đặt tạm trong phiên capture |
| Dọn gốc cây | Sáu khung 110 ms. Lặp chu kỳ 660 ms trong thao tác giữ 3 giây | MagicalTree2D cung cấp frame, dùng chung nhánh Collect và động tác grabber/túi |
| Bón phân | Sáu khung, mỗi khung 150 ms, tổng 900 ms | PlayerFertilize2D thay tay phải bằng sprite tay bón phân, scale theo bề ngang cổ tay áo |
| Gục | 0, 160, 320, 480, 640 và 800 ms, thêm mẫu giữ ở 960 ms | ModularPlayerAction2D dùng các góc 0°, 30°, 65° và 90°, đổi đầu nhắm mắt, sau đó giữ tư thế cuối |

## Phương pháp

- Chụp player của scene gameplay trong Play Mode. Đặt mốc trạng thái trên các component runtime rồi gọi LateUpdate theo thứ tự thật để vẽ cả hai hình dáng. Dùng cùng một camera 224×224, màu nền, vị trí gốc và tỷ lệ cho mọi khung. Ảnh và contact sheet giữ toàn bộ canvas.
- Các ảnh là mẫu tại mốc xác định, có sai số lấy mẫu khoảng 2 ms sau biên. GIF làm tròn về đơn vị 10 ms; marker trong report dùng thời gian gốc. Chuyển state được xác định từ mã runtime, các GIF minh họa chuỗi pose thay vì một lượt chơi ghi liên tục.
- Các đạo cụ, cảnh báo thế giới và UI nằm ngoài camera nhân vật. Vệt khí chỉ ghi đoạn gần nhân vật tại lúc khai hỏa; đường bay đầy đủ không nằm trong khung so sánh trang bị. Một phiên camera 2D riêng giữ nguyên sorting layer của sprite.
- Tủ đồ và chọn nhân vật dùng StudentCharacterPreview. Đây là bố cục front tĩnh, không có bộ clip riêng. Biểu tượng chính xác của tủ đồ xuất từ EquipmentArt.Icon. Báo cáo không chứa ảnh ghép lại toàn bộ cửa sổ UI.
- Nhân vật đi theo xe buýt hoặc NPC sử dụng pose đi bộ. Động tác lên xe nội suy vị trí gốc theo cung trong HomeBusJourney2D và tái dùng pose đi bộ, không có sprite nhảy riêng. Cung dịch chuyển qua cửa xe không nằm trong bộ chụp cố định gốc.
- Chỉ lớp sprite đang hiển thị được ghi trong bảng metadata. Góc thân, flip X, vị trí cục bộ, độ lệch so với gốc, scale và sorting order có trong JSON cho từng khung. Với frame tay/vũ khí liền sprite, pivot thuộc cả cụm tay–vũ khí và không có renderer lưỡi hoặc tay cầm riêng.
- Các pose chi tiết từ sheet fallback nằm trong assets với nhãn riêng. Capture chính ưu tiên bộ rig modular hiện dùng cho cả hai nhân vật.
