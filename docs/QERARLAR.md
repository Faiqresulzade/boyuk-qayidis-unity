# Qərarlar — Böyük Qayıdış Unity versiyası

Hamısı Faiqin cavablarıdır (3 dekabr 2026, çat sessiyası). Yeni qərar olanda bu fayla tarixlə əlavə et, köhnəni silmə,
"əvəz olundu" kimi qeyd et.

## Əsas məqsəd
| # | Qərar |
|---|---|
| Q1 | Unity-yə keçməyin səbəbi **qrafikadır**. Ən önəmli şey qrafikadır. |
| Q2 | Oyunun **bütün funksiyaları olduğu kimi** Unity-də yazılır (tam paritet). Heç bir funksiya itməməlidir. |
| Q3 | İş qaydası: əvvəl **arxitektura**, sonra **plan**, sonra işi **tasklara bölüb hissə-hissə** etmək. |

## Play və paket
| # | Qərar |
|---|---|
| Q4 | Unity versiyası **eyni oyuna yeniləmə** kimi çıxır: `com.faig.boyukqayidis`, eyni upload key (SHA-256 `C2:F6:1F:11:…:9A:D0`). versionCode köhnə oyunun sonuncusundan böyük olmalıdır (indi 96). |
| Q5 | Köhnə oyunçuların proqresi **köçürülür**: coin, XP/rütbə, alınmış silahlar/upgrade-lər/texnika/formalar/skinlər, keçilmiş missiyalar, gündəlik seriya və s. |
| Q6 | Play-ə yalnız **bütün funksiyalar hazır olanda** çıxır (tam paritet), bir yeniləmə kimi. |
| Q7 | Unity hazırlanarkən köhnə WebView oyunu **dondurulur**: yalnız xəta düzəlişi. Yeni xəritələr (Xocalı, Laçın dəhlizi) birbaşa Unity-də çıxır. İstisna: proqresi köçürmək üçün köhnə oyuna bir "export" yeniləməsi lazımdır (bax ARXITEKTURA.md §12). |
| Q8 | Android indi, **iOS sonra** — arxitektura iOS-a mane olmamalıdır (platformaya bağlı kod ayrı qatda). |

## Repo
| # | Qərar |
|---|---|
| Q9 | Unity layihəsi **yeni private repoda**: `Faiqresulzade/boyuk-qayidis-unity`. Ağır fayllar Git LFS ilə (Karantin kimi). |
| Q10 | Köhnə repo `Faiqresulzade/boyuk-qayidis` istinad (reference) kimi qalır: köhnə oyunun kodu, data, testlər, keystore oradadır. |

## Qrafika və cihazlar
| # | Qərar |
|---|---|
| Q11 | Xəritələrin planı **indikinin eynisi (1:1)**: eyni relyef, yollar, evlərin yerləri, düşmən mövqeləri, tapşırıq nöqtələri. Yalnız qrafika yaxşılaşır. |
| Q12 | Ən zəif hədəf: **Android 7+, 2 GB RAM**. Keyfiyyət səviyyələri: güclü telefonda Ultra, zəif telefonda Low. (Diqqət: Unity 6-nın minimum Android API-si Faz 2-də yoxlanmalıdır — bax ARXITEKTURA.md §2.) |
| Q13 | Yükləmə həcmi **vacib deyil**, hər şey birlikdə yüklənir. Texniki olaraq Play-in 200 MB baza limitinə görə install-time asset pack-lər istifadə olunur — oyunçu üçün fərq yoxdur. |
| Q14 | İşıq: **bir neçə hazır vaxt** (səhər/gün/axşam/gecə və s., köhnə oyunun 16 `dc` presetinə uyğun), bişmiş (baked) işıq. Tam dinamik gecə-gündüz yoxdur. |
| Q15 | UI: **eyni funksiyalar, yeni dizayn** — bütün ekranlar və düymələr qalır, amma yeni qrafikaya uyğun real stil. |

## Onlayn
| # | Qərar |
|---|---|
| Q16 | Onlayn **indiki Firebase RTDB** üzərində qalır (layihə `boyuk-qayidis`, europe-west1, anonim auth). |
| Q17 | Köhnə və yeni versiya **bir-biri ilə oynamır**: Unity yeni protokol (pv 4) işlədir, köhnə oyunçulara lobbidə "yenilə" deyilir. |

## Assetlər
| # | Qərar |
|---|---|
| Q18 | Modellər və səslər **yalnız pulsuz** (kommersiya istifadəsinə icazəli lisenziya). |
| Q19 | Əsgərlər: **daha real pulsuz modellər** + Mixamo animasiyaları. Formalar Blender-də Azərbaycan ordusuna uyğunlaşdırılır. |
| Q20 | Səslər: **yeni real səslər** (atış, partlayış, texnika, 3D məkan səsi, əks-səda). Radio səsləri (ElevenLabs "Arif", `app/src/main/assets/vo/`) qalır. |
| Q21 | Axın Karantin kimidir: Faiq saytlardan yükləyib çata atır, Claude layihəyə əlavə edir, lazım olsa Blender-də uyğunlaşdırır. |

## Karantinlə əlaqə
| # | Qərar |
|---|---|
| Q22 | Karantin (`Faiqresulzade/Baku-quarantine`) ilə **ortaq kod paketi** olacaq (silah sistemi, idarəetmə, keyfiyyət səviyyələri, kamera, animasiya, audio, UI dəsti, reklam/analitika qatı). Onlayn qatı ortaq deyil (Karantin Netcode + UGS, bu oyun Firebase RTDB). |
| Q23 | Prioritet: **Karantin əvvəl**. "Başla" deyiləndə Böyük Qayıdış-da əvvəl **arxitektura + plan** hazırlanır (bu repo), kodlama Karantinin cari mərhələsi bitəndən sonra başlayır. |
