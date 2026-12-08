# HANDOFF — Böyük Qayıdış (Unity) — yeni sessiya buradan başlayır

> Bu repo köhnə WebView oyunu "Böyük Qayıdış"ın (Three.js, Play-də `com.faig.boyukqayidis`) **Unity-də yenidən yazılmasıdır**.
> Səbəb: qrafika. Şərt: bütün funksiyalar olduğu kimi qalır.

## 1. Əvvəlcə oxu (bu ardıcıllıqla)
1. **Bu fayl** — kim, qaydalar, cari vəziyyət, növbəti addım
2. [docs/QERARLAR.md](docs/QERARLAR.md) — Faiqin bütün qərarları (Q1–Q23). Mübahisəli bir şey olsa, bura qərar verir.
3. [docs/PLAN.md](docs/PLAN.md) — fazalar və tasklar (T0.1 … T14.3), hansı bitib
4. [docs/ARXITEKTURA.md](docs/ARXITEKTURA.md) — texnologiya, kod qatları, data axını, qrafika, onlayn, köçürmə
5. [docs/FUNKSIYALAR.md](docs/FUNKSIYALAR.md) — köhnə oyunun bütün funksiyaları (paritet siyahısı A1 … M2)
6. [docs/ASSETLER.md](docs/ASSETLER.md) — lazım olan modellər/səslər, mənbələr, lisenziya qaydaları
7. [docs/KOHNE_OYUN.md](docs/KOHNE_OYUN.md) — köhnə repoda hansı sistem harada

## 2. Kim / necə danışmaq
- Sahib: **Faiq** (bəzən İsmayıl kimi imzalayır). Unity developer.
- **Yalnız Azərbaycan dilində** cavab ver.
- Sualları həmişə **kliklənən variant kartları** ilə ver (AskUserQuestion), nömrələnmiş mətn siyahısı ilə yox.
- Böyük iş istəyəndə: 2–4 real sualı kartla ver, sonra et. Faiq "bütün sualları əvvəlcədən ver, başla deyəndə başla" deyib.
- İşi fazalara/tasklara böl, hər hissəni ciddi et. Claude hər şeyi edir; Faiqin işi assetləri yükləyib çata atmaq,
  telefonda test etmək, konsol/hesab işləri və qərarlardır.

## 2a. PRİORİTET (Q33, 6.12)
**Oyunçu (player controller) ən önəmli sistemdir**: TPS bədəni + silah tutma, yeriş/qaçış/çöməlmə/uzanma animasiyaları, TPS/FPS kamera,
FPS qolları və animasiyaları. Başqa fazalardan əvvəl bu, detallı və vizual yoxlanaraq işlənir.
**Yerli iş (6.12-dən):** Faiq Claude Code-u öz kompüterində işlədir (Zed) — `tools/local/README.md`: `setup.sh` bir dəfə,
sonra hər dəyişiklikdən sonra `lab.sh` (PlayerLab videosu dəqiqələrlə). CI yekun yoxlama kimi qalır. Sürətli yoxlama dövrü: Blender CI-da
(başsız), oyunçu test səhnəsi (yaxın planda kadrlar), `tools/viewmodel` proqram renderi.

## 3. Sərt qaydalar
- Assetlər **yalnız pulsuz**, kommersiya lisenziyası ilə (ASSETLER.md). Hər asset cədvələ yazılır.
- İmza yalnız **upload key** ilə (köhnə repoda `keystore/`, SHA-256 `C2:F6:1F:11:…:9A:D0`). Parolları heç vaxt çata yazma.
  Keystore bu repoya kopyalanmır — CI-da GitHub secret.
- Play Console-da **heç vaxt Publish/Upload basma** — AAB-ı Faiq özü yükləyir.
- Faiqin hesablarında brauzer işi: oxumaq üçün, o başqa demirsə. Parol istəmə.
- Uydurma fakt yox (xəritə faktları, mağaza mətni, video yazıları — yoxlanmış mənbə).
- Brend adları/loqolar yox (köhnə 2.4.1 qərarı: "Kobra 4×4", "MRAP", "JF-17").
- Divar yazıları məscid/landmark/adlı binalara qoyulmur; adlar monoxrom sprey (rəng yox, şrift yox).
- Hər turun sonunda **commit + push**. Commit trailer-ləri sessiyanın verdiyi kimi
  (`Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>` + `Claude-Session: <cari sessiya url>`).
- Köhnə WebView oyunu **dondurulub** (Q7): yalnız xəta düzəlişi + bir dəfəlik köçürmə export yeniləməsi (T1.10).

## 4. Cari vəziyyət (5 dekabr 2026; oyunçu işi 6.12 — §6 sonu və docs/Q33_OYUNCU_PLANI.md)
| | |
|---|---|
| Faz | Faz 1–2 bitib. **Faz 3 (görünüş) və Faz 4 (oyunçu/silah) paralel gedir** — Faiq: "fazaları ardıcıl, dayanmadan; özün test et, düzəlt, davam et" |
| Növbəti | Unity run-un kadrlarına bax (`shots` budağı: köhnə \| Unity yan-yana + `*_fire.jpg` zərbə sınağı + `logs/*.txt`; bot videosu `play_shusha.mp4` — indi **TPS**, ortada FPS hissəsi). Faiqin son istəyi: **TPS əsas, FPS ayarlarda** (bitdi, yoxlanır); FPS qolları üçün Sketchfab "AK-74M Animations (BLENDER)" (LokitoBlu, CC-BY, bizim AK ilə eyni model) Faiqin Chrome-unda yükləndi — zip çata gələndə assets reposuna qoy, FPS-də istifadə et. Sonra: TPS reload/qumbara/bıçaq klipləri (köhnə `mtpa.js`), sürünmə, T4.7, T3.7. Qeyd: `ci/unity.trigger`-in son sətri (`run=N`) dəyişəndə Unity CI işə düşür (~45 dəq) |
| Unity | 6.3 LTS (`6000.3.30f1`), min API 25, target 36 (Q27). Karantinlə ortaq paket yoxdur (Q28) |
| Testlər | `logic.yml` (Unity-siz `dotnet test`): 85/85 — missiya dövrü (Şuşa 7 mərhələ), düşmən AI (görmə vaxtı, eşitmə, seriyalar, isabət, qumbaradan qaçış, nav grid A*, örtük), köhnə 77 səs × 2 tezlik, güllə dünyası (400 xətt), qumbara uçuşu (30 atış), zireh, oyunçu hərəkəti (16 ssenari), köhnə toqquşma dünyası, silah (13 ssenari, telefon daxil), çətinlik 612 hal, dəstə 450, rütbələr, təkmilləşdirmələr, 256 radio açarı, 3028 divar, platforma, gündəlik (120 gün), kilidlər (60 profil × 128 missiya), köçürmə + `__rkMig`, divar (6 il həftə açarı, 121 ad), killstreak/hava zərbəsi/dirilmə/reklam/dəvət, iqtisadiyyat (sonsuz əmsal 40 bölgə, yeni mağaza 30 hal), sonsuz bölgələr (30 bölgə × az/en: adlar, plan, 13 230 hündürlük nöqtəsi, missiyalar, texnika versiyaları), silah təkmilləşdirmələri (40 dəst × 25 silah, Zəfər), analitika qaydaları |
| Assetlər | Poly Haven wave 1 (60, CC0) CI ilə avtomatik (`tools/assets`, `assets.yml`); binarlar git-də deyil. Lisenziyalı (Mixamo personajlar/animasiyalar, Sketchfab ağac/kol/kisə/AK-74M) — private `boyuk-qayidis-assets` (Q31), CI `ASSETS_TOKEN` ilə klonlayır (`Art/Licensed`, binarlar git-ignored) |
| Faz 3 (5.12) | Xəritə görünüşü köhnə oyunun öz datasından: `props.js` → `props.json` (köhnə qurucunun hər parçası + qutu növü + su), `ground.js` → `ground_col/aux.png` (köhnə torpaq rəngi: küçə/yol/cığır/krater). Unity: `PropBuilder` (PBR parçalar, kisə, real modellər, görünməz kollayderlər), `GroundPainter` (4 terrain qatı, ot detalları), ağac miqyası düzəldildi. Kadrlar + filtrlənmiş Unity logları: `shots` budağı (`logs/*.txt`) |
| Köhnə oyun | 2.9.16, versionCode 96, Play-də canlı, dondurulub. Export yeniləməsi (T1.10, vc 97) Unity hazır olmağa yaxın (Q25). Unity versionCode 100-dən başlayır |
| Repo | public (Q29). Keystore/parol/secret yazılmır |

