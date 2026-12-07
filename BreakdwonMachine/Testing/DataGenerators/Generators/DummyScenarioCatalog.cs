using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Testing.DataGenerators.Generators;

public enum FailureSeverity
{
    Ringan = 1,
    Sedang = 2,
    Berat = 3,
    Kritis = 4
}

public enum FailureCategory
{
    Hidrolik,
    Mekanikal,
    Elektrikal,
    Pneumatik,
    Termal,
    KontrolPlc
}

public enum BreakdownLifecycle
{
    RejectedReport,
    OpenReport,
    PendingSchedule,
    RejectedSchedule,
    PendingKyt,
    RejectedKyt,
    InProgressRepair,
    CompletedStandard,
    CompletedWithReschedule,
    CompletedWithKytRevision,
    CompletedWithReworkLog
}

public sealed record MachinePlacementRef(
    int MachineId,
    string MachineName,
    int DepartmentId,
    int LineId,
    string LineName,
    double BreakdownWeight,
    FailureCategory[] PreferredCategories);

public sealed record GeneratedDamageReportRef(
    int ReportId,
    int MachineId,
    int DepartmentId,
    int LineId,
    DateTime ReportedAt,
    bool? Status,
    FailureCategory Category,
    FailureSeverity Severity,
    int ScenarioIndex,
    BreakdownLifecycle Lifecycle,
    DateTime MaxCycleEndUtc);

public sealed record GeneratedRepairScheduleRef(
    int ScheduleId,
    int ReportId,
    int MachineId,
    int DepartmentId,
    DateTime CreatedAt,
    DateTime ScheduleDate,
    bool? ApprovalStatus,
    FailureCategory Category,
    FailureSeverity Severity,
    int ScenarioIndex,
    BreakdownLifecycle Lifecycle,
    bool IsFinalSchedule,
    DateTime MaxCycleEndUtc);

public sealed record GeneratedKytReportRef(
    int KytId,
    int ScheduleId,
    int ReportId,
    int MachineId,
    int DepartmentId,
    DateTime KytCreatedAt,
    DateTime KytApprovedAt,
    FailureSeverity Severity,
    BreakdownLifecycle Lifecycle,
    DateTime MaxCycleEndUtc);

public sealed record KytGenerationResult(
    IReadOnlyList<GeneratedKytReportRef> ApprovedKyts,
    int TotalKytReportsInserted,
    int TotalKytTechniciansInserted);

public sealed record DamageScenarioTemplate(
    FailureCategory Category,
    string Symptom,
    string ScheduleWorkPlan,
    string RootCauseAnalysis,
    string CorrectiveAction,
    string PrepareProcess,
    string PreparePrediction,
    string PrepareControl,
    string MainProcess,
    string MainPrediction,
    string MainControl,
    string ConfirmProcess,
    string ConfirmPrediction,
    string ConfirmControl,
    FailureSeverity[] LikelySeverities);

public sealed record RepairTimingBudget(
    int ScheduleCreateDelayMinutes,
    int ScheduleLeadMinutes,
    int KytCreateDelayMinutes,
    int KytReviewDelayMinutes,
    int RepairWorkMinutes);

public static class DummyScenarioCatalog
{
    private const int WibOffsetHours = 7;

