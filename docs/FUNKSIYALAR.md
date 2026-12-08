# Paritet siyahısı — köhnə oyunun (2.9.16) bütün funksiyaları

Bu fayl Unity versiyasında **olmalı olan hər şeyin** siyahısıdır. Hər sətir bir yoxlama bəndidir: Unity-də hazır olanda
`[ ]` → `[x]` et və yanına task id-sini yaz (məs. `[x] … (T7.3)`). Release yalnız bütün bəndlər `[x]` olanda (Q6).

Mənbə: köhnə repo `Faiqresulzade/boyuk-qayidis` (2.9.16, versionCode 96). "HO §…" = köhnə `HANDOFF.md`-dəki bölmə.
Kod: `workspace/**` (modullar), oyunun özü `app/src/main/assets/game.html` / `game_en.html` (minified),
köhnə prettified versiya `workspace/h/pretty.js` (daha köhnə build, ümumi quruluşu başa düşmək üçün).

> Rəqəmlər (zərər, sürət, qiymət, XP) köhnə oyundan **dəqiq** götürülür — Faz 1-də JSON-a ixrac olunur
> (`data/export/*.json`). Bu siyahıda yalnız nə olduğu yazılıb, dəqiq dəyərlər ixracdadır.

---

## A. Oyunçu (piyada)
- [ ] A1 Hərəkət: yerimə, qaçış, sprint, oturma (crouch), uzanma (prone) + sürünmə (0.7 m/s TPS), tullanma, sağa/sola əyilmə (Q/E lean), yıxılma zərəri (8 m-dən, ×8/m — HO §2.9.1)
- [ ] A2 Kamera: birinci şəxs (FPS) və üçüncü şəxs (TPS, sağ çiyin 0.8 m, 3 m arxa, divara görə sol çiyinə keçir) — yalnız Parametrlərdə seçilir (HO §2.1.3)
- [ ] A3 TPS bədəni: Mixamo motion-capture animasiyalar (76 klip: 8 istiqamət yerimə/qaçış/sprint/crouch, prone crawl, keçidlər, reload ayaq üstə/oturaq/uzanaraq, qumbara, bıçaq, silahı çiyinə asma), ayaqlar yerdə sabit (foot IK, sürüşmə yox), tüfəng çiyində (rshoulder), RPG/İqla çiyində, tapança budda qobur (HO §2.1.3–2.1.7, 2.9.5)
- [ ] A4 Can, zireh (dəbilqə + jilet səviyyələri), aptek (medkit; 3 ədəd, mərhələ qutusunda +1, max 5), ölüm ekranı + məsləhətlər
- [~] A5 (7.12: sursat qutuları və meyitlərdən götürmə ✅; çanta (I / Tab / ÇANTA) + "Yaxınlıqda" siyahısı ✅ — tək-tək və ya hamısı; `wpn`/`a762`/`att` silahları gələnə qədər boz göstərilir, yerə atmaq qalır) Çanta / inventar: loot növləri `wpn`, `a545`, `a762`, `a9`, `frag`, `smoke`, `gear`, `att`; "Yaxınlıqda" siyahısı; öldürülən düşməndən loot (silahlar avtomatik götürülmür — HO §2.9.15)
- [~] A6 (8.12: 4 yuva — əsas (AK + götürülən/alınan silahlar, 1-ə yenidən bas → növbəti), PM, RPG-7, İqla; toxunmada SİLAH raketsiz yuvaları ötür; mağaza qalır) Silah yuvaları: AK + mağazadan 2 silah, slota toxunub dəyişmək; avtomatik silah dəyişmə yoxdur
- [ ] A7 Qumbara, tüstü qumbarası, bıçaq
- [ ] A8 Nişan alma (ADS), hipfire, geri təpmə, səpələnmə, nişangahlar: kollimator (red-dot), 2×, 3×, PSO (SVD), öz optikası olan snayperlər (M24, Vashag, İstiqlal…), lazer, səsboğucu (gecə tapşırıqları)
- [x] A9 (7.12: toxunmada nişan düşmənin üstündə — baxış ×.55 / ×.7 yavaşlayır, avto-atəş açıqdırsa özü atır; parametr "Avto-atəş") Yüngül avtomatik nişan (touch auto-aim) və "avtomatik atəş" seçimi
- [ ] A10 Durbin (kəşfiyyatçı tapşırığı, ×9) və mina detektoru (1.5 m, səs + göstərici, [F] zərərsizləşdirmə)
- [ ] A11 Bayraq qaldırma, ilk yardım (rescue), interaksiya düyməsi [F]