## 5. Yeni sessiyada iş mühiti
1. Bu repo: `add_repo` (access push) → `git clone`. **LFS bu sessiyalarda yüklənmir** (push ilişir): `data/export/**` adi git blob-dur
   (`.gitattributes`), Assets-ə binar fayl qoyma — CI bot (`unity.yml`) `--renormalize` ilə LFS-ə köçürür.
2. Köhnə oyun (ixrac üçün): `add_repo Faiqresulzade/boyuk-qayidis`, klonla, sonra `bash tools/export/run_all.sh`
   (köhnə oyunu qurur, export səhifələrini yaradır, hamısını ixrac edir, ~25 dəq). Format: `data/export/README.md`.
3. C# yalnız CI-da kompilyasiya olunur (sessiyada dotnet/mono yoxdur): mühərriksiz kod → push → `gh run list` / `gh run view <id> --log`
   (`logic.yml`). Unity kodu → `ci/unity.trigger` dəyiş + push (`unity.yml`, secret lazımdır).
4. Karantin (`Faiqresulzade/Baku-quarantine`) yalnız istinad: CI modeli və Unity 6.3 API nümunələri. **Ona toxunma** (Q28, orada paralel iş gedir).
   Qeyd: orada `ProjectSetup.Assign` enum-a `enumValueIndex` yazır → URP əlavə işıqları PerVertex olur (bizdə `intValue`).
5. Sessiyanın bash-ında şəbəkə məhduddur (paket yükləmək olmur) — nə varsa onunla işlə, lazım olanı Faiqə de.

## 6. Tarixçə (bu repoda)
- 2026-12-03 — Repo yaradıldı. Faiqin qərarları (Q1–Q23), arxitektura layihəsi, paritet siyahısı, asset siyahısı, plan.
- 2026-12-04/05 — Unity CI işləyir; lisenziyalı assetlər (Q31); Faz 3: evlər, işıq, ağaclar, proplar (props.js/PropBuilder), torpaq (ground.js/GroundPainter), ot.
- 2026-12-05 — Faz 3: köhnə ağac qərarı (trees.js), köhnə yağış (1 px xətlər), qraffiti (gfx.js), uzaq dağlar, köhnə rənglərə tint. Faz 4: PlayerMotor +
  BoxWorld + Gunner (paritet, 64 test), PlayerController, ViewmodelRig (köhnə FPS görünüşü), ShotFx (zərbə effektləri).
  Sonra: gilizlər, köhnə güllə dünyası, zireh, qumbara, touch v1, Füzuli/Murovdağ kalibri; **bot oyun testi** (`play=1`: PlayMode
  `PlayTour` Şuşada oynayır, video `shots` budağında `play_shusha.mp4`).
  Faz 5 başladı: `EnemyBrain`/`Squad`/`NavGrid` (köhnə AI Unity-siz, 8 test), `EnemyDirector` + `Soldier` (missiya nöqtələrində zirehli
  düşmənlər: görür, eşidir, örtüyə qaçır, atəş açır, ölür). Səslər: köhnə səs worker-i C#-a (`SoundSynth`, 77 səs paritet) + `SoundBank`.
- 2026-12-03/04 — Faiq "başla" (Q24–Q30). Faz 1: `tools/export` + `data/export` (34 xəritə, 128 missiya + 34 variant, cədvəllər, formullar,
  mətnlər, save açarları, analitika, inf vektorları, istinad kadrları, VO). Faz 2: Unity skeleti (assembly-lər, ProjectSetup, URP 4 səviyyə,
  DataImporter, MapImporter v1, platforma qatı), CI (`logic.yml` işləyir, `unity.yml` secret gözləyir).
- 2026-12-05 (axşam) — FPS əlləri: əsgər modelinin qolları əvəzinə AK-ya uyğun modelləşdirilmiş əlcək + qol (`tools/viewmodel`, yerli
  proqram renderi ilə yoxlanır) + köhnə reload (`ViewmodelReload`). **TPS əsas rejim** (`TpsBody`, `GunHold`: sol əl IK, onurğa nişanı,
  kamera köhnə `__tpCam` kimi; F5 / ekran düyməsi, `PlayerPrefs bq.view.tps`). Düşmənlər: 8 istiqamətli blend tree + real sürətlə
  oynatma (sürüşmə yox) + `GunHold`. Gilizlər/güllə izləri oyunçunun altında gəzirdi (uşaq obyekt idi) — düzəldi. Terrain lightmap-static
  idi (Şuşa qayası qara) — düzəldi. Səslər: UI/ürək/od/helikopter/radio CC0 yazılarla.
- 2026-12-06 — Q33 oyunçu (yerli, Unity açıq, **MCP for Unity** stdio ilə): `GunHold.aim` (Mixamo nişan klipləri lüləni ~21° sola tuturdu → onurğa
  lüləni baxışa çevirir), reload / qumbara / bıçaq (tüfəng sol əldə `support`, prosedur bıçaq), Animator oyun saatında (`GameClock`: <20 fps-də klip
  qabağa qaçırdı), yerində dönmə, tullanma, uzanma keçidləri, lean bədəndə, ölüm zərbədən uzağa, foot IK, qobur = aşağı hazır, atəş təpməsi;
  FPS: forma kamuflyajı qollar, köhnə kadra uyğun kompozisiya (FOV 68); **səsboğuculu tapança** (CC0 Makarov, itch.io-dan brauzersiz yüklənib,
  `tools/weapons` ilə emal, assets reposunda) TPS + FPS. Yoxlama alətləri: `BQ → Lab → Pose sheet` (PoseSheet), lab PlayMode testi açıq redaktorda
  MCP `run_tests` ilə (`lab.sh` redaktor bağlı olanda). Ətraflı: docs/Q33_OYUNCU_PLANI.md.
