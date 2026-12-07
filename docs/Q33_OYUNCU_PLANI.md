# Q33 — Oyunçu (player controller) iş planı

Tarix: 6.12.2026. Yerli iş (`D:\BoyukQayidis`). Hər dövr: dəyişiklik → `tools/local/lab.sh` → videodan kadrları çıxarıb
baxmaq → düzəliş → commit + push (main). Bir dövr = bir problem qrupu, kiçik commit-lər.

**Unity açıq olanda (MCP for Unity, stdio):** pozanı oyunsuz yoxlamaq — `BQ → Lab → Pose sheet` (və ya `PoseSheet.Render` kodla):
Player prefabı gizli preview səhnəsində, kliplərdən pozalanır, `GunHold` tətbiq olunur, yan / ön / çiyin üstündən kadrlar →
`Temp/poselab/pose_sheet.png` + lülə bucaqları və sol əl xətası. Açıq səhnəyə toxunmur. `lab.sh` redaktor bağlı olanda işləyir
(layihə kilidi). Qeyd: Unity Hub PATH-i açılanda götürür — Python / uv quraşdırılandan sonra Hub tam bağlanıb (tray → Quit) açılmalıdır.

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
- [~] Lokomosiya: 8 istiqamət, klip `GroundSpeed`-lə real sürətdə. Ölçmə (6.12, yerə basan ayağın üfüqi sürəti, ən aşağı 10 %): çöməlib .13 m/s (5 %), yana .35, geri .32 (~7 %) — yaxşı; qaçış / sprint üçün bu metod etibarsızdır (uçuş fazası, 30 fps-də təmas 3–6 kadr: eyni şəraitdə .26 və 1.27 m/s). (8.12) Yeni ölçmə: 120 fps, `LateUpdate`-də hər ayaq + motor, dayaq = ayaq minimumdan ≤3 sm və şaquli sürət <.25 m/s; açıq istiqamət sprint sınağı ilə seçilir (başlanğıc qum kisələrinə baxırdı — bədən dururdu). Nəticə (sürüşmə / bədən sürəti, median): qaçış 8 %, yan 11 %, geri 11 %, çöməlib 21 %, sprint 27 %; işarə mənfi — klip sürətli oynayırdı. `TpsBody.StrideFix` (×.93 / ×.88 / ×.86) sonra: 5 / 8 / 4 / 18 / 15 %, işarəli ±3 % (qalan hissə yan/şaquli səs-küy). `FootSlipTests.Slip_PerGait_At120fps`
- [x] Yerində dönmə: ayaqlar yerində, onurğa baxışı izləyir (`GunHold.aimYaw`); 50°-dən sonra `turn 90` / `crouching turn 90` klipləri, 145°/s (klipin 90°-si .62 s); hərəkət / nişan / atəş / aksiya zamanı bədən dərhal baxışa dönür
- [x] Tullanma: `JumpUp` (Vy > 1.5) → `JumpLoop` (havada) → `JumpDown` (> .3 s düşmədən sonra .28 s); pilləkən enişi (.15 s-dən qısa) tullanma sayılmır
- [x] Duruş keçidləri: `CrouchToProne` / `ProneToCrouch` motorun `ProneT` dəyişməsi boyunca (`PoseSpeed` 2.7: 1.8 s klip ≈ .67 s)
- [x] Sürünmə 4 istiqamət (sol = sağ strafe güzgü) — əvvəldən var idi, lab-da yoxlandı
- [x] Lean (Q/E) bədəndə: onurğa bədənin önü ətrafında `LeanT × 26°` (lab: Q sola, E sağa görünür)
- [x] Foot IK: `TpsBody.OnAnimatorIK` — hər ayağın altına ray (Default qatı: terrain + proplar), klipin ayaq qaldırması saxlanır, altdakı ayağa görə kalça enir, ayaq yerin normalına (70 %); havada / uzanmış / sprint / enmədə sönür. Yoxlama: 24° yamacda yuxarıdakı ayaq IK-sız 9 sm batırdı, IK ilə hər iki topuq .11 m
- [x] Ölüm klipləri son zərbədən uzağa (öndən / baş / arxa / sağ / sol = sağın güzgüsü; `PlayerController.Hit`); ölüm kamerası əvvəldən var. Play-də yoxlandı (sağdan → DeathRight)
Controller-ə yeni vəziyyətlər `EnemySetup.AddExtras` ilə (mövcud controller-ə də) əlavə olunur: JumpUp/Loop/Down, Turn*, CrouchTurn*, DeathRight, `PoseSpeed`.