## B. Silahlar (hamısı köhnə statistikalarla)
- [~] B1 (8.12: RPG-7 / İqla raketləri (köhnə uçuş, partlayış), PKM / SVD ölüdən götürülür (ortaq 7.62), snayper variantında SVD; modellər kub əvəzedici — `WeaponStandIns`; PSO nişangahı və İqla hədəf kilidi qalır) Baza: AK-74M, səsboğuculu tapança (+ Zəfər), RPG-7 (PGO-7), İqla PZRK, PKM, SVD
- [ ] B2 Mağaza 2.0: M24, UP-7.62 (HP-7.62), M762, Groza, UZI, pump (9 qırma), Vaşaq, İstiqlal (`ap` — zirehə zərər), Zəfər tapança
- [ ] B3 2.9.15 silahları: M416, SCAR, AUG, Tavor, AKS-74U, UMP, Vector, M249, Negev, SKS, Kar98, Galil (snayper), AWM — `workspace/ks/arms.js`
- [ ] B4 Upgrade-lər: 5 səviyyə × zərər / daraq / dəqiqlik / reload (`__shopStats`)
- [ ] B5 Silah rəngləri (skinlər): Mat qara 250, Səhra 400, Meşə 400, Qış 600, Şəhər rəqəmsal 600; missiya ilə: Mavi polad (100 headshot), Üçrəngli (20 qələbə), Od seriyası (15 seriya), Qızıl (8 antiterror) — FPS, TPS və lobbidə görünür (HO §2.9.4)
- [ ] B6 Real atış səsləri, uzaq/yaxın/şəhər/dağ əks-sədası (indi `gunshot221.js` prosedur səs; Unity-də yeni real səslər — Q20)

## C. Dəstə (squad)
- [x] C1 (7.12: brifinqdə DƏSTƏ 2/4/6/8/10, `bq_squadn`; 6/8/10 xəritəyə görə açılır — reklam SDK-sı gələnə qədər redaktor/dev build-də reklamsız, release-də "Reklam hazır deyil") Dəstə ölçüsü 2/4 pulsuz, 6/8/10 reklamla (həmin missiya üçün açılır, ✓ nişanı) — `bq_squadn` (HO §1.9.8–1.9.9)
- [x] C2 (8.12: `MissionRunner.Diff` + `More`, `MissionDirector.Context`: qrupların ilk çıxışı round(5·min(1.8, F)), müdafiə / hold / sonsuz dalğaları `__wv`, `__more` əlavə əsgərləri şablondan klonlanır; düşmən statları da missiyanın kontekstindən — variant, dəstə, yeni oyunçu yüngülləşdirməsi) Düşmən sayı dəstəyə görə böyüyür: `__sqF() = (1+0.3·N)/1.9`, dalğalar `n·F·1.15`
- [x] C3 (7.12: O / toxunma ƏMR: İZLƏ → QAL → HÜC, 75 m qaydası, 10 formasiya yeri; yeni: A* ilə evlərin ətrafından keçid) Əmrlər: izlə (İZLƏ), dayan/saxla (hold — 75 m-də ləğv olunmur), hücum; formasiya (10 yer)
- [x] C4 (7.12: yıxılır, sürünür, radio çağırır, 60 s → şəhid, F / QALDIR 3 s → aptek −1, can 50, +200; 8.12: `Hud.Squad` — minimapda yaşıl nöqtələr, yıxılan qırmızı ✚, onun üstündə ✚ + ad · metr · qalan saniyə) Yaralı dəstə üzvü: sürünür, radio çağırır, ✚ işarəsi + minimapda, 3 s "Qaldır" (aptek −1, can 50), 60 s → şəhid (HO §2.9.5)
- [ ] C5 Dəstə seçilmiş formanı geyinir (mağaza)
- [ ] C6 Konvoy mühafizəçiləri, girovlar, yaralılar — dost personajlar