- 2026-12-06 (axşam) — HUD (`Hud.cs`, T6.7): köhnə "təmiz" HUD uGUI-də. **Qayda:** canvas Screen Space Overlay olmalıdır — overlay görünüş kamerasına bağlı
  Screen Space Camera canvas URP-də çəkilmir (touch düymələri də belə idi); RT-yə çəkilişlər (lab / tur) üçün `PlayerController.UiForCapture()`.
  `manage_camera screenshot` overlay canvas-ı göstərmir — real pəncərə üçün `ScreenCapture.CaptureScreenshot`. Həmçinin: yarımçıq `git stash` yerli import
  fayllarını (material / meta / terrain / səhnə — 556 fayl) geri qaytarmışdı, dünya ağ görünürdü; `git checkout stash@{0} --pathspec-from-file` ilə
  bərpa olundu (stash ehtiyat nüsxə kimi qalır; **yerli dəyişikliklərə (~900 fayl) heç vaxt `git add -A` etmə**).
- 2026-12-07 — oyun axını və missiya mərhələləri: **Boot səhnəsini aç → Play** = ana menyu (`GameFlow`) → xəritə brifinqi → BAŞLA → xəritə səhnəsi; Esc = pauza (menyuya qayıt).
  HUD ekranları `Hud.Screens.cs` (ölüm "Son nöqtədən davam et", qələbə: xal / coin / XP, uğursuzluq "Yenidən cəhd et", pauza). Mərhələlər: **minefield** (`MineField`, köhnə
  koddan node referansı ilə eyni minalar, [F] zərərsizləşdirmə) və **destroy** (`VehicleTarget`/`Charge`, taymer, uğursuzluq; texnika hələ yer tutan gövdədir) — Füzuli əsas
  missiyası başdan axıra mərhələlərə malikdir (mina, səngər, türbə, karvansaray, Qrad, bayraq). Core testləri 98/98 (`dotnet test tools/dotnet/BQ.Core.Tests`). Qalır:
  PUA zərbəsi, güllənin texnikaya zərəri, escort / overwatch / rescue / endless / stealth handler-ləri, missiya variantları (gecə / snayper).
  **Missiya axını testi** (`MissionFlow`, PlayMode): Füzuli (6 mərhələ: mina → səngər → türbə → karvansaray → Qrad → bayraq) və Şuşa (7, müdafiə dalğaları daxil) başdan qələbə ekranına qədər keçir — MCP `run_tests`.
  Köhnə oyunun mənbəyi (məntiqi oxumaq üçün): `gh api repos/Faiqresulzade/boyuk-qayidis/contents/app/src/main/assets/game.html -H "Accept: application/vnd.github.raw"` (9 MB, tək fayl).
  Qeyd (7.12): Murovdağ səhnəsi redaktorda `MapImporter.Import("murovdag")` ilə yerli olaraq yenidən quruldu (əvvəlki səhnə CI-nin GUID-lərinə istinad edirdi və terrain faylı yüklənmirdi) — indi açılır, 3 missiya testi keçir.

## 7.12 — güllənin texnikaya zərəri
`TargetLayer.Shoot` (hər texnikaya trigger BoxCollider, `PlayerController.OnFired` döyüşçüdən sonra çağırır): yumşaq texnika (yük maşını, Qrad) `dmg × .15` alır (köhnə `bulletMul` default), tank/BTR piyada silahına tab gətirir (yalnız partlayış/RPG). `MissionFlow.Fuzuli` testi bunu yoxlayır (30 × .15 = 4.5). Qalır: köhnə `ap` cədvəli (silah üzrə zireh deşmə), RPG-nin texnikaya zərəri.

## 7.12 — PUA zərbəsi (T6.8)
`DroneStrike` (MissionDirector əlavə edir): **B** dronu qaldırır (135 m, hədəf oyunçudan 45 m irəlidə, WASD sürüşdürür, ≤170 m), klik/Boşluq təsdiqləyir (oyunçudan <20 m rədd), 3.2 s siqnal, partlayış R10: əsgər 420·(1−d/R)^1.3, texnika 3500·(1−d/R), oyunçu 160. Dron zamanı oyunçu girişi ölüdür (`ReadDevices`). Hər missiyada 1 zərbə (`Left`). Üçüncü şəxs çiyin dəyişməsi B-dən **H**-yə keçdi. Test: `DroneStrikeTests` (oyun vaxtı arxa planda yavaş axır — gözləmə 90 s). Qalır: raket effekti, dron səsi/UI çərçivəsi, ART/HAVA, xəritə üzrə zərbə sayı, reklam.

## 7.12 — stealth mərhələsi və yan missiyalar
- **Core:** `MissionRunner.UpdateStealth` (köhnə updateStealth/sabotage/blowDepot): `sneak` → anbarın yanında [F] 3.5 s → `charge` (fitil `fuse`, siqnal 1 s / son 2 s-də .35 s) → partlayış (+600, aşkarsız +1000, `Silent`) → `exfil` (varsa `exit`) → bitdi. Həyəcan: `IHost.Detected` (döyüşdə olan düşmən) → `RaiseAlarm` (banner + `alarm.group` oyanır, `IHost.AlertGroup`). IHost-a iki **default** üzv əlavə olundu (Detected, AlertGroup) — köhnə host-lar sınmır. `Objective` mərhələyə görə dəyişir, `StagePoint` exfil-də çıxışı göstərir. `MissionRunner.Supports(mission)` — menyu yalnız dəstəklənən mərhələlərdən ibarət missiyaları göstərir.
- **Host:** `StealthLayer` (qutu yığını, hold prompt, siqnal səsi, partlayış R8: oyunçu 140·(1−d/R)^1.3, əsgər 300…), `EnemyDirector.AnyCombat/Alert`.
- **Missiya seçimi:** `MissionDirector.Awake` indi `GameFlow.MissionId`-i oxuyur (əvvəl sənəd belə deyirdi, amma oxumurdu!): yan missiyanın `Mission_<id>` qrupu açılır, `Mission_main` söndürülür, oyunçu missiyanın öz `start`-ında doğulur. `@night/@sniper` variantları hələ əsas planı işlədir (özünün gün vaxtı/havası yoxdur) — menyuda yoxdur.
- **Menyu:** əsas missiya + dəstəklənən yan missiyalar (Füzuli: qrad, xətt; Şuşa: gecə, qapı; Murovdağ: yarğan).
- **Testlər:** Core 100/100 (+2 stealth), PlayMode `Fuzuli_Xett_StealthDepot`, `Shusha_Gece_TwoStealthDepots` keçdi (anbar + çıxış, həyəcansız). Qalır: `escort`, `overwatch`, `rescue`, `endless`; hər missiyanın tod/rain-i.

## 7.12 — rescue mərhələsi
`MissionRunner`: faza `reach` → yaralının 2.4 m-də [F] 4 s (`PromptText/PromptProgress`, `Aided`, +300) → `waves` varsa faza `defend` (defend məntiqi: dalğalar `waveFrom`-dan) → bitdi; yoxdursa dərhal. `WoundedLayer` — yatan/oturan yer tutan bədən (dost rig-ləri gələnə qədər). Menyuya `rescue` mərhələli missiyalar düşdü (Şuşa «vaqif», Murovdağ «eks»). Test: Core 101/101 (+Rescue), PlayMode `Shusha_Vaqif_Rescue` (bulaq → hold → yaralı) keçdi; testdə `hold` zonasında vaxt `HoldLeft = 4`-ə qısaldılır (redaktorda oyun vaxtı yavaş axır). Qalır: `escort`, `overwatch`, `endless`.

