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
### §1 — Faz 3 (qrafika hədəfi, Şuşa + Füzuli + Murovdağ) — siyahı hazırdır (4 dekabr 2026)

**A. Avtomatik — Poly Haven (CC0), Faiqin işi yoxdur.** `tools/assets/polyhaven.json` → CI (`assets.yml`, `unity.yml`) Poly Haven
API-dən yükləyir, Actions cache-də saxlayır (~615 MB); binarlar git-də deyil, yalnız `.meta` + manifest. Redaktorda: menyu
"Böyük Qayıdış/4". 4 dekabrda CI-da yoxlanıb: 60 asset, xəta yoxdur.
- Teksturlar (2k PBR, 34): daş divarlar (`large_sandstone_blocks_01` — köhnə oyunun daşı, qum daşı, qala kərpici, yonma blok),
  kərpic/suvaq (təmiz, zədəli, çatlamış beton), dəmir dam (sinklənmiş, paslı), yer (ot+qaya, cığır, meşə torpağı, palçıq, quru torpaq,
  çınqıl yol, asfalt, **yanmış torpaq**, qaya, mamırlı qaya, daş döşəmə — Şuşa küçələri)
- HDRI səmalar (8): şəfəq, açıq səhər, günorta (dağ), buludlu ×2, fırtına, qürub, gecə
- Modellər (29): qayalar və dağ yamacları, quru ağac gövdəsi, kötük, kollar, ot; hərbi/küçə proplar — beton bariyerlər, köhnə hərbi
  qutu, sursat qutusu, yaşıl kanistr, sement kisəsi, bareller, təkər, disk, elektrik dirəkləri, tor hasar, küçə lampası, elektrik qutusu
- **Canlı ağaclar Poly Haven-dən götürülmür**: onların ağacları film keyfiyyətidir (`pine_tree_01` 937 MB, `fir_tree_01` 487 MB) — telefonda işləməz.

**B. Faiq yükləyir (hesab tələb edir) — ağaclar** (Faiqin seçimi: "pulsuz paket axtar", 4 dekabr):
| # | Paket | Link | Lisenziya | Niyə |
|---|---|---|---|---|
| B1 | **Free Realistic Lowpoly Trees Pack** (CGTrader) — 7 ağac, 1 300–7 000 üz, PBR (BaseColor, Normal, Roughness, Opacity), FBX/OBJ/blend | https://www.cgtrader.com/3d-models/plant/leaf/tree-lowpoly-ac488f4b-35ed-40d3-a0e7-ff4c81f781c6 | CGTrader Royalty Free (kommersiya OK) | realist + mobil poliqon — əsas namizəd |
| B2 | **Free Tree pack** (CGTrader), realist | https://www.cgtrader.com/free-3d-models/plant/conifer/free-tree-pack-2a02c580-4e6a-4ff0-96d9-6af97d03fd50 | CGTrader Royalty Free | ehtiyat / əlavə növ |
| B3 | (opsional) **Terrain Sample Asset Pack** (Unity, pulsuz, 1.6 GB) — ot/kol detalları, terrain materialları | https://assetstore.unity.com/packages/3d/environments/landscapes/terrain-sample-asset-pack-145808 | Standard Unity Asset Store EULA | ot örtüyü |
- Yükləyəndə: ZIP-ləri çata at (və ya Google Drive linki). Mən import edirəm, LOD/billboard qururam, teksturları 1–2k-a salıram.
- Yoxlanıb, **uyğun deyil**: Megascans Trees (vələs, fıstıq — pulsuzdur, amma yalnız Unreal formatı), Realistic Forest Tree Pack ($20),
  "pulsuz yüklə" saytlarındakı ödənişli paketlər (kommersiya qadağandır — Q18).
- B1/B2 kifayət etməsə: ağacları özüm kodla qururam (Poly Haven yarpaq/qabıq teksturları ilə, ~1 500 poliqon + külək).

**C. Sonrakı dalğalar üçün** (Faz 4: əsgər, FPS əllər, AK-74M) — §2/§3-də; Faz 3 kadrları silahsız da çəkilə bilər.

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
| Səslər: Free Firearm Sound Library, 150 Combat SFX (untamedpixels), Kenney Impact Sounds, assault rifle reload (SpringySpringo), Rain loopable (Ylmir), Wind (IgnasD), Mild Wind (Bashar3A), Kenney Interface Sounds, Heartbeat sounds (bart), Helicopter SFX, Fire Crackling (AntumDeluge), Radio Noise 1 | tools/sounds/packs.txt (opengameart.org, github) | CC0 | göstərilən | T4.13 səslər (CI, git-də deyil) | 2026-12-05 |
| Poly Haven wave 1 (60 asset) | tools/assets/polyhaven.json | CC0 | Poly Haven | Faz 3 materialları, səmalar, qayalar, proplar | 2026-12-04 |
| FPS qolları: "AK-74M Animations (BLENDER)" — LokitoBlu | sketchfab.com/3d-models/effd52406532433eaac9454740572c57 (assets reposu `fps/ak74m`) | CC BY 4.0 | kreditdə ad | FPS görünüş modeli (13 animasiya) | 2026-12-05 |
| Səsboğuculu tapança: "Free CC0 Guns & Explosives Pack" — 3dmodelscc0 (Makarov) | 3dmodelscc0.itch.io/free-cc0-guns-explosives-pack (assets reposu `weapons/makarov_pb`) | CC0 | tələb yoxdur (kreditdə yazılıb) | tapança (TPS + FPS): daraq tutacaqda, səsboğucu əlavə, tutacaq emblemi silindi (`tools/weapons`) | 2026-12-06 |
| TPS hərəkət klipləri (Mixamo: reload, qumbara, bıçaq, sürünmə) | github.com/S-N-D-R/UnityMixamoLibrary (köhnə oyunun mənbəyi; CI `tools/mixamo/fetch_actions.sh`) | Mixamo şərtləri (oyunda pulsuz) | — | TPS hərəkətləri | 2026-12-05 |