## D. Düşmən AI
- [ ] D1 Hallar: idle, patrol, investigate (səs/görmə), attack, örtük; reaksiya/aşkar etmə/dəqiqlik/zərər çətinliyə görə (`yg`, `Ss()`)
- [ ] D2 Rollar: avtomatçı (AK), pulemyotçu (PKM), snayper (SVD), RPG atıcı (`at:1`), pəncərə atıcıları (garnizon: ev + mərtəbə)
- [ ] D3 Çətinlik: asan / normal / çətin + yeni oyunçu yüngülləşdirməsi (lv1/lv2, HO §2.9.1) + səviyyə yüngülləşdirməsi (1–5: ×0.9, 6+: ×0.85, HO §2.9.14) — co-op-da yox
- [ ] D4 Düşmən texnikası: tank, BTR, BMP, yük maşını, Grad, top (gun), ZU-23, Osa, S-300 radar/buraxıcı, ATGM mövqeyi, MANPADS, düşmən helikopteri (Mi-24), qırıcılar, hücum təyyarələri
- [ ] D5 Düşmən artilleriyası (`x.incoming` mərmiləri), minomyot
- [ ] D6 Düşmənlər köhnə instanced əsgər görünüşündə idi (2.2.0) — Unity-də real pulsuz model (Q19)

## E. Missiya sistemi
- [~] E1 (6.12: `minefield` ✅, `destroy` ✅; 7.12: `stealth` ✅, `rescue` ✅, `endless` ✅, `overwatch` ✅, `recon` durbin + işarələr ✅; qalır: `escort`, `artillery`, `grad`, `attack` və xüsusi növlər) Mərhələ növləri: `destroy`, `reach`, `escort`, `raise` (bayraq), `defend` (dalğalar), `stealth`, `overwatch`, `hold` (taymer), `rescue`, `recon`, `minefield`, `artillery`, `grad`, `attack`, `endless` + xüsusi: `xt:snipe/demine/cover/evac`, `bt:drop/board/load/intercept`, `dr:spot/fly/intercept`, `jt:intercept`, `zr:ied`, antiterror `hostage/cqb/hvt/hevac`
- [~] E2 (6.12: mərhələ taymeri, uğursuzluq ekranı + yenidən cəhd; 7.12: dəstə (overwatch); 8.12: konvoy (escort) — kolon zədələnib dayananda uğursuz; girov qalır) Taymerlər, uğursuzluq şərtləri (konvoy çatdı, girov öldü, dəstə itdi, Harop bitdi…)
- [~] E3 (6.12: ölüm ekranında pulsuz "Son nöqtədən davam et" + "Yenidən başla" — `Hud.Screens.cs`; reklamla dirilmə reklamla gələcək) Checkpoint-dən davam ("Son nöqtədən davam et", pulsuz), reklamla dirilmə (5/missiya), pulsuz dirilmə reklam yoxdursa (3/missiya)
- [~] E4 (6.12: qələbə ekranı — mətn, xal, öldürülən, başdan, vaxt, coin, XP: `Economy.VictoryScore / WinCoins / Xp`; qalır: brifinq, uğursuzluq, reklam düymələri) Brifinq ekranı ("Reklam — əlavə təchizat": +2 qumbara, +1 aptek, +1 RPG, +1 PUA), qələbə ekranı (xal, XP, coin, "Reklam — xalı ikiqat"), uğursuzluq ekranı
- [ ] E5 Qələbə kinematikası, "Son vuruş" kamerası (×0.2 zaman 2.1 s, orbit, "SON VURUŞ", kadr paylaşma — HO §2.9.4)
- [~] E6 (7.12: dalğalar halqadan, təchizat, rekord, yıxılanda qaçış bitir ✅; reklamla bir dəfə davam qalır) Sonsuz müdafiə rejimi (endless defence, revive limitsiz)
- [ ] E7 Radio mesajları + səs (90 səsli xətt `vo/<fnv1a32>.mp3`, qalanları mətn), yazı maşını effekti
- [~] E8 (6.12: hədəf almazı + məsafə, kompas, minimap, düşmən işarələri 170 m — `Hud.cs`; HVT etiketləri qalır) Hədəf göstəricisi, naviqasiya nöqtəsi, kompas, minimap, düşmən işarələri (170 m), HVT işarələri (ad + məsafə)
- [~] E9 (7.12: sursat qutuları — `Crate` + `CrateLayer`: [F] sığanı götürür, qalanı qutuda; tarix qeydləri [F] oxunur; raket/İqla/attachment silahları ilə gələcək) Mərhələ qutuları (crate), loot
- [ ] E10 Yan missiyalar kilidi: növbəti xəritə yalnız əvvəlkilərin əsas + yan missiyaları bitəndə açılır (`__blk`, HO §2.0.1)
- [ ] E11 Missiya vaxtı (`tod` = 16 `dc` presetindən biri), hava (yağış, duman), mərhələdə vaxt dəyişməsi (məs. 6→10)

