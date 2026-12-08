# İş planı — Böyük Qayıdış (Unity)

Qayda: işi **fazalarla, hər fazanı tasklarla** edirik (Q3). İşarələr: `[x]` bitib, `[~]` kod hazır / Unity-də yoxlanmayıb, `[-]` ləğv. Hər task: nə edilir → nəticə (fayl/build) → qəbul meyarı.
Task bitəndə: `[ ]` → `[x]`, tarix, commit; FUNKSIYALAR.md-də uyğun bəndi işarələ; HANDOFF.md-də "Cari vəziyyət"i yenilə.

**Başlama vaxtı:** Faiq 3 dekabr 2026-da "başla" dedi (Q24): fazalar dayanmadan gedir, hər fazanın sonunda qısa hesabat (Q26).

Rollar: **C** = Claude (hər şeyi edir), **F** = Faiq (asset yükləyir, telefonda test edir, hesab/konsol işləri, qərar verir).

Fazaların ardıcıllığı və asılılığı:
```
F0 → F1 (ixrac) → F2 (skelet + nüvə + CI) → F3 (qrafika hədəfi: Şuşa look-dev)  ← Faiqin "bəli"si olmadan F7-yə keçmirik
                         └→ F4 (oyunçu + silahlar) → F5 (AI + dəstə) → F6 (missiya sistemi)
                                                                        └→ F7 (17 kampaniya xəritəsi + xt + at)
                                                                        └→ F8 (texnika: 13 maşın, 6 xəritə)
                                                   F9 (meta) paralel F6-dan sonra
                                                   F10 (sonsuz bölgələr) F7-dən sonra
                                                   F11 (onlayn + battleground) F6, F9-dan sonra
                                                   F12 (platforma + köçürmə) F2-dən sonra hissə-hissə, sonu F13-dən əvvəl
                                                   F13 (QA + buraxılış)
                                                   F14 (yeni xəritələr: Xocalı, Laçın) — Faiqin qərarı ilə F13-dən əvvəl və ya sonra
```

---

## Faz 0 — Hazırlıq ✅ (3 dekabr 2026)
- [x] T0.1 Köhnə oyunun təhlili, Faiqin sualları cavablandırması (QERARLAR.md)
- [x] T0.2 Arxitektura layihəsi (ARXITEKTURA.md)
- [x] T0.3 Paritet siyahısı (FUNKSIYALAR.md), asset siyahısı (ASSETLER.md), köhnə oyun xəritəsi (KOHNE_OYUN.md)
- [x] T0.4 Bu plan + HANDOFF.md

## Faz 1 — Köhnə oyundan data ixracı (Unity tələb etmir) ✅ (3 dekabr 2026, T1.10 Q25-ə görə sonraya)
Məqsəd: köhnə oyunun bütün rəqəm və planlarını maşın oxuya bilən JSON-a çıxarmaq — 1:1 paritetin təməli.
Mühit: köhnə repo + `workspace/restore_bq.sh` + Playwright (köhnə HANDOFF "Fresh session setup").
- [x] T1.1 (3.12) İxrac alətinin skeleti `tools/export/` (Node + Playwright): köhnə test səhifəsini açır, xəritəni yükləyir, JSON yazır.
      Qəbul: `murovdag` üçün boş-olmayan JSON.
- [x] T1.2 (3.12) Xəritə ixracı: heightfield (addım, ölçü), su/çay, yollar, evlər (`__gwRec`: fasad, açılışlar, material, rəng),
      xüsusi binalar, landmark-lar (ad, fakt az/en, yer), proplar (instanced qatlar), bitki nöqtələri (növ), spawn-lar,
      örtüklər, uzaq dağ halqası parametrləri. 17 kampaniya + `hava mil ter araz xt zr jt at br`.
      Qəbul: hər xəritə üçün JSON + yuxarıdan görünüş PNG (yoxlama üçün), köhnə oyunun xəritəsi ilə üst-üstə düşür.
- [x] T1.3 (3.12) Missiya/mərhələ ixracı: hər xəritənin bütün missiyaları, mərhələ növləri və parametrləri, tod/hava, loadout,
      dəstə, radio mətnləri (az/en), brifinq mətnləri, uğursuzluq mətnləri. Qəbul: 105+ missiyanın hamısı, sayı köhnə
      `qa/sweep.js` ilə eyni.
- [x] T1.4 (3.12) Statistik cədvəllər: silahlar (`PWS`/`PWM` + `__ARMS` + upgrade), texnika (`__TKK`, heli, jet `__JTK`, dron),
      düşmənlər (`yg`, rollar, çətinlik çarpanları, `__nbD`, `__lvE`), mağaza qiymətləri, rütbələr (19 + mükafatlar),
      gündəlik (seriya, tapşırıqlar, sandıq), reklam limitləri (`IH`), coin qaydaları. Qəbul: JSON + qısa cədvəl Markdown-da.
- [x] T1.5 (3.12) Mətnlər: bütün UI sətirləri az/en (köhnə `workspace/i18n` + oyundan), radio xətləri + vo açarları, divar adları
      (`__NAMES`), sprey qliflər (`__GLY`) — Unity-də istifadə üçün.
- [x] T1.6 (3.12) Saxlama açarları: oyunun yazdığı bütün `localStorage` açarları və formatları (köçürmə üçün). Qəbul: siyahı +
      nümunə JSON (test hesabından).