    public static readonly IReadOnlyList<DamageScenarioTemplate> Scenarios =
    [
        // --- HIDROLIK ---
        new(
            FailureCategory.Hidrolik,
            "Tekanan pompa hidrolik utama turun di bawah ambang 120 bar saat siklus beban penuh.",
            "Inspeksi pompa hidrolik, pengecekan relief valve, dan kalibrasi tekanan kerja.",
            "Keausan vane/piston pompa hidrolik akibat kontaminasi partikel halus pada oli.",
            "Overhaul cartridge pompa hidrolik, flushing tangki, dan penggantian filter return.",
            "Matikan unit power pack, pasang LOTO, dan buang tekanan akumulator ke nol.",
            "Potensi semburan oli bertekanan tinggi saat membuka sambungan manifold.",
            "Verifikasi pressure gauge di 0 bar dan gunakan face shield serta sarung tangan nitril.",
            "Pembongkaran housing pompa hidrolik dan penggantian seal serta cartridge kit.",
            "Risiko terjepit komponen pompa berat dan lantai licin akibat tumpahan oli.",
            "Gunakan hoist portabel, drip tray, dan oil absorbent pad di area kerja.",
            "Bleeding udara sirkuit hidrolik dan uji tekan bertahap hingga tekanan nominal.",
            "Risiko kebocoran sambungan flare saat tekanan dinaikkan.",
            "Periksa seluruh fitting dari jarak aman menggunakan karton uji, bukan tangan kosong.",
            [FailureSeverity.Sedang, FailureSeverity.Berat, FailureSeverity.Kritis]
        ),
        new(
            FailureCategory.Hidrolik,
            "Kebocoran oli pelumas pada rod seal silinder aktuator bawah disertai rembesan manifold.",
            "Pembongkaran silinder hidrolik dan penggantian seal kit serta pemeriksaan piston rod.",
            "Degradasi elastomer seal akibat siklus temperatur tinggi dan goresan mikro pada rod.",
            "Penggantian rod seal, wiper seal, polishing ringan permukaan rod, dan top-up oli.",
            "Turunkan posisi ram ke titik mati bawah, pasang ganjal mekanik, dan aktifkan LOTO.",
            "Risiko ram jatuh tiba-tiba akibat kehilangan tekanan penahan hidrolik.",
            "Pastikan mechanical safety block terpasang penuh sebelum melepas selang hidrolik.",
            "Melepas gland nut silinder, mengeluarkan piston, dan memasang seal kit baru.",
            "Risiko jari terjepit ulir gland atau tergores tepi tajam alur seal.",
            "Gunakan kunci pas khusus gland, sarung tangan mekanik, dan alat bantu pasang seal.",
            "Uji langkah naik-turun silinder tanpa beban sebanyak 10 siklus dan cek rembesan.",
            "Risiko gerakan aktuator tersendat akibat udara terjebak dalam silinder.",
            "Lakukan siklus bleeding perlahan dengan seluruh personel di luar zona gerak ram.",
            [FailureSeverity.Ringan, FailureSeverity.Sedang, FailureSeverity.Berat]
        ),
        new(
            FailureCategory.Hidrolik,
            "Katup directional control valve tersumbat sehingga respon langkah aktuator lambat.",
            "Pembersihan spool directional valve, pengecekan koil solenoid, dan penggantian O-ring.",
            "Akumulasi sludge oli hidrolik menyebabkan spool valve lengket di bore.",
            "Flushing spool valve, penggantian O-ring subplate, dan pembersihan strainer.",
            "Isolasi suplai listrik panel hidrolik dan depresurisasi jalur kerja.",
            "Potensi aktivasi solenoid tak terduga dan cipratan oli panas.",
            "Pastikan gembok LOTO terpasang dan temperatur tangki oli di bawah 45 C.",
            "Pelepasan blok katup dari manifold, pembersihan spool, dan uji resistansi koil.",
            "Risiko komponen kecil pegas spool terpental saat pembongkaran.",
            "Bongkar katup di meja kerja bersih dengan kacamata pelindung.",
            "Pemasangan ulang katup dengan torsi standar dan uji respon switching.",
            "Risiko pemasangan arah spool terbalik menyebabkan aktuator bergerak berlawanan.",
            "Verifikasi diagram hidrolik dan lakukan uji jog pada kecepatan minimum.",
            [FailureSeverity.Ringan, FailureSeverity.Sedang]
        ),
        new(
            FailureCategory.Hidrolik,
            "Temperatur oli hidrolik melewati 68 C akibat aliran heat exchanger tersumbat kerak.",
            "Pembersihan saluran oil cooler, pemeriksaan katup air pendingin, dan uji suhu operasi.",
            "Penumpukan kerak mineral pada pipa pendingin menurunkan efisiensi perpindahan panas.",
            "Descaling tube heat exchanger, pembersihan strainer air, dan verifikasi sensor suhu.",
            "Hentikan operasi mesin, isolasi listrik serta katup suplai air pendingin.",
            "Risiko luka bakar akibat kontak dengan pipa oli dan cooler yang masih panas.",
            "Tunggu suhu permukaan turun aman dan gunakan sarung tangan tahan panas.",
            "Pelepasan cover heat exchanger, pembersihan saluran, dan penggantian gasket.",
            "Risiko iritasi kulit/mata dari cairan pembersih kerak.",
            "Gunakan goggles kimia, apron, dan sarung tangan tahan bahan kimia.",
            "Uji sirkulasi air pendingin dan pantau kestabilan suhu oli selama 30 menit.",
            "Risiko pencampuran air ke oli jika gasket tidak rapat sempurna.",
            "Lakukan pressure test sisi air sebelum menyalakan pompa hidrolik utama.",
            [FailureSeverity.Sedang, FailureSeverity.Berat]
        ),

        // --- MEKANIKAL ---
        new(
            FailureCategory.Mekanikal,
            "Vibrasi abnormal dan suara gesekan kasar terdeteksi pada bearing spindel utama.",
            "Pembongkaran housing spindel, penggantian angular contact bearing, dan alignment.",
            "Kelelahan material raceway bearing akibat beban radial tinggi dan interval grease terlewat.",
            "Penggantian set bearing spindel, pelumasan grease spesifikasi tinggi, dan uji run-out.",
            "Matikan breaker utama, pasang LOTO, dan pastikan spindel berhenti total.",
            "Risiko spindel berputar mendadak saat pelepasan locknut.",
            "Kunci saklar utama dan verifikasi zero-energy sebelum membuka cover spindel.",
            "Ekstraksi bearing aus menggunakan puller hidrolik dan pemasangan bearing baru.",
            "Risiko bearing pecah saat ditekan atau tangan terjepit alat puller.",
            "Gunakan bearing heater induksi, sarung tangan pelindung, dan kacamata safety.",
            "Uji run-in bertahap dari RPM rendah ke tinggi sambil memantau vibrasi dan suhu.",
            "Risiko overheating awal jika preload bearing terlalu kencang.",
            "Pantau temperatur bearing tiap 5 menit dengan thermal gun selama uji jalan.",
            [FailureSeverity.Sedang, FailureSeverity.Berat, FailureSeverity.Kritis]
        ),
        new(
            FailureCategory.Mekanikal,
            "Sabuk penggerak (V-belt) mengalami keausan tidak merata dan selip saat start beban.",
            "Penggantian set V-belt, pengecekan kesejajaran pulley, dan penyetelan tension.",
            "Ketidaksejajaran pulley motor-driven menyebabkan gesekan sisi sabuk berlebih.",
            "Penggantian V-belt satu set lengkap, laser alignment pulley, dan tensioning ulang.",
            "Matikan motor penggerak, pasang LOTO, dan buka pelindung sabuk.",
            "Risiko jari terjepit titik jepit antara pulley dan sabuk.",
            "Pastikan motor terisolasi total dan tidak ada energi tersimpan pada beban.",
            "Melonggarkan dudukan motor, melepas belt lama, dan menyetel kesejajaran pulley.",
            "Risiko kunci selip dan benturan tangan ke rangka mesin.",
            "Gunakan kunci pas ukuran presisi dan sarung tangan mekanik.",
            "Pasang kembali guard pelindung dan lakukan uji putar tanpa beban serta beban normal.",
            "Risiko sabuk terlalu kencang membebani bearing motor.",
            "Ukur defleksi sabuk menggunakan tension gauge sesuai spesifikasi pabrikan.",
            [FailureSeverity.Ringan, FailureSeverity.Sedang]
        ),
        new(
            FailureCategory.Mekanikal,
            "Chuck penjepit benda kerja selip dan kehilangan gaya cengkeram pada putaran tinggi.",
            "Pembongkaran unit chuck, pembersihan scroll/jaw, dan kalibrasi tekanan jepit.",
            "Serpihan gram logam masuk ke jalur luncur jaw dan menghambat penguncian penuh.",
            "Pembersihan internal chuck, penggantian jaw aus, dan pelumasan moly grease.",
            "Isolasi sumber daya mesin dan bersihkan area kerja dari serpihan logam tajam.",
            "Risiko luka sayat akibat gram tajam dan komponen chuck berat jatuh.",
            "Gunakan kuas/pengait gram, sarung tangan anti-sayat, dan penyangga kayu.",
            "Melepas jaw, membersihkan mekanisme penggerak, dan memeriksa toleransi ulir.",
            "Risiko jari terjepit saat menggeser mekanisme jaw.",
            "Gunakan alat bantu pengungkit dan hindari posisi jari di antara jaw.",
            "Uji gaya cengkeram menggunakan gripping force meter dan cek konsentrisitas.",
            "Risiko benda kerja terlempar bila baut jaw kurang kencang.",
            "Kencangkan baut jaw dengan kunci torsi dan tutup pintu interlock saat uji putar.",
            [FailureSeverity.Sedang, FailureSeverity.Berat]
        ),
        new(
            FailureCategory.Mekanikal,
            "Rantai konveyor penggerak mengalami elongasi dan melompat pada gigi sprocket.",
            "Penggantian segmen rantai konveyor, pemeriksaan sprocket, dan penyetelan tensioner.",
            "Keausan pin rantai akibat beban tarik kontinu dan kurangnya pelumasan rantai.",
            "Penggantian rantai penggerak, penggantian sprocket aus, dan penyetelan take-up.",
            "Aktifkan emergency stop, isolasi panel konveyor, dan pasang LOTO.",
            "Risiko konveyor bergerak mendadak karena tarikan beban jalur.",
            "Kosongkan jalur konveyor dan pasang stopper mekanik pada sisi beban.",
            "Melepas master link rantai lama, mengganti sprocket, dan merangkai rantai baru.",
            "Risiko tangan terjepit gigi sprocket dan rantai terlepas mendadak.",
            "Gunakan chain puller khusus dan sarung tangan kerja berat.",
            "Pasang guard rantai dan jalankan konveyor pada kecepatan rendah untuk verifikasi tracking.",
            "Risiko rantai keluar jalur jika ketegangan kanan-kiri tidak simetris.",
            "Pastikan skala tensioner kiri dan kanan sejajar sebelum operasi produksi.",
            [FailureSeverity.Sedang, FailureSeverity.Berat, FailureSeverity.Kritis]
        ),

        // --- ELEKTRIKAL ---
        new(
            FailureCategory.Elektrikal,
            "Panel kontrol menampilkan alarm overload inverter (OC/OL) saat akselerasi motor.",
            "Diagnosa fault log inverter, pengecekan isolasi motor, dan kalibrasi parameter arus.",
            "Lonjakan arus start akibat beban mekanik berat dan kapasitor DC bus mulai menurun.",
            "Pembersihan heatsink inverter, uji megger motor, penggantian fan pendingin, dan retuning.",
            "Matikan MCCB utama, pasang LOTO, dan tunggu 10 menit pengosongan kapasitor DC bus.",
            "Risiko sengatan listrik tegangan tinggi dari sisa muatan kapasitor inverter.",
            "Ukur tegangan DC bus dengan multimeter terkalibrasi hingga kurang dari 10 VDC.",
            "Pemeriksaan terminal daya, pengukuran isolasi belitan motor, dan penggantian kipas inverter.",
            "Risiko korsleting akibat baut terminal longgar atau alat jatuh ke busbar.",
            "Gunakan obeng berinsulasi 1000V dan sarung tangan dielektrik.",
            "Energize terkontrol dan pantau arus 3 fasa saat motor berjalan tanpa beban dan berbeban.",
            "Risiko trip berulang jika parameter ramp-up terlalu singkat.",
            "Catat arus tiap fasa dengan clamp meter dan pastikan sesuai nameplate motor.",
            [FailureSeverity.Sedang, FailureSeverity.Berat, FailureSeverity.Kritis]
        ),
        new(
            FailureCategory.Elektrikal,
            "Kontaktor magnetik panel daya bergetar keras dengan permukaan kontak hangus.",
            "Penggantian kontaktor magnetik, pemeriksaan thermal overload relay, dan pengencangan kabel.",
            "Arcing berulang pada kontak daya akibat frekuensi switching tinggi dan tegangan koil drop.",
            "Penggantian kontaktor utama, penggantian skun kabel teroksidasi, dan uji tegangan kontrol.",
            "Putuskan suplai utama panel, pasang LOTO, dan lakukan uji LOTO (Test-Before-Touch).",
            "Risiko tersengat listrik dari jalur kontrol interkoneksi panel lain.",
            "Verifikasi tidak ada tegangan pada seluruh terminal menggunakan voltage detector.",
            "Melepas kabel berlabel, mengganti unit kontaktor, dan merapikan terminasi skun.",
            "Risiko kesalahan pengkabelan fasa menyebabkan arah putar motor terbalik.",
            "Berikan penomoran ferrule sebelum melepas kabel dan cocokkan dengan wiring diagram.",
            "Uji koil kontrol, verifikasi urutan fasa, dan cek temperatur terminal dengan thermography.",
            "Risiko panas berlebih pada terminal bila torsi baut kurang.",
            "Lakukan torque check pada seluruh terminal daya sebelum menutup pintu panel.",
            [FailureSeverity.Ringan, FailureSeverity.Sedang, FailureSeverity.Berat]
        ),
        new(
            FailureCategory.Elektrikal,
            "Motor penggerak utama overheat disertai indikasi ketidakseimbangan arus antar fasa.",
            "Pengukuran resistansi belitan motor, inspeksi terminal box, dan pembersihan jalur ventilasi.",
            "Sambungan terminal motor longgar meningkatkan resistansi kontak dan panas lokal.",
            "Re-terminasi kabel motor, penggantian kipas pendingin belakang, dan pembersihan sirip.",
            "Isolasi panel daya motor, pasang LOTO, dan biarkan body motor mendingin.",
            "Risiko luka bakar dari casing motor panas dan bahaya listrik tegangan menengah.",
            "Gunakan sarung tangan tahan panas serta verifikasi zero voltage di terminal box.",
            "Membuka terminal box, mengganti lug terbakar, dan mengukur tahanan isolasi gulungan.",
            "Risiko kerusakan isolasi kabel saat penarikan di konduit.",
            "Gunakan cable gland baru dan selongsong isolasi tahan panas.",
            "Uji jalan motor selama 20 menit sambil memonitor arus 3 fasa dan temperatur casing.",
            "Risiko lonjakan panas ulang bila beban mekanik kopling tidak sejajar.",
            "Cek keselarasan kopling dan batas arus maksimum sebelum diserahkan ke produksi.",
            [FailureSeverity.Sedang, FailureSeverity.Berat]
        ),
        new(
            FailureCategory.Elektrikal,
            "Kabel daya fleksibel pada drag chain putus parsial sehingga suplai aktuator intermiten.",
            "Penggantian kabel fleksibel di drag chain dan pengecekan kontinuitas jalur kontrol.",
            "Fatigue konduktor tembaga akibat radius tekuk berulang melebihi batas kabel standar.",
            "Pemasangan kabel tipe high-flex khusus drag chain dan penataan ulang separator kabel.",
            "Matikan suplai daya utama, pasang LOTO, dan posisikan sumbu gerak di posisi aman.",
            "Risiko korsleting sesaat saat menggerakkan kabel yang terkelupas.",
            "Pastikan seluruh sirkuit daya dan kontrol 24V telah terputus sebelum membuka drag chain.",
            "Menarik keluar kabel rusak, memasang kabel high-flex baru, dan menyambung konektor.",
            "Risiko jari terjepit segmen drag chain saat membuka klip pengunci.",
            "Gunakan alat pembuka klip dan kacamata safety.",
            "Uji kontinuitas, isolasi, serta gerakan penuh sumbu sambil memantau kestabilan sinyal.",
            "Risiko kabel tertarik kencang di ujung langkah jika panjang kurang.",
            "Berikan slack terukur pada titik strain relief di kedua ujung drag chain.",
            [FailureSeverity.Ringan, FailureSeverity.Sedang]
        ),

        // --- PNEUMATIK ---
        new(
            FailureCategory.Pneumatik,
            "Katup solenoid pneumatik 5/2 macet pada posisi terbuka sehingga silinder gagal retract.",
            "Penggantian katup solenoid 5/2, pembersihan manifold udara, dan pengecekan unit FRL.",
            "Kandungan uap air dan kondensat pada jalur udara menyebabkan korosi spool katup.",
            "Penggantian katup solenoid, pengurasan water trap FRL, dan pembersihan silencer.",
            "Tutup katup isolasi udara tekan, buang tekanan sisa jalur, dan pasang LOTO.",
            "Risiko silinder bergerak cepat saat udara bertekanan dilepas atau disambung.",
            "Pastikan pressure gauge FRL di 0 bar dan amankan posisi mekanik aktuator.",
            "Melepas konektor koil dan blok katup, lalu memasang katup solenoid pengganti.",
            "Risiko debu atau kondensat tersembur ke mata saat melepas tubing.",
            "Gunakan kacamata pelindung dan arahkan saluran pembuangan menjauh dari wajah.",
            "Buka katup udara perlahan dan uji manual override serta siklus otomatis silinder.",
            "Risiko kebocoran udara pada fitting push-in jika potongan selang miring.",
            "Potong ujung tubing tegak lurus dengan tube cutter dan uji kebocoran dengan air sabun.",
            [FailureSeverity.Ringan, FailureSeverity.Sedang]
        ),
        new(
            FailureCategory.Pneumatik,
            "Kebocoran udara tekan signifikan pada regulator FRL dan fitting quick-connect.",
            "Penggantian unit regulator FRL, penggantian fitting bocor, dan kalibrasi tekanan kerja.",
            "Diafragma regulator retak dan O-ring fitting mengeras akibat usia pakai.",
            "Penggantian regulator assembly, penggantian selang getas, dan penyetelan 6 bar.",
            "Tutup valve utama jalur udara dan kuras tekanan sisa pada saluran cabang.",
            "Risiko selang pneumatik mencambuk (whipping) jika dilepas saat masih bertekanan.",
            "Verifikasi nol tekanan sebelum melepas quick-connect.",
            "Pembongkaran modul FRL, penggantian elemen filter 5 mikron, dan penggantian fitting.",
            "Risiko serpihan mangkuk polikarbonat retak melukai tangan.",
            "Gunakan sarung tangan kerja dan periksa kondisi pelindung logam mangkuk FRL.",
            "Beri tekanan bertahap hingga 6 bar dan verifikasi tidak ada penurunan tekanan saat statis.",
            "Risiko tekanan berlebih merusak silinder jika knob regulator tidak dikunci.",
            "Kunci knob regulator setelah setpoint stabil dan cek akurasi gauge.",
            [FailureSeverity.Ringan, FailureSeverity.Sedang]
        ),
        new(
            FailureCategory.Pneumatik,
            "Tekanan suplai udara drop drastis saat aktuasi bersamaan karena kebocoran piston silinder.",
            "Pembongkaran silinder pneumatik, penggantian piston seal, dan uji kebocoran internal.",
            "Piston seal aus menyebabkan udara bocor langsung ke saluran exhaust saat langkah kerja.",
            "Overhaul silinder pneumatik dengan seal kit OEM dan penyetelan speed controller.",
            "Isolasi sumber udara tekan dan listrik kontrol, lalu pasang pengaman posisi mekanik.",
            "Risiko gerakan mendadak komponen terhubung saat melepaskan clevis silinder.",
            "Topang beban mekanik sebelum melepas pin pengunci silinder.",
            "Membuka tie-rod silinder, membersihkan tabung barel, dan mengganti piston seal.",
            "Risiko tergores tepi lubang port atau terjepit batang piston.",
            "Gunakan pelumas silikon khusus pneumatik dan sarung tangan mekanik.",
            "Uji langkah kerja silinder dengan penyetelan speed controller bertahap.",
            "Risiko benturan keras di akhir langkah jika cushion belum disetel.",
            "Setel sekrup cushioning dan speed control hingga gerakan halus tanpa hentakan.",
            [FailureSeverity.Sedang, FailureSeverity.Berat]
        ),

        // --- TERMAL ---
        new(
            FailureCategory.Termal,
            "Heater zona pemanas tidak mencapai temperatur kerja meskipun indikator SSR aktif.",
            "Pengecekan resistansi elemen heater, pengujian output SSR, dan penggantian elemen putus.",
            "Elemen pemanas putus internal akibat siklus thermal shock dan usia pakai.",
            "Penggantian band/cartridge heater, penggantian thermal paste, dan kalibrasi PID.",
            "Matikan breaker pemanas, pasang LOTO, dan tunggu suhu barrel turun di bawah 45 C.",
            "Risiko luka bakar serius dan sengatan listrik pada jalur suplai heater.",
            "Verifikasi suhu dengan termometer inframerah dan cek tegangan nol sebelum kerja.",
            "Pelepasan cover insulasi, pembongkaran heater rusak, dan pemasangan elemen baru.",
            "Risiko iritasi debu fiberglass dari selimut insulasi termal.",
            "Gunakan masker partikulat, goggles, dan sarung tangan tahan panas.",
            "Pemanasan bertahap hingga setpoint dan verifikasi kestabilan arus serta kontrol PID.",
            "Risiko overshoot temperatur jika kontak heater ke permukaan kurang rapat.",
            "Pastikan klem heater terpasang rapat dan pantau grafik suhu hingga stabil.",
            [FailureSeverity.Sedang, FailureSeverity.Berat]
        ),
        new(
            FailureCategory.Termal,
            "Unit chiller pendingin gagal menjaga suhu fluida proses di bawah ambang 32 C.",
            "Inspeksi sirkuit refrigeran, pembersihan sirip kondensor, dan pemeriksaan pompa sirkulasi.",
            "Sirip kondensor tertutup debu tebal dan tekanan refrigeran rendah akibat kebocoran kecil.",
            "Pembersihan kondensor, perbaikan titik bocor flare nut, vakum, dan isi ulang refrigeran.",
            "Matikan unit chiller, pasang LOTO, dan siapkan alat ukur manifold gauge.",
            "Risiko frostbite dari paparan refrigeran dan sengatan listrik kompresor.",
            "Gunakan sarung tangan dingin/mekanik dan goggles saat menyambung manifold.",
            "Pembersihan koil kondensor, uji tekanan nitrogen, dan pengisian refrigeran terukur.",
            "Risiko tekanan berlebih saat proses purging atau pengisian refrigeran.",
            "Gunakan regulator nitrogen dan ikuti spesifikasi berat refrigeran pada nameplate.",
            "Jalankan chiller dan verifikasi penurunan suhu hingga setpoint stabil selama 30 menit.",
            "Risiko kompresor trip high-pressure jika kipas kondensor tidak berputar optimal.",
            "Periksa arah putar kipas kondensor dan arus kerja kompresor.",
            [FailureSeverity.Sedang, FailureSeverity.Berat, FailureSeverity.Kritis]
        ),
        new(
            FailureCategory.Termal,
            "Pembacaan thermocouple fluktuatif ekstrem sehingga kontrol pemanasan sering trip.",
            "Penggantian sensor thermocouple, pemeriksaan kabel kompensasi, dan kalibrasi controller.",
            "Konektor thermocouple teroksidasi dan kabel sensor mengalami gangguan mekanik.",
            "Penggantian thermocouple tipe K, pembersihan terminal blok, dan verifikasi akurasi.",
            "Isolasi daya zona pemanas dan pastikan area sekitar dudukan sensor cukup dingin.",
            "Risiko luka bakar kontak permukaan panas sekitar manifold pemanas.",
            "Gunakan sarung tangan tahan panas dan alat bantu kunci panjang.",
            "Melepas probe sensor lama, membersihkan lubang dudukan, dan memasang sensor baru.",
            "Risiko ujung probe patah di dalam ulir jika dipaksa.",
            "Gunakan pelumas anti-seize suhu tinggi dan kunci sesuai ukuran.",
            "Bandingkan pembacaan controller dengan termometer referensi pada suhu kerja.",
            "Risiko pembacaan terbalik apabila polaritas kabel kompensasi tertukar.",
            "Verifikasi warna kabel polaritas positif-negatif sebelum energize penuh.",
            [FailureSeverity.Ringan, FailureSeverity.Sedang]
        ),

        // --- KONTROL & PLC ---
        new(
            FailureCategory.KontrolPlc,
            "Sensor proximity posisi home tidak terbaca PLC saat akhir siklus kerja.",
            "Pemeriksaan jarak deteksi sensor proximity, pengecekan kabel I/O, dan penggantian sensor.",
            "Bracket sensor bergeser akibat getaran mesin dan ujung sensing tergores benda kerja.",
            "Penggantian sensor proximity induktif, pengencangan bracket, dan uji sinyal input PLC.",
            "Hentikan siklus otomatis, alihkan ke mode manual, dan pasang LOTO pada aktuator.",
            "Risiko aktuator bergerak tiba-tiba saat sensor dipicu manual untuk pengujian.",
            "Isolasi tenaga aktuator selama penggantian sensor dan pastikan area gerak steril.",
            "Melepas sensor rusak, memasang sensor baru dengan jarak sensing 2 mm, dan merapikan kabel.",
            "Risiko salah pasang tipe PNP/NPN menyebabkan input PLC tidak aktif.",
            "Cocokkan kode spesifikasi sensor dengan diagram I/O panel kontrol.",
            "Lakukan uji trigger sensor sambil memantau LED indikator dan bit input PLC.",
            "Risiko tabrakan mekanik jika jarak deteksi terlalu dekat dengan target gerak.",
            "Lakukan uji dry-run kecepatan rendah sebelum mengembalikan ke mode auto.",
            [FailureSeverity.Ringan, FailureSeverity.Sedang]
        ),
        new(
            FailureCategory.KontrolPlc,
            "Encoder sumbu kerja kehilangan sinkronisasi pulsa sehingga deviasi posisi melebihi toleransi.",
            "Inspeksi kopling fleksibel encoder, pengujian sinyal A/B/Z, dan kalibrasi titik nol (homing).",
            "Kopling fleksibel encoder retak menyebabkan slip sudut antara poros dan encoder.",
            "Penggantian kopling encoder, pengecekan grounding kabel shielded, dan kalibrasi ulang.",
            "Matikan servo drive, pasang LOTO, dan amankan sumbu vertikal dari potensi turun.",
            "Risiko pergeseran sumbu mendadak akibat gaya gravitasi saat rem servo dilepas.",
            "Pasang penyangga mekanik pada sumbu kerja sebelum membuka cover encoder.",
            "Pelepasan encoder, penggantian kopling fleksibel, dan verifikasi kesenteran poros.",
            "Risiko kerusakan piringan optik encoder bila terkena benturan langsung.",
            "Hindari memukul poros encoder; pasang kopling secara presisi tanpa gaya aksial.",
            "Lakukan prosedur homing ulang dan uji akurasi posisi menggunakan dial indicator.",
            "Risiko over-travel sumbu jika arah hitung pulsa tidak terverifikasi.",
            "Uji gerak jog bertahap dari kecepatan terendah dengan tombol emergency siap diakses.",
            [FailureSeverity.Sedang, FailureSeverity.Berat, FailureSeverity.Kritis]
        ),
        new(
            FailureCategory.KontrolPlc,
            "Modul input analog PLC mengalami fluktuasi sinyal akibat interferensi EMI kabel daya.",
            "Pengecekan jalur grounding shield, pemisahan tray kabel sinyal, dan verifikasi modul analog.",
            "Terminasi shield kabel sinyal terlepas dan jalur kabel berimpitan dengan output inverter.",
            "Re-routing kabel analog terpisah dari kabel daya, perbaikan grounding, dan uji stabilitas.",
            "Isolasi daya panel kontrol dan pastikan area kerja bebas listrik statis.",
            "Risiko kerusakan komponen elektronik modul PLC akibat pelepasan muatan statis (ESD).",
            "Gunakan gelang anti-statis dan verifikasi sumber daya 24V telah diputus.",
            "Merapikan jalur kabel sinyal, memperbaiki terminasi shield satu sisi, dan cek terminal.",
            "Risiko terminal sinyal tertukar saat penataan ulang ducting kabel.",
            "Labeli setiap ujung kabel sinyal sebelum dilepas dari blok terminal.",
            "Pantau kestabilan nilai analog 4-20 mA saat inverter berjalan pada beban penuh.",
            "Risiko gangguan kontrol proses bila kalibrasi scaling berubah.",
            "Verifikasi rentang baca minimum-maksimum sensor terhadap alat ukur referensi.",
            [FailureSeverity.Ringan, FailureSeverity.Sedang]
        ),
        new(
            FailureCategory.KontrolPlc,
            "HMI layar sentuh freeze dan komunikasi Modbus ke servo drive terputus sesaat.",
            "Diagnosa komunikasi serial/Ethernet, penggantian konektor RJ45/RS485, dan pengecekan PSU 24V.",
            "Tegangan power supply 24V DC drop sesaat dan konektor komunikasi longgar akibat vibrasi.",
            "Penggantian power supply 24V DC, penggantian kabel komunikasi berpelindung, dan backup program.",
            "Hentikan operasi mesin secara aman, backup parameter, lalu isolasi breaker kontrol.",
            "Risiko kehilangan resep/parameter mesin bila daya diputus saat proses penulisan memori.",
            "Pastikan mesin dalam kondisi standby idle sebelum mematikan panel kontrol.",
            "Penggantian unit PSU 24V, crimping ulang konektor komunikasi, dan pengecekan resistor terminasi.",
            "Risiko korsleting jalur 24V DC bila polaritas terbalik.",
            "Ukur output tegangan PSU sebelum menyambungkan ke beban PLC dan HMI.",
            "Nyalakan panel, verifikasi stabilitas komunikasi HMI-PLC-Servo selama 30 menit.",
            "Risiko alarm residual tertahan pada servo drive.",
            "Lakukan reset fault terkontrol dan uji seluruh tombol interlock serta emergency stop.",
            [FailureSeverity.Ringan, FailureSeverity.Sedang, FailureSeverity.Berat]
        )
    ];