## F. Kampaniya xəritələri (17) — plan 1:1 (Q11)
Hər xəritə: əsas missiya + 2–3 yan missiya, tarix/koordinat/işğal/azadlıq kartı, görməli yerlər (landmark) + faktlar.
- [ ] F1 Murovdağ (1) · F2 Böyük Mərcanlı (2) · F3 Talış (3) · F4 Suqovuşan (4) · F5 Cəbrayıl (5) · F6 Hadrut (6)
- [ ] F7 Xocavənd meşələri (7) · F8 Füzuli (8) · F9 Xudafərin (9) · F10 Zəngilan (10) · F11 Mincivan (11)
- [ ] F12 Ağbənd (12) · F13 Qubadlı (13) · F14 Şuşa (14) · F15 Azıx və Tuğ (15) · F16 Ağdam (16) · F17 Gədəbəy (17)
- [ ] F18 Kampaniya ekranı: iki səhifə (bölgələr siyahısı + əməliyyat səhifəsi), fəsillər I/II, icmal xəritəsi (`D3`), jurnal (landmark faktları)
- [ ] F19 Divar yazıları: "GƏNCƏ", "İSİ 052" (səliqəsiz), oyunçu adları (sprey, ağ/qara mürəkkəb, 2 m-ə qədər) — ad siyahısı `__NAMES` (HO §2.1.1–2.1.6)
- [ ] F20 Müharibə dağıntısı: güllə izləri, krater, his, deşik (evlərin ~55 %-i, HO §2.0.7), dağılmış evlər

## G. Xüsusi xəritələr
- [ ] G1 Xüsusi tapşırıqlar `xt` (4): Qartal yuvası (snayper, aşkar olunma göstəricisi, 3 HVT), Mina (detektor), Gözçü (durbin + artilleriya koordinatı), Xilas (yaralının təxliyəsi) — HO §2.1.9, 2.2.1
- [ ] G2 Antiterror `at` (8): səngərlər, atəş, yol, anbar, girov, bina (CQB), gecə, son — HO §2.9.0
- [ ] G3 Müharibədən sonra — sonsuz bölgələr: generator (10 real rayon, ~950 kənd adı, 66 kod adı), 1 bölgə = xəritə + 3 missiya, hər 5-ci ağır (×2), biomlar dağ/düzən/çay + gecə/duman/yağış, avtomatik açılış, texnika versiyası yalnız sahibdirsə — HO §2.8.0. Eyni nömrə = eyni bölgə (co-op üçün də)
- [ ] G4 Döyüş meydanı `br`: 1.4 km xəritə, 100 düşmən, daralan zona, helikopterdən drop (AWM/M249/lv3), ev loot qutuları, minimapda zona, dirilmə yox (reklamla 3 dəfə), solo + co-op — HO §2.7.0–2.7.1

## H. Texnika (hamısı pullu, 2500 coin)
- [ ] H1 Mi-35M helikopter (`hava`: 3 missiya — əsas, Dağ yolu, Sübh zərbəsi), raketlər, top, flare, təmir reklamı
- [ ] H2 T-72B tank (`mil`: Zirehli yarma, Təchizat kolonu, Səhər hücumu), BOPS/OFS, avtoyükləyici 7 s, PKT, tüstü, nişangah ×7
- [ ] H3 BTR-82A (`ter`: Çay keçidi, Təxliyə, Pusqu) — üzə bilir, desant (6 nəfər), 2A72 iki lent
- [ ] H4 PUA: Bayraktar TB2 (orbit, EO/IR, MAM-L) + Harop (`araz`: əsas, Harop, Gecə ovu), Osa təhlükəsi
- [ ] H5 Zirehli texnika `zr`: T-90S, BMP-3, Kobra 4×4, MRAP (fuqas/IED) — hər biri 1 missiya
- [ ] H6 Hava qüvvələri `jt`: Su-25, MiG-29, JF-17 — 3 missiya, raketlər, bombalar (CCIP, LS-6), hava-hava raketləri, flare
- [ ] H7 Hər texnikanın öz HUD-u, kamerası, zərər modeli, təmir/doldurma nöqtəsi, reklamla təmir (limitlə)
- [~] H8 (7.12: PUA zərbəsi ✅ B, ART ✅ N, seriya: 5 PUA kəşfiyyatı ✅ / 10 HAVA ✅ (K) / 15 ART ✅; reklam qalır) Piyada dəstək: PUA zərbəsi (PUA düyməsi + reklam), artilleriya (ART — dron görünüşündən koordinat, ≥30 m), hava zərbəsi (HAVA — 10 seriya), dron kəşfiyyatı (5 seriya)

