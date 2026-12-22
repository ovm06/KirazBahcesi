# Kiraz Bahçesi — Kurulum ve Çoklu Platform Derleme Rehberi (Android + Masaüstü)

Bu proje, **Unity 2D (2022.3 LTS veya üzeri)** ile tek kod tabanından hem **Android (APK / AAB)** hem **Masaüstü (Windows / macOS / Linux)** derlemesi alacak şekilde tasarlanmıştır. Tamamen çevrimdışıdır, reklam veya ağ çağrısı içermez.

---

## 1. Unity Editor'da İlk Kurulum (Tek Tık)

1. **Unity Hub** üzerinden `Add > Add project from disk` ile `KirazBahcesi/` klasörünü açın (**Unity 2022.3 LTS** veya **Unity 6** önerilir).
2. Proje açıldığında paket yöneticisi `com.unity.inputsystem`, `com.unity.textmeshpro`, `com.unity.2d.sprite` ve `com.unity.test-framework` paketlerini otomatik indirecektir.
3. **Input System Onayı:** Unity yeni Input System için yeniden başlatma sorarsa **Yes** seçin. (`Project Settings > Player > Other Settings > Active Input Handling = Input System Package (New)` veya `Both`).
4. **TextMeshPro Temel Kaynakları:** `Window > TextMeshPro > Import TMP Essential Resources` seçeneğini bir kez çalıştırın.
   - **Türkçe Karakterler (`ğ, ş, ı, İ, ö, ü, ç`):** `Window > TextMeshPro > Font Asset Creator` ile OpenDyslexic veya Nunito/Lexend TTF yazı tipini seçip **Character Set: Unicode Range (Hex)** alanına `0020-007E,00A0-00FF,011E-011F,0130-0131,015E-015F,2010-2027,2212,25CF,25CB,25A0-25A1,2588` ekleyerek `Assets/_Project/Fonts/` altına kaydedin.
5. **Tek Tıkla Tüm Sahneleri Kur:** Üst menüden:
   ```
   Kiraz Bahçesi > 1. Tüm Sahneleri ve Projeyi Kur
   ```
   Bu komut otomatik olarak:
   - 7 sahneyi (`Scene_MainMenu`, `Scene_RekenrekBranch`, `Scene_TenFrameCrate`, `Scene_SakuranboTree`, `Scene_GardenScale`, `Scene_GardenPath`, `Scene_ParentPanel`) `Assets/_Project/Scenes/` altında oluşturur,
   - `Build Settings` sahne sırasını ayarlar,
   - Tüm sprite'lara `PPU: 100`, `Bilinear`, `Compression: None`, `Full Rect`, pivot ve `9-Slice (24px)` standartlarını uygular.

---

## 2. EditMode Birim Testlerini Çalıştırma

1. `Window > General > Test Runner` penceresini açın.
2. **EditMode** sekmesine geçin.
3. **Run All** butonuna tıklayarak `AdaptiveEngineTests` ve `ProblemGeneratorTests` test paketlerinin tamamının yeşil geçtiğini doğrulayın.

---

## 3. Android Derleme (APK ve Google Play AAB)

### Ön Gereksinimler
- Unity Hub > Installs > Add Modules: **Android Build Support** (Android SDK & NDK Tools + OpenJDK dâhil).

### Player Settings (Android)
`File > Build Settings > Android > Switch Platform` ardından `Player Settings`:
- **Company Name:** Kendi stüdyo/okul adınız
- **Product Name:** `Kiraz Bahçesi`
- **Package Name:** `com.kirazbahcesi.matematik` (örnek)
- **Minimum API Level:** Android 7.0 (API 24) veya üzeri
- **Target API Level:** Automatic (highest installed) / API 34+
- **Scripting Backend:** `IL2CPP`
- **Target Architectures:** `ARM64` (Google Play için zorunlu) + isteğe bağlı `ARMv7`
- **Default Orientation:** `Auto Rotation` (yalnızca `Landscape Left` ve `Landscape Right` işaretli; tablet ve telefon için en rahat 2×5 kasa ve Rekenrek yerleşimi).
- **Internet Access:** `Require` yerine `Auto` (oyun internet kullanmaz).

### APK (Doğrudan Cihaza Kurulum)
1. `File > Build Settings > Android` ekranında **Build App Bundle (Google Play)** seçeneğini **kapalı** bırakın.
2. **Build** diyerek `KirazBahcesi.apk` dosyasını oluşturun.

### AAB (Google Play Store Dağıtımı)
1. `Player Settings > Publishing Settings` altında Keystore oluşturun/seçin.
2. `File > Build Settings > Android` ekranında **Build App Bundle (Google Play)** seçeneğini **işaretleyin**.
3. **Build** diyerek `KirazBahcesi.aab` dosyasını oluşturun.

---

## 4. Masaüstü Derleme (Windows / macOS / Linux)

1. `File > Build Settings` ekranında **Windows, Mac, Linux** platformunu seçip **Switch Platform** deyin.
2. **Target Platform** açılır menüsünden hedef işletim sistemini seçin:
   - **Windows (x86_64):** `KirazBahcesi.exe` + `_Data` klasörü üretir.
   - **macOS (Universal — Apple Silicon + Intel):** `KirazBahcesi.app` paketi üretir.
   - **Linux (x86_64):** `KirazBahcesi.x86_64` çalıştırılabilir dosyası üretir.
3. **Player Settings > Resolution and Presentation:**
   - `Fullscreen Mode`: `Fullscreen Window` (veya sınıf tahtaları için pencereye geçilebilir `Resizable Window: true`).
   - `Canvas Scaler` (`1920×1080`, `Match 0.5`) ve `SafeAreaFitter` tüm masaüstü ve akıllı tahta oranlarına otomatik uyum sağlar.
4. **Build** butonuna tıklayın.

---

## 5. Çevrimdışı Veri Konumu

En fazla 5 çocuk profili, ustalık istatistikleri ve ebeveyn ayarları cihaz içinde yerel JSON dosyası olarak saklanır (`Application.persistentDataPath/kiraz_bahcesi_profiles.json`):
- **Android:** `/storage/emulated/0/Android/data/<package>/files/kiraz_bahcesi_profiles.json`
- **Windows:** `%USERPROFILE%\AppData\LocalLow\<Company>\Kiraz Bahçesi\kiraz_bahcesi_profiles.json`
- **macOS:** `~/Library/Application Support/<Company>/Kiraz Bahçesi/kiraz_bahcesi_profiles.json`
- **Linux:** `~/.config/unity3d/<Company>/Kiraz Bahçesi/kiraz_bahcesi_profiles.json`
