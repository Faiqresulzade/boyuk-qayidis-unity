# Assetlər — siyahı, mənbələr, qaydalar

## Qaydalar (Q18–Q21)
1. **Yalnız pulsuz** və **kommersiya istifadəsinə icazəli** lisenziya (oyunda reklam var → kommersiya).
   - OK: CC0 (Poly Haven, ambientCG, Kenney), Unity Asset Store pulsuz paketlər (Standard Unity Asset Store EULA), Mixamo
     (Adobe hesabı ilə, oyunlarda pulsuz), Sketchfab **CC-BY** (müəllifi Credits-də yazmaq şərti ilə) və CC0, Freesound **CC0/CC-BY**.
   - YOX: CC-BY-NC (qeyri-kommersiya), "Editorial", lisenziyası yazılmayan, başqa oyundan çıxarılmış (ripped) modellər,
     brend loqoları (HO §2.4.1 — brend adları oyundan çıxarılıb).
2. Axın: Claude siyahını və axtarış linklərini verir → **Faiq yükləyib çata atır** (Claude onun hesablarına daxil olmur) →
   Claude layihəyə əlavə edir, lazım olsa **Blender**-də uyğunlaşdırır (poly sayı, LOD, tekstur ölçüsü, forma rəngi,
   Azərbaycan bayrağı/nişanları).
3. Hər asset bu fayldakı cədvələ yazılır: ad, mənbə linki, lisenziya, müəllif, harada istifadə olunur.
   CC-BY olanlar oyunun "Credits" ekranına düşür.
4. Büdcə: hər modelin LOD0/LOD1/LOD2 olmalıdır; tekstur 2048 (Ultra) → 512 (Low) Unity import-da.

## Mənbələr
| Mənbə | Nə üçün | Lisenziya |
|---|---|---|
| Unity Asset Store (Free) | ev dəstləri, mühit, silah, texnika, FX | Standard EULA |
| Mixamo | əsgər animasiyaları (+ bəzi personajlar) | Adobe — oyunlarda pulsuz |
| Poly Haven / ambientCG | PBR teksturlar, HDRI səma, proplar | CC0 |
| Sketchfab (filter: Downloadable + CC-BY/CC0) | silahlar, texnika, landmark istinadları | CC-BY / CC0 |
| Kenney | UI ikonları, sadə proplar | CC0 |
| Freesound (CC0 / CC-BY) | atış, partlayış, mühit səsləri | CC0 / CC-BY |
| Sonniss GDC paketləri | real səs effektləri | royalty-free (paketin lisenziyasını yoxla) |
| Wikimedia Commons | landmark-lar üçün **istinad şəkilləri** (modelləmək üçün, oyuna qoyulmur) | — |

## Dalğalar (Faza görə)
### §1 — Faz 3 (qrafika hədəfi, Şuşa + Füzuli + Murovdağ)
- [ ] Ev dəstləri: Qafqaz/Qarabağ tipli daş evlər (yonma daş, çay daşı), suvaqlı evlər, kərpic evlər, dəmir/kirəmit damlar,
      taxta balkon/eyvan, pəncərə/qapı variantları — modulyar
- [ ] Dağılmış ev hissələri, daş qalaqları, yanmış divar decal-ları
- [ ] PBR teksturlar: yonma qum daşı (köhnə: `large_sandstone_blocks_01`), köhnə daş divar, qırmızı kərpic, suvaq (təmiz/zədəli),
      sinklənmiş dəmir dam, asfalt, torpaq yol, ot, qaya, palçıq
- [ ] Səma: HDRI-lər (səhər, gün, buludlu, qürub, gecə) — 16 preset üçün baza
- [ ] Bitki: küknar/şam, palıd, vələs, qovaq, meyvə bağı, üzüm bağı, kollar, ot (külək animasiyası ilə)
- [ ] Qayalar, dağ siluetləri
- [ ] Hərbi proplar: qum torbaları, səngər, bunker, beton blok, tikanlı məftil, qutular, yanmış maşınlar, bayraq dirəyi
- [ ] Şuşa landmark-ları üçün istinad şəkilləri (Commons) → Blender-də model
- [ ] Bizim əsgər (real, pulsuz, humanoid rig) + düşmən əsgəri
- [ ] FPS əllər (əlcəkli) + AK-74M