## 7.12 — endless (sonsuz dalğalar) + gizli xətalar
- **Core:** `UpdateEndless/StartEndlessWave` (köhnə updateEndless): 5 s hazırlıq → dalğa n = round((3 + n + ⌊n²/7⌋)·1.15) düşmən; zonanın ətrafında halqa nöqtələri (`IHost.EndlessFrom`: 24 bucaq × 60/70/52/82/44 m, görünməzlər əvvəl, 0.8 rad aralı, ≤6), dalğa ≥4 pulemyotçu, ≥6 snayper, eyni anda ≤13; dəf ediləndə +250·n, 6 s sonra növbəti, təchizat (`EndlessCleared`: güllə +3 məgazin, aptek, qumbara) — rekord `bq.endless.<xəritə>`. Oyunçu yıxılanda qaçış bitir (`EndRun` → «YENİDƏN CƏHD ET», `Retry` bütün dalğa əsgərlərini söndürür).
- **Tapılan xətalar:** (1) `MissionDirector` şablon əsgəri `windows == null` ilə axtarırdı, amma səhnədə boş massiv (`Length 0`) idi — yan missiyalarda (öz əsgəri olmayan) şablon yox idi → dalğalar doğulmurdu; (2) dalğa əsgəri şablonun valideyninə (söndürülmüş `Mission_main`) doğulurdu → aktiv olmurdu; indi direktorun öz altına. Hər ikisi düzəldildi (Şuşa main hələ keçir).
- **Testlər:** Core 102/102 (+Endless), PlayMode `EndlessTests` keçdi (dalğa 1 → 2, yıxılma, retry). MCP qeydi: kompilyasiyadan sonra `run_tests` işi bəzən «failed to initialize» deyir, amma test aslında gec başlayır — nəticəni `AppData/LocalLow/Faig/Böyük Qayıdış/TestResults.xml`-dən oxu.
- Qalır: `escort`, `overwatch`.

## 7.12 — missiya variantları (gecə / snayper) və hər missiyanın öz işığı
- `MissionDirector.Awake`: `GameFlow.MissionId` indi `main@night` / `main@sniper` kimi variantları da qəbul edir: **düzən** (əsgərlər, başlanğıc) əsas missiyanın `Mission_main` qrupundan (`layout = id.Split('@')[0]`), **JSON** isə variantın öz faylından. Gecə variantında `lend.rifle.muzzle == "supp"` → səsboğuculu tüfəng (Noise 24, `Suppressed`).
- `BQ.World.TodLook` (yeni): səhnə əsas missiyanın vaxt presetinə bişirilib; missiyanın `tod`/`rain`-i fərqlidirsə, işləmə zamanı tətbiq olunur (günəş rəngi/şiddəti × `LightScale`, hemisfer işığı, duman, `MapLighting` vasitəsilə FPS qolunun işıqları, səma materialının `_Exposure/_Tint`, `RainFx.amount`). Səma şəkli bişirilmiş qalır (gecə səmasında ulduz yoxdur).
- Menyu indi bütün dəstəklənən missiyaları göstərir (əsas, gecə, snayper, yan missiyalar, sonsuz).
- Test: `VariantTests.Fuzuli_Night_…` keçdi (işıq azalır, səsboğuculu tüfəng, 6 mərhələ); ekran görüntüsü `Temp/variant_night.png` — səma qaralır, amma **ot hələ də çox işıqlıdır** (torpaq/ot şeyderi gecə işığına tam uyğun deyil) — sonra baxılmalıdır.

## 7.12 — recon: durbin (4 s) və işarələr
`MissionRunner` recon mərhələsi indi köhnə kimidir: nöqtədən 3.2 m-də [F] 4 s ("Durbinlə müşahidə et", `PromptText`), sonra `reveal` qrupları doğulur və `revealFor` (default 90) saniyə **işarələnir** (`RevealT`, `RevealGroups`; +300). HUD: işarələnmiş hər canlı əsgərin başı üzərində qırmızı romb (`Hud.Reveals`, `MissionDirector.IsRevealed`). `Scored` artıq hamısı `MissionDirector`-də toplanır (StealthLayer-dəki ikiqat abunə silindi). Test: `MissionFlow.Fuzuli_Qrad_ReconDestroyDefend` (clear → recon → destroy → clear → defend) keçdi; güllə→texnika yoxlaması dəymə məsafəsini indi aralıqla yoxlayır (texnikanın bucağı missiyaya görə dəyişir).

## 7.12 — overwatch (dost kəşfiyyat dəstəsi)
- **Core:** `AllySquad` (köhnə `j2`): ≤4 döyüşçü yol boyunca (polilayn `g3`, formasiya `SH`), sürətlənmə 2 m/s², dayanma 4 m/s², ortaq can (100). `MissionRunner.UpdateAlly`: mərhələnin `groups` düşmənlərindən dəstəyə 70 m-dən yaxın olan → dəstə yatır (`Hold`, ipucu), yaxındakılar dəstəyə atəş açır (tüfəng ~2.5/s, pulemyot 6/s, snayper 1/2.8 s; köhnə `tS` şansı .2/.16/.5, zərər `dmg × .09/.35`); can bitəndə uğursuzluq, yolun sonunda mərhələ bitir. `Objective` "dəstə: N% · DƏSTƏ DAYANIB", `StagePoint` dəstənin başçısı. IHost-a default `EnemiesOf(groups)`, `EnemyDmg`.
- **Host:** `AllyLayer` — yer tutan dost bədənləri (kürəkdə yaşıl nişan), yatanda təhlükəyə tərəf; yatarkən 0.9–2.2 s-dən bir atəş, 12% ehtimalla 34 zərər.
- **Testlər:** Core 103/103 (+Overwatch: yeriş, atəş altında dayanma, can azalması, qan itirib uğursuzluq), PlayMode `Fuzuli_Karvan_Overwatch` (karvansara → kənar → Qrad) keçdi. İndi data-dakı bütün mərhələ növləri dəstəklənir (escort heç bir missiyada yoxdur).

## 7.12 — sursat qutuları və tarix qeydləri (E9)
- **Core:** `Crate` (`Mission/Loot.cs`): missiyanın `crates` siyahısı; `TakeInto(Gunner, Grenades)` sığanı götürür (ehtiyat `ReserveMax`-a qədər, qumbara ≤4, tüstü ≤3), qalanı qutuda qalır; raket/İqla/attachment hələ götürülmür (silahları yoxdur).
- **Host:** `CrateLayer` — hər qutu yerində zeytun rəngli sursat yeşiyi (sarı zolaq), 2.5 m-də **[F] bas** (saxlamaq yox) → götürülənlər toast-da; boş qutu qaralır. Missiyanın `items` (tarix qeydləri) — yerdə kağız, [F] mətni Qərargah xəttində göstərir (+100). HUD prompt-u: `SetPrompt(text, -1)` = "bas" (zolaqsız), ≥0 = "basıb saxla" + zolaq.
- **Testlər:** Core 104/104 (+Crates), PlayMode `CrateTests` keçdi (ekran görüntüsü `Temp/crate.png`); uzun dəstdə PUA testinin gözləməsi 60 s-ə qaldırıldı (keçir). Regressiya: 7 MissionFlow + Endless + Variant + Drone + Crate — hamısı yaşıl.

