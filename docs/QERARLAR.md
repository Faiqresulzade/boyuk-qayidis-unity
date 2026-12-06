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
| Q9 | Unity layihəsi **yeni repoda** (görünürlük: Q29 — public qalır): `Faiqresulzade/boyuk-qayidis-unity`. Ağır fayllar Git LFS ilə (Karantin kimi). |
| Q10 | Köhnə repo `Faiqresulzade/boyuk-qayidis` istinad (reference) kimi qalır: köhnə oyunun kodu, data, testlər, keystore oradadır. |

## Qrafika və cihazlar
| # | Qərar |
|---|---|
| Q11 | Xəritələrin planı **indikinin eynisi (1:1)**: eyni relyef, yollar, evlərin yerləri, düşmən mövqeləri, tapşırıq nöqtələri. Yalnız qrafika yaxşılaşır. |
| Q12 | Ən zəif hədəf: **Android 7+, 2 GB RAM** (minimum versiya Q27 ilə dəqiqləşdi: Android 7.1, API 25). Keyfiyyət səviyyələri: güclü telefonda Ultra, zəif telefonda Low. (Diqqət: Unity 6-nın minimum Android API-si Faz 2-də yoxlanmalıdır — bax ARXITEKTURA.md §2.) |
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
| Q22 | ~~Karantin (`Faiqresulzade/Baku-quarantine`) ilə **ortaq kod paketi** olacaq (silah sistemi, idarəetmə, keyfiyyət səviyyələri, kamera, animasiya, audio, UI dəsti, reklam/analitika qatı). Onlayn qatı ortaq deyil (Karantin Netcode + UGS, bu oyun Firebase RTDB).~~ **Əvəz olundu: Q28.** |
| Q23 | ~~Prioritet: **Karantin əvvəl**. "Başla" deyiləndə Böyük Qayıdış-da əvvəl **arxitektura + plan** hazırlanır (bu repo), kodlama Karantinin cari mərhələsi bitəndən sonra başlayır.~~ **Əvəz olundu: Q24.** |

## 3 dekabr 2026, ikinci sessiya ("başla")
| # | Qərar |
|---|---|
| Q24 | "Başla" — fazalarda **dayanmadan davam et**, mümkün qədər irəli get, hər fazanın sonunda hesabat ver. İşin çoxluğuna baxmayaraq **hər işə ciddi yanaş**. (Q23-ü əvəz edir: kodlama indi başlayır.) |
| Q25 | Proqres köçürmə üçün köhnə oyuna "export" yeniləməsi (T1.10, 2.9.17, versionCode 97) **Unity hazır olmağa yaxın** hazırlanır — format sonra dəyişsə təkrar yeniləmə lazım olmasın. |
| Q26 | Faza hesabatları **yalnız qısa xülasə**: nə edildi, problem var ya yox. Detallar repoda. |
| Q27 | **Unity 6.3 LTS** (dekabr 2027-yə qədər dəstək), minimum **Android 7.1 (API 25)**. Android 7.0 telefonları Unity yeniləməsini almır, Play onları köhnə 2.9.16-da saxlayır. (Unity 6.0 Android 7.0-ı dəstəkləyirdi, amma dəstəyi oktyabr 2026-da bitib.) |
| Q28 | Karantinlə **ortaq paket yoxdur** — iki oyunun kodu ayrı-ayrıdır (Q22-ni əvəz edir). Karantindən fikir/kod götürmək olar, amma asılılıq yoxdur; Karantin reposuna toxunulmur. |
| Q29 | Repo **public qalır** (GitHub Actions public repoda limitsizdir). Keystore, parollar, secret-lər bu repoya heç vaxt yazılmır (onsuz da qayda idi). |
| Q30 | CI secret-ləri (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`) Faiq **sonra** əlavə edəcək. CI faylları hazır olur, ilk kompilyasiya yoxlaması secret-lər gələndə. |
| Q31 | (4.12) Lisenziyalı assetlər (Asset Store, Mixamo; Sketchfab CC-BY də) ayrıca **private** repoda: `boyuk-qayidis-assets` (release-lərdə, dalğa-dalğa). Əsas repo public qalır (Actions limitsiz). CI onu `ASSETS_TOKEN` (fine-grained, read-only) ilə çəkir. Faiq faylları brauzerdə endirir (Claude Chrome ilə), release-ə özü yükləyir. Asset Store paketləri yalnız Unity Editor ilə endirilir — qərar gözlənilir. |
| Q32 | (5.12) **TPS əsas rejimdir, FPS ayarlardadır** (köhnə oyunun TPS kamerası və hərəkətləri əsasında). |
| Q33 | (6.12) **Ən önəmli sistem — oyunçu (player controller): bədən, silah tutma, yeriş/qaçış animasiyaları, TPS/FPS kamera, FPS qolları.** Prioritet budur; detallı, keyfiyyətli işlənməlidir. Alətlər: Blender (CI-da başsız — modelləri/animasiyaları redaktə, önizləmə), Claude in Chrome (asset tapmaq/endirmək), yerli proqram renderi (`tools/viewmodel`), sürətli oyunçu test səhnəsi. Problemin kökü araşdırılır və həll olunur, sonra digər fazalar. |
| Q34 | (6.12) TPS-də **nişan alanda kamera çiyin üstündən yaxınlaşır** (FOV daralır, bədən və silah görünür, nişangah ekranda) — köhnə oyun kimi FPS nişangahına keçmir. |
| Q35 | (6.12) **FPS qolları**: LokitoBlu modelinin çılpaq qolu əvəzinə formamızın kamuflyaj qolu + tünd əlcək (Blender-də), saat yoxdur — TPS əsgəri ilə eyni görünüş. |
