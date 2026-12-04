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

## 4. Cari vəziyyət (5 dekabr 2026)
| | |
|---|---|
| Faz | **Faz 1 bitib** (data ixracı). **Faz 2 kodu hazır** (Unity skeleti, importerlər, CI); Unity-də yoxlama CI secret-ləri gələndə (Q30) |
| Növbəti | Faiq secret-ləri əlavə edəndə: `ci/unity.trigger`-də `compile=1 tests=1 setup=1 maps=shusha` → push → xətaları düzəlt → Şuşa blokautunun kadrları. Paralel: mühərriksiz qaydaların C# portu davam edir (killstreak, dirilmə, reklam limitləri, dəvət, iqtisadiyyat, sonsuz bölgə generatoru hazırdır; qalan: bölgənin spawn siyahıları — dünya qurulması ilə birgə, Unity lazımdır). Faiqdən: ağac paketləri. Unity CI işləyir (4.12): kompilyasiya OK, Unity-də 58/58 test, setup Şuşanı import edir (344 divar, 91 ev, 1437 qutu, 1066 ağac, 7 missiya); kadrlar: `shots=1` → `shots` budağı (köhnə | Unity yan-yana, eyni kamera nöqtələri); terrain qatları + gecə səması, `HouseBuilder` evləri (daş, pəncərə, kirəmit dam), işıq köhnə kadrların parlaqlığına kalibr (gecə; `[BQ-SHOT] luma`). Qeyd: MapImporter-də GameTables yüklənmirdi — vaxt presetləri indi birbaşa export-dan (`DataImporter.LoadTod`); səbəbi runtime üçün yoxlanmalıdır; növbəti — Faz 3 görünüş (evlər, işıq, ağaclar) və Faz 4 (oyunçu, silah) |
| Unity | 6.3 LTS (`6000.3.30f1`), min API 25, target 36 (Q27). Karantinlə ortaq paket yoxdur (Q28) |
| Testlər | `logic.yml` (Unity-siz `dotnet test`): 58/58 — çətinlik 612 hal, dəstə 450, rütbələr, təkmilləşdirmələr, 256 radio açarı, 3028 divar, platforma, gündəlik (120 gün), kilidlər (60 profil × 128 missiya), köçürmə + `__rkMig`, divar (6 il həftə açarı, 121 ad), killstreak/hava zərbəsi/dirilmə/reklam/dəvət, iqtisadiyyat (sonsuz əmsal 40 bölgə, yeni mağaza 30 hal), sonsuz bölgələr (30 bölgə × az/en: adlar, plan, 13 230 hündürlük nöqtəsi, missiyalar, texnika versiyaları), silah təkmilləşdirmələri (40 dəst × 25 silah, Zəfər), analitika qaydaları |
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
- 2026-12-03/04 — Faiq "başla" (Q24–Q30). Faz 1: `tools/export` + `data/export` (34 xəritə, 128 missiya + 34 variant, cədvəllər, formullar,
  mətnlər, save açarları, analitika, inf vektorları, istinad kadrları, VO). Faz 2: Unity skeleti (assembly-lər, ProjectSetup, URP 4 səviyyə,
  DataImporter, MapImporter v1, platforma qatı), CI (`logic.yml` işləyir, `unity.yml` secret gözləyir).
