# Q33 — Oyunçu (player controller) iş planı

Tarix: 6.12.2026. Yerli iş (`D:\BoyukQayidis`). Hər dövr: dəyişiklik → `tools/local/lab.sh` → videodan kadrları çıxarıb
baxmaq → düzəliş → commit + push (main). Bir dövr = bir problem qrupu, kiçik commit-lər.

## M0 — Mühit (Unity qurulan kimi)
- [ ] Unity 6000.3.30f1 + Android (D:\Unity\Editor), lisenziya aktivləşməsi (Hub-a giriş — Faiq)
- [ ] `setup.sh`-ın Windows-da işləməsi: `python3` (WindowsApps stub-u yox, real Python), `7z` PATH-də, `sha256sum`/`stat -c` (Git Bash) — lazım olsa skriptlərə Windows düzəlişi
- [ ] `setup.sh` (paketlər + Şuşa/Füzuli qurulumu) → xətasız
- [ ] `.gitattributes`: binar `*_Terrain.asset` mətn (`eol=lf`) kimi işarələnib → klonda "dəyişmiş" görünür; düzgün qayda (binar / LFS)
- [ ] Run 53-ün lisenziya xətası (`com.unity.editor.headless`) — CI-da səbəbi; Faiqə nə lazımdır (secret / lisenziya növü)

## M1 — Baza: hazırkı vəziyyətin ölçülməsi
- [ ] `lab.sh` → `play_lab_fuzuli.mp4`; hər mərhələdən (durur, yeriş 4 istiqamət, sprint, çöməlmə, uzanma, sürünmə,
      atəş, reload, qumbara, bıçaq, ADS, FPS hissəsi) kadrları `ffmpeg` ilə çıxarıb tək-tək baxmaq
- [ ] Problem siyahısı (bu faylda, aşağıda "Tapılanlar") — hər biri: nə görünür, səbəb, düzəliş
- [ ] Lab-ı genişləndirmək (çatmayan ssenarilər): yerində dönmə, tullanma/düşmə, lean Q/E, yuxarı/aşağı baxış (pitch ±60°),
      divar yanında kamera, diaqonal yeriş, qobur (X), tapança (2), ölüm

## M2 — TPS bədəni (hərəkət)
- [ ] Lokomosiya: 8 istiqamət yeriş/qaçış/sprint — ayaq sürüşməsi yox, blend keçidləri hamar, sürətə uyğun
- [ ] Yerində dönmə: bədən kameranı dərhal izləmir — ayaqlar yerində, çiyin/onurğa döner, həddən sonra `turn 90` klipi
- [ ] Tullanma: `jump up / loop / down` (indi yoxdur), enmə zərbəsi
- [ ] Duruş keçidləri: ayaq üstə ↔ çöməlmə ↔ uzanma (`crouch to prone`, `prone to crouch` klipləri — indi sadə crossfade)
- [ ] Sürünmə 4 istiqamət (irəli/geri/sağ/sol-güzgü), uzanıb dönmə
- [ ] Lean (Q/E) bədəndə görünsün (indi yalnız kamerada)
- [ ] Foot IK: pilləkən/yamacda ayaqlar yerdə
- [ ] Ölüm klipləri (istiqamətə görə), ölüm kamerası

## M3 — Silah tutma (TPS)
- [ ] Sağ əl tutacaqda, şəhadət barmağı tətikdə; sol əl ön tutacaqda (IK) — bütün gait-lərdə, çöməlib, yeriyərkən
- [ ] Lülə nişangahın baxdığı yerə: onurğa bucağı + silah istiqamətinin düzəlişi (pitch ±, yan ofset), atəş zamanı lülə alovu düzgün yerdə
- [ ] Sprint / qobur pozası: silah aşağı/çiyində (`holster shoulder` klipləri), sonra geri nişana
- [ ] Atəş geri təpməsi bədəndə (çiyin/silah zərbəsi), seriya
- [ ] Aksiyalar üst bədəndə: reload (daraq sol əldə — vaxtlama), qumbara, bıçaq; uzanıb reload/qumbara
- [ ] Tapança (slot 2) tutma, keçid animasiyası

## M4 — TPS kamera
- [ ] Çiyin ofseti, divar toqquşması, sol/sağ çiyin (B, avtomatik), titrəmə yox
- [ ] ADS: çiyin → FPS nişangahına hamar keçid (və geri), FOV
- [ ] Çöməlmə/uzanma hündürlükləri, yamacda/yer altında kamera yox
- [ ] Nişangah (crosshair) ilə güllənin düşdüyü yer eyni (Converge) — yaxın divarlarda da

## M5 — FPS qolları (LokitoBlu AK-74M)
- [ ] Göz mövqeyi, FOV, qolların kadrda yeri (köhnə oyunla müqayisə), near clip/divara girmə
- [ ] Klipləri vəziyyətə bağlamaq: idle, walk (sürətə görə), sprint, shot (hər atəş), reload fast/complete (boş daraq), draw/holster, jump
- [ ] ADS: arxa nişangah + mürgü bir xətdə, göz .3 m; nişan alarkən sway azalır
- [ ] Sway/bob/nəfəs/geri təpmə yayları — kliplərlə üst-üstə düşsün, ikiqat hərəkət yox
- [ ] Materiallar/işıq (gündüz/gecə), kölgə, qolların teksturu (2K)

## M6 — TPS ↔ FPS və idarəetmə
- [ ] F5 / ekran düyməsi: keçid zamanı vəziyyət itmir (reload davam edir, ADS)
- [ ] Touch: stik, baxış, düymələr — hər iki rejimdə; giroskop sonra (T4.10)
- [ ] Hər iki görünüşdə səslər, gilizlər, lülə alovu düzgün mənbədən

## M7 — Yekun
- [ ] Lab videosu: hər ssenari təmiz (Faiqə göstərmək üçün yekun `play_lab_fuzuli.mp4`)
- [ ] EditMode/`logic.yml` testləri yaşıl; lazım olsa yeni paritet testləri (PlayerMotor)
- [ ] CI run (Unity) — yekun yoxlama
- [ ] `HANDOFF.md`, `PLAN.md` (T4.1–T4.3), `FUNKSIYALAR.md` (A1–A3, A7, A8) yenilənir

## Tapılanlar
(M1-də doldurulur)