## 7.12 — Murovdağ yerli olaraq quruldu
Köhnə `murovdag.unity` CI-də yaradılmışdı: Poly Haven modellərinin GUID-ləri bu kompüterdəkindən fərqli idi (164 «Missing Prefab») və `murovdag_Terrain.asset` yüklənmirdi. Redaktorda `BQ.EditorTools.MapImporter.Import("murovdag")` (execute_code ilə, ~30 s) səhnəni yerli assetlərlə yenidən qurdu: 0 çatışmayan prefab, terrain 460×460, 52 əsgər, 6 missiya. Səhnə faylları yaradılandır (commit olunmur). Testlər: `MissionFlow.Murovdag_Main` (post → yəhər → kəşfiyyat → zirvə → yol/texnika), `Murovdag_Eks` (recon → hold → rescue), `Murovdag_Yargan` (stealth → clear → stealth) — hamısı keçdi. Güllə→texnika yoxlaması indi zirehli texnikada (tank/BTR) zərər gözləmir.

## 7.12 — Gündəlik (T9.3 / I4) və testlərdə profilin qorunması
- `DailyProfile` (PlayerPrefs `bq.dy.*`, `BQ.Core.Daily` qaydaları üzərində): seriya (gündə bir dəfə, 7 gün, 3+ gün fasilədən sonra +300), günün 3 tapşırığı (qələbədən irəliləyiş, coini bir dəfə alınır), günün missiyası (+300 bir dəfə; hovuz = kataloqdakı xəritələr sırası ilə, oynana bilən missiyalar, endless/variantsız), qələbədən sonra sandıq (ilk dəfə 3 s, sonra 4 s; 150–400 coin). `Profile`: `IsDone("map:mid")` yan missiyalar üçün, `MapsDone`, `AddCoins`; `AwardWin` missiya id-sini də yazır.
- Menyu (`GameFlow.Daily.cs`): aşağı-solda GÜNDƏLİK paneli (seriya AL, tapşırıqlar irəliləyiş/AL, günün missiyası, sandıq saatı/AÇ). Kartlar 1280×720 istinad ölçüsünə görə yuxarı qaldırıldı (220 hündürlük) — ekran görüntüsü `Temp/menu_daily.png`. Qələbə ekranında «GÜNÜN MİSSİYASI +300».
- **Testlər redaktorun profilini artıq pozmur:** `PrefsGuard` (PlayMode) — MissionFlow / Endless / Daily testləri `bq.*` açarlarını əvvəl saxlayır, sonra qaytarır (yoxlandı: test öncəsi coin 1234 / done "shusha" → testdən sonra eyni). Qeyd: əvvəlki test qaçışları redaktorun PlayerPrefs-inə test qələbələri yazmışdı (coin, done) — bunlar oyunçu məlumatı deyildi və bu sessiyada sıfırlandı.
- Test: `DailyTests` (seriya, tapşırıqlar, günün missiyası, sandıq, yeni gün) keçdi.

## 7.12 — Qərargah radio xətti (T6.6)
`MissionDirector.Say` köhnə `hud.hint` kimi: əvvəlki xətt 4 s-dən az göstərilibsə, uzun (≥3.5 s) yeni xətt növbəyə düşür (ən çox 2, təkrarsız); eyni mətn yalnız müddəti uzadır. `HintSeq` hər yeni xətti sayır → HUD xətti saniyədə ~55 hərf yazır və `radioStatic` səsi çalır. Canlı status xətləri (PUA göstəricisi) `md.Status(...)` ilə — növbəsiz, səssiz, yazısız. Prompt: qutu "[F] Sursat qutusundan götür" (zolaqsız). Regressiya: Şuşa main, PUA, qutu testləri keçdi.

## 7.12 — düşmən meyitlərindən götürmə (A5)
`Crate.ForCorpse(role)` (köhnə meyit lootu): avtomatçı 30 × 5.45 + 6 × 9 mm, pulemyotçu PKM + 100 × 7.62, snayper SVD + 20 × 7.62 (bizdə hələ silahları yoxdur — qalır), üstəlik 30% qumbara, yoxsa 12% tüstü. `CrateLayer.Corpses`: meyitin üstündən (1.6 m) keçəndə sığan özü götürülür (toast), yarımçıq qalan meyit oyunçu 3 m uzaqlaşıb qayıdana qədər gözləyir. Testlər: Core 105/105 (+Corpse), PlayMode `Fuzuli_Corpse_LootedByWalkingOver` keçdi.

## 7.12 — seriya mükafatları və "SON VURUŞ" kamerası (köhnə 2.9.4)
- **Core:** `KillStreak` — son ölümdən bəri öldürülənlər: 5 → PUA kəşfiyyatı (250 m-dəki hər düşmən 20 s işarələnir), 10 → hava zərbəsi, 15 → artilleriya. Test (Core 106/106).
- **Host:** `MissionDirector.Streak/Deaths`; mükafat toast + Qərargah xətti; hava/artilleriya hələlik **+1 PUA zərbəsi** kimi (B) — ART/HAVA nişan rejimi gələnə qədər. HUD: slotların üstündə seriya çipi ("SERİYA n · növbəti · PUA saniyə"), işarələr `Hud.Reveals` ilə (recon + seriya PUA-sı).
- **`KillCam`:** son mərhələni bitirən öldürmə (1.5 s ərzində) → vaxt 1/5, 2 s real vaxt düşmənin ətrafında dairəvi kamera, kino zolaqları, "SON VURUŞ", HUD gizlənir, 0.6 s-də kadr `persistentDataPath/son_vurus.png`; qələbə ekranı kamera bitənə qədər gözləyir. Paylaşma (Android share sheet) Faz 12-də.
- Test: PlayMode `StreakTests` (5 → işarə, 10 → +1 zərbə, kamera vaxtı qaytarır, kadr saxlanır) keçdi; kadr `Temp/son_vurus.png`.

## 7.12 — ART (artilleriya) zərbəsi
`DroneStrike` iki rejimdə: **B** — PUA (əvvəlki kimi), **N** — ART (köhnə `__artFire`): eyni dron görünüşü (250 m-ə qədər), oyunçudan ≥30 m; 7 s sonra 6 mərmi 0.5–0.9 s aralıqla nöqtənin ±9 m-inə düşür (R 9: əsgər 380, oyunçu 150, texnika 2500). `ArtyLeft` (15 seriya +1). Status xətti rejimə görə. Partlayışlar ümumi `Blast(x, z, r, dmg, pdmg, vdmg)`. Test: `DroneStrikeTests.Artillery_SixShells_NotTooClose` + PUA + Streak keçdi.

## 7.12 — klaviatura və toxunma: dəstək düymələri
- Klaviatura: **B** PUA, **N** ART, **H** aptek (əvvəldən), **Y** — üçüncü şəxs çiyin dəyişmə (əvvəl B idi, sonra səhvən H-yə köçürülmüşdü və aptek ilə toqquşurdu — düzəldildi).
- Toxunma (`TouchControls`): NİŞAN üstündə dəstək sırası **PUA · ART · ✚** (köhnə `bqx` sırası); dron görünüşündə hərəkət çubuğu hədəfi sürüşdürür, ATƏŞ təsdiqləyir; ✚ aptek. Qeyd: redaktor pəncərəsində (Screen.dpi 480, cəmi 648 px hündürlük) düymələr həddən böyük görünür — `u` = dpi/160 × hündürlük əmsalı; real telefonda (1080 px, 480 dpi) normaldır (köhnə məlum kosmetik qeyd).

