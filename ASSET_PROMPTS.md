# Kiraz Bahçesi — Sanat Yönergesi, Unity Import Standartları ve Görsel Üretim Prompt'ları

## Renk Paleti

| Kullanım | Renk Adı | Hex Kodu |
| --- | --- | --- |
| Gökyüzü / Arka Plan Zemin | Krem | `#FBF8F1` |
| Çimen / Bahçe Tepeleri | Bahçe Yeşili | `#6B9B6E` |
| Yaprak / 2. Grup Boncuk | Yaprak Zümrüt | `#0F766E` |
| Kiraz / 1. Grup Boncuk | Kiraz Kırmızısı | `#C83E4D` |
| Renk Körlüğü Modu (1. Grup) | Kobalt Mavi | `#1D4ED8` |
| Kasalar / Terazi / Paneller | Ahşap Meşe | `#A97852` |
| Ahşap Kasa İçi | Açık Meşe Krem | `#E9DEC9` |
| Çizgi / Kontur / Metin | Koyu Kontur | `#2F2A26` |

## Unity Import Standartları

- **Format:** Karakter ve objeler şeffaf PNG (`512×512` veya `1024×1024`), arka planlar `1920×1080` opak PNG.
- **Texture Type:** `Sprite (2D and UI)`
- **Pixels Per Unit (PPU):** `100`
- **Filter Mode:** `Bilinear`
- **Compression:** `None` (UI ve ikonlar)
- **Mesh Type:** `Full Rect`
- **Pivot Noktaları:**
  - Meyveler / Boncuklar: `Center (0.5, 0.5)`
  - Terazi kefesi ve kurbağa: `Bottom Center (0.5, 0.0)`
  - Ahşap UI panelleri: `9-Slice (24px)` (`border = (24, 24, 24, 24)`)
- **Animasyon Ayrımı:** Sakuranbo kiraz bölme animasyonu için çift kiraz ayrıca iki tek kiraz (`cherry_single.png`) ve iki ayrı yeşil sap (`cherry_stem_left.png`, `cherry_stem_right.png`) olarak ayrılmıştır.

*(Bu ayarların tamamı `Kiraz Bahçesi > 1. Tüm Sahneleri ve Projeyi Kur` menüsü çalıştırıldığında `KirazBahcesiSetupEditor.cs` tarafından otomatik uygulanır.)*

---

## Görsel Üretim Prompt'ları

### 1. Gündüz Bahçe Arka Planı (`bg_day.png`, 1920×1080)
```text
Soft flat-vector 2D children's storybook game background, calm sunlit cherry orchard garden, gentle rolling grassy hills in muted sage green (#6B9B6E), warm cream sky (#FBF8F1) with two soft wispy clouds, subtle distant cherry blossom tree silhouettes on left and right edges, wide open uncluttered center area for UI and math crates, matte gouache texture feel, low saturation, no harsh outlines, no characters, no text, no numbers, 16:9.
```

### 2. Akşam Kapanış Arka Planı (`bg_dusk.png`, 1920×1080)
```text
Same calm sunlit cherry orchard garden composition transformed into cozy soft dusk twilight, warm amber-peach horizon fading to gentle slate lavender sky, soft firefly dots near distant trees, peaceful bedtime wind-down mood, wide uncluttered center area, flat 2D storybook vector style, no characters, no text, 16:9.
```

### 3. Kirpi Maskot — 4 İfade (`mascot_hedgehog.png`, şeffaf 1024×1024)
```text
Friendly minimalist 2D game mascot character sheet: cute small hedgehog gardener wearing a tiny leaf cap, soft rounded shapes, warm brown-taupe (#7A5C48, #D9C3B0), dark soft outlines (#2F2A26), 4 clean poses with generous spacing on transparent background: happy waving, curious thinking, gently pointing left, calm proud smile holding a cherry. No sad/angry expressions, no text.
```

### 4. Çift Dallı Kiraz — Sakuranbo (`cherry_pair.png`, şeffaf 512×512)
```text
Isolated 2D sprite of a plump glossy double cherry with two curved green stems meeting at a tiny leaf, cherry red (#C83E4D), dark rounded outline (#2F2A26), flat storybook vector style, transparent background, crisp edges for splitting into two single cherries, no text.
```
*Ek animasyon parçaları:* `cherry_single.png` (512×512), `cherry_stem_left.png` (256×256), `cherry_stem_right.png` (256×256).

### 5. Tek Meyve Boncukları (`bead_red.png`, `bead_green.png`, `bead_blue.png`, şeffaf 512×512)
```text
Identical circular matte fruit-bead sprites (#C83E4D cherry red, #0F766E emerald green, and #1D4ED8 colorblind cobalt blue variant), subtle top highlight, dark rounded outline (#2F2A26), transparent background, no stems, no faces, no text.
```

### 6. 10'lu Ahşap Meyve Kasası (`ten_frame_crate.png`, şeffaf 1024×512)
```text
Front-facing 2D sprite of a minimalist rectangular wooden fruit crate divided cleanly into exactly 2 rows by 5 columns (10 equal square compartments), light oak (#A97852), soft interior (#E9DEC9), dark outline (#2F2A26), transparent background, empty, symmetrical grid, no text.
```

### 7. İki Kefeli Bahçe Terazisi (`balance_scale.png`, şeffaf 1024×768)
```text
Isolated 2D sprite of a rustic wooden garden balance scale, triangular timber base, horizontal pivot bar separated visually with two hanging rope pans, oak brown (#A97852), muted brass pivot ring, dark outline (#2F2A26), transparent background, empty balanced pans, no text.
```

### 8. Rekenrek Tahta Dalı (`rekenrek_frame.png`, şeffaf 1024×512)
```text
Minimalist horizontal wooden counting rack frame with two parallel smooth rods spanning left-to-right wooden posts, oak wood (#A97852), flat storybook vector style, transparent background, completely empty rods, no text.
```

### 9. Yaprak Örtüsü (`cover_cloth.png`, şeffaf 1024×512)
```text
Soft linen orchard cloth draped smoothly with two sage-green leaves at corners, warm cream-green (#DDE6DC), opaque center to hide objects underneath, dark outline (#2F2A26), transparent background, no text.
```

### 10. Bahçe Kurbağası & Taş (`frog_hop.png`, `stepping_stone.png`, şeffaf 512×512)
```text
Two isolated sprites: smiling small green garden frog in mid-hop profile facing right (#5A9A68), and smooth rounded stepping stone in light grey (#CFCAC2) with tiny moss detail, dark outline (#2F2A26), transparent background, no text.
```

### 11. UI İkon Seti (`ui_icons.png`, şeffaf 512×512)
```text
6 minimalist rounded flat-vector icons on transparent background: eye ("Tekrar Bak"), 2x5 grid ("10 Yaptım"), twin cherries ("İki Kat"), curved hop arrow ("Üzerine Saydım"), sparkle bulb ("Aklımdan Bildim"), brass padlock ("Ebeveyn Kilidi"). 4px rounded stroke in #2F2A26 with #0F766E and #C83E4D accents, no text.
```