## M3 — Silah tutma (TPS)
- [ ] Sağ əl tutacaqda, şəhadət barmağı tətikdə; sol əl ön tutacaqda (IK) — bütün gait-lərdə, çöməlib, yeriyərkən
- [x] Lülə nişangahın baxdığı yerə: `GunHold.aim` (yaw / pitch dəqiq), lülə alovu `body.muzzle`-da (lab: nişanlı atəş kadrları)
- [x] Qobur (X): aşağı hazır vəziyyət bütün yerişlərdə (`GunHold.lower`: sağ qol 38° aşağı, 22° içəri; `holster shoulder` klipi uyğun deyil — kürəyə atır); sprint: klipin öz daşıması
- [x] Atəş geri təpməsi bədəndə: `Gunner.Kick` / `KickRoll` → yuxarı sinə 4.5° geri + 3° yana (nişan düzəlişindən sonra), sol əl IK ilə tüfəngdə; uzanmışda 40 %
- [x] Aksiyalar: reload (nişan düzəlişi, yarım pitch), qumbara və bıçaq (tüfəng sol əldə, `support`), qumbara / bıçaq reload klipini kəsir; uzanıb reload / qumbara — klipin özü
- [x] Tapança (slot 2) TPS: CC0 Makarov (3dmodelscc0 "Guns & Explosives", itch.io) → səsboğuculu (`tools/weapons`: daraq tutacaqda, səsboğucu, tutacaq emblemi silindi) → `Weapon_makarov_pb`; üst bədəndə `PistolAim` (Mixamo "pistol idle"), iki əlli tutuş (sol əl sağın güzgüsü), nişan düzəlişi, lülə alovu / gilizlər tapançadan; tüfəng gizli. FPS: LokitoBlu qolları tapançanı IK ilə tutur (`ViewmodelRig.PistolArms`: AK hissələri gizli, sağ bilək AK tutacağındakı kimi, sol əl altdan qucaqlayır, nişan arxa nişangah oxda, reload əyilmə); kadr 4×3 variantdan seçildi

## M4 — TPS kamera
- [~] Çiyin ofseti, divar toqquşması, sol/sağ çiyin (B, avtomatik) — kod var (köhnə `__tpCam` paritet: divara görə sol çiyinə keçid, kamera divarın önünə çəkilir); divar yanında ayrıca lab ssenarisi **yoxdur** (Füzuli açıq sahədir) — Şuşa lab-ı ilə yoxlanmalı
- [x] ADS: Q34 — TPS-də nişan çiyin üstündən qalır (1.35 m / .55 m, FOV silahın zoom-u ilə), lab-da nişanlı atəş kadrları
- [x] Çöməlmə/uzanma hündürlükləri (2.6 m, .06 m), kamera yerdən .25 m-dən aşağı düşmür — kod var, lab-da çöməlmə / uzanma kadrları
- [x] Nişangah ilə güllə eyni yerə (`PlayerController.Converge`, köhnə qayda: 1.2 m-dən yaxın / kameranın arxasındakı nöqtə əyilmir); TPS lüləsi də baxışa (`GunHold.aim`)