    public static (double Weight, FailureCategory[] PreferredCategories) InferMachineProfile(string machineName)
    {
        var lower = machineName.ToLowerInvariant();

        if (lower.Contains("hydraulic") || lower.Contains("press"))
        {
            return (1.9, [FailureCategory.Hidrolik, FailureCategory.Mekanikal, FailureCategory.Elektrikal]);
        }

        if (lower.Contains("cnc") || lower.Contains("lathe") || lower.Contains("milling") || lower.Contains("grinder"))
        {
            return (1.7, [FailureCategory.Mekanikal, FailureCategory.KontrolPlc, FailureCategory.Elektrikal]);
        }

        if (lower.Contains("injection") || lower.Contains("molding") || lower.Contains("heater") || lower.Contains("induction"))
        {
            return (1.6, [FailureCategory.Termal, FailureCategory.Hidrolik, FailureCategory.KontrolPlc]);
        }

        if (lower.Contains("welder") || lower.Contains("laser"))
        {
            return (1.3, [FailureCategory.Elektrikal, FailureCategory.Pneumatik, FailureCategory.Termal]);
        }

        if (lower.Contains("conveyor") || lower.Contains("assembly") || lower.Contains("pneumatic"))
        {
            return (1.1, [FailureCategory.Mekanikal, FailureCategory.Pneumatik, FailureCategory.KontrolPlc]);
        }

        if (lower.Contains("chiller") || lower.Contains("compressor"))
        {
            return (0.9, [FailureCategory.Termal, FailureCategory.Pneumatik, FailureCategory.Elektrikal]);
        }

        if (lower.Contains("test") || lower.Contains("balancing") || lower.Contains("qc"))
        {
            return (0.65, [FailureCategory.KontrolPlc, FailureCategory.Elektrikal, FailureCategory.Hidrolik]);
        }

        return (1.0, [FailureCategory.Mekanikal, FailureCategory.Elektrikal, FailureCategory.KontrolPlc]);
    }

