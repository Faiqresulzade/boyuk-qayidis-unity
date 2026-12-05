# Yerli iş (Q33) — Claude Code sənin kompüterində

CI bir yoxlamaya ~45–60 dəq verir; burada eyni iş dəqiqələrlə gedir.

1. Bir dəfə: `git clone https://github.com/Faiqresulzade/boyuk-qayidis-unity` və yanına `boyuk-qayidis-assets`.
2. Unity Editor bağlı olsun (batch mode layihəni kilidləyir). `bash tools/local/setup.sh` — assetlər + Unity qurulumu
   (ilk dəfə uzun çəkir: paketlər və import; sonra Library hazırdır).
3. Hər dəyişiklikdən sonra: `bash tools/local/lab.sh` → `Shots/play_lab_fuzuli.mp4` (solda oyun kamerası, sağda əsgərin
   ətrafında fırlanan kamera). `ALL=1` ilə Şuşa turu da.
4. Claude Code: layihə qovluğunda `claude --chrome` (Chrome uzantısı ilə; endirilən fayllar birbaşa diskə düşür).
   İlk mesaj: "HANDOFF.md-ni oxu, Q33 prioritetdir, davam et".
5. Blender (varsa): `blender -b -P skript.py` ilə modeli/animasiyanı redaktə və önizləmə.