## I. Meta / iqtisadiyyat
- [ ] I1 Coin: öldürmə 2 (çətin 3), qələbə 120/180/260, reklam +150 / 1 dəq, rütbə mükafatları, gündəlik
- [ ] I2 19 rütbə (Əsgər → Ordu generalı, 0 → 350 000 XP), çiyin nişanları (SVG), rütbə mükafatları (coin, optika, qumbara, can +15/25 %)
- [ ] I3 Mağaza: Silahlar, Upgrade-lər, Texnika, Formalar (QQ pulsuz / XTQ 500 / DSX 800 / XTQ qış 1200 / Komando 1500), Rənglər
- [~] I4 (7.12: seriya, qayıdış bonusu, 3 tapşırıq, günün missiyası, sandıq — menyuda GÜNDƏLİK paneli ✅; sandığı reklamla dərhal açmaq qalır) Gündəlik: 7 günlük seriya (100…1000), qayıdış bonusu +300, günün missiyası (+300), 3 gündəlik tapşırıq, yavaş açılan sandıq (3–4 saat, reklamla dərhal)
- [ ] I5 "Adın divarda" (7 günlük seriya → ad həftə ərzində divarda + başqalarının adları, söyüş filtri), hədiyyə kodları (`gifts/<CODE>`)
- [ ] I6 "Dostunu çağır": link, dost ilk qələbədən sonra çağırana +1500 (max 10), `refs/` RTDB
- [ ] I7 Seriya mükafatları: 5 → dron kəşfiyyatı, 10 → HAVA, 15 → +1 ART + Od seriyası skin
- [ ] I8 Reytinq (Google Play Games): missiyalar (ümumi + gündəlik), öldürmələr (ümumi + gündəlik), "ən uzaq əməliyyat"
- [ ] I9 Test build-i: sonsuz coin + bütün missiyalar açıq (`qaCoins`)

## J. Onlayn (Firebase RTDB)
- [ ] J1 Anonim hesab, nik, dost kodu, dostlar, dəvətlər
- [ ] J2 Otaq 2–4 nəfər (6 simvollu kod), avtomatik lobbi, host missiya seçir, READY/START, otaqdan çıx
- [ ] J3 3D lobbi: hər oyunçunun əsgəri öz forması + silahı + skini ilə, başında ad/rütbə/silah/READY
- [ ] J4 Saxlanan otaq (30 dəq), host bağlantısı kəsiləndə otaq qalır, yenidən qoşulma
- [ ] J5 Co-op sinxron: hər düşmənin sahibi (ən yaxın oyunçu), puppet-lər, zərər/öldürmə hadisələri, ümumi qələbə/uğursuzluq, lobbiyə qayıdış geri sayımı, komanda yoldaşlarının başında ad
- [ ] J6 Boş yerlərdə bot dəstə üzvləri
- [ ] J7 Bulud yaddaşı (cloud save, birləşdirmə: max/union)
- [ ] J8 Battleground co-op (eyni seed, kim çıxıb `brd/`)
- [ ] J9 Trafik qənaəti (Spark: 100 eyni anda bağlantı, 10 GB/ay) — yalnız onlayn ekranda qoşul
- [ ] J10 Protokol versiyası pv 4 — köhnə versiya ilə uyğunsuzluq mesajı (Q17)