    public static (int ScenarioIndex, DamageScenarioTemplate Template, FailureSeverity Severity) PickScenario(
        MachinePlacementRef placement,
        Random random)
    {
        var usePreferred = placement.PreferredCategories.Length > 0 && random.Next(100) < 78;
        List<int> matchingIndices = [];

        if (usePreferred)
        {
            var preferredSet = placement.PreferredCategories;
            for (var i = 0; i < Scenarios.Count; i++)
            {
                if (Array.IndexOf(preferredSet, Scenarios[i].Category) >= 0)
                {
                    matchingIndices.Add(i);
                }
            }
        }

        var scenarioIndex = matchingIndices.Count > 0
            ? matchingIndices[random.Next(matchingIndices.Count)]
            : random.Next(Scenarios.Count);

        var template = Scenarios[scenarioIndex];
        var severity = PickSeverity(template.LikelySeverities, random);
        return (scenarioIndex, template, severity);
    }

    public static RepairTimingBudget GetTimingBudget(FailureSeverity severity, Random random)
        => severity switch
        {
            FailureSeverity.Ringan => new(
                ScheduleCreateDelayMinutes: random.Next(5, 25),
                ScheduleLeadMinutes: random.Next(15, 60),
                KytCreateDelayMinutes: random.Next(10, 30),
                KytReviewDelayMinutes: random.Next(5, 25),
                RepairWorkMinutes: random.Next(20, 75)),
            FailureSeverity.Sedang => new(
                ScheduleCreateDelayMinutes: random.Next(10, 45),
                ScheduleLeadMinutes: random.Next(30, 150),
                KytCreateDelayMinutes: random.Next(15, 60),
                KytReviewDelayMinutes: random.Next(10, 45),
                RepairWorkMinutes: random.Next(60, 180)),
            FailureSeverity.Berat => new(
                ScheduleCreateDelayMinutes: random.Next(15, 60),
                ScheduleLeadMinutes: random.Next(45, 240),
                KytCreateDelayMinutes: random.Next(20, 90),
                KytReviewDelayMinutes: random.Next(15, 60),
                RepairWorkMinutes: random.Next(150, 420)),
            _ => new( // Kritis
                ScheduleCreateDelayMinutes: random.Next(5, 20), // respon cepat untuk breakdown kritis
                ScheduleLeadMinutes: random.Next(20, 90),
                KytCreateDelayMinutes: random.Next(15, 60),
                KytReviewDelayMinutes: random.Next(10, 40),
                RepairWorkMinutes: random.Next(240, 720))
        };