## 7.12 — yükləmə ekranı və brifinqdə missiya sırası
- `GameFlow.Loading.cs`: BAŞLA → yükləmə ekranı (tarix · koordinat, xəritə adı, missiya, xəritənin faktlarından biri, irəliləyiş zolağı); səhnə `LoadSceneAsync` ilə yüklənir — menyu daha donmur. Ekran görüntüsü `Temp/loading.png`.
- **Tapılan xəta:** brifinqdə missiyalar idxal sırası ilə idi və ilk (avtomatik seçilən) «endless» idi — BAŞLA əsas missiyanı yox, sonsuz müdafiəni açırdı. İndi sıra: əsas → variantlar (gecə/snayper) → yan missiyalar → sonsuz.
- Test: `FlowTests.Menu_Brief_Start_LoadingScreen_Mission` (Boot → brifinq → BAŞLA → yükləmə → Füzuli «main») keçdi. PlayMode asmdef-ə `BQ.Data` istinadı əlavə olundu.

## 7.12 — avto-atəş və giroskop (A9 / T9.8)
- `GameSettings`: `AutoFire` (default açıq, köhnə v4 kimi), `Gyro` (0 bağlı / 1 nişanda / 2 həmişə), `SensGyro` (1.2). Parametrlər panelində 3 yeni sətir (sətirlər 1280×720-yə sığsın deyə sıxlaşdırıldı).
- `PlayerController`: toxunmada hər 3 kadrdan bir mərkəz şüası (köhnə `aimEnemy`) — canlı düşmən 120 m-də, divarsız → `AimOnEnemy`: baxış ×.55 (avto-atəşlə) / ×.7 yavaşlayır, avto-atəş açıqdırsa tətik basılır. Giroskop: Input System `Gyroscope.angularVelocity` (rad/s) × həssaslıq (nişanda ×.8) yaw/pitch-ə.
- Test: `AutoFireTests.Touch_AutoFire_OnEnemy` keçdi (düşmənə baxanda daraq azalır). Giroskopu redaktorda yoxlamaq mümkün deyil (cihaz yoxdur) — telefonda yoxlanmalıdır.

## 7.12 — HAVA zərbəsi (plan bəndi 1)
Köhnə `__ksAir`: 10 öldürmə seriyası `DroneStrike.AirLeft++` verir (əvvəl müvəqqəti olaraq +1 PUA idi). **K** (toxunmada **HAVA** düyməsi — yalnız zərbə hazır olanda görünür): dron yoxdur, oyunçunun öz nişan şüası 2 m addımlarla yerə qədər (25–300 m); 3 s sonra (1.2 s qalmış fit səsi) Su-25 baxış xətti boyunca 5 bomba atır: −15…+15 m, 7.5 m aralı, ±1.5 m səpələnmə, 0.16 s fasilə; R 10 — əsgər 420, oyunçu 150, texnika 3000. `TouchControls.Hit` gizli düymələri atlayır. Testlər: `DroneStrikeTests.AirStrike_AlongTheLineOfSight` (12 m rədd, 45 m-də xətt üzərindəki düşmən ölür), `StreakTests` (10 → `AirLeft` 1) keçdi.

## 7.12 — gecə variantının parlaqlığı (plan bəndi 2)
Səbəb: Füzuli səhnəsində lightmap yoxdur (işıq tam real vaxt), amma səhnənin `PostFx` həcmi gündüz profilinə bişirilib (doyğunluq +6, kontrast 10) — gecə variantında işıq azalsa da ot parlaq-yaşıl qalırdı. `TodLook.Post(night)` indi importerin gecə görünüşünü həcmin profil **nüsxəsinə** tətbiq edir: ağ balans −12, doyğunluq −12, kontrast 6, ekspozisiya +.15, bloom .35 (gündüz geri qaytarır). `BQ.World` asmdef-ə URP istinadları əlavə olundu. Test: `VariantTests` gündüz/gecə kadrlarının ortalama luma-sını kameradan `RenderTexture`-ə çəkib ölçür (redaktor fokusda olmayanda `WaitForEndOfFrame` ilişir — istifadə etmə): gündüz 0.363, gecə 0.200 — keçdi. Köhnə oyunun gecə Füzuli kadrı əlimizdə yoxdur; luma dəqiq paritet deyil, nisbi yoxlamadır.

## 7.12 — çanta və "Yaxınlıqda" (plan bəndi 3)
`Hud.Bag.cs`: **I / Tab** (toxunmada **ÇANTA**) çantanı açır, oyun dayanır (`timeScale 0`, `Hud.BagOpen` zamanı oyunçu girişi ölüdür). Sol tərəfdə oyunçunun cibləri (hər silahın darağı / ehtiyatı / maksimumu, qumbara, tüstü, aptek, PUA·ART·HAVA zərbələri), sağda **YAXINLIQDA** — 3 m-dəki qutular və yıxılmış düşmənlər (`CrateLayer.Nearby`, yaxından uzağa), hər element ayrıca **GÖTÜR** (sığan qədər) və ya konteyner üzrə **HAMISI**. Silahı olmayanlar (PKM, SVD, 7.62, RPG/İqla raketi, nişangahlar) boz, "silahı yoxdur". Core: `Crate.TakeItem`, `NameOf`, `Carryable` (+test, 107/107). PlayMode `BagTests` keçdi (ekran görüntüsü `Temp/bag.png`). Qalır: yerə atmaq (köhnə `dropToGround` yığınları).

## 7.12 — düymələrin yeri (plan bəndi 4, K4)
`TouchControls.Layout.cs`: pauza menyusunda (yalnız toxunma aktivdirsə) **DÜYMƏLƏRİN YERİ** → oyun dayanır, düymələr barmaqla (redaktorda siçanla) sürüşdürülür, ekrandan kənara çıxmır; **HAZIR** yerləri `PlayerPrefs bq.layout` ("id:sağ,aşağı;…", yalnız defoltdan fərqlənənlər) saxlayır, **SIFIRLA** defoltları qaytarır. `Build()` sonunda `LoadLayout()`. Test: `LayoutTests` (yer dəyişir, səhnə yenidən yükləndikdə qalır, SIFIRLA) keçdi; oyunçunun öz düzəni test öncəsi saxlanılıb qaytarılır.

