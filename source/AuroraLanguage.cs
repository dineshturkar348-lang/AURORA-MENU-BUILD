using System;
using System.Collections;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        // 0 English, 1 Indonesian, 2 Vietnamese, 3 Thai,
        // 4 Turkish, 5 Arabic, 6 Simplified Chinese, 7 Portuguese.
        public static int MzLanguage=0;
        public static bool MzChooseLanguage;
        public static Hashtable MzTranslations,MzLocalized;
        public static string[] MzLanguageNames={"English","Indonesia","Tiếng Việt","ไทย","Türkçe","العربية","中文","Português"};
        public static void MzLanguageInit()
        {
            MzEmbeddedRightsNotice=MzRightsNotice();MzEmbeddedRightsContextNotice=MzRightsContextNotice();
            string s=PlayerPrefs.GetString("Aurora.Language.V1","0");
            int n;MzLanguage=Int32.TryParse(s,out n)&&n>=0&&n<8?n:0;
            MzChooseLanguage=false;
        }
        public static void MzSetLanguage(int language)
        {
            if(language<0||language>=8)return;
            MzLanguage=language;MzChooseLanguage=false;
            PlayerPrefs.SetString("Aurora.Language.V1",language.ToString());
            MzChanceLabel=null;MzResetCounts();MzNextEsp=0;
            // Force dynamic font fallback to repopulate for Thai/Arabic/Chinese.
            MzFont=null;MzStrongFont=null;
        }
        public static string MzUiText(string input)
        {
            if(input==null||MzLanguage==0)return input;
            if(MzLocalized==null)MzTranslationInit();
            if(input.StartsWith("Fov Size  "))return MzUiText("Fov Size")+input.Substring(8);
            if(input.StartsWith("Aim Range  "))return MzUiText("Aim Range")+input.Substring(9);
            if(input.StartsWith("Red "))return MzUiText("Red")+input.Substring(3);
            if(input.StartsWith("Green "))return MzUiText("Green")+input.Substring(5);
            if(input.StartsWith("Blue "))return MzUiText("Blue")+input.Substring(4);
            if(input.StartsWith("#")&&input.EndsWith("  Menu Color"))return input.Substring(0,input.Length-12)+"  "+MzUiText("Menu Color");
            if(input.StartsWith("#")&&input.EndsWith("  Fov Color"))return input.Substring(0,input.Length-11)+"  "+MzUiText("Fov Color");
            string[] row=MzLocalized[input] as string[];
            if(row!=null&&row.Length==7)return row[MzLanguage-1];
            // Older Vietnamese UI/status strings still pass through the existing
            // dictionary, then translate where a corresponding localized row exists.
            string english=MzTranslations[input] as string;
            if(english!=null){row=MzLocalized[english] as string[];if(row!=null)return row[MzLanguage-1];}
            return english??input;
        }
        public static void MzLanguagePanel(float x,float y)
        {
            for(int i=0;i<8;i++){
                float row=y+i*42;
                MzTint(.115f,.133f,.16f,MzOpenAnim);MzFill(x,row,292,38,8);
                if(MzLanguage==i){MzAccent(MzOpenAnim);MzFill(x+3,row+4,3,30,1.5f);}
                MzTint(.92f,.93f,.96f,MzOpenAnim);MzText(x+15,row+5,262,MzLanguageNames[i]);
                if(MzTap(x,row,292,38))MzSetLanguage(i);
            }
        }
        public static void MzLangRow(string english,string id,string vi,string th,string tr,string ar,string zh,string pt)
        {
            MzLocalized[english]=new string[]{id,vi,th,tr,ar,zh,pt};
        }
        public static void MzTranslationInit()
        {
            MzTranslations=new Hashtable(180);MzTranslationRows();
            MzLocalized=new Hashtable(190);
            // Main navigation and headings.
            MzLangRow("AIMBOT","Bidikan otomatis","Tự động ngắm","เล็งอัตโนมัติ","Otomatik nişan","تصويب تلقائي","自动瞄准","Mira automática");
            MzLangRow("VISUALS","Visual","Hiển thị","การแสดงผล","Görseller","المرئيات","视觉","Visuais");
            MzLangRow("MISC","Lainnya","Khác","อื่น ๆ","Diğer","متفرقات","其他","Outros");
            MzLangRow("SETTINGS","Pengaturan","Cài đặt","ตั้งค่า","Ayarlar","الإعدادات","设置","Configurações");
            MzLangRow("ACCOUNT","Akun","Tài khoản","บัญชี","Hesap","الحساب","账户","Conta");
            MzLangRow("Premium Gaming Interface","Premium Gaming Interface","Giao diện chơi game cao cấp","อินเทอร์เฟซเกมระดับพรีเมียม","Premium oyun arayüzü","واجهة ألعاب متميزة","高级游戏界面","Interface de jogo premium");
            MzLangRow("Aimbot","Bidikan otomatis","Tự động ngắm","เล็งอัตโนมัติ","Otomatik nişan","تصويب تلقائي","自动瞄准","Mira automática");
            MzLangRow("Visuals","Visual","Hiển thị","การแสดงผล","Görseller","المرئيات","视觉","Visuais");
            MzLangRow("Misc","Lainnya","Khác","อื่น ๆ","Diğer","متفرقات","其他","Outros");
            MzLangRow("Settings","Pengaturan","Cài đặt","ตั้งค่า","Ayarlar","الإعدادات","设置","Configurações");
            MzLangRow("Account","Akun","Tài khoản","บัญชี","Hesap","الحساب","账户","Conta");
            MzLangRow("Language","Bahasa","Ngôn ngữ","ภาษา","Dil","اللغة","语言","Idioma");
            MzLangRow("Enable Esp","Aktifkan ESP","Bật ESP","เปิด ESP","ESP'yi aç","تفعيل ESP","启用 ESP","Ativar ESP");
            MzLangRow("Line","Garis","Đường kẻ","เส้น","Çizgi","خط","连线","Linha");
            MzLangRow("Line Mode","Mode garis","Chế độ đường kẻ","โหมดเส้น","Çizgi modu","وضع الخط","连线模式","Modo de linha");
            MzLangRow("Bottom","Bawah","Dưới","ล่าง","Alt","أسفل","底部","Inferior");
            MzLangRow("Top","Atas","Trên","บน","Üst","أعلى","顶部","Superior");
            MzLangRow("Distance","Jarak","Khoảng cách","ระยะทาง","Mesafe","المسافة","距离","Distância");
            MzLangRow("Box","Kotak","Khung","กรอบ","Kutu","صندوق","方框","Caixa");
            MzLangRow("Name","Nama","Tên","ชื่อ","İsim","الاسم","名称","Nome");
            MzLangRow("Skeleton","Kerangka","Bộ xương","โครงกระดูก","İskelet","الهيكل","骨骼","Esqueleto");
            MzLangRow("Health Bar","Bar nyawa","Thanh máu","แถบพลังชีวิต","Sağlık çubuğu","شريط الصحة","生命条","Barra de vida");
            MzLangRow("Enemy Counter","Penghitung musuh","Đếm kẻ địch","นับศัตรู","Düşman sayacı","عداد الأعداء","敌人计数","Contador de inimigos");
            MzLangRow("Silent","Senyap","Im lặng","เงียบ","Sessiz","صامت","静默","Silencioso");
            MzLangRow("Target Part","Bagian target","Vị trí ngắm","ตำแหน่งเป้า","Hedef bölgesi","منطقة الهدف","目标部位","Parte alvo");
            MzLangRow("Head","Kepala","Đầu","ศีรษะ","Baş","الرأس","头部","Cabeça");
            MzLangRow("Neck","Leher","Cổ","คอ","Boyun","الرقبة","颈部","Pescoço");
            MzLangRow("Body","Tubuh","Thân","ลำตัว","Gövde","الجسم","身体","Corpo");
            MzLangRow("Auto Fire","Tembak otomatis","Tự động bắn","ยิงอัตโนมัติ","Otomatik ateş","إطلاق تلقائي","自动开火","Disparo automático");
            MzLangRow("Show FOV Circle","Tampilkan lingkaran FOV","Hiện vòng FOV","แสดงวง FOV","FOV dairesini göster","إظهار دائرة الرؤية","显示 FOV 圈","Mostrar círculo FOV");
            MzLangRow("Aim Target Line","Garis target","Đường ngắm","เส้นเป้าหมาย","Hedef çizgisi","خط الهدف","瞄准连线","Linha de mira");
            MzLangRow("Fov Size","Ukuran FOV","Kích thước FOV","ขนาด FOV","FOV boyutu","حجم مجال الرؤية","FOV 大小","Tamanho FOV");
            MzLangRow("Aim Range","Jangkauan bidik","Tầm ngắm","ระยะเล็ง","Nişan mesafesi","مدى التصويب","瞄准范围","Alcance da mira");
            MzLangRow("Avoid excessive headshots to reduce","Hindari terlalu banyak headshot","Tránh bắn trúng đầu quá nhiều","หลีกเลี่ยงการยิงหัวมากเกินไป","Aşırı kafa vuruşundan kaçının","تجنب ضربات الرأس المفرطة","避免过多爆头","Evite tiros excessivos na cabeça");
            MzLangRow("unexpected detections.","deteksi tak terduga.","để giảm nguy cơ bị phát hiện.","เพื่อลดการตรวจจับ","beklenmeyen tespitleri.","لتقليل الاكتشاف.","以减少意外检测。","para reduzir detecções.");
            // Misc rows and notices.
            MzLangRow("This features may unsafe,","Fitur ini mungkin tidak aman,","Các tính năng có thể không an toàn,","ฟีเจอร์เหล่านี้อาจไม่ปลอดภัย","Bu özellikler güvensiz olabilir,","قد تكون هذه الميزات غير آمنة،","这些功能可能不安全，","Estas funções podem ser inseguras,");
            MzLangRow("use with own risk.","gunakan dengan risiko sendiri.","hãy tự chịu rủi ro.","ใช้ด้วยความเสี่ยงของคุณเอง","kendi riskinizle kullanın.","استخدمها على مسؤوليتك.","请自行承担风险。","use por sua conta e risco.");
            MzLangRow("Autofire","Tembak otomatis","Tự động bắn","ยิงอัตโนมัติ","Otomatik ateş","إطلاق تلقائي","自动开火","Disparo automático");
            MzLangRow("Aimlag scope","Aimlag scope","Aimlag khi ngắm","เล็งหน่วงเมื่อส่อง","Nişan gecikmesi","تأخير التصويب","开镜延迟","Atraso de mira");
            MzLangRow("Hide autofire anim","Sembunyikan animasi tembak","Ẩn hiệu ứng tự bắn","ซ่อนแอนิเมชันยิง","Ateş animasyonunu gizle","إخفاء الحركة","隐藏开火动画","Ocultar animação");
            MzLangRow("No reload","Tanpa isi ulang","Không nạp đạn","ไม่ต้องรีโหลด","Şarjörsüz","بدون إعادة تعبئة","无需换弹","Sem recarga");
            MzLangRow("Rapid fire","Tembak cepat","Bắn nhanh","ยิงเร็ว","Hızlı ateş","إطلاق سريع","快速开火","Disparo rápido");
            MzLangRow("No recoil","Tanpa recoil","Không giật","ไม่มีแรงถีบ","Geri tepme yok","بدون ارتداد","无后坐力","Sem recuo");
            MzLangRow("Run speed x5","Lari cepat x5","Chạy nhanh x5","วิ่งเร็ว x5","Koşu hızı x5","سرعة الجري x5","跑速 x5","Velocidade x5");
            MzLangRow("Aimkill (beta)","Aimkill (beta)","Aimkill (thử nghiệm)","Aimkill (เบต้า)","Aimkill (beta)","Aimkill (تجريبي)","Aimkill（测试）","Aimkill (beta)");
            // Settings and account.
            MzLangRow("Fov","Fov","FOV","FOV","Fov","مجال الرؤية","视野","Fov");
            MzLangRow("Menu","Menu","Menu","เมนู","Menü","القائمة","菜单","Menu");
            MzLangRow("Fov Color","Warna FOV","Màu FOV","สี FOV","FOV rengi","لون الرؤية","FOV 颜色","Cor FOV");
            MzLangRow("Menu Color","Warna menu","Màu menu","สีเมนู","Menü rengi","لون القائمة","菜单颜色","Cor do menu");
            MzLangRow("Menu Mode","Mode menu","Cách mở menu","โหมดเมนู","Menü modu","وضع القائمة","菜单模式","Modo do menu");
            MzLangRow("4 Finger x3","4 jari x3","4 ngón x3","4 นิ้ว x3","4 parmak x3","4 أصابع ×3","四指 x3","4 dedos x3");
            MzLangRow("Toggle Button","Tombol buka","Nút bật tắt","ปุ่มเปิดปิด","Aç/kapat düğmesi","زر التبديل","切换按钮","Botão alternar");
            MzLangRow("Reset To Orange","Atur ulang ke oranye","Đặt lại màu cam","รีเซ็ตเป็นสีส้ม","Turuncuya sıfırla","إعادة للبرتقالي","重置为橙色","Repor laranja");
            MzLangRow("Red","Merah","Đỏ","แดง","Kırmızı","أحمر","红色","Vermelho");
            MzLangRow("Green","Hijau","Xanh lá","เขียว","Yeşil","أخضر","绿色","Verde");
            MzLangRow("Blue","Biru","Xanh dương","น้ำเงิน","Mavi","أزرق","蓝色","Azul");
            MzLangRow("Your subscription expires at","Langganan berakhir pada","Gói đăng ký hết hạn lúc","การสมัครสมาชิกหมดอายุ","Abonelik bitiş tarihi","ينتهي اشتراكك في","订阅到期时间","Assinatura expira em");
            MzLangRow("Time remaining","Sisa waktu","Thời gian còn lại","เวลาที่เหลือ","Kalan süre","الوقت المتبقي","剩余时间","Tempo restante");
            MzLangRow("This build is version 1.4.0","Versi build 1.4.0","Bản build 1.4.0","เวอร์ชัน 1.4.0","Sürüm 1.4.0","الإصدار 1.4.0","构建版本 1.4.0","Versão 1.4.0");
            MzLangRow("For game version 1.132.1","Untuk game 1.132.1","Cho game 1.132.1","สำหรับเกม 1.132.1","Oyun sürümü 1.132.1","للعبة 1.132.1","游戏版本 1.132.1","Para o jogo 1.132.1");
            MzLangRow("Feedback","Masukan","Phản hồi","ข้อเสนอแนะ","Geri bildirim","ملاحظات","反馈","Feedback");
            MzLangRow("Logout","Keluar","Đăng xuất","ออกจากระบบ","Çıkış","تسجيل الخروج","退出登录","Sair");
            MzLangRow("License verification","Verifikasi lisensi","Xác thực giấy phép","ตรวจสอบใบอนุญาต","Lisans doğrulama","التحقق من الترخيص","许可证验证","Validação de licença");
            MzLangRow("Enter your license key","Masukkan kunci lisensi","Nhập mã bản quyền","กรอกรหัสไลเซนส์","Lisans anahtarını gir","أدخل مفتاح الترخيص","输入许可证密钥","Introduza a chave");
            MzLangRow("Validate","Verifikasi","Xác minh","ตรวจสอบ","Doğrula","تحقق","验证","Validar");
            MzLangRow("Checking...","Memeriksa...","Đang kiểm tra...","กำลังตรวจสอบ...","Kontrol ediliyor...","جار التحقق...","检查中...","A verificar...");
            MzLangRow("Validating license...","Memverifikasi lisensi...","Đang xác minh...","กำลังตรวจสอบใบอนุญาต...","Lisans doğrulanıyor...","جار التحقق من الترخيص...","正在验证许可证...","A validar licença...");
            MzLangRow("License activated","Lisensi aktif","Đã kích hoạt","เปิดใช้งานแล้ว","Lisans etkin","الترخيص مفعل","许可证已激活","Licença ativada");
            MzLangRow("Invalid license key","Kunci tidak valid","Mã không hợp lệ","รหัสไม่ถูกต้อง","Geçersiz anahtar","مفتاح غير صالح","无效密钥","Chave inválida");
            MzLangRow("License invalid, paused or expired","Lisensi tidak valid atau kedaluwarsa","Giấy phép không hợp lệ hoặc hết hạn","ใบอนุญาตไม่ถูกต้องหรือหมดอายุ","Lisans geçersiz veya süresi dolmuş","الترخيص غير صالح أو منتهي","许可证无效或过期","Licença inválida ou expirada");
            MzLangRow("License expired","Lisensi kedaluwarsa","Giấy phép hết hạn","ใบอนุญาตหมดอายุ","Lisans süresi doldu","انتهى الترخيص","许可证已过期","Licença expirada");
            MzLangRow("Cannot validate license online","Tidak dapat memvalidasi lisensi","Không xác minh được trực tuyến","ไม่สามารถตรวจสอบออนไลน์","Çevrimiçi doğrulama başarısız","تعذر التحقق عبر الإنترنت","无法在线验证","Falha na validação online");
            MzLangRow("Missing license expiry in API response","Tanggal kedaluwarsa tidak ada","Thiếu ngày hết hạn","ไม่พบวันหมดอายุ","Süre sonu eksik","تاريخ الانتهاء مفقود","缺少到期时间","Expiração em falta");
            MzLangRow("Signed out","Keluar","Đã đăng xuất","ออกจากระบบแล้ว","Çıkış yapıldı","تم الخروج","已退出","Sessão terminada");
            MzLangRow("Invalid license endpoint","Alamat lisensi tidak valid","Địa chỉ cấp phép không hợp lệ","ที่อยู่ไลเซนส์ไม่ถูกต้อง","Geçersiz lisans adresi","عنوان الترخيص غير صالح","许可地址无效","Endereço inválido");
            MzLangRow("Invalid license response","Respons lisensi tidak valid","Phản hồi giấy phép không hợp lệ","ผลตอบกลับไม่ถูกต้อง","Geçersiz lisans yanıtı","استجابة ترخيص غير صالحة","许可响应无效","Resposta inválida");
            MzLangRow("License expired or validation timed out","Lisensi kedaluwarsa atau habis waktu","Giấy phép hết hạn hoặc quá thời gian","ใบอนุญาตหมดอายุหรือหมดเวลา","Lisans veya doğrulama süresi doldu","انتهى الترخيص أو المهلة","许可证或验证已过期","Licença ou validação expirada");
            MzLangRow("License check failed","Pemeriksaan lisensi gagal","Kiểm tra giấy phép thất bại","ตรวจสอบใบอนุญาตล้มเหลว","Lisans kontrolü başarısız","فشل فحص الترخيص","许可检查失败","Falha ao verificar licença");
            MzLangRow("Waiting","Menunggu","Đang đợi","กำลังรอ","Bekliyor","انتظار","等待","A aguardar");
            MzLangRow("Applied","Diterapkan","Đã áp dụng","ใช้งานแล้ว","Uygulandı","تم التطبيق","已应用","Aplicado");
            MzLangRow("Not ready","Belum siap","Chưa sẵn sàng","ยังไม่พร้อม","Hazır değil","غير جاهز","未就绪","Não está pronto");
            MzLangRow("Error","Kesalahan","Lỗi","ข้อผิดพลาด","Hata","خطأ","错误","Erro");
            MzLangRow("Waiting target","Menunggu target","Chờ mục tiêu","รอเป้าหมาย","Hedef bekleniyor","انتظار الهدف","等待目标","A aguardar alvo");
            MzLangRow("Waiting for match and local player","Menunggu permainan","Chờ trận đấu","รอเกม","Maç bekleniyor","انتظار المباراة","等待对局","A aguardar partida");
            MzLangRow("Waiting for player attributes","Menunggu atribut","Chờ thuộc tính","รอค่าตัวละคร","Özellikler bekleniyor","انتظار الخصائص","等待属性","A aguardar atributos");
            MzLangRow("Scope to hold","Bidik untuk tahan","Mở ngắm để giữ","เล็งเพื่อค้าง","Tutmak için nişan al","صوّب للتثبيت","开镜保持","Mire para manter");
            MzLangRow("Render not ready","Render belum siap","Render chưa sẵn sàng","เรนเดอร์ยังไม่พร้อม","Görüntü hazır değil","العرض غير جاهز","渲染未就绪","Render não está pronto");
            MzLangRow("Model not ready","Model belum siap","Model chưa sẵn sàng","โมเดลยังไม่พร้อม","Model hazır değil","النموذج غير جاهز","模型未就绪","Modelo não está pronto");
        }
    }
}