    public static string GetShiftLabel(DateTime utcTime)
    {
        var wibHour = new DateTimeOffset(DateTime.SpecifyKind(utcTime, DateTimeKind.Utc))
            .ToOffset(TimeSpan.FromHours(WibOffsetHours))
            .Hour;

        return wibHour switch
        {
            >= 7 and < 15 => "Shift 1",
            >= 15 and < 23 => "Shift 2",
            _ => "Shift 3"
        };
    }

    public static string MapLifecycleToMachineStatus(BreakdownLifecycle lifecycle)
        => lifecycle switch
        {
            BreakdownLifecycle.OpenReport => MachineStatuses.Rusak,
            BreakdownLifecycle.PendingSchedule => MachineStatuses.Pending,
            BreakdownLifecycle.PendingKyt => MachineStatuses.Pemeriksaan,
            BreakdownLifecycle.InProgressRepair => MachineStatuses.Perbaikan,
            _ => MachineStatuses.Operasional
        };

    public static DateTime ClampTimestamp(DateTime candidate, DateTime minUtc, DateTime maxUtc)
    {
        if (maxUtc < minUtc)
        {
            return minUtc;
        }

        if (candidate < minUtc)
        {
            return minUtc;
        }

        return candidate > maxUtc ? maxUtc : candidate;
    }

    public static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];

    private static FailureSeverity PickSeverity(FailureSeverity[] likelySeverities, Random random)
    {
        // Distribusi realistis: Sedang paling sering, Kritis paling jarang
        if (likelySeverities.Length == 0)
        {
            return FailureSeverity.Sedang;
        }

        var roll = random.Next(100);
        var desired = roll switch
        {
            < 28 => FailureSeverity.Ringan,
            < 68 => FailureSeverity.Sedang,
            < 90 => FailureSeverity.Berat,
            _ => FailureSeverity.Kritis
        };

        return Array.IndexOf(likelySeverities, desired) >= 0
            ? desired
            : likelySeverities[random.Next(likelySeverities.Length)];
    }
}