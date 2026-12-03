# Arxitektura — Böyük Qayıdış (Unity)

Status: **layihə (draft)**, 3 dekabr 2026; Q24–Q30-dan sonra yeniləndi (ortaq paket yox, Unity 6.3 / API 25, Faz 1 ixracı hazır). "Yoxlanmalı" yazılan yerlər Faz 2-də prototiplə
təsdiqlənməli və bu fayl yenilənməlidir. Qərarlar: [QERARLAR.md](QERARLAR.md). Funksiyalar: [FUNKSIYALAR.md](FUNKSIYALAR.md).

---

## 1. Prinsiplər
1. **Qrafika birinci** (Q1). Hər sistem keyfiyyət səviyyəsinə (tier) görə miqyaslanır: Ultra güclü telefonda ən yaxşı görüntü,
   Low 2 GB RAM-lı telefonda oynanılan oyun.
2. **Tam paritet** (Q2). Köhnə oyunun rəqəmləri (zərər, sürət, qiymət, XP, limitlər) və ID-ləri (xəritə id, missiya id,
   reklam növü, analitika hadisə adları, saxlama açarları) **dəyişmir**. Bunlar köhnə oyundan ixrac olunur, əl ilə yenidən yazılmır.
3. **Data-driven**. Silahlar, texnika, düşmənlər, missiyalar, mərhələlər, mağaza, rütbələr — hamısı data (ScriptableObject /
   JSON). Kod yalnız davranışdır.
4. **Platforma qatı ayrıdır** (Q8). Reklam, analitika, push, paylaşma, Play Games — hamısı interfeys arxasında; Android
   implementasiyası, Editor üçün saxta (fake) implementasiya. iOS sonra eyni interfeysə əlavə olunur.
5. **Böyüməyə hazır**. Yeni xəritə / silah / texnika = yeni data + (lazım olsa) yeni mərhələ handler-i. Mərkəzi kodu dəyişmədən.
6. **Karantindən asılılıq yoxdur** (Q28): ümumi sistemlər (giriş, kamera, keyfiyyət, save, audio, UI dəsti, platforma) bu repoda
   `BQ.Kit` assembly-sindədir. Karantindən fikir/kod götürmək olar, paket paylaşılmır.