## 7.12 — dəstə əmrləri (plan bəndi 5, T5.4 / C1, C3, C4)
Core `PlayerSquad` (köhnə `PSq`, `__bqxOrd`, `__rvDown/__rvTick/__rvUp` — `dl/old_game.html`-dən sətir-sətir): Kamran, Elvin, … (2–10) oyunçunun arxasında köhnə 10 formasiya yerində; **O** (toxunmada **ƏMR**: İZLƏ / QAL sarı / HÜC qırmızı) əmri dəyişir — QAL: hər kəs olduğu yerdə qalır, HÜC: baxılan yer (6–90 m şüa, tapılmasa 35 m irəli) ətrafında 4 nöqtə; izlə/hücum oyunçu 75 m uzaqlaşanda ləğv olur, QAL olmur. Hər .35 s 80 m-dəki döyüşən/yaralı, görünən düşmən seçilir; dayananda nişan alır, 2–4 güllə seriyası, isabət max(.07, .4 − d/170), 26–38 zərər (oyunçunun öldürməsi sayılmır: `Soldier.LastBySquad`). Düşmən güllələri yaxın yoldaşa gedə bilər (`IAiWorld.Absorb` → `EnemyDirector.AbsorbHook`), qumbara/PUA/ART/HAVA partlayışları onlara da dəyir. 45 can — "Yaralandım", 0 — yıxılır, sürünür, 12 s-dən bir köməyə çağırır, 60 s sonra şəhid; yanında **F** / **QALDIR** 3 s → aptek −1, can 50, +200. Köhnədə yol tapma yox idi (divara ilişirdilər) — yenisi: düşmənlər kimi nav grid üzrə gedirlər (A* yol, divar boyu sürüşmə, `Collide` ilə qutulardan itələnmə); qutu yoxlaması (.45 m) dar keçidləri bağlayırdı, ona görə nav grid varsa keçid ona görədir. Ölçü: brifinqdə **DƏSTƏ** 2/4 (`bq_squadn`), 6/8/10 xəritəyə görə açılır (reklam SDK-sı gələnə qədər redaktor/dev build-də reklamsız). Snayper variantında 1, texnika xəritələrində yoxdur. Bədənlər müvəqqətidir (zeytun kapsul, kürəkdə yaşıl nişan, tüfəng). Testlər: Core `PlayerSquadTests` (8, cəmi 115/115), PlayMode `SquadTests` (Füzuli: 4 nəfər, QAL-da yerində, HÜC-də 60 m-dən 20 s-də nöqtəyə — orta 2.4 m, alarmdakı qrupa atəş, Qaldır) keçdi; Layout/Drone/Streak/Endless/Bag 7/7 keçdi. Unity fonda olanda kadr az olur, oyun saatı kadrda .05 s ilə məhduddur — PlayMode testlərində `WaitForSeconds` yox, layerin öz saatı (`SquadLayer.Time`) gözlənilir. Qeyd: 7 GB RAM-da Unity + Zed yaddaşı bitirdi — Unity "out of memory" ilə çökdü, yenidən açıldı.

## 8.12 — dil: az / en (plan bəndi 6, T9.8 / K5, K6)
Kod və xəritə datası azərbaycanca qalır; ingiliscə köhnə oyunun öz cədvəllərindən gəlir (`data/export/strings`: base az→en, dom və defs yol→{az, en} — brifinqlər, faktlar, missiya/radio mətnləri) + yeni oyunun sətirləri (`data/lang/en_extra.json`, üstün gəlir). `node tools/lang/build.js` → `Assets/_Game/Resources/Lang/en.json` (3198 cüt). Core `Loc.T`: bütöv mətn, sonra hissə-hissə — rich-text teqləri saxlanır, sətirlər, " · " / iki boşluq hissələri, "•" maddələri; hər hissə dəqiq, böyük hərflə ("PARAMETRLƏR" ↔ "Parametrlər"), rəqəmlər `#` ("DALĞA # / #"; köhnə cütlər də avtomatik şablona çevrilir), baş ad `#` ("# şəhid oldu…"), "Etiket: qalan". Tapılmayan azərbaycanca qalır. `LocRuntime` (Gameplay): cədvəli ilk səhnədən əvvəl yükləyir, `bq.lang` (yoxdursa cihaz dili: Türk/Rus/Unknown → az, qalan → en — Unity-də Azərbaycan dili yoxdur), `Canvas.willRenderCanvases`-də ekrandakı bütün `Text`-ləri çevirir — hər Text-in mənbəyi saxlanır, ona görə az-a qayıtmaq dərhal işləyir. **Qayda: kodda mətnləri həmişə azərbaycanca yaz** (məs. `m.nameAz`), tərcüməni tərcüməçi edir; yeni sətir cədvəldə yoxdursa `en_extra.json`-a əlavə et və `build.js`-i işlət. İstisna: HUD-un qərargah sətri hərf-hərf yazıldığı üçün mənbədə `Loc.T` ilə çevrilir. Parametrlər → **Dil** (Azərbaycanca / English). Brifinq kiçik hündürlüklü enli ekranlar üçün sıxlaşdırıldı (missiya addımı 38, DƏSTƏ sətri siyahının altında, GERİ yuxarı solda, BAŞLA aşağıda). Qeyd: əsas menyuda da enli ekranda başlıq kartların, GÜNDƏLİK paneli kartın üstünə düşür (köhnə layout problemi, `Temp/menu_en.png`) — düzəldilməlidir. Testlər: Core `LocTests` (3, cəmi 118/118), PlayMode `LangTests` keçdi, `FlowTests` keçdi.

## 8.12 — bot sürücüsü: bütün missiyalar bir testdə (plan bəndi 7, T6.10)
PlayMode `BotSweep.AllMissions_OneRun`: `MapCatalog`-dakı hər xəritə üçün brifinqin təklif etdiyi missiyalar (əsas, gecə/snayper variantları, yan missiyalar; sonsuz müdafiə yox — onun sonu yoxdur, `EndlessTests`-də) `MissionFlow.Play` (indi `internal static`) ilə ardıcıl qələbəyə qədər oynanılır; istisna tutulur, növbəti missiyaya keçilir, sonda `[BQ-SWEEP]` cədvəli, hər hansı uğursuzluqda test düşür. Missiyalar arasında `Resources.UnloadUnusedAssets` + GC (7 GB RAM). Nəticə 8.12: **17 / 17** — Murovdağ 5, Füzuli 6, Şuşa 6 (Şuşa `qapi` ilk dəfə yoxlandı), 1356 s. Yeni missiya əlavə olunanda bu test onu avtomatik götürür.

## 8.12 — ayaq sürüşməsi və gecə FPS qolları (plan bəndi 8, T4.3 / T4.2)
PlayMode `FootSlipTests`: (1) `Slip_PerGait_At120fps` — Füzulidə açıq istiqamət sprint sınağı ilə seçilir, hər gait 120 fps-də, ayaqlar və motor `LateUpdate`-də yazılır, dayaq fazasında ayağın üfüqi sürəti / bədən sürəti (+ işarəli). Klip sürəti bir az çox idi (ayaq geri itələnirdi): `TpsBody.StrideFix` → qaçış 8→5 %, yan 11→8 %, geri 11→4 %, çöməlib 21→18 %, sprint 27→15 %. (2) `FpsArms_NightAndDay` — gecə/gündüz FPS kadrı və qolun parlaqlığı: gecə qollar gündüzdən parlaq idi (köhnə alt hədlər + güclü ay) → `TodLook.NightArms` ×.35 (runtime və `MapImporter`): qol gecə .195 / gündüz .252. Yolüstü: missiya başlanğıc banneri xəritə id-si əvəzinə adını göstərir (`MissionRunner.MapName`: "FÜZULİ · MƏRHƏLƏ 1 / 6"). Qeyd: 120 fps-də redaktor ~10 fps işləyir — test 12–25 dəq çəkir (limit 30 dəq). **Yerli plan (8 bənd) bitdi.** Növbəti: asset tələb edənlər (dost modelləri, RPG/İqla, texnika) — Faiqin qərarı.

## 8.12 — menyu enli ekranda
Menyu canvas-ı (`GameFlow.FitScreen`, hər kadr yoxlanır): 16:9-dan enli ekranda hündürlüyə (`matchWidthOrHeight` 1), daha dar ekranda (planşet 4:3) enə uyğunlaşır — 20:9 telefonda başlıq kartların, GÜNDƏLİK paneli kartın, DƏSTƏ sətri BAŞLA-nın üstünə düşmür; 16:9-da dəyişiklik yoxdur. Kartlar 16 vahid aşağı ("XƏRİTƏ SEÇ" üstə toxunmur). `Temp/menu_en.png` (2658×960) ilə yoxlandı; LangTests + FlowTests keçdi.

