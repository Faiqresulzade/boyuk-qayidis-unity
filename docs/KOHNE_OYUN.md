# Köhnə oyun (WebView, 2.9.16) — harada nə var

Repo: `Faiqresulzade/boyuk-qayidis` (private, **keystore burada**). Sessiyaya əlavə et (`add_repo`), klonla:
`git clone --depth 1 https://github.com/Faiqresulzade/boyuk-qayidis /home/claude/boyuk-qayidis`.
Əsas sənəd: onun `HANDOFF.md`-i (173 KB, versiya tarixçəsi; "START HERE" bloku başda). Bu faylda "HO §x" = o fayldakı bölmə.

## Oyunun özü
| Nə | Harada |
|---|---|
| Release oyun (minified, ~9.5 MB) | `app/src/main/assets/game.html` (az), `game_en.html` (en) |
| Radio səsləri (90 mp3) | `app/src/main/assets/vo/<fnv1a32>.mp3`, xətlər `workspace/vo/lines.json` |
| Android qabığı | `app/src/main/java/com/faig/boyukqayidis/MainActivity.java` (bridge mesajları: `ad:`, `ev:`, `up:`, `lb:`, `notif:`, `share:`, `shareimg:`, `ref:`, `priv:`, `inst:`), `BqMessagingService.java`, `LocalNotif.java` |
| Gradle, asılılıqlar, versiya | `app/build.gradle` (versionCode 96 / 2.9.16), `res/values/games.xml` (Play Games id-ləri) |
| Köhnə prettified kod (daha köhnə build, quruluş üçün) | `workspace/h/pretty.js` |
| Build zənciri | `workspace/work/game212{az,en}.html` (baza) → `work/patch218.py` (+ `patch_online.py`, `patch_br.py`, `patch_xt.py`, `patch_rank.py`, `patch_veh.py`, `patch_jet.py`, `patch_inf.py`, `patch_ref.py`, `patch_at.py`, `patch_nb.py`, `patch_daily.py`, `patch_ks.py`) → `work/b213.sh` → `/root/bq/work/game213*.html` |
| Test səhifəsi qurmaq | `bash workspace/restore_bq.sh` → `bash workspace/work/b213.sh`; tester səhifə `game213testaz.html` (HO "Testing notes") |

## Oxunaqlı modullar (C#-a köçürərkən əsas istinad)
| Sistem | Fayllar | HO § |
|---|---|---|
| Silah modelləri (prosedur) + yeni silahlar | `workspace/guns/gunlib.js`, `guns/guns215.js`, `ks/arms.js` | 2.0 Phase 1b, 2.9.15 |
| TPS animasiya mühərriki, Mixamo | `workspace/maps/mtp218.js`, `maps/mtpa.js`, `mixamo/*.py`, `gfx/tpanim.json` | 2.1.3–2.1.7, 2.9.5 |
| Dəstə/düşmən bədənləri | `workspace/maps/msq.js` | 2.1.4, 2.2.0 |
| Divar yazıları, adlar, sprey | `maps/m208.js`, `m209.js`, `m210.js`, `mnames215/217/220.js` | 2.0.3–2.1.6 |
| Müharibə dağıntısı | `maps/mdmg212.js` | 2.0.7 |
| Ev teksturları | `maps/mtex211.js`, `gfx/phx211.json`, `phx212.json` | 2.0.6–2.0.7 |
| Ağdam + Gədəbəy | `maps/m206.js` | 2.0.1 |
| Reytinq | `maps/mlb213.js` | 2.0.8 |
| Atış səsi | `maps/gunshot221.js` | 2.1.8 |
| Helikopter | `workspace/heli/` | 2.0 Phase 2 |
| Tank (T-72B) | `workspace/tank/` | 2.0 Phase 3 |
| BTR + ümumi texnika | `workspace/veh/` | 2.0 Phase 4 |
| Dron (TB2, Harop, Osa) | `workspace/drone/` | 2.0 Phase 5 |
| Zirehli texnika + rütbələr | `workspace/veh2/`, `work/patch_rank.py` | 2.3.0 |
| Qırıcılar | `workspace/jet/` | 2.4.0 |
| Xüsusi tapşırıqlar | `workspace/xt/xt_map.js` | 2.1.9, 2.2.1 |
| Antiterror | `workspace/at/at_map.js` | 2.9.0 |
| Sonsuz bölgələr | `workspace/inf/inf_names.js`, `inf_gen.js`, `inf_mis.js`, `inf_ui.js` | 2.8.0 |
| Döyüş meydanı | `workspace/br/br_map.js`, `br_core.js` | 2.7.0–2.7.1 |
| Onlayn | `workspace/online/net.js`, `coop.js`, `ui.js`, `lobby3d.js`, `menu.js`, `cloud.js`, `rules.json`, `fb_config.js` | 2.5.x–2.6.0, ONLINE PLAN |
| Dəvət | `workspace/ref/ref.js` | 2.8.2 |
| Yeni oyunçu yüngülləşdirməsi | `workspace/nb/nb.js` | 2.9.1 |
| Gündəlik, adın divarda, hədiyyə kodları | `workspace/daily/daily.js`, `daily/walls.js` | 2.9.2–2.9.3 |
| Skinlər, seriyalar, son vuruş, dirilmə, layout, ergonomika, ART görünüşü, analitika, səviyyə yüngülləşdirməsi, radio səsi | `workspace/ks/skins.js`, `streak.js`, `revive.js`, `layout.js`, `ergo.js`, `artview.js`, `anx.js`, `easy.js`, `vo.js` | 2.9.4–2.9.16 |
| QA alətləri (bot keçidi, perf, HUD üst-üstə düşmə) | `workspace/qa/*.js` | 2.9.6 |
| Lokalizasiya (az → en) | `workspace/i18n/` | 1.9.2 |
| Video pipeline-ları | `workspace/vid*/` | Videos |

## Minified daxili adlar (oyunun içində axtaranda)
`x` = oyun vəziyyəti (`window.__S`), `Pl` düşmən sinfi, `iu()` əsgər rig-i, `Q2` missiya, `Cx` missiyanı başlat, `Tu` menyuya,
`fA` kadr funksiyası, `jn` renderer, `Z`/`ve` relyef hündürlüyü, `dc` 16 vaxt preseti, `PWS`/`PWM` silah cədvəlləri,
`__MK` silah modelləri, `yg` düşmən statları, `Ss()` çətinlik, `IH` reklam limitləri, `__gwRec` ev fasadları. (HO "Game internals cheat-sheet")

## Hesablar və xidmətlər (köhnə oyunla eyni qalır)
- Play Console: paket `com.faig.boyukqayidis`; Play Games: games_app_id `744700840179`, reytinqlər HO §2.1.0.
- Firebase layihəsi `boyuk-qayidis` (RTDB europe-west1, anonim auth, Analytics property `p564246195`, Crashlytics, FCM).
- AdMob (GDPR mesajı dərc olunub), Unity Ads mediation.
- Gizlilik siyasəti: https://faigrasulzada-png.github.io/boyuk-qayidis-privacy/
- Upload key: köhnə repoda `keystore/` (SHA-256 `C2:F6:1F:11:84:9F:B2:51:D2:17:1F:6E:49:44:54:EB:46:20:46:51:A6:DF:4A:38:91:08:06:DE:2A:E6:9A:D0`).
  **Parolları heç vaxt çata yazma.**