## M5 — FPS qolları (LokitoBlu AK-74M)
- [x] Göz mövqeyi, FOV, qolların kadrda yeri — köhnə kadrla müqayisə (#8: FOV 68, `armsShift`); near clip .01 (görünüş kamerası) — divara girmə yoxlanmayıb
- [x] Kliplər vəziyyətə bağlı (əvvəlki sessiya: `ViewmodelRig.ArmsAnim`): idle, walk, sprint, shot, reload fast / complete, draw / holster, jump — lab FPS hissəsində
- [x] ADS: arxa nişangah + mürgü bir xətdə, göz .3 m (b3895ce); tapança: arxa nişangah oxda, .32 m
- [ ] Sway/bob/nəfəs/geri təpmə yayları — kliplərlə üst-üstə düşsün, ikiqat hərəkət yox
- [x] Qolların teksturu: forma kamuflyajı (#7); gecə (8.12): köhnə görünüş işıqlarının alt hədləri və güclü köhnə ay (hemi 1.66) qolları gecə gündüzdən parlaq edirdi (.23 / .21, dünya 46 %) — `TodLook.NightArms` ×.35 (runtime + idxalçı) → qol gecə .195 / gündüz .252; `FootSlipTests.FpsArms_NightAndDay`, `Temp/fps_night.png`

## M6 — TPS ↔ FPS və idarəetmə
- [x] F5 / ekran düyməsi: keçid zamanı vəziyyət itmir — play-də yoxlandı (6.12): reload TPS-də başlayıb FPS-ə keçəndə davam edir (`ReloadT` 1.65 → 1.30 → .96), FPS qolları `ReloadFast` vəziyyətində (animasiya gizlin də addımlayır); ADS motorun `AdsT`-sindədir, görünüşdən asılı deyil
- [x] Touch: giriş `PlayerController.ReadDevices`-də görünüşdən asılı deyil; düymələr görünüş kamerasının qatındadır və TPS-də də çəkilir (`SetVisible` yalnız qolları / silahı gizlədir). Giroskop — T4.10
- [x] Lülə alovu / gilizlər TPS-də əldəki silahdan (`TpsBody.Held`: tüfəng və ya tapança, səsboğucunun ucu), FPS-də görünüş modelindən

## M7 — Yekun
- [ ] Lab videosu: hər ssenari təmiz (Faiqə göstərmək üçün yekun `play_lab_fuzuli.mp4`)
- [x] Core paritet testləri yerli `dotnet test`: 85/85 (6.12; Core dəyişmədi); PlayMode `PlayerLab` açıq redaktorda keçir
- [ ] CI run (Unity) — yekun yoxlama
- [ ] `HANDOFF.md`, `PLAN.md` (T4.1–T4.3), `FUNKSIYALAR.md` (A1–A3, A7, A8) yenilənir

## Tapılanlar
İlk yerli lab (6.12, `08518df`, Füzuli) — kadrlar: game kamera | fırlanan kamera.

| # | Harada | Nə görünür | Ehtimal səbəb | Mərhələ |
|---|---|---|---|---|
| 1 ✅ | TPS, bütün kadrlar | AK-74M ağ-mavi parlaq metal kimi (FPS-də isə tünd, düzgün) | TPS silahının glTF materialı (metallic/base map) düzgün çevrilmir | M3 |
| 2 ✅ | TPS durur / yeriyir (f8–60) | Tüfəng sinədən çəpinə, lülə yana baxır; durarkən üzə yaxın, yuxarı | Ölçüldü: Mixamo nişan kliplərində lülə bədənin önündən ~21° sola, 3–5° aşağı (durur / yeriş / qaçış / çöməlmə). Düzəliş: `GunHold.aim` — animasiyadan sonra onurğa (30/30/40 %) lülə baxış istiqamətinə (yaw 0, pitch = nişan) düşənə qədər döndərilir, ayaqlar klipdə qalır; düşmənlərdə də. Yoxlama: `BQ → Lab → Pose sheet` — lülə 0.0°, ±34° nişan dəqiq, sol əl qundaqda (0 sm) | M3 |
| 3 ✅ | TPS bıçaq (f475) | Qollar T-poza kimi açılır, tüfəng əldə yana atılır | `knife stab` iki əlli (dual wield) klipdir, başqa bıçaq klipi yoxdur. Düzəliş: klip yox — `GunHold.stab`: sağ qol IK ilə zərbə (kalça yanında hazırlıq, .3–.45 irəli zərbə, geri), proqramla qurulan bıçaq (silahın materialı); tüfəng sol əldə (`support`) | M3 |
| 4 ✅ (lab-da yoxla) | TPS qumbara (f450–460) | Atma hərəkəti görünmür — nişan pozası qalır | (a) atan sağ əldir, tüfəng sağ ələ bağlı idi → atışda tüfəng havada fırlanırdı: `GunHold.support` — tüfəng sol əldə aşağı hazır vəziyyətdə; (b) Animator real vaxtla, oyun ≤ .05 s/kadr ilə gedirdi → 20 fps-dən aşağı klip oyundan qabağa qaçırdı (redaktorda 4 fps: atış 1 kadrda): `an.speed = TpsBody.GameClock(dt)` (oyunçu + düşmənlər). Play-də yoxlandı: klip `ThrowT` ilə addımlayır | M3 |
| 5 ✅ | TPS reload (f345–410) | Tüfəng yuxarı-şaquli, bədən geri əyilir; yeriyərək reload-da daraq havada | Klip tüfəngi 36° sola, 50° yuxarı aparır. Düzəliş: reload klipində də `aim` (yaw tam, pitch `aimPitch` .5) → lülə irəli, ən çox ~12° yuxarı. Yeriyərək reload-da daraq — lab videosunda yoxlanacaq | M3 |
| 6 ✅ Q34 | TPS ADS | Bədən yox olur (yalnız kölgə) — köhnə kimi FPS nişangahına keçir | dizayn (köhnə `__tpCam`); TPS nişanı üçün qərar lazımdır | M4 (sual) |
| 7 ✅ | FPS bütün kadrlar | Qollar çılpaq dəri + saat (LokitoBlu modeli), əsgərin forması yox | `PlayerSetup.FpsSleeves`: dəri+əlcək mesh-i sümük çəkilərinə görə iki submesh — əl / barmaq (əlcək teksturu qalır), ön qol → forma kamuflyajı (`VM_arm_camo`: Ch49_1002 atlasının tikişsiz kəsiyi); manjet kamuflyaj; saat gizli | M5 |
| 8 ✅ | FPS | Silah kadrın yarısını tutur, çox yaxın/böyük | Model müəllifin öz kamerası ilə çəkilib (FOV məlumatı yoxdur), bizdə 56°. Köhnə kadrla tutuşdurma (6 variant): `armsFov` 68°, `armsShift` (.04, −.06, .12) → lülə ucu ekranın ~57 % / 57 %-də (köhnə 56 / 58), silah sağ aşağıda | M5 |
| 9 ✅ | Lab | Qumbaradan sonra kamera göyə baxır (pitch sıfırlanmır) — FPS hissəsi göy fonunda | PlayerLab: qumbara addımında `look (0,-1)` | M1 |
| 10 ✅ | Lab | Uzanma/sürünmə görünmür — fırlanan kamera .35 m, otun içində | PlayerLab kamera hündürlüyü | M1 |
| 11 ✅ | Lab | Tullanma, yerində dönmə, lean, pitch, qobur, tapança, ölüm yoxdur | ssenari yoxdur | M1 |
| 12 | Görünüş (Faz 3, qeyd) | Üfüqdə boz düz zolaq (uzaq dağ halqası teksturasız), ümumi işıq tutqun | uzaq dağ materialı / işıq | Faz 3 |

İkinci lab (37 ssenari): AK TPS-də tünd metal (URP Lit, glTF ORM → metal/smoothness); TPS nişan çiyin üstündən (Q34), bədən görünür;
uzanma/sürünmə yuxarıdan görünür; yeni: dönmə, tullanma (havada poza yoxdur → M2), Q/E (bədəndə görünmür → M2), pitch, qobur, tapança, ölüm (işləyir).