## 8.12 — düşmən sayı dəstəyə görə (C2)
Köhnə `__sqF = (1 + .3·N)/1.9` (N: brifinqdə seçilən dəstə, snayperdə 1; texnika xəritələrində 1) indi missiyaya təsir edir: `MissionDirector.Context` → `Runner.Diff` (çətinlik normal, xəritənin sırası, variant, dəstə, yeni oyunçunun yüngülləşdirməsi `Profile.MapsDone`-a görə, heli/tank/uav). Runner: 6-dan böyük qrupun ilk çıxışı max(2, round(5·min(1.8, F)) − postlar); müdafiə, hold və sonsuz dalğaları `Difficulty.Wave` (n·F·1.15); `Runner.More` — `__more`: hər qrupa round(n·((1+k)·F−1)) əsgər (k .65 normal), əsas avtomatçıların surəti 2.5–5.5 m halqada (su / nav-da bağlı yer atlanır), `MissionDirector` onları şablondan klonlayır (`More_<qrup>`). `EnemyDirector` statları da bu kontekstdən (əvvəl dəstə 2, variant std sabit idi). Ölçü (dəstə 4, F 1.16): Füzuli əsas +5, qrad +3, Murovdağ eks +1 əsgər. Testlər: Core `MissionRunnerTests.C2_TheSquadMakesTheGroupsBigger` (cəmi 119/119), PlayMode Füzuli əsas / qrad, Murovdağ eks, Endless keçdi. Kontekstsiz runner (Core testləri) köhnə saylarla qalır.

## 8.12 — dəstə HUD-da (C4)
`Hud.Squad.cs`: minimapda dəstə yaşıl nöqtələr (170 m-dən uzaqdakılar kənarda), yıxılan yoldaş qırmızı ✚; dünyada onun üstündə qırmızı ✚ və "ad · metr · qalan saniyə". Qaldırma sorğusu HUD-un "[F] basıb saxla — " önlüyü ilə ikiləşirdi — indi "qaldır: Kamran (59 s)". `SquadTests` minimap ✚-nı yoxlayır, `Temp/squad_down.png`.

## 8.12 — escort (konvoy müşayiəti)
İxrac olunmuş 34 xəritədə runner-in tanımadığı yeganə mərhələ növü `escort` idi (28 mərhələ: Ağdam, Hadrut, Mil, At …) — indi dəstəklənir, menyu bu missiyaları xəritələr gələndə özü göstərəcək. Core `Convoy` (köhnə `vp`): maşınlar (növlər, defolt BTR + yük maşını) yol boyu `gap` (13) m aralı, ≤ `speed` (5.5), sürətlənmə 1.4 / tormoz 3.2; ardıcıl escort mərhələsi yolu uzadır (`Extend`, irəliləmə oradan); BTR/tank qülləsi kolon dayananda pusquçuya dönür, 5-lik seriyalar, hər güllə 3 % ilə 60 zərər. Runner `UpdateEscort`: mərhələ qruplarından biri 55 m-də (`stopR`) → pusqu, dayanır; oyunçu başçıdan 85 m-dən (`waitR`) uzaqdırsa gözləyir; düşmən güllələri canını yeyir, 0-da uğursuz (`failText`); yolun sonunda mərhələ bitir; status "kolon: N% · KOLON DAYANIB", hədəf nöqtəsi başçı. Köhnə `anchorOnly`: mərhələlərin `groups` siyahısındakı qruplar kolona / overwatch dəstəsinə yaxınlaşanda çıxır (oyunçuya +50 m). İxracdakı `$ref` növ siyahısı birinci escort-un siyahısına yönəlir. `ConvoyLayer` (müvəqqəti maşın bədənləri, BTR qülləsi, trasser, pulemyot səsi). Qalır: `manpads` (3 mərhələ), maşın modelləri (T8.8). Testlər: Core `EscortTests` (2, cəmi 121/121); bu 3 xəritədə escort yoxdur — PlayMode yoxlaması xəritə gələndə; karvan (overwatch) keçdi.

## 8.12 — 14 xəritə yerli idxal + baza silahlar (yerli plan 2, bənd 1–2)
**Xəritələr:** `MapImporter.Import(id)` (execute_code ilə, ikisi bir çağırışda, ~30–60 s hər biri) ilə Mərcanlı, Talış, Süqovuşan, Cəbrayıl, Hadrut, Xocavənd, Xudafərin, Zəngilan, Mincivan, Ağbənd, Qubadlı, Azıx, Ağdam, Gədəbəy quruldu; `ProjectSetup.BuildCatalog()` + `UpdateBuildSettings()` → kataloqda 17 xəritə. Səhnələr və `MapCatalog.asset` yerli yaradılır, commit olunmur (başqa kompüterdə eyni çağırış). Bot sürücüsü partiyalarla: `BQ_SWEEP="agdam talis"` mühit dəyişəni (execute_code ilə `Environment.SetEnvironmentVariable`) — partiya 1: 9/13; sürücüyə `reach` (oyunçu nöqtəyə) və `escort` (kolon sürətləndirilir, qruplar təmizlənir, oyunçu başçının yanında) əlavə olundu.
**Silahlar:** `Gunner` 4 yuva (0 əsas, 1 PM, 2 RPG-7, 3 İqla), əsas yuvada siyahı (`Prim`: AK + götürülən/alınan, `CyclePrimary` — 1-ə yenidən bas), ortaq sursat hovuzu (`Ammo.Pool`, "762"), `NextSlot` (toxunma SİLAH raketsiz yuvanı ötür). Core `Projectiles` (köhnə `Kd/_E/I7/EE`): RPG 72 m/s, qravitasiya 2.5, 4 s, birbaşa texnikaya 1050 / əsgərə 400, partlayış R 5.5 (260 / oyunçu 120); İqla 35→230 m/s, idarə olunur (hədəf lazımdır — düşmən aviasiyası gələndə), R 3.5. `RocketLayer` (uçuş, silindr raket + tüstü izi, partlayış, zərər, dəstə). Xəritənin `rpg` sayı (def) RPG-yə; ölü pulemyotçu → PKM + 7.62, snayper → SVD (çantada artıq boz deyil, əvvəl silah sonra sursat götürülür); snayper variantında SVD (`Arsenal.Get` — cədvəldən, PSO zoom 18.75). **Kub əvəzedicilər:** `WeaponStandIns` — AK-dan başqa silah əldə olanda AK modeli (FPS-də LokitoBlu qollarının içindəki AK mesh-i də) gizlənir, lülə boyunca forma (pulemyot, snayper, SMG, ov tüfəngi, RPG borusu, İqla); **model gələndə yalnız `WeaponStandIns.Build` dəyişəcək.** HUD yuvaları: "3 · RPG-7 ×3", "1 · PKM (2/2)". Testlər: Core `ProjectileTests`, `WeaponSlotTests` (cəmi 125/125); PlayMode `WeaponTests` (RPG əsgəri öldürür, PKM götürülür, əvəzedici görünür; `Temp/weapon_*.png`).