## K. UI / idarəetmə / parametrlər
- [ ] K1 Əsas menyu: tablar Oyna / Əməliyyatlar / Onlayn / Mağaza / Reytinq + coin + idarəetmə + parametrlər; Oyna: Kampaniya, Gündəlik, Onlayn, Xüsusi tapşırıqlar, Antiterror, Döyüş meydanı, Dostunu çağır, rütbə kartı; Əməliyyatlar: heli, tank, BTR, PUA, zirehli, qırıcılar
- [~] K2 (6.12: menu, brief, pause, death, victory, fail ✅; loading, campaign, controls, settings, cine, map, journal, shop, online, ad, privacy qalır) Ekranlar: loading, menu, campaign, brief, controls, settings, pause, death, victory, cine, map, journal, shop, online, ad, privacy
- [ ] K3 Touch HUD: sol joystick, sağda baxış sürüşdürməsi, atəş, ADS, tullanma, oturma, uzanma, reload, qumbara, bıçaq, çanta, silah slotları, aptek (✚ slotların solunda), can + zireh, dəstək sütunu (İZLƏ/HAVA/ART/✚ — toxunma ilə, ART/HAVA təsdiq), minimap, kompas, radio, PUA düyməsi (reklam nişanı)
- [x] K4 (7.12: pauza → DÜYMƏLƏRİN YERİ: sürüşdür, HAZIR saxlayır (`bq.layout`), SIFIRLA; köhnə 2.9.9 "iki dəfə bas" qoruması qalır) "Düymələrin yeri" layout redaktoru (bütün düymələr, dəstək düymələri də)
- [~] K5 (6.12: `GameSettings` + `SettingsPanel` — kamera TPS/FPS, həssaslıq, nişan həssaslığı, Y-çevir, səs, keyfiyyət (Low/Medium/High/Ultra), FPS göstər; menyudan və pauzadan; giroskop, avtomatik atəş ✅ 7.12, dil az/en ✅ 8.12; işarələr, naviqasiya, reklam razılığı qalır) Parametrlər: keyfiyyət (Min/Aşağı/Orta/Yüksək + avtomatik), FPS limiti, FPS göstər, GPU, həssaslıq, ADS həssaslığı, giroskop + giroskop həssaslığı, invert, avtomatik atəş, işarələr, naviqasiya, kamera (FPS/TPS), səs, dil (az/en), reklam razılığı düyməsi
- [x] K6 (8.12: `LocRuntime.DeviceLang` — Türk/Rus/Unknown → az, qalan → en; Parametrlər → Dil) Dil: cihaz dili az/tr/ru → Azərbaycanca, qalan → İngiliscə; oyunda dəyişmək olar
- [ ] K7 Klaviatura/siçan (masaüstü test) — vacib deyil, amma redaktorda test üçün lazımdır
- [ ] K8 Adaptiv keyfiyyət: dinamik rezolyusiya, 30 FPS geri düşmə və bərpa (HO §2.0.2 D)

## L. Platforma (Android)
- [ ] L1 AdMob rewarded + Unity Ads mediation; reklam növləri: `revive`, `double`, `supply`, `drone`, `heli`, `tank`, `btr`, `uav`, `squad`, `coins`, `crate`, `brrev`; limitlər missiya başına
- [ ] L2 UMP razılığı (GDPR), şəbəkə qayıdanda yenidən cəhd, reklam yükləmə backoff (HO §2.9.12)
- [ ] L3 Firebase Analytics: bütün `bq_*` hadisələri eyni adlarla + user properties (rank, maps_done, days_in, sessions, missions, coins, weak, quality, lang, src, ad_views, ad_ltv_usd) — GA-da qeydə alınmış custom dimension-lar işləməyə davam etməlidir
- [ ] L4 Crashlytics
- [ ] L5 Push (FCM): topic `all`, `lang_az`/`lang_en`, icazə sorğusu ilk qələbədən sonra
- [ ] L6 Lokal bildirişlər: sandıq hazırdır, seriya, günün missiyası, qayıdış (gündə max 1)
- [ ] L7 Install Referrer (dəvət linki), paylaşma (mətn + şəkil)
- [ ] L8 Play Games Services (reytinqlər, giriş)
- [ ] L9 Immersive ekran, notch, landscape, aşağı yaddaş siqnalı (`bq_lowmem`)
- [ ] L10 Proqres köçürmə (köhnə WebView → Unity), Q5

## M. Mağaza səhifəsi və marketinq (oyunun hissəsi deyil, amma unudulmasın)
- [ ] M1 Yeni skrinşotlar və feature graphic (Unity qrafikası ilə)
- [ ] M2 TikTok video pipeline-ı Unity üçün (Unity Recorder) — köhnə video skriptləri yalnız WebView üçündür