### §2 — Faz 4 (silahlar)
AK-74M, səsboğuculu tapança, Zəfər (Blender), RPG-7 + PGO-7, İqla, PKM, SVD + PSO, M24, UP-7.62 (Blender), M762, Groza, UZI,
pump ov tüfəngi, Vaşaq (Blender), İstiqlal (Blender), M416, SCAR, AUG, Tavor, AKS-74U, UMP, Vector, M249, Negev, SKS, Kar98,
Galil snayper, AWM; bıçaq, F-1/RGD qumbara, tüstü qumbarası; optikalar (red-dot, 2×, 3×), lazer, səsboğucu; durbin, mina detektoru.
Brend loqoları modeldən silinir.

### §3 — Faz 4–5 (personajlar və animasiya)
- [ ] Formalar (Blender-də rəngləmə/tekstur): QQ (pulsuz), XTQ, DSX, XTQ qış, Komando — bizim əsgər + dəstə
- [ ] Düşmən variantları (avtomatçı, pulemyotçu, snayper, RPG), girovlar/yaralılar (silahsız)
- [ ] Mixamo animasiyaları (köhnə oyunun siyahısı: Rifle 8-Way Locomotion Pack + rifle/movement kitabxanası — köhnə HO §2.1.3)

### §4 — Faz 8 (texnika)
Bizim: Mi-35M, T-72B, T-90S, BTR-82A, BMP-3, 4×4 zirehli maşın, MRAP, Bayraktar TB2 (+ MAM-L), Harop (+ buraxıcı konteyner),
Su-25, MiG-29, JF-17, yük maşınları. Düşmən: tank, BTR, BMP, yük maşını, BM-21 Grad, top (D-30 tipli), ZU-23, Osa (9K33),
S-300 radar + buraxıcı, ATGM üçayaq, Mi-24, qırıcı/hücum təyyarələri. Hamısında Azərbaycan / düşmən nişanları Blender-də,
brend adı yox.

### §5 — Faz 7 (xəritələrin landmark-ları — Blender, istinad şəkli ilə)
Murovdağ zirvəsi və yolu; Talış kəndi, Urek məbədi; Suqovuşan su anbarı və SES; Xudafərin körpüləri (15 və 11 aşırımlı),
Qız qalası; Cəbrayıl; Hadrut; Azıx və Tağlar mağaraları, Tuğ bəy evləri və məktəbi; Füzuli — Hacı Ələkbər məscidi,
Mir Əli türbəsi, Qarğabazar karvansarayı; Məmmədbəyli türbəsi, İmam Hüseyn məscidi (Zəngilan); Göy qala, Laləzar körpüsü,
Dəmirçilər türbələri (Qubadlı); Rzaqulu bəy türbəsi, Çıraquz bulağı, su dəyirmanı, köhnə daş körpü (Xocavənd);
Mincivan və Ağbənd stansiyaları, Ağbənd sərhəd zastavası; Ağdam — Cümə məscidi, Çörək muzeyi xarabaları, Şahbulaq qalası,
İmarət kompleksi; Gədəbəy — Mis çayı körpüsü, Siemens mis zavodu xarabaları, dar ensiz dəmiryolu; Şuşa (§1).
(Tam siyahı və yerlər Faz 1 ixracından — `data/export/maps/*.json` → `landmarks`.)

### §6 — Səslər (Q20)
Hər silah üçün yaxın/orta/uzaq qatlar, mexanika (reload, bolt, daraq), səsboğuculu variant; partlayışlar (qumbara, RPG, mərmi,
bomba), mərmi fiti, güllə yanından keçmə, rikoşet, material zərbələri (torpaq, daş, metal, taxta, ət), texnika mühərrikləri
(tank, BTR, heli, jet, dron), mühit (külək, yağış, çay, quşlar, uzaq döyüş), UI səsləri. Radio VO köhnədən (`vo/*.mp3`).

## İzləmə cədvəli
| Asset | Mənbə (link) | Lisenziya | Müəllif | Harada | Tarix |
|---|---|---|---|---|---|
| — | — | — | — | — | — |