- [x] T1.7 (3.12) Sonsuz bölgələr: generatorun PRNG-si və r1…r30 üçün gözlənilən ad/missiya nəticələri (C# portunu yoxlamaq üçün).
- [x] T1.8 (3.12) İstinad kamera nöqtələri: hər xəritədə 4–6 nöqtədən skrinşot (vizual müqayisə üçün) + nöqtələrin koordinatları.
- [x] T1.9 (3.12) Köhnə səslər/VO: `app/src/main/assets/vo/*.mp3` köçürülür (90 fayl + 256 xətt). Prosedur silah səslərinin wav dump-ı
      edilmədi: Q20-yə görə yeni real səslər gəlir; istinad lazım olsa T4.13-də `formulas`-dakı `gunshot221` mənbəyindən.
- [ ] T1.10 **(Q25: Unity hazır olmağa yaxın — Faz 12-də, T12.7 ilə birlikdə)** **Köçürmə export yeniləməsi** (köhnə WebView oyunu, 2.9.17, versionCode 97): JS → bridge → `filesDir/bq_migrate.json`.
      Q7-yə görə donmuş oyuna icazə verilən yeganə funksional dəyişiklik. Faiq Play-ə yükləyir (erkən — çox oyunçu alsın).
      Qəbul: test APK-da fayl yaranır, məzmunu T1.6 ilə uyğundur.

**Faz 1 nəticəsi:** `tools/export/` (Node + Playwright, `run_all.sh`), `data/export/` (formatlar: `data/export/README.md`,
icmal: `data/export/SUMMARY.md`): 34 xəritə (17 kampaniya + 9 xüsusi + r1–r8), 128 missiya + 34 gecə/snayper variantı,
762 ev, 1 808 düşmən spawn-u, 200 cədvəl, qayda funksiyalarının mənbəyi, 9 642 mətn cütü, save açarları, 62 analitika hadisəsi,
r1–r30 generator test vektorları, istinad kadrları + kamera nöqtələri, 90 VO. Dünya ixracı deterministikdir (iki qaçış bayt-bayt eyni).

## Faz 2 — Unity skeleti, CI, importerlər (3–4 dekabr 2026) — kod hazır; Unity-də yoxlama CI secret-ləri gələndə (Q30)
- [x] T2.1 (3.12) Minimum Android API yoxlaması: Unity 6.3, Firebase Unity SDK, Google Mobile Ads plugin, Play Games plugin.
      Nəticə: Unity 6.3 minimumu API 25 → Q27 (Android 7.1+, Unity 6.3 LTS).
- [~] T2.2 (4.12) Unity layihəsi (Karantinlə eyni versiya), URP, Android parametrləri (paket adı, IL2CPP, ARMv7+ARM64, Vulkan+GLES),
      `.gitignore`, Git LFS, assembly-lər (§5). Fayllar hazırdır (`ProjectSetup` ayarları CI-da yazır); Unity-də ilk açılış secret-lərdən sonra.
- [x] T2.3 (4.12) CI: GitHub Actions (Karantinin `ci/unity.trigger` modeli), secret-lər; test APK artifact. Upload key ilə imza (secret — Faz 13).
      `logic.yml`: Unity-siz `dotnet test` (BQ.Core/BQ.Kit + paritet testləri) — işləyir, 11/11. `unity.yml`: compile/tests/setup/build — secret-lər gələndə.
- [-] ~~T2.4 Ortaq nüvə paketi:~~ **Ləğv (Q28)** — ümumi sistemlər `BQ.Kit`-də. Karantinlə birlikdə `fps-core` repo + submodule; Karantindən çıxarılan ilk hissələr (giriş, kamera,
      keyfiyyət səviyyələri, save çərçivəsi, platforma interfeysləri).
- [~] T2.5 (4.12) Data importerləri: `data/export/*.json` → ScriptableObject-lər (silah, texnika, düşmən, mağaza, rütbə, missiya).
- [x] T2.6 (4.12) Xəritə importeri v1: heightfield → Terrain, yollar, evlərin yer tutanları (boz qutular), spawn/mərhələ nöqtələri.
      Qəbul: Şuşa redaktorda açılır, plan köhnə ilə üst-üstə düşür (T1.2 PNG ilə). Kod: `MapImporter` (terrain, açılışlı divarlar,
      mərtəbə/dam, qutular, ağaclar, missiya markerləri, `MapInfo`); divar alqoritmi 3028 divarda test olunub. Unity-də qəbul — secret-lərdən sonra.
- [x] T2.7 (4.12) Platforma qatının saxta (fake) implementasiyaları + Android implementasiyası üçün boş siniflər.
- [ ] T2.8 Perf baza: boş Şuşa + 20 əsgər + atış — **Faiqin zəif telefonunda** ölçmə (F test edir). Büdcə cədvəli (§17) yenilənir.

## Faz 3 — Qrafika hədəfi (look-dev): Şuşa, sonra Füzuli (düzən) və Murovdağ (dağ/meşə)
Q1: ən önəmli faza. Faiqin təsdiqi olmadan xəritələrin kütləvi istehsalına (Faz 7) keçilmir.
- [x] T3.1 (4.12) Asset siyahısının 1-ci dalğası Faiqə (ASSETLER.md §1): ev dəstləri, daş/suvaq teksturları, bitki, səma, Şuşa landmark istinadları.
      Poly Haven (CC0, 60 asset) CI ilə avtomatik (`tools/assets`, `assets.yml`, cache, git-də binar yox) + `PolyHavenSetup` (material, terrain qatı, səma);
      ağaclar: pulsuz paketlər Faiqə (B1/B2) — gözlənilir.
- [~] T3.2 Modulyar ev sistemi (v1 4.12: `HouseBuilder` — daş divarlar dünya UV ilə, çərçivəli pəncərə + şüşə, qapı çərçivəsi, taxta döşəmə, kirəmit dam; qalır: balkon, dam növləri, dağıntı variantları): ixracdakı ölçü/açılışlardan real ev yığmaq (daş, suvaq, kərpic, dam növləri, pəncərə/qapı, balkon),
      müharibə dağıntısı variantları.
- [~] T3.2b (5.12) Proplar — `PropBuilder` (`tools/export/props.js` → `props.json`, 34 xəritə): köhnə qurucunun evdən başqa hər
      parçası (səngər, bunker, gözətçi qülləsi, keçid məntəqəsi, maşın/BTR/tank qalıqları, alçaq divar, xarabalıq, landmark kütlələri,
      bayraq dirəyi…) dəqiq yerində/formasında, PBR materialla (Poly Haven, köhnə rəngə doğru tint); kisələr — köhnə yastıq forması +
      hessian; yeşik, beton blok, çəllək, kanistr, təkər — real modellər; toqquşma = köhnə qutular (görünməz, səth üzrə qruplu).
- [~] T3.3 (5.12) Torpaq — `tools/export/ground.js` köhnə rəng funksiyasını (palitra + xəritənin paint(): küçə, yol, cığır, krater,
      sahil) 1 m tor ilə çıxarır → 4 qat (ot · torpaq · yol · qaya); su müstəviləri (çay) — `props.json`; qayalar — Poly Haven
      modelləri köhnə ellipsoidlərdə. Qalır: uzaq dağlar, yol kənarı detalları, daha yaxşı su şeyderi.
- [~] T3.4 (5.12) Bitki örtüyü: lisenziyalı ağaclar (miqyas düzəldildi: GLB kökünün 0.01 miqyası itirdi → 100× böyük idi; hündürlüyə ən
      yaxın variant), ot — yaradılan ot kolu teksturu + çarpaz kvadratlar, terrain detail (GPU instancing), evlər/qutular/su kənarda.
      `trees.js` (5.12): köhnə render-in öz qərarı — enliyarpaq / iynəyarpaq (`coniferP`) / yanmış, çəkilən ölçü, yaw, əyilmə, rəng
      (`world.json`-un 5-ci dəyəri "keep"dir, iynəyarpaq deyil); yanmış ağac = yarpaqsız, kömürləşmiş qabıq; payız rəngləri.
      Qalır: kollar, külək, impostor.
- [~] T3.5 İşıq (4.12: kadr parlaqlığı köhnə ilə ölçülür — `[BQ-SHOT] luma`; gecə kalibrə olundu): 16 vaxt presetinin hamısı (səma, günəş, duman, ambient, gecə), bişmiş işıq sınağı (APV scenario və ya lightmap set),
      runtime xəritə üçün real vaxt variantı — vizual uyğunluq.
- [ ] T3.6 Post-processing və keyfiyyət səviyyələri (Low/Medium/High/Ultra) — hər biri üçün skrinşot və perf.
- [ ] T3.7 Şuşa landmark-ları (Gəncə qapısı, Yuxarı/Aşağı Gövhər Ağa, Saatlı məscidi, Vaqif türbəsi, Natəvan evi, Bülbül evi, Üzeyir
      evi, güllələnmiş heykəllər, Pənahəli xan sarayı, Mehmandarov mülkü, Xan qızı bulağı, Cıdır düzü…) — Blender, foto istinadla.
- [~] T3.8 Decal-lar: güllə izləri, krater, his, graffiti (GƏNCƏ, İSİ 052, sprey adlar — köhnə qliflərlə), yerləşdirmə qaydaları.
      (5.12) Qraffiti: `gfx.js` köhnə yerləşdirməni və canvas şəkillərini missiya üzrə çıxarır → `GraffitiBuilder`; güllə izləri — `ShotFx`.
      Uzaq tüstü sütunları + yanan qalıqlar/xarabalar (köhnə `Ee.plumes` / `Ee.emitters`, 34 xəritə səhifədən — `plumes.js`;
      köhnə canvas toxumaları `fx_tex.js`) → `PlumeFx` (köhnə tezlik/ölçü/rəng, 14 s qabaqcadan). Qalır: krater, his.
- [~] T3.9 Personaj sınağı: bizim əsgər + düşmən (real pulsuz model, Azərbaycan forması Blender-də), FPS əllər + AK-74M.
      (5.12) 6 personaj pozada (lineup kadrı); FPS: əsgərin yalnız qolları (əlcəkli) + AK-74M köhnə hip pozasında — `ViewmodelRig`.
- [ ] T3.10 **Faiqə təqdimat:** köhnə vs yeni yan-yana (T1.8 nöqtələri), 4 keyfiyyət səviyyəsi, gecə/gündüz, qısa video.
      Faiq "bəli" deyənə qədər T3.2–T3.9 təkrarlanır. Qəbul edilən görünüş = "Qrafika standartı" (yazılı + şəkillər `docs/look/`).

## Faz 4 — Oyunçu və silahlar
- [~] T4.1 Hərəkət: yerimə/qaçış/sprint/crouch/prone/sürünmə/tullanma/lean/yıxılma zərəri (köhnə rəqəmlər) — A1
      (5.12) `PlayerMotor` (Unity-siz, 16 ssenari paritet) + `BoxWorld` (köhnə toqquşma dünyası) + `PlayerController` (klaviatura/siçan/pult).
- [~] T4.2 FPS kamera + viewmodel; TPS kamera (çiyin, divar toqquşması, çiyin dəyişmə) — A2
      (5.12) `ViewmodelRig`: öz kamerası (fov 56, near 1 sm, divara girmir), köhnə işıqlar (dünyaya bağlı), köhnə poza + sway/bob/nəfəs/
      sprint/qobur/5 geri təpmə yayı, ADS arxa nişangahda. Əllər: silaha uyğun modelləşdirilmiş əlcək + qol (`tools/viewmodel/vm_hands.py`
      → `data/export/viewmodel/ak74m_hands.json`; sol əl tutacağı altdan qucaqlayır, baş barmaq yanda, sağ əl tapança tutacağında,
      şəhadət barmağı tətikdə; yerli proqram renderi ilə yoxlanılıb), köhnə reload (`ViewmodelReload`: silah əyilir, əl darağa,
      daraq düşür/taxılır, boşdan sonra zatvor).
      (5.12) **TPS əsas rejimdir, FPS ayarlardadır** (F5 / ekranda düymə, `PlayerPrefs bq.view.tps`): `TpsBody` — soldier_az +
      düşmən kontrolleri (Mixamo 8 istiqamətli blend tree-lər), AK sağ əldə, `GunHold` sol əli ön tutacaqda saxlayır (iki
      sümüklü IK), onurğa baxış bucağı ilə əyilir, reload eyni yolla; kamera köhnə `__tpCam` kimi (sağ çiyin 3 m arxa / .8 m yan / .1 m
      yuxarı, çöməlib 2.6 m; sağda divar → sol çiyin; divar/yer toqquşması; nişan alanda FPS nişangahına keçir; ölüm kamerası; B — çiyin), güllələr nişangahın baxdığı nöqtəyə yönəlir, gilizlər silahın pəncərəsindən, lülə alovu. FPS-də bədən yalnız
      kölgə salır. Düşmənlərə də `GunHold` (sol əl + nişan bucağı). Qalır: FPS üçün Sketchfab "AK-74M Animations" qolları.
      (6.12, Q33) FPS: LokitoBlu qolları forma kamuflyajında (saat gizli), köhnə kadra uyğun (FOV 68, `armsShift`); tapança IK ilə
      (`ViewmodelRig.PistolArms`). TPS nişanı çiyin üstündən qalır (Q34). Lab Şuşada da (divarlar, gecə).
- [~] T4.3 TPS animasiya: Mixamo klipləri (köhnə siyahı), lokomosiya blend tree, foot IK, aksiyalar, tüfəng çiyində, RPG/İqla, qobur — A3
      (6.12, Q33 — docs/Q33_OYUNCU_PLANI.md) `GunHold.aim` (lülə baxışa: kliplər 21° sola tuturdu), reload / qumbara / bıçaq (tüfəng sol
      əldə, prosedur bıçaq), Animator oyun saatında, yerində dönmə, tullanma, uzanma keçidləri, lean, ölüm zərbədən uzağa, foot IK,
      qobur = aşağı hazır, atəş təpməsi; səsboğuculu tapança (TPS + FPS), tapança çıxanda tüfəng kürəkdə. Qalır: RPG / İqla
      (modellər T4.12), sağ əlin barmaq tutuşu (tətik).
      (8.12) Ayaq sürüşməsi ölçüldü (PlayMode `FootSlipTests`, 120 fps, açıq istiqamət sınaqla seçilir): klipin öz sürəti bir az qısa idi —
      dayaqdakı ayaq geri itələnirdi; `TpsBody.StrideFix` (qaçış ×.93, çöməlib ×.88, sprint ×.86) → sürüşmə 5 / 8 / 4 / 18 / 15 %, işarəli hissə ±3 %.
- [~] T4.4 Silah sistemi: atış, ADS, səpələnmə, geri təpmə, reload, daraq/ehtiyat, `pool`, pump qırmaları, `ap` — B1–B3
      (5.12) `Gunner` (Unity-siz, 13 ssenari paritet, telefonda geri təpmə ×0.5), oyunçuda: atəş/ADS/reload/dəyiş/qobur, hitscan,
      zərbə effektləri (toz, qırıntı, qığılcım, iz), gilizlər; köhnə güllə dünyası (`ao`: qutular, qaya ellipsoidləri, ağac
      gövdələri, yer — 400 xətt paritet). Düşmənə zərər (hit-sferalar, baş ×3.2). Qalır: deşib keçmə, `pool`, pump, `ap`.
- [ ] T4.5 Attachment-lər və nişangahlar (red-dot, 2×, 3×, PSO, öz optikası, lazer, səsboğucu) — A8
- [~] T4.6 Qumbara, tüstü, bıçaq, RPG-7, İqla (hədəf kilidi) — A7, B1
      (5.12) Qumbara + tüstü: atış, uçuş (köhnə zE, 30 atış paritet), partlayış zərəri, effektlər. Qalır: bıçaq, RPG-7, İqla.
- [~] T4.7 Can, zireh səviyyələri, aptek, ölüm — A4
      (5.12) Dəbilqə/jilet (səviyyə, kəsmə payı, köhnəlmə) — `Armor`, testlər. (6.12) HUD-da can + zireh göstəricisi, zərbə vinyeti, "ŞƏHİD OLDUN",
      ölüm istiqamətli animasiya. Qalır: aptek animasiyası / səsi, ölüm ekranı (nəticə, yenidən başla düymələri).
- [ ] T4.8 Çanta/inventar/loot, "Yaxınlıqda", silah slotları — A5, A6
- [ ] T4.9 Durbin, mina detektoru, interaksiya [F], bayraq qaldırma — A10, A11
- [~] T4.10 Touch idarəetmə (ergonomik default), layout redaktoru, giroskop, avtomatik atəş, auto-aim — K3, K4, A9
      (5.12) v1: köhnə yerlərdə düymələr, üzən stik, sürüşdürüb baxmaq. Qalır: layout redaktoru, giroskop, avtomatik atəş, auto-aim.
- [ ] T4.11 Upgrade-lər və skin shader — B4, B5
- [ ] T4.12 Silah modelləri: 30+ silah (ASSETLER.md §2) — pulsuz modellər + Blender (Vaşaq, İstiqlal, UP-7.62, Zəfər)
- [~] T4.13 Silah səsləri: yeni real səslər + məsafə qatları + mühit əks-sədası — B6
      (5.12) Köhnə oyunun səs sintezi tam portu (`SoundSynth`: 77 səs, köhnə worker-lə 2 tezlikdə paritet) + köhnə oynatma qaydaları
      (`SoundBank`: məsafə/pan/boşluq/limit/səs gecikməsi, yaxın-orta-uzaq atış, tail, tinnitus) — oyunun bütün səsləri var.
      (5.12, Faiq: "səsləri kodla hazırlama, internetdən tap") Real CC0 yazılar: `tools/sounds` (packs.txt → fetch.sh → pick.txt
      kəsir) — Free Firearm Sound Library (əsl AK-47, Mosin, Walther, PPSh), 150 Combat SFX (partlayış, bıçaq), Kenney Impact
      (addım, zərbə, giliz), əsl daraq dəyişmə, yağış, külək. CI yükləyir (git-də deyil) → `Resources/Sounds`; `SoundBank` real
      yazını oynadır, sintez yalnız hələ yazısı olmayanlar üçün (UI tonları, radio, texnika — qalır).
- [ ] T4.14 Paritet testləri: zərər/rate/reload köhnə ilə eyni (EditMode)

## Faz 5 — AI və dəstə
- [~] T5.1 Persepsiya (görmə/səs/gecə), FSM, örtük nöqtələri, NavMesh — D1
      (5.12) Yeriş/qaçış: 8 istiqamətli blend tree (Walk/Run/Sprint/CrouchWalk), bədənə görə hərəkət istiqaməti — yan/geri addımlar sürüşmür.
      (5.12) `EnemyBrain` (Unity-siz, köhnə `Pl` sətir-sətir): görmə (FOV, məsafə, duruş, duman, çətinlik), eşitmə (atəş/partlayış/addım/
      zərbə), idle/patrul/araşdırma/qaçış/döyüş, örtük (köhnə 2268 nöqtə, `findCover` balı), hide/peek/return/overwatch/push/search/
      flank, atəş tokeni, seriyalar, daraq, M2 isabət; `Squad` (intel, rollar, morale); köhnə nav grid (`walk.u8` + A*), unstick.
      `EnemyDirector` + `Soldier`: xəritədə, pozalar, trasserlər, oyunçuya zərər. 8 test. Qalır: pəncərə garnizonu, yaralını çəkmə,
      düşmən qumbarası, gecə görmə, animasiya hit-sferaları.
- [~] T5.2 Rollar: avtomatçı, pulemyotçu, snayper, RPG, pəncərə garnizonu — D2
      (5.12) Avtomatçı/pulemyotçu/snayper (köhnə məsafə, seriya, snayper nişanı), pəncərə garnizonu (köhnə `combatWindow`). Qalır: RPG.
- [~] T5.3 Çətinlik və yüngülləşdirmələr (`yg`, `__nbD`, `__lvE`, `__sqF`, `__more`) — D3, C2 (paritet testi ilə)
- [~] T5.4 Dəstə: ölçü 2–10 (reklamla 6/8/10), formasiya, əmrlər, yaralı + Qaldır, forma — C1, C3–C5
      (7.12) Core `PlayerSquad` (köhnə `PSq` / `__bqxOrd` / `__rvDown`): 10 ad və formasiya yeri, əmrlər İZLƏ → QAL → HÜC (75 m qaydası),
      hədəf seçimi (80 m, döyüşən, görünən), seriyalar və isabət, düşmən güllələrini üzərinə çəkmə (absorb), partlayışlar, yıxılma / sürünmə / 60 s,
      Qaldır; yeni: nav grid A* + divar boyu sürüşmə. `SquadLayer` (müvəqqəti bədənlər), brifinqdə DƏSTƏ sətri. Qalır: real dost modelləri (asset),
      forma (C5). (8.12) ✚ işarəsi / minimap nöqtələri ✅, C2 ✅: düşmən sayı dəstəyə görə (`__sqF`, `__more`, `__wv`).
- [ ] T5.5 Dost personajlar: konvoy mühafizəsi, girovlar, yaralılar — C6
- [ ] T5.6 Düşmən artilleriyası/minomyotu — D5
- [ ] T5.7 AI LOD + animasiya LOD (100 düşmən üçün) — battleground hazırlığı
- [~] T5.8 Düşmən modelləri (real pulsuz model, rollara görə silah) — D6
      (5.12) Zirehli düşmən modeli missiya nöqtələrində, AK əlində, Mixamo pozaları (nişan/yerimə/qaçış/çömbəlmə/ölüm). Qalır: rollara görə silah/geyim.

## Faz 6 — Missiya sistemi və HUD
- [~] T6.1 `MissionRunner`, mərhələ ardıcıllığı, checkpoint, qələbə/uğursuzluq — E1–E3
      (5.12) Köhnə missiya dövrü Unity-siz (qruplar, 110 m yaxınlaşanda doğulma, ehtiyat/kömək, clear/raise/reach/defend dalğaları,
      checkpoint, qələbə; Şuşa testi) + `MissionDirector` (əsgərlər doğulana qədər söndürülü, ölümdən 3 s sonra checkpoint, [F]
      bayraq, müvəqqəti HUD). Qalır: qalan mərhələ növləri (T6.2), uğursuzluq, taymerlər.
- [~] T6.7 HUD (E8 qismən, K3 qismən) — 6.12: `Hud.cs` (uGUI, işləmə zamanı qurulur; köhnə `workspace/hud` "təmiz" yerləşməsi): minimap (baxış yuxarı,
      düşmən 170 m, hədəf kənarda), mərhələ bloku (xəritə · n/N, başlıq, tapşırıq · qalan düşmən · məsafə), kompas (ŞM/ŞQ/CN/QB · dərəcə),
      "Qərargah:" ipucu, banner / toast, öldürmə lenti, dünyada hədəf almazı + məsafə, nişangah (TPS-də həmişə, FPS-də nişana qədər),
      can + zireh, silah / daraq / ehtiyat / qumbara / aptek, silah slotları, zərbə / az can vinyeti, "ŞƏHİD OLDUN". Canvas **Screen Space Overlay**
      (qolların üstündə; overlay görünüş kamerasına bağlı canvas heç vaxt çəkilmirdi — touch düymələri də). Lab / tur kadrları üçün
      `PlayerController.UiForCapture()` canvas-ı əsas kameraya keçirir. Qalır: radio sətri, HVT etiketləri, dost işarələri (dəstə T5.4), mərhələ
      qutuları (E9), "İzlə / Art / ✚" dəstək sütunu, menyu düymələri, real şrift (Rajdhani-tipli), taymer, naviqasiya xətti, minimap kataloq
      qatı (relyef konturu).
      (6.12) Ölüm ekranı ("ŞƏHİD OLDUN" + pulsuz "SON NÖQTƏDƏN DAVAM ET" / "YENİDƏN BAŞLA": Enter / Space / toxunma) və qələbə ekranı (köhnə
      qələbə mətni, xal `VictoryScore`, öldürülən, başdan, vaxt, `WinCoins` + öldürmə coini, XP) — `Hud.Screens.cs`; coin / XP hələ profilə yazılmır (T9.x).
- [~] T6.2 (6.12: minefield ✅, destroy ✅; 7.12: stealth ✅, rescue ✅, endless ✅, güllə→texnika ✅; overwatch ✅; qalır: escort (data-da yoxdur), artillery) Ümumi mərhələ handler-ləri: destroy, reach, escort, raise, defend, stealth, overwatch, hold, rescue, recon, minefield, artillery — E1
      (6.12) **minefield**: `BQ.Core.Mission.MineField` (köhnə `buildMinefield` / `updateMines`; mulberry32 e·977+seed — mina yerləri köhnə koddan `node` ilə
      alınmış referansla eyni: Füzuli 44 mina + x oxlu zolaq 30; 3.2 m aralıq, çıxışdan 4 m; 2 m / çömbəlib 4.6 m-də görünür; üstünə basanda klik, .4 s sonra partlayış;
      [F] 2.5 s tutaraq zərərsizləşdirmə +50) + `MissionRunner` (çıxış radiusunda bitir; əvvəl qrupsuz mərhələ dərhal keçilirdi) + `MineLayer` (səhnədə: mina, lövhələr,
      partlayış, zərər, HUD halqası). Testlər 94/94.
      (6.12) **destroy** + taymer + uğursuzluq (E2): `VehicleTarget` / `Charge` (köhnə `plant` / `updateCharges`: [F] 2.5 s texnikanın uzunluğu/2 + 1.6 m-də, 5 s piltə, 5000 zərər;
      partlayış payı `vdmg·(1−d/R)`: Qrad / BTR 90, yumşaq 260, qalan 40) + `MissionRunner` (stage `timer` → 30 s ipucu, 0-da `MissionFailed`; `TargetsLeft`; `RetryStage`) +
      Füzuli "qrad" mərhələsi (800 HP Qrad ×2, 240 s) — `TargetLayer` (yer tutan Qrad gövdəsi + qurğu, şarj, qalıq) + HUD taymeri + uğursuzluq ekranı ("YENİDƏN CƏHD ET").
      Testlər 98/98. **Qalır:** real texnika modelləri (T8.8), `escort`, `overwatch`,
      `rescue`, `endless`, `stealth` handler-ləri.
- [~] T6.3 (7.12: sonsuz müdafiə ✅ — `UpdateEndless`; pacing/ehtiyat T6.1-də) Pacing, dalğalar, sonsuz müdafiə — E6
- [~] T6.4 (6.12: ölüm, qələbə, uğursuzluq, pauza ✅; brifinq ✅ xəritə brifinqi; reklam düymələri və "əlavə təchizat" qalır) Brifinq / qələbə / uğursuzluq / ölüm ekranları + reklam düymələri (supply, double, revive, pulsuz revive) — E3, E4
- [~] T6.5 (7.12: "SON VURUŞ" kamerası ✅ — `KillCam`: 1/5 sürət 2 s, ölən düşmənin ətrafında dairə, kadr `son_vurus.png`; paylaşma (native) Faz 12) Kinematika: qələbə, "Son vuruş" + şəkil paylaşma — E5
- [~] T6.6 (7.12: radio xətti — yazı effekti, statik səsi, köhnə növbə qaydası ✅; VO qalır) Radio + VO + yazı effekti — E7
- [ ] T6.7 HUD: kompas, minimap, naviqasiya, işarələr, HVT etiketləri, mərhələ qutuları — E8, E9
- [~] T6.8 Dəstək (PUA zərbəsi ✅ 7.12: `DroneStrike` — B; ART ✅ — N, ≥30 m, 7 s sonra 6 mərmi R9; seriya mükafatları ✅; HAVA ✅ — K, öz nişanı ilə 25–300 m, 3 s sonra 5 bomba; dron kəşfiyyat seriyası ✅): PUA zərbəsi, ART (dron görünüşündən koordinat), HAVA, dron kəşfiyyatı, seriyalar — H8, I7
- [~] T6.9 (6.12: ana menyu + xəritə brifinqi — `GameFlow`: 3 xəritə kartı köhnə sıra ilə, brifinq mətni / faktlar xəritənin öz verilənindən, "BAŞLA" səhnəni yükləyir; pauza menyusundan geri; qalır: 2 səhifəli kampaniya, icmal xəritəsi, jurnal, kilidlər, missiya variantları (gecə / snayper — səhnədə öz başlanğıc / tod / hava lazımdır)) Kampaniya ekranı (2 səhifə), icmal xəritəsi, jurnal, yan missiya kilidi — F18, E10
- [x] T6.10 (8.12: PlayMode `BotSweep.AllMissions_OneRun` — kataloqdakı hər xəritənin brifinqdə təklif olunan bütün missiyaları (sonsuzdan başqa) `MissionFlow.Play` ilə; uğursuz olan dayandırmır, sonda cədvəl; yerli 17/17, 23 dəq) Bot sürücüsü (köhnə `qa/sweep.js` portu) — hər missiyanı avtomatik keçir

## Faz 7 — Xəritələr (F3-də təsdiqlənmiş standartla)
Hər xəritə üçün eyni addımlar: import (plan) → ev/landmark yığımı → bitki/terrain → işıq (istifadə olunan presetlər) →
missiyalar (mərhələ data-sı) → bot keçidi → köhnə vs yeni skrinşotlar → Faiqə.
- [ ] T7.1 Şuşa (F3-dən davam) · T7.2 Murovdağ · T7.3 Böyük Mərcanlı · T7.4 Talış · T7.5 Suqovuşan · T7.6 Cəbrayıl
- [ ] T7.7 Hadrut · T7.8 Xocavənd meşələri · T7.9 Füzuli · T7.10 Xudafərin · T7.11 Zəngilan · T7.12 Mincivan
- [ ] T7.13 Ağbənd · T7.14 Qubadlı · T7.15 Azıx və Tuğ · T7.16 Ağdam · T7.17 Gədəbəy
- [ ] T7.18 Xüsusi tapşırıqlar `xt` (4 missiya + xüsusi handler-lər: snipe/demine/cover/evac) — G1
- [ ] T7.19 Antiterror `at` (8 missiya + hostage/cqb/hvt/hevac) — G2
- [ ] T7.20 Divar adları + graffiti + dağıntı bütün xəritələrdə (köhnə say və qaydalarla) — F19, F20

## Faz 8 — Texnika
- [ ] T8.1 Texnika çərçivəsi: girmə/çıxma, kamera, HUD, zərər modeli (istiqamət əmsalları), təmir/doldurma, reklamla təmir — H7
- [ ] T8.2 Mi-35M + `hava` xəritəsi (3 missiya) — H1
- [ ] T8.3 T-72B + `mil` (3) — H2
- [ ] T8.4 BTR-82A (üzmə, desant) + `ter` (3) — H3
- [ ] T8.5 TB2 + Harop + Osa/S-300 + `araz` (3) — H4
- [ ] T8.6 T-90S, BMP-3, Kobra 4×4, MRAP + `zr` (4) — H5
- [ ] T8.7 Su-25, MiG-29, JF-17 + `jt` (3) — H6
- [ ] T8.8 Düşmən texnikası modelləri (tank, BTR, BMP, yük maşını, Grad, top, ZU-23, Osa, S-300, Mi-24, qırıcılar) — D4
- [ ] T8.9 Texnika modelləri: pulsuz model + Blender (bayraqlar, nömrələr, Azərbaycan rəngləri; brend adı yox — HO §2.4.1)

## Faz 9 — Meta
- [~] T9.1 (6.12: `Profile` — coin / XP / rütbə / tamamlanan xəritələr PlayerPrefs-də; qələbə bankı bir dəfə yazır, keçilən rütbələrin coini ödənir, menyuda başlıq + "TAMAMLANDI"; qalır: köhnə saxlama formatı, çiyin nişanları, rütbə perkləri oyunda) Coin, XP, 19 rütbə + çiyin nişanları + mükafatlar — I1, I2 (qaydalar: `BQ.Core.Ranks`, `Upgrades`, `__rkMig` — paritet testli)
- [~] T9.2 Mağaza: silahlar, upgrade, texnika (missiya kilidi), formalar, rənglər — I3 (qaydalar: `BQ.Core.Economy` — coin, qələbə xalı, sonsuz əmsal, yeni mağaza; paritet testli)
- [~] T9.3 Gündəlik: seriya, qayıdış, günün missiyası, tapşırıqlar, sandıq — I4 (qaydalar: `BQ.Core.Daily` — 120 gün paritet testli; 7.12: `DailyProfile` + menyuda GÜNDƏLİK paneli ✅, qələbə ekranında günün missiyası bonusu; bildirişlər/bulud qalır)
- [~] T9.4 Adın divarda + hədiyyə kodları — I5 (qaydalar: `BQ.Core.Walls` — həftə açarı köhnə oyunla ortaq, ad filtri; paritet testli)
- [ ] T9.5 Dostunu çağır — I6
- [ ] T9.6 Reytinq sayğacları (Play Games-ə Faz 12-də bağlanır) — I8
- [ ] T9.7 Test build-i (sonsuz coin, hamısı açıq) — I9
- [~] T9.8 (6.12: əsas hissə — menyu və pauza; 7.12: avto-atəş ✅, giroskop (bağlı / nişanda / həmişə + həssaslıq) ✅; 8.12: dil az/en ✅ (köhnə oyunun az→en cədvəli + yeni sətirlər, `Loc` + `LocRuntime`), cihaz dili ✅; reklam razılığı qalır) Parametrlər ekranı (bütün seçimlər), dil, keyfiyyət — K5, K6

## Faz 10 — Müharibədən sonra (sonsuz bölgələr)
- [~] T10.1 Generator C# portu (PRNG eyni, T1.7 testləri keçir) — G3 (`BQ.Core.Inf`: adlar, rayon, plan, relyef hündürlüyü/su, əlamətdar yerlər, 3 missiya + 11 yan şablon, texnika versiyaları, faktlar — 30 bölgə × az/en paritet testli; qalır: spawn siyahıları — dünya qurulması ilə, T10.2)
- [ ] T10.2 Biomlar (dağ/düzən/çay), kəndlər/ferma/anbar/yüksəklik/snayper yuvası, real vaxt işıq + hava
- [~] T10.3 Missiya şablonları (3 əsas + 11 yan növ, hər 5-ci ağır), mükafat əmsalları (məlumat hissəsi və əmsallar hazırdır; oyun içi icrası Faz 5–7 missiya sistemi ilə)
- [ ] T10.4 Kampaniya ekranında fəsil II, kilidli bölgələr (+7), "ən uzaq əməliyyat"

## Faz 11 — Onlayn və Döyüş meydanı
- [ ] T11.1 Firebase Auth + RTDB transport (interfeys), mock transport (redaktor testləri üçün), mobil perf ölçüsü
- [ ] T11.2 Profil: nik, dost kodu, dostlar, dəvətlər; köhnə kimliyin bağlanması (ARXITEKTURA §12) — J1
- [ ] T11.3 Otaq + avtomatik lobbi + host missiya seçimi + READY/START + saxlanan otaq + yenidən qoşulma — J2, J4
- [ ] T11.4 3D lobbi (forma, silah, skin, etiketlər) — J3
- [ ] T11.5 Co-op sinxron pv 4 (sahiblik, puppet, hadisələr, lobbiyə qayıdış, ad etiketləri, botlar) — J5, J6, J10
- [ ] T11.6 Bulud yaddaşı — J7
- [ ] T11.7 Döyüş meydanı: 1.4 km xəritə, 100 düşmən, zona, helikopter drop, loot, minimap, reklamla dirilmə — G4
- [ ] T11.8 Battleground co-op — J8
- [ ] T11.9 RTDB qaydaları (yeni sahələr varsa) — Faiqin konsolunda dərc
- [ ] T11.10 İki telefonda real test (F)

## Faz 12 — Platforma və köçürmə
- [ ] T12.1 Reklam: AdMob rewarded + Unity Ads mediation, bütün növlər və limitlər, offline/backoff — L1, L2
- [ ] T12.2 UMP razılığı + Parametrlərdə "Reklam razılığı" — L2
- [~] T12.3 Firebase Analytics (bütün `bq_*` hadisələri + user properties), Crashlytics — L3, L4 (qaydalar: `BQ.Core.AnalyticsCore` — bq_ax, ilk addımlar, qayıdış pəncərələri, bucket-lər, FPS ölçən; SDK qoşulması qalır)
- [ ] T12.4 Push (FCM topic-lər) + lokal bildirişlər — L5, L6
- [ ] T12.5 Install Referrer + paylaşma (mətn, şəkil) — L7
- [ ] T12.6 Play Games: giriş + 5 reytinq — L8
- [~] T12.7 Proqres köçürmə: `bq_migrate.json` oxuyucu + LevelDB ehtiyat yolu + hadisə; test: köhnə APK → oyna → Unity APK üstündən quraşdır — L10
      Hazır: `BQ.Core.SaveStore` (köhnə açar→JSON quruluşu olduğu kimi) + `Migration.FromOld` (bq_shusha, __rkMig, coin bərpası) + kilid qaydaları
      (`ProgressRules`, 60 profil paritet testi). Qalır: Android oxuyucu (fayl/LevelDB), cihazda test.
- [ ] T12.8 Immersive, notch, aşağı yaddaş, şəbəkə izləmə — L9

## Faz 13 — QA və buraxılış
- [ ] T13.1 Bütün missiyalar bot ilə (CI), 0 xəta; texnika missiyaları skriptli keçid
- [ ] T13.2 Perf: zəif (2 GB) və güclü telefonda hər xəritə növü; büdcə daxilində
- [ ] T13.3 FUNKSIYALAR.md-də hər bənd `[x]` — çatışmayan qalmayıb
- [ ] T13.4 Mağaza materialları: yeni skrinşotlar, feature graphic, təsvir yenilənməsi (az/en) — M1
- [ ] T13.5 Release AAB: versionCode > köhnə sonuncu, upload key, `jarsigner -verify`; test APK (Google test ad unit)
- [ ] T13.6 Faiq yükləyir (Claude heç vaxt Publish/Upload basmır)
- [ ] T13.7 Buraxılışdan sonra: Crashlytics/ANR, GA (retention, `bq_screen`), köçürmə uğuru (`bq_migrate`)

## Faz 14 — Yeni məzmun (Faiqin qərarı ilə)
- [ ] T14.1 Xocalı xəritəsi (əsas + yan missiyalar, radio, faktlar yoxlanmış)
- [ ] T14.2 Laçın dəhlizi xəritəsi
- [ ] T14.3 TikTok video pipeline-ı (Unity Recorder) — M2

> 7.12 (yeniləmə): T6.2 — stealth, rescue, endless mərhələləri Core-da (`MissionRunner`) + host qatları (`StealthLayer`, `WoundedLayer`, endless `MissionDirector`-də); T6.8 — PUA zərbəsi (`DroneStrike`); T6.9 — yan missiyalar və variantlar (`GameFlow.MissionId`, `TodLook`); mərhələ başlanğıcında radio xətti (`radio` → `hint`-dən əvvəl). Core testləri 102/102; PlayMode: MissionFlow (Füzuli/Şuşa əsas + xətt/gecə/vaqif), DroneStrikeTests, EndlessTests, VariantTests. Qalır: escort, overwatch (dost dəstələr), ART/HAVA dəstəyi, gecə otunun parlaqlığı, real texnika modelləri (T8.8).

---
## Yerli iş planı (sıra ilə; model/servis tələb etməyən qalıqlar) — qurulub 7.12
Qayda: hər bənd → kod + Core/PlayMode testi (Unity MCP, yerli) → HANDOFF/PLAN/FUNKSIYALAR yenilənir → yalnız öz fayllarım commit+push. CI/APK yox.

| # | Bənd | Plan bəndi | Qəbul meyarı |
|---|------|-----------|--------------|
| 1 | ✅ HAVA zərbəsi öz rejimində (10 seriya; Su-25 keçidi, xətt üzrə bombalama) | T6.8 / H8 | PlayMode: xətt üzrə düşmən ölür, ≥25 m qaydası — keçdi |
| 2 | ✅ Gecə variantında otun/torpağın parlaqlığı (TodLook gecə post-effekti) | T3.5 | Gecə kadrı luma 0.200 / gündüz 0.363 (≤ 0.75 şərti) — keçdi |
| 3 | ✅ Çanta/inventar UI + "Yaxınlıqda" siyahısı (I / Tab / ÇANTA) | A5 / T4.8 | PlayMode: siyahı açılır, element götürülür — keçdi |
| 4 | ✅ Düymələrin yeri redaktoru (toxunma layout, saxlanır) | K4 / T4.10 | Test: yer dəyişir, yenidən açanda qalır — keçdi |
| 5 | ✅ Dəstə əmrləri: izlə / mövqe tut / hücum, dəstə ölçüsü 2–10 (dost bədənlər müvəqqəti) | T5.4 | PlayMode: QAL-da yerində qalırlar, HÜC nöqtəsinə gedirlər, döyüşdə atəş, Qaldır — keçdi |
| 6 | ✅ Dil seçimi az/en (UI mətnləri cədvəldən) | T9.8 | PlayMode: menyu və brifinq ingiliscəyə keçir, yenidən açanda qalır, az-a qayıdır — keçdi |
| 7 | ✅ Bot sürücüsü: bütün missiyalar bir testdə (T6.10) | T6.10 | Tək test 17 missiyanı keçir (3 xəritə × əsas + gecə + snayper + yan missiyalar) — 17/17, 23 dəq |
| 8 | ✅ Sprint ayaq sürüşməsi ölçüsü, gecə FPS qolları | T4.3 / T4.2 | 120 fps ölçü: sürüşmə qaçış 5 %, yan 8 %, geri 4 %, çöməlib 18 %, sprint 15 % (əvvəl 8/11/11/21/27); gecə qolu gündüzün 77 %-i (əvvəl 110 %) — `Temp/fps_night.png`, `Temp/sprint_side.png` |

Asset tələb edənlər (silah/texnika/dost modelləri) və servislər (reklam, Firebase, Play Games, co-op) bu plandan kənardadır — Faiqin qərarı / hazır model lazımdır.

## Yerli plan 2 (8.12, Faiq: "qalan nə varsa ardıcıllıqla et; asset lazımdırsa kublar qoy, asset gələndə əvəzlənsin")
Qayda: asset tələb edən hər şey müvəqqəti kub/primitiv bədənlə (bir yerdə qurulur ki, model gələndə tək dəyişiklik olsun); hər bənd → test → sənəd → commit.

| # | Bənd | Plan |
|---|------|------|
| 1 | [~] Qalan 14 kampaniya xəritəsini yerli idxal et (`MapImporter.Import`), kataloq, bot sürücüsü — 8.12: 14 xəritə idxal olundu (kataloq 17), partiya 1 (Mərcanlı, Talış, Ağdam) 9/13, 4 uğursuzluq sürücünün `reach`/`escort` bilməməsi idi — düzəldildi, qalan partiyalar gedir | F7, T6.10 |
| 2 | ✅ Baza silahlar: PKM, SVD (PSO), RPG-7, İqla — kub modellər, çanta / qutularla (8.12) | B1, T4.6 |
| 3 | Düşmən RPG atıcısı, düşmən artilleriyası / minomyot | D2, D5, T5.2, T5.6 |
| 4 | Nişangahlar və attachment-lər (red-dot, 2×, 3×, PSO, səsboğucu, lazer) | A8, T4.5 |
| 5 | Mağaza silahları (B2 + B3) kub modellərlə, `pool` / `ap` / qırma | B2, B3, T4.4 |
| 6 | Mağaza ekranı, upgrade-lər, silah rəngləri, formalar | I3, B4, B5, C5 |
| 7 | Kilidlər (yan missiyalar), kampaniya ekranı, əsas menyu tabları | E10, F18, K1 |
| 8 | Xüsusi tapşırıqlar (xt) və antiterror (at) | G1, G2 |
| 9 | Texnika: helikopter, tank, BTR, PUA, zirehli, təyyarə — kub bədənlər | H1–H7, F8 |
| 10 | Sonsuz bölgələr, döyüş meydanı | G3, G4 |
| — | Xidmətlər (reklam, Firebase, Play Games, onlayn, push) — Faiqin hesabları lazımdır | L, J |