## 2. Texnologiya
| Sahə | Seçim | Qeyd |
|---|---|---|
| Mühərrik | **Unity 6.3 LTS** (`6000.3.30f1`, dəstək dekabr 2027-yə qədər) — Q27 | CI image ProjectVersion-dakı 6000.3 üçün ən son Android image-i seçir |
| Render | URP (Universal Render Pipeline) | HDRP Android-də yoxdur. URP + yaxşı işıq + post = mobil üçün ən real yol |
| Skript backend | IL2CPP, **ARMv7 + ARM64** | 2 GB RAM-lı köhnə telefonların bir qismi 32-bit-dir; Play 64-bit tələb edir — ikisi birlikdə |
| Min Android | **API 25 (Android 7.1)** — Q27 (T2.1) | Unity 6.3-ün minimumu API 25-dir; GMA Next-Gen SDK API 24, Firebase (BoM 35) API 23 — Unity həlledicidir. Target API 36 |
| Grafik API | Vulkan + OpenGL ES 3.x fallback | Köhnə/zəif telefonlarda Vulkan driver-ləri problemli olur — cihaz siyahısı ilə GLES-ə məcburi keçid |
| Giriş | Input System (yeni) | Touch, giroskop, klaviatura/siçan (redaktor testləri) |
| Animasiya | Mecanim Humanoid + Animation Rigging (IK) | Mixamo klipləri humanoid olaraq retarget |
| Naviqasiya | AI Navigation (NavMesh) | Xəritə başına bişirilir; generator xəritələri üçün runtime NavMesh |
| Assetlər | Addressables + Play Asset Delivery (install-time pack-lər) | Q13: hamısı birlikdə yüklənir |
| Lokalizasiya | Unity Localization | az + en, köhnə oyunun mətnlərindən import |
| Onlayn | Firebase Unity SDK: Auth (anonim) + Realtime Database | Q16 |
| Reklam | Google Mobile Ads Unity plugin + Unity Ads mediation adapter + UMP | Köhnə ad unit-lər qalır |
| Analitika | Firebase Analytics + Crashlytics + Messaging (Unity SDK) | Hadisə adları eyni |
| Bildiriş | Unity Mobile Notifications (lokal) + FCM (push) | |
| Play Games | Google Play Games plugin for Unity | Reytinq id-ləri köhnə `games.xml`-dən |
| CI | GitHub Actions + `unityci/editor` docker (Karantin kimi) | Secret-lər: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`, keystore |

## 3. Repo strukturu
```
boyuk-qayidis-unity/
├─ HANDOFF.md                 ← yeni sessiya buradan başlayır
├─ docs/                      ← qərarlar, arxitektura, funksiyalar, plan, assetlər, köhnə oyun xəritəsi
├─ Assets/
│  ├─ _Game/                  ← bu oyuna xas hər şey
│  │  ├─ Scripts/<Assembly>/  ← bax §5
│  │  ├─ Data/                ← ScriptableObject-lər (silah, texnika, missiya, mağaza…)
│  │  ├─ Maps/<mapId>/        ← səhnə, terrain, lighting scenario-lar, NavMesh
│  │  ├─ Prefabs/ Art/ Audio/ UI/ Localization/
│  ├─ ThirdParty/             ← pulsuz assetlər (lisenziya faylı ilə, bax ASSETLER.md)
├─ Packages/
│  ├─ manifest.json
├─ data/export/               ← köhnə oyundan ixrac olunmuş JSON (Faz 1), importerin girişi
├─ tools/
│  ├─ export/                 ← köhnə oyundan data ixracı (Node + Playwright)
│  ├─ blender/                ← model hazırlama skriptləri (bpy)
│  └─ ci/
├─ ci/unity.trigger           ← Karantin kimi: dəyiş + push = CI build
└─ .github/workflows/
```

## 4. Ümumi sistemlər (`BQ.Kit`) — Karantinlə paylaşılmır (Q28)
- Əvvəlki plan (ortaq `fps-core` paketi, Q22) ləğv olundu. Ümumi, oyundan asılı olmayan sistemlər bu repoda `BQ.Kit` assembly-sindədir:
  giriş (touch, giroskop, klaviatura), kamera (FPS/TPS), keyfiyyət səviyyələri və adaptiv keyfiyyət, save çərçivəsi, audio menecer,
  UI dəsti, platforma interfeysləri (`IAds`, `IAnalytics`…), lokalizasiya köməkçiləri, debug/perf alətləri.
- `BQ.Kit` oyunun heç bir assembly-sinə istinad etmir (yuxarı asılılıq yoxdur) — lazım olsa gələcəkdə ayrıca paketə çıxarmaq asandır.

## 5. Kod qatları (assembly definition-lar)
| Assembly | Nə edir | Asılı olduğu |
|---|---|---|
| `BQ.Kit` | Oyundan asılı olmayan sistemlər (§4). İndi: platforma interfeysləri + `FakePlatform` (mühərriksiz, `noEngineReferences`). Giriş/kamera/keyfiyyət/audio/UI kimi mühərrikli hissələr `BQ.Kit.Runtime`-da olacaq | — |
| `BQ.Core` | ID-lər, data tipləri, RNG (köhnə oyunla eyni), hadisə şinası (event bus), servis lokatoru, köhnə oyunun formulları (C# port) | Kit |
| `BQ.Data` | ScriptableObject tərifləri: WeaponDef, VehicleDef, EnemyDef, MapDef, MissionDef, StageDef, ShopItem, RankDef… | Core |
| `BQ.Gameplay` | Oyunçu, silah istifadəsi, can/zireh, inventar/loot, interaksiya | Kit, Core, Data |
| `BQ.AI` | Düşmən AI, dəstə AI, persepsiya, örtük, AI LOD | Gameplay |
| `BQ.Missions` | Missiya icrası, mərhələ handler-ləri, checkpoint, radio, kinematika, generator (sonsuz bölgələr) | Gameplay, AI |
| `BQ.Vehicles` | Ümumi texnika çərçivəsi + heli, jet, tank/APC, dron, Harop | Gameplay |
| `BQ.Meta` | Coin, XP/rütbə, mağaza, upgrade, forma/skin, gündəlik, hədiyyə kodları, dəvət, reytinq sayğacları | Core, Data |
| `BQ.Online` | Firebase transport, lobbi, otaq, co-op sinxron, bulud yaddaşı, battleground sinxron | Missions, Meta |
| `BQ.Platform` | Android implementasiyaları (reklam, analitika, push, referrer, paylaşma, Play Games, miqrasiya oxuyucu) | Core |
| `BQ.UI` | Menyu, ekranlar, HUD, layout redaktoru | hamısı (yalnız oxuyur, hadisə göndərir) |
| `BQ.Editor` | Importerlər (data/export → SO + səhnə), xəritə alətləri, look-dev alətləri, build skriptləri | — |
| `BQ.Tests` | EditMode (formul paritet testləri) + PlayMode (bot ilə missiya keçmə, perf). Mühərriksiz testlər (`Tests/EditMode/Core`) həm Unity-də, həm `dotnet test`-də (`tools/dotnet`, `logic.yml`) işləyir | — |
| `BQ.Bootstrap` | Editor: paket quraşdırma (adla), CI giriş nöqtələri, Android build — heç nəyə istinad etmir, həmişə kompilyasiya olunur | — |

Qayda: Gameplay UI-ı tanımır (UI hadisələrə qulaq asır). Platforma kodu yalnız `BQ.Platform`-da, qalanı interfeysi görür.

## 6. Data axını: köhnə oyun → Unity (paritetin açarı)
Köhnə oyunda xəritələr **kodla qurulur** (seed + build funksiyası). 1:1 köçürmə üçün onları yenidən əl ilə yazmırıq —
köhnə oyunu headless brauzerdə işlədib **qurulmuş nəticəni ixrac edirik** (Faz 1 — **hazırdır**, 3 dekabr 2026). Real format və
fayllar: [`data/export/README.md`](../data/export/README.md); aşağıdakı sxem ilkin plandır:

```
köhnə game.html (Playwright, /root/bq/t2 test səhifəsi)
   └─ tools/export/*.js  → data/export/
        maps/<id>.json     : heightfield (n×n, addım), su/çay, yollar (spline), evlər (yer, ölçü, mərtəbə, fasad, açılışlar,
                             material, dağıntı), xüsusi binalar/landmark-lar, proplar, bitki örtüyü (növ + nöqtələr),
                             spawn-lar, örtük nöqtələri, mərhələ nöqtələri, landmark faktları (az/en), xəritə kartı
        missions/<map>.json: missiyalar → mərhələlər (növ + bütün parametrlər), tod, hava, dəstə, loadout, mətnlər
        weapons.json, vehicles.json, enemies.json (yg + rollar), shop.json, ranks.json, daily.json, adlimits.json
        strings_az.json / strings_en.json, radio.json (+ vo açarları), names.json (divar adları)
   └─ Unity BQ.Editor importerləri → ScriptableObject-lər + xəritə səhnələri (terrain + prefab yerləşdirmə)
```
- Evlər: ixracdakı hər evin ölçüsü/açılışları ilə **modulyar real ev dəsti** (Qarabağ daş evləri, suvaqlı evlər, kərpic)
  avtomatik yığılır — eyni yer, eyni ölçü, eyni pəncərə/qapı yerləri → AI, örtük və tapşırıqlar eyni işləyir.
- Landmark-lar (Gəncə qapısı, Gövhər Ağa məscidləri, Ağdam Cümə məscidi, Xudafərin körpüləri və s.) — xüsusi modellər
  (Blender, foto istinadla), ixracdakı yer və ölçüyə qoyulur.
- Mərhələ/missiya **məntiqi** isə C#-da yenidən yazılır (handler-lər), parametrləri ixracdan gəlir.
- Yoxlama: köhnə və yeni oyunda eyni kamera nöqtəsindən skrinşot (yan-yana) + bot keçidi.

## 7. Missiya sistemi
- `MissionRunner`: missiyanı yükləyir, mərhələləri ardıcıl işlədir, checkpoint saxlayır, qələbə/uğursuzluq verir.
- `IStageHandler` hər növ üçün bir sinif: `Destroy`, `Reach`, `Escort`, `Raise`, `Defend`, `Stealth`, `Overwatch`, `Hold`,
  `Rescue`, `Recon`, `Minefield`, `Artillery`, `Endless` + xüsusi: `XtSnipe`, `XtDemine`, `XtCover`, `XtEvac`, `BtDrop`,
  `BtBoard`, `BtLoad`, `BtIntercept`, `DrSpot`, `DrFly`, `DrIntercept`, `JtIntercept`, `ZrIed`, `AtHostage`, `AtCqb`, `AtHvt`,
  `AtHevac`, `BrZone` … (tam siyahı ixracdan çıxarılır).
- Mərhələ = data (növ + parametrlər) + handler. Yeni növ = yeni handler, qalan heç nə dəyişmir.
- Pacing (düşmənlərin mərhələ ilə gəlməsi), dalğalar, `__more` (dəstəyə görə əlavə düşmən) formulları köhnə ilə eyni.
- ID-lər köhnə kimi: `map.id` + `mission.id` (məs. `shusha:main`, `agdam:kolon`, `r12:s1tank`) — saxlama, analitika, onlayn
  üçün vacibdir.
- Sonsuz bölgələr generatoru (`inf_*`) C#-a köçürülür, **köhnə PRNG ilə eyni** ki, region k eyni ad və missiyaları versin
  (oyunçunun proqresi region nömrəsi ilə saxlanılır). Relyef hissəsi yeni qrafikaya uyğunlaşdırılır, amma plan eyni qalır.

## 8. Oyunçu, kamera, animasiya
- Oyunçu: `CharacterController` əsaslı (deterministik, mobil üçün ucuz), köhnə sürətlər və hündürlüklər.
- FPS: ayrıca əl + silah viewmodel-i (öz kamerası/layı, FOV ayrı). TPS: tam bədən (§Q19 real model), silah eyni data.
- Animasiya: Mixamo klipləri (köhnə oyunun 76 klipinin eyniləri, Mixamo-dan humanoid FBX olaraq yenidən yüklənir),
  Animator layer-ləri: aşağı bədən lokomosiya (8 istiqamət blend tree), yuxarı bədən aksiyaları (reload, qumbara, bıçaq,
  holster), Animation Rigging: foot IK (ayaq sürüşməsi yox), sol əl IK silaha, tüfəng çiyində, baş/onurğa nişana.
- Eyni animasiya sistemi dəstə, düşmən və lobbi əsgərləri üçün; uzaqda AI/animasiya LOD (köhnə: <14 m hər kadr … >70 m 5-ci).

## 9. Silahlar
- `WeaponDef` (statlar ixracdan: magSize, rate, dmg, hip, ads, recoil, reload, noise, zoom, pellets, ap, pool…).
- Atış: hitscan + uzaq snayperlər üçün sadə ballistika (köhnə oyunun davranışına uyğun — Faz 1-də yoxlanır).
- Attachment-lər: optika (red-dot, 2×, 3×, PSO 4×/6×, öz optikası), lazer, səsboğucu.
- Skinlər: obyekt-məkanında camo shader (UV-siz, köhnə kimi), FPS/TPS/lobbi eyni material.
- Modellər: yeni real pulsuz modellər (ASSETLER.md); tapılmayanlar (Vaşaq, İstiqlal, UP-7.62, Zəfər) Blender-də.

## 10. AI
- Persepsiya: görmə konusu + LOS raycast, səs (silahın `noise` dəyəri, səsboğucu), işıq/gecə əmsalı.
- FSM: Idle → Patrol → Investigate → Attack (örtük, flank, qumbara) → Dead; rollar data ilə.
- Dəstə: formasiya, əmrlər (izlə/saxla/hücum), yaralı vəziyyəti, dirilmə.
- Texnika AI: yol spline-ı ilə konvoy, tank atəşi, ATGM, ZU, SAM, qırıcı/helikopter yolları.
- Performans: AI update tezliyi məsafəyə görə, 100 düşmənli battleground üçün AI LOD + instancing (Low-da "lite" bədən).

## 11. Qrafika
### 11.1 Keyfiyyət səviyyələri (təklif, Faz 3-də rəqəmlər təsdiqlənir)
| | Low (2 GB) | Medium | High | Ultra |
|---|---|---|---|---|
| Rezolyusiya | 0.6–0.75 dinamik | 0.8 | 0.9 | 1.0 |
| FPS | 30 | 30/45 | 60 | 60 |
| Kölgə | yalnız günəş, 1 kaskad, 25 m | 2 kaskad, 50 m | 2–3 kaskad, 80 m | 4 kaskad, 120 m, yumşaq |
| İşıq | lightmap/APV + SH | + specular probe | + SSAO | + SSAO yüksək, kontakt kölgə |
| Post | tonemap + rəng | + bloom | + DoF (ADS), motion blur yox | + bütün |
| Tekstur | 512 | 1024 | 2048 | 2048 + detail |
| Bitki | qısa məsafə, impostor | orta | uzun, külək | uzun, sıx ot |
| Decal-lar (güllə izi, graffiti, dağıntı) | az, yaxın | orta | hamısı | hamısı |
| Personajlar | LOD1–2, sadə shader | LOD0 yaxında | LOD0 | LOD0 + yüksək tekstur |
- Avtomatik seçim: GPU adı + RAM + ilk açılışda qısa benchmark; adaptiv keyfiyyət (dinamik rezolyusiya + 30 FPS geri düşmə və
  bərpa — köhnə oyun kimi, HO §2.0.2 D).
### 11.2 İşıq (Q14)
- 16 vaxt presetinin (`dc[0..15]`) hər biri bir **lighting scenario**: günəş istiqaməti/rəngi, səma, duman, ambient.
- Statik kampaniya xəritələri: bişmiş işıq (APV lighting scenarios və ya lightmap set-ləri) — **yoxlanmalı (Faz 3):** Unity 6
  URP-də APV lighting scenario blending mobil telefonda nə qədər yaddaş/performans tələb edir; alternativ = hər xəritə üçün
  yalnız istifadə olunan presetlərin lightmap-ları.
- Runtime qurulan xəritələr (sonsuz bölgələr, battleground) bişirilə bilmir → real vaxt günəş + preset-ə görə SH ambient +
  (High+) SSAO. Bunlar statik xəritələrlə vizual uyğun olmalıdır (Faz 3-də yan-yana yoxlanır).
- Hava: yağış (partikl + islaq səth), duman (hündürlük dumanı), gecə (səsboğucu missiyalar, IR dron görüntüsü).
### 11.3 Mühit
- Terrain: ixrac heightfield → Unity Terrain (layers: torpaq, ot, daş, yol, palçıq), uzaq dağ halqaları real dağ siluetləri ilə.
- Bitki: köhnə növlər (küknar/şam, palıd, vələs, qovaq, üzüm bağı, bağlar) — real pulsuz modellər, GPU instancing, LOD + impostor.
- Binalar: modulyar dəstlər + landmark modelləri; müharibə dağıntısı və graffiti URP Decal Projector ilə (köhnə yerləşdirmə
  qaydaları: landmark/adlı binaya yox, pəncərə üstünə yox).
- FX: atış alovu, tracer, toz/qum zərbələri (material növünə görə), partlayış, tüstü, yanğın, qan (16+ reytinqə uyğun yüngül).

## 12. Saxlama və proqres köçürmə (Q5)
- `SaveData` (JSON, versiyalı): köhnə localStorage açarlarının məzmunu eyni semantika ilə — `bq_shop`, `bq_rank`/XP,
  `bq_done`, `bq_dy`, `bq_sk`, `bq_lb`, `bq_inf`, `bq_ref`, `bq_wall`, `bq_squadn`, `bq_nick`, parametrlər, layout.
  (Tam açar siyahısı Faz 1-də ixrac olunur.)
- **Köçürmə yolu (əsas):** köhnə oyuna son bir "export" yeniləməsi (WebView 2.9.17): JS bütün `bq_*` açarlarını oxuyur →
  bridge → `filesDir/bq_migrate.json`. Unity versiyası ilk açılışda bu faylı oxuyur, `SaveData`-ya çevirir, faylı silir,
  `bq_migrate` hadisəsi göndərir. Bu yeniləmə Unity-dən **əvvəl** çıxmalıdır ki, oyunçuların çoxu onu alsın.
- **Ehtiyat yol:** export yeniləməsini almayanlar üçün Unity WebView-in localStorage faylını özü oxuyur
  (`app_webview/Default/Local Storage/leveldb`, sadə LevelDB oxuyucu) — Faz 12-də yoxlanır.
- Onlayn kimlik: köhnə anonim Firebase hesabı WebView-in daxilində saxlanılır, Unity SDK onu götürə bilmir → Unity yeni anonim
  hesab yaradır. Export köhnə uid-i, nik-i, dost kodunu və dost siyahısını da yazır; Unity bunları yeni uid-ə yenidən bağlayır
  (`codes/` yolu, dostlar, `refs/` — dəvət mükafatının itməməsi üçün köhnə uid → yeni uid xəritəsi). Dəqiq axın Faz 11-də
  qaydalarla birlikdə yazılır.

## 13. Onlayn (Q16, Q17)
- Eyni Firebase layihəsi və RTDB. Yollar köhnə kimi (`users`, `codes`, `rooms`, `invites`, `refs`, `walls`, `gifts`,
  `gifts_used`), qaydalar `workspace/online/rules.json`-dan; yeni sahə lazım olsa qaydalar yenilənir.
- Protokol **pv 4**: Unity paketləri ikili/kompakt massivlər; köhnə pv 3 otaqları ilə qarışmır (lobbi "yenilə" deyir).
- Model köhnə kimi: host otaq/missiya seçir; düşmən sahibliyi (ən yaxın oyunçu, 20 m histerezis); 125 ms-də max bir yazı,
  dead reckoning; puppet-lər 100–120 ms gecikmə ilə interpolasiya; hadisələr (zərər, öldürmə, qələbə).
- Spark limiti (100 bağlantı): yalnız onlayn ekranda qoşul, fonda `GoOffline`.
- Firebase Unity SDK-nın mobil performansı (GC, listener-lər) Faz 11-in əvvəlində ölçülür; problem olsa REST/streaming öz
  transportumuz (interfeys eyni qalır).

## 14. Platforma (Android)
- Interfeyslər: `IAds` (rewarded, kind → nəticə, limitlər oyun qatında), `IConsent`, `IAnalytics` (event + user property),
  `ICrash`, `IPush`, `ILocalNotif`, `IReferrer`, `IShare` (mətn + şəkil), `ILeaderboards`, `IMigration`.
- Editor-da hamısının saxta versiyası (reklam = 1 s gözlə + uğur/uğursuz seçimi) — testlər üçün.
- Analitika: köhnə hadisə adları və parametr adları **eyni** (GA4-də qeydə alınmış custom dimension-lar işləsin). Yeni
  hadisələr `bq_u_*` prefiksi ilə (Unity-ə xas).
- AndroidManifest: POST_NOTIFICATIONS, ACCESS_NETWORK_STATE, AD_ID, FileProvider (paylaşma), Play Games APP_ID.
- İmza: upload key (`keystore/boyuk-qayidis-upload.jks` köhnə repoda). CI-da GitHub secret kimi (base64) saxlanılır,
  repo-ya **kopyalanmır**.

## 15. UI
- Bütün köhnə ekranlar və düymələr qalır, yeni dizayn (Q15). Dizayn Faz 3-də maket kimi Faiqə göstərilir.
- Texnologiya: menyular üçün UI Toolkit, HUD üçün uGUI (Canvas, az draw call, touch üçün sadə).
- Touch layout redaktoru: hər düymə sürüklənir, ölçü dəyişir, JSON-da saxlanılır; köhnə "ergonomik" default düzülüş
  (HO §2.9.9–2.9.11) başlanğıc kimi.
- Mətnlər yalnız Localization cədvəllərindən (az/en).

## 16. Audio
- Audio Mixer: musiqi/ambient, SFX, silahlar, radio səsi (radio danışanda digərləri ducking).
- 3D səs: məsafə əyriləri, yaxın/orta/uzaq silah qatları, mühitə görə əks-səda (açıq/şəhər/dağ — köhnə oyunda da var),
  okklüziya (Medium+).
- Radio VO: köhnə `vo/<key>.mp3` faylları, açar = normallaşdırılmış mətnin fnv1a32-si (köhnə kimi).

## 17. Performans büdcəsi (Low, 2 GB — Faz 2-də ölçülüb dəqiqləşdirilir)
| | Low | High |
|---|---|---|
| Draw call | ≤ 150 | ≤ 350 |
| Üçbucaq (kadrda) | ≤ 250k | ≤ 900k |
| Tekstur yaddaşı | ≤ 250 MB | ≤ 700 MB |
| Ümumi RAM (oyun) | ≤ 750 MB | ≤ 1.6 GB |
| Kadr vaxtı | 33 ms | 16.6 ms |
Ölçmə: real telefonlarda (Faiqin zəif və güclü telefonu) development build + Profiler; CI-da sabit səhnələrdə avtomatik perf testi.

## 18. Test strategiyası
- **Paritet testləri (EditMode):** formullar köhnə oyunla eyni nəticə verir (zərər × zireh × çətinlik, `__sqF`, coin, XP,
  rütbə hədləri, generator region k → eyni ad/missiyalar). Gözlənilən dəyərlər köhnə oyundan ixrac.
- **Bot keçidi (PlayMode):** köhnə `workspace/qa/sweep.js`-in Unity versiyası — hər missiyanı avtomatik keçir, xəta və
  ilişmə axtarır. CI-da gecəlik.
- **Vizual müqayisə:** köhnə və yeni oyunda eyni kamera nöqtələri (Faz 1-də yığılır) → yan-yana şəkillər Faiqə.
- **Perf testi:** sabit kamera marşrutları, draw call/tris/RAM/kadr vaxtı hesabatı.
- **Real telefon:** hər mərhələnin sonunda test APK (Google test ad unit) Faiqə.

## 19. Riskler
| Risk | Nə edirik |
|---|---|
| 2 GB RAM + real qrafika | Low səviyyəsi ayrıca dizayn olunur (yüngül shader, kiçik tekstur, az bitki), erkən real telefonda ölçülür (Faz 2) |
| Unity/SDK minimum API Android 7-dən yuxarı | Faz 2-nin ilk işi; nəticəni Faiqə seçim kimi veririk |
| Pulsuz assetlərdə Azərbaycan texnikası/formaları yoxdur | Ümumi modellər Blender-də uyğunlaşdırılır; siyahı ASSETLER.md-də |
| Firebase RTDB real vaxt atışma üçün zəif | Köhnə optimallaşdırmalar (dead reckoning, sahiblik) saxlanılır; ölçülür |
| Proqres köçürməsi | Export yeniləməsi erkən (Faz 12-dən əvvəl, Faz 1-in sonunda hazırlanır) |
| İş həcmi çox böyükdür (105+ missiya, 13 texnika) | Data ixracı + importerlər; mərhələ handler-ləri təkrar istifadə; bot testləri |
| Unity build-ləri bu sessiya mühitində işləmir | Karantin kimi GitHub Actions CI ilə build; lokal yalnız kod + data. Saf C# qaydalar (formullar, generator) Unity-siz `dotnet` ilə də test olunur |
