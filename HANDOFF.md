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

## 4. Cari vəziyyət (3 dekabr 2026)
| | |
|---|---|
| Faz | **Faz 0 bitib** (sənədlər). Kod yoxdur. |
| Növbəti | **Faz 1** (köhnə oyundan data ixracı) — yalnız Faiq "başla" deyəndə; Karantinin cari mərhələsi əvvəl gedir (Q23) |
| Unity layihəsi | hələ yaradılmayıb (T2.2). `.gitignore` və `.gitattributes` (LFS) hazırdır |
| Köhnə oyun | 2.9.16, versionCode 96, Play-də canlı. Növbəti köhnə versiya (export) = versionCode 97 |
| Karantin | `Faiqresulzade/Baku-quarantine` — Unity 6000.3.30f1, URP, Netcode + UGS, GitHub Actions CI (`ci/unity.trigger`). Ortaq nüvə oradan çıxarılacaq |

## 5. Yeni sessiyada iş mühiti
1. Bu repo: `git clone https://github.com/Faiqresulzade/boyuk-qayidis-unity` (əgər sessiyada yoxdursa `add_repo` ilə əlavə et).
2. Köhnə oyun lazımdırsa: `add_repo Faiqresulzade/boyuk-qayidis`, klonla, onun `HANDOFF.md` "Fresh session setup"
   (restore_bq.sh, Playwright Chromium, b213.sh).
3. Karantin lazımdırsa (ortaq nüvə, CI nümunəsi): `add_repo Faiqresulzade/Baku-quarantine`
   (LFS fayllarını çəkməmək üçün `GIT_LFS_SKIP_SMUDGE=1`).
4. Unity Editor bu sessiya mühitində işləmir → build və Unity testləri **GitHub Actions CI** ilə (Karantin kimi).
5. Sessiyanın bash-ında şəbəkə məhduddur (paket yükləmək olmaya bilər) — nə varsa onunla işlə, lazım olanı Faiqə de.

## 6. Tarixçə (bu repoda)
- 2026-12-03 — Repo yaradıldı. Faiqin qərarları (Q1–Q23), arxitektura layihəsi, paritet siyahısı, asset siyahısı, plan.
