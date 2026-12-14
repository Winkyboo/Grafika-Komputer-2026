# Final Project — Dark Fantasy Interactive Courtyard (Unity 3D URP)

Proyek Final Project (EAS) Mata Kuliah **EF234504 • Grafika Komputer** — sebuah lingkungan 3D interaktif bertema *Dark Fantasy Gothic Courtyard* yang dibangun menggunakan **Unity 6 (URP)** dengan dukungan pencahayaan dinamis & *Mixed Baked Lighting*, material PBR, *Custom Shader Graph*, VFX partikel, audio spasial, NPC interaktif, serta optimasi performa real-time.

---

## 1. Identitas & Pembagian Kontribusi Anggota

- **Mata Kuliah:** EF234504 — Grafika Komputer

| No | Nama Lengkap | NRP | Peran & Kontribusi Utama |
| :-: | :--- | :--- | :--- |
| 1 | **Willy Marcelius** | `5025241096` | Pemrograman sistem kontrol pemain (TPS/FPS), seluruh skrip interaksi (`IInteractable`, Brazier, Gate, Chest, Lore, Fire Keeper NPC), *Editor Builder* otomatis, *Custom Shader Graph* (`SG_AnimatedFlame`, `SG_ArcaneCrystalPulse`), sistem audio, dan optimasi performa |
| 2 | **Rennard Filbert Tanjaya** | `5025241122` | Pemodelan 3D aset utama di Blender (`DF_Altar`, `DF_Brazier`, `DF_Gate`, `DF_Wall_Ruined`, `DF_Pillar_Ruined`, `DF_Sword_Lore`, `DF_Chest_Old`), kurasi aset eksternal & PBR textures, penyusunan layout benteng, *Lighting* (Night/Dusk & *Mixed Lightmap Baking*), VFX partikel, dan *Post-Processing* |

---

## 2. Konsep dan Tema

**Halaman Abu (*The Ashen Courtyard*)** mengusung tema **Dark Fantasy Gothic Ruins** yang terinspirasi dari atmosfer *Dark Souls*. Pemain berperan sebagai seorang ksatria (*Dark Fantasy Knight*) yang tiba di depan gerbang sebuah benteng batu kuno di tengah hutan konifer berkabut.

Lingkungan disusun menjadi **4 zona eksplorasi** dalam benteng batu tertutup berukuran `48m × 48m` (dengan 1 pintu masuk/keluar utama melalui gerbang ganda selatan):
1. **Forest Approach & South Gatehouse:** Jalan masuk berbatu diapit menara gerbang, obor anglo, dan hutan konifer lebat di sekeliling luar benteng.
2. **West Reliquary Crypt:** Sayap barat dengan lengkungan gotik, 2 peti relik interaktif (`DF_Chest_WestCrypt_North/South`), dan **Prasasti Pedang Penjaga** (`DF_Sword_Lore`).
3. **East Arcane Chamber:** Sayap timur berisi lingkaran 6 pilar kuno, pecahan kristal arkanum berdenyut, partikel *arcane wisps*, peti relik, dan **Sumpah Ruang Arkanum**.
4. **North Grand 3-Tier Cathedral Sanctum:** Titik fokus utama berupa mimbar bertingkat tiga yang menempatkan **Altar Kristal** (`DF_Altar`), **NPC Fire Keeper** (`PF_Firekeeper`), **Kronik Penjaga Api**, serta peti kerajaan.

---

## 3. Petunjuk Kontrol

Proyek menggunakan **Unity Legacy Input Manager** (dengan `Active Input Handling: Both`) sehingga langsung dapat dimainkan tanpa konfigurasi tambahan.

| Tombol / Input | Fungsi |
| :--- | :--- |
| **`W` `A` `S` `D`** | Bergerak (*camera-relative movement*) |
| **`Shift`** | Berlari (*sprint*) |
| **`Space`** | Melompat (*responsive jump*) |
| **`Mouse`** | Mengarahkan kamera / orbit TPS & pandangan FPS |
| **`V`** | Ganti sudut pandang pemain antara **Third-Person (TPS)** dan **First-Person (FPS)** |
| **`E`** | Berinteraksi dengan objek (*Brazier, Double Gate, Relic Chest, Lore Sword, Fire Keeper NPC*) |
| **`G`** | Melakukan *gesture* (memicu reaksi animasi *twirl/bow* dari Fire Keeper jika berada di dekatnya) |
| **`L`** | Mengubah suasana pencahayaan secara *real-time* antara **Malam Bulan (Night)** ↔ **Senja Kelabu (Dusk)** |
| **`M`** | *Mute / Unmute* musik latar (BGM) |
| **`1` – `5`** | Berpindah sudut kamera: **`1`** Player (TPS/FPS), **`2`** *Gothic Fortress Wide*, **`3`** *Sanctum & Fire Keeper*, **`4`** *West Crypt*, **`5`** *East Arcane Chamber* |
| **`P`** | Toggle **Post-Processing ON / OFF** dari sudut kamera yang sama |
| **`F`** | Toggle **Depth of Field (Bokeh) ON / OFF** secara manual |
| **`ESC`** | Membebaskan kursor (*unlock cursor*); klik jendela Game View untuk mengunci kembali |

---

## 4. Versi Unity dan Cara Menjalankan Proyek

### Spesifikasi Lingkungan
- **Unity Editor:** `6000.6.10f1` (Unity 6)
- **Render Pipeline:** Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.6.0`, *Forward+* di `PC_Renderer.asset`)
- **UI & Input:** `com.unity.ugui` `2.6.0` (termasuk TextMeshPro), `com.unity.inputsystem` `1.20.1` (`activeInputHandler: 2` — *Both*)
- **Bahasa Pemrograman:** C# 9.0

### Cara Menjalankan Proyek
1. Clone atau ekstrak folder proyek ini.
2. Buka melalui **Unity Hub** menggunakan **Unity 6000.6.10f1**.
3. Pastikan proyek selesai mengimpor aset dan mengompilasi skrip tanpa error di Console.
4. Buka salah satu scene utama pada folder `Assets/Scenes/`:
   - `Assets/Scenes/Scene_Night.unity` — suasana malam bulan berkabut dengan dominasi cahaya hangat 16 anglo (*brazier*) dan kristal arkanum.
   - `Assets/Scenes/Scene_Dusk.unity` — suasana senja kelabu hangat dengan sudut matahari rendah dan kabut senja.
5. Tekan tombol **Play** pada Unity Editor untuk mulai menjelajahi scene.
6. *(Opsional — Rebuild Otomatis)* Jika ingin membangun ulang seluruh struktur scene, prefab, material, audio, dan karakter dari awal, pilih menu **`Tools → Build Dark Fantasy Scenes`** di toolbar Unity (terdefinisi di `Assets/Editor/DarkFantasySceneBuilder.cs`).

### Struktur Folder Proyek
```text
Assets/
├── Audio/              # BGM Night/Dusk, ambience angin, dan SFX langkah/api/gerbang/blessing
├── Editor/             # Otomasi builder (Scene, WorldLayout, Character, Audio)
├── ExternalAssets/     # Aset eksternal (AllSkyFree, DarkFantasyKnight, Firekeeper, Conifers BOTD, Rock_Moss_Set_01)
├── Materials/          # Material URP Lit PBR, Shader Graph materials, dan 9 material Firekeeper
├── Models/             # 7 model FBX buatan kelompok di Blender (DF_*.fbx)
├── Prefabs/            # 14 Prefab reusable + Animator Controller (AC_DarkFantasyKnight)
├── Scenes/             # Scene_Night.unity, Scene_Dusk.unity + folder baked lightmaps & ReflectionProbe
├── Scripts/            # 12 skrip runtime C# modular (Controller, Interactables, Camera, Audio, Shader Reactor)
├── Settings/           # PC_RPAsset, PC_Renderer (SSAO), DarkFantasyVolumeProfile
├── Shaders/            # 2 Custom URP Shader Graph (SG_AnimatedFlame, SG_ArcaneCrystalPulse)
└── Textures/           # 4 pasang tekstur PBR 2K (Base Color + OpenGL Normal Map)
```

---

## 5. Penjelasan Teknis: Lighting, Material, Shader, VFX, Audio & Interaksi

### A. Lighting, Baked/Mixed Lightmap & Post-Processing
- **Dua Suasana Pencahayaan + Transisi Runtime:**
  - **Night (`Scene_Night.unity`):** Skybox *Night Moon Burst*, `Directional Light` cahaya bulan biru dingin (`#9BB6E8`, *intensity* `0.7`, *soft shadows*), kabut eksponensial biru gelap (`density: 0.015`), serta 16 `Point Light` hangat pada anglo (*range* `14m`, *intensity* `6.0`) dan lampu aksen pada Altar Kristal & Fire Keeper.
  - **Dusk (`Scene_Dusk.unity`):** Skybox *Deep Dusk*, `Directional Light` senja hangat sudut rendah (`#FFB37A`, *intensity* `1.35`, *soft shadows*), serta kabut abu-abu hangat (`density: 0.014`).
  - **`LightingAtmosphereController.cs`:** Memungkinkan transisi mulus **Night ↔ Dusk** saat *runtime* lewat tombol **`L`** atau opsi *Blessing* pada dialog Fire Keeper.
- **Mixed Lighting & Baked Lightmaps:**
  - Kedua scene telah melalui proses **Generate Lighting** dengan mode **Mixed** (`Shadowmask`), menghasilkan masing-masing `LightingData.asset`, 6 pasang lightmap (`Lightmap-0..5_comp_light.exr`, `comp_dir.png`, `comp_shadowmask.png`), dan `ReflectionProbe-0.exr` untuk struktur statis (`Ground`, 62 `Wall`, 40 `Pillar`, 41 `Rock`, `DF_Altar`, dan `DF_Gate_Frame`).
- **Post-Processing (`Assets/Settings/DarkFantasyVolumeProfile.asset` & `PC_Renderer.asset`):**
  - **Tonemapping:** `ACES` (menjaga rentang dinamis area gelap & highlight HDR api/kristal).
  - **Color Adjustments:** `Contrast: 15`, `Saturation: -20` untuk nuansa kelam khas *dark fantasy*.
  - **Bloom:** `Threshold: 0.9`, `Intensity: 0.8`, `Scatter: 0.65` sehingga hanya elemen HDR (api anglo, kristal altar, bara partikel) yang berpendar.
  - **Depth of Field:** Mode `Bokeh` (`Focus Distance: 4.2`, `Focal Length: 50`, `Aperture: 3.2`, `Blade Count: 6`), otomatis aktif di kamera *close-up* (`[3]` & `[4]`) atau di-toggle via `[F]`.
  - **Screen Space Ambient Occlusion (SSAO):** Aktif pada `PC_Renderer.asset` (`Intensity: 0.4`, `DirectLightingStrength: 0.25`, `Radius: 0.3`) untuk mempertegas bayangan kontak pada celah batu, pilar, dan lantai.

### B. Material & Texturing PBR (URP Lit)
Seluruh permukaan utama menggunakan shader **`Universal Render Pipeline/Lit`** dengan peta tekstur 2K (*Base Map* + *OpenGL Normal Map*, keyword `_NORMALMAP` aktif) dan karakter permukaan yang kontras:

| Material | Tekstur PBR (`Assets/Textures/`) | Tiling | Metallic | Smoothness | Kegunaan |
| :--- | :--- | :---: | :---: | :---: | :--- |
| `Mat_Ground_Cobblestone` | `cobblestone_floor_001` (Diff + Nor) | `10×10` | `0.0` | `0.25` | Lantai halaman & jalan masuk |
| `Mat_Stone_Dark` | `rustic_stone_wall_02` (Diff + Nor) | `2×2` | `0.0` | `0.25` | Dinding benteng, pilar, altar, rangka gerbang |
| `Mat_Wood_Dark` | `dark_wood` (Diff + Nor) | `1.5×1.5` | `0.0` | `0.35` | Daun gerbang, peti relik, detail anglo |
| `Mat_Metal_Iron` | `rusty_metal` (Diff + Nor) | `1.5×1.5` | `0.9` | `0.70` | Besi anglo, penguat gerbang/peti, bilah pedang |
| `Mat_Rock_Moss` | `rock_moss_set_01` (Diff + Nor) | `1×1` | `0.0` | `0.22` | 41 batu berlumut (`PF_Rock_Moss_01..06`) |
| `FK_*.mat` (9 material) | Tekstur karakter Fire Keeper | `1×1` | Bervariasi | Bervariasi | Mahkota perak, jubah, kain, kulit, rambut NPC |

### C. Custom Shader Graph (URP)
Proyek memiliki **2 Custom Shader Graph** di `Assets/Shaders/` yang terhubung langsung dengan skrip interaksi menggunakan **`MaterialPropertyBlock`** (sehingga tidak memutus *GPU Instancing* maupun menduplikasi instance material):
1. **`SG_AnimatedFlame.shadergraph`** *(diterapkan pada 16 api brazier — `Mat_Emission_Flame`)*
   - Menganimasikan gerakan lidah api dengan *vertex displacement* berbasis `Time`, `Sine`, dan `Wave Strength`, dipadukan dengan `Simple Noise` bergulir untuk variasi warna inti–ujung api (*Tip Color*) dan emisi HDR.
   - Menggunakan mode **Opaque + Alpha Clip** (`m_SurfaceType: 0`, `m_AlphaClip: true`, `m_CastShadows: false`) dengan properti `_DissolveAmount` dan `_EmissionIntensity` yang dikendalikan halus oleh `BrazierInteractable.cs` saat api dinyalakan/dipadamkan.
2. **`SG_ArcaneCrystalPulse.shadergraph`** *(diterapkan pada Altar Kristal & East Arcane Shard — `Mat_Emission_Crystal` & `Mat_Emission_Crystal_Arcane`)*
   - Menggabungkan efek **Fresnel** (`_FresnelPower`), denyut emisi berbasis waktu (`_PulseSpeed`, `_PulseIntensity`), dan animasi melayang vertikal (*vertex position offset* via `_FloatAmplitude`).
   - Terhubung ke `CrystalShaderReactor.cs`: saat pemain mengubah atmosfer **Night ↔ Dusk**, kristal memicu lonjakan resonansi (*surge*) dan menggeser warna emisi HDR dari biru arkanum ke ungu-magenta senja secara mulus.

### D. VFX Partikel & Sistem Audio
- **7 Particle Systems (`Mat_Particle_Ember.mat`):**
  - `VFX_AmbientEmbers` — bara api melayang pelan di udara menyelimuti halaman benteng.
  - `VFX_EastArcaneWisps` — partikel cahaya arkanum di Ruang Arkanum Timur.
  - `VFX_FirekeeperBlessingBurst` — ledakan partikel emas saat Fire Keeper memberikan restu perubahan suasana.
  - `VFX_ChestSparkle` (×4) — kilauan emas yang memancar setiap kali salah satu dari 4 peti relik dibuka.
- **Sistem Audio (`SceneAudioManager.cs` + `DarkFantasyAudioBuilder.cs`):**
  - Crossfade otomatis BGM **Night** (`BGM_Night_FirelinkShrine.mp3`) ↔ **Dusk** (`BGM_Dusk_Premonition.mp3`) serta *ambience* angin & hembusan acak malam hari.
  - *Dialogue ducking* otomatis saat berbicara dengan Fire Keeper, ditambah SFX 3D spasial untuk suara api anglo, *toggle* brazier, derit gerbang ganda, langkah kaki batu, pendaratan lompatan, dan denting *blessing*.

### E. Sistem Interaksi Pengguna
Seluruh objek interaktif mengimplementasikan antarmuka modular **`IInteractable`** (`Interact()` dan `GetPromptText()`), dideteksi oleh `PlayerController` (gabungan *center raycast* + *proximity assist* untuk mode TPS):
1. **Player Controller (`PlayerController.cs`):** Gerak WASD *camera-relative*, lari (`Shift`), lompat (`Space`), orbit kamera TPS dengan *SphereCast anti-clipping* dinding, toggle TPS/FPS (`V`), serta dukungan *Animator* karakter ksatria.
2. **16 Anglo Api (`BrazierInteractable.cs`):** Menyalakan/memadamkan api dengan animasi *dissolve* Shader Graph, transisi intensitas `Point Light`, dan audio api 3D.
3. **Gerbang Ganda Benteng (`GateInteractable.cs`):** Membuka/menutup kedua daun pintu berputar mulus terhadap engsel vertikal (`DoorPivot_Left` & `DoorPivot_Right`) lengkap dengan collider terpisah pada kusen dan daun pintu agar pemain dapat melintas.
4. **4 Peti Relik (`ChestInteractable.cs`):** Membuka/menutup tutup peti berengsel disertai pancaran cahaya emas (`treasureLight`), VFX `VFX_ChestSparkle`, dan SFX.
5. **3 Prasasti Pedang Lore (`LoreInteractable.cs`):** Menampilkan dan menutup panel lore dengan judul & teks berbeda pada masing-masing sayap benteng (*West Crypt*, *East Arcane*, *North Sanctum*).
6. **Fire Keeper NPC (`FirekeeperNPC.cs` & `FirekeeperAnimator.cs`):** Dialog bergaya *Dark Souls* dengan pilihan cerita lore, reaksi animasi *twirl/giggle/shy/bow* (termasuk reaksi otomatis terhadap tombol gesture **`G`**), serta *Blessing* untuk mengubah suasana **Night ↔ Dusk**.
7. **Showcase Camera & Post-FX Controller (`ShowcaseCameraManager.cs`):** Perpindahan 5 kamera (`1–5`), perbandingan Post-Processing ON/OFF (`P`), dan kontrol Depth of Field (`F`).

---

## 6. Optimasi & Perbandingan Performa Sebelum–Sesudah

### Teknik Optimasi yang Diterapkan
1. **LOD (Level of Detail) + Cross-Fade**
   - Seluruh **148 pohon Conifer BOTD** di luar benteng menggunakan `LODGroup` dengan **`m_EnableLODCrossFade = 1`** pada `Assets/Settings/PC_RPAsset.asset`.
   - **Dampak:** Menurunkan jumlah segitiga (*Triangles/Vertices*) pohon di kejauhan secara drastis tanpa terlihat efek *pop-in* yang kasar.
2. **Texture Compression & Mipmaps**
   - Seluruh tekstur PBR 2K di `Assets/Textures/` aktif menggunakan **`enableMipMap: 1`**, **`textureCompression: 1`**, dan **`maxTextureSize: 2048`**.
   - **Dampak:** Menghemat penggunaan VRAM GPU secara signifikan serta mencegah *texture aliasing / shimmering* pada permukaan jauh seperti lantai *cobblestone* dan dinding batu.
3. **Kontrol Post-Processing (SSAO & DoF)**
   - **Bokeh Depth of Field** dimatikan saat eksplorasi normal (`active: 0`) dan hanya diaktifkan pada kamera *close-up showcase* (`[3]` & `[4]`) atau melalui toggle `[F]`, sedangkan keseluruhan **Post-FX** dapat diuji ON/OFF secara langsung lewat tombol `[P]`. **SSAO** disetel efisien (`Intensity: 0.4`, `Radius: 0.3`).
   - **Dampak:** Mengurangi beban *full-screen shader pass* di GPU saat pemain bergerak bebas dalam mode gameplay.
4. **Pengurangan Overdraw (Alpha-Clip Opaque pada Api)**
   - Custom Shader Graph **`SG_AnimatedFlame.shadergraph`** menggunakan mode **Opaque + Alpha Clip** (`m_SurfaceType: 0`, `m_AlphaClip: true`, `m_CastShadows: false`) alih-alih *Transparent*.
   - **Dampak:** Menghindari *transparent overdraw* dan biaya *depth sorting* pada **16 api brazier** yang tersebar di seluruh benteng, serta mencegah mesh api membuang *shadow pass* yang tidak diperlukan.
5. **Optimasi Pendukung (Batching, Instancing & Baked Lighting)**
   - Penggunaan **`MaterialPropertyBlock`** pada `BrazierInteractable` dan `CrystalShaderReactor` mencegah pembuatan *material instance* per objek.
   - Struktur statis (`Ground`, 62 `Wall`, 40 `Pillar`, 41 `Rock`, `DF_Altar`, `DF_Gate_Frame`) ditandai `Static` dan menggunakan *Mixed Lightmaps* + 14 Prefab reusable (`317 PrefabInstance`).

### Hasil Pengukuran Performa Runtime (Unity Game View Statistics)

Pengujian dilakukan pada **sudut kamera dan kondisi yang sama**: `Scene_Night.unity`, Kamera **`[2] Gothic Fortress` (`Cam_WideCourtyard`)**, resolusi **QHD (`2560×1440`)**, Graphics API **DirectX 12 (`Unity 6000.6.10f1`)**.

| Metrik (Unity Statistics) | Sebelum Optimasi *(LOD Bias tinggi + Bokeh DoF ON)* | Sesudah Optimasi *(LOD + Cross-Fade + DoF OFF di gameplay)* | Perubahan / Dampak |
| :--- | :---: | :---: | :--- |
| **Frame Rate (FPS)** | `57.6 FPS` | **`61.6 FPS`** | **`+4.0 FPS` (`+6.9%`)** — menembus target mulus `> 60 FPS` di QHD |
| **Global Frametime** | `17.4 ms` | **`16.2 ms`** | **`-1.2 ms` (`-6.9%`)** — masuk budget 60 FPS (`≤ 16.67 ms`) |
| **GPU Frametime** | `17.4 ms` | **`15.2 ms`** | **`-2.2 ms` (`-12.6%`)** — penurunan beban render GPU yang paling terasa |
| **Triangles** | `8.3M` | **`8.1M`** | **`-200K` segitiga** berkurang dari transisi LOD hutan konifer |
| **Vertices** | `7.6M` | `7.6M` | Stabil |
| **Draw Calls** | `1978` (`1972 instances`) | **`1975`** (`1974 instances`) | **`-3` draw calls** |
| **Set Pass Calls** | `158` | `159` | Stabil (`~158–159`) |
| **CPU Main vs Render Thread** | `86.0% vs 14.0%` | `84.7% vs 15.3%` | Beban Main Thread sedikit lebih seimbang |

### Ringkasan Perbandingan Teknis Sebelum vs. Sesudah Optimasi

| Aspek Optimasi | Kondisi Sebelum Optimasi | Kondisi Sesudah Optimasi (Konfigurasi Akhir) | Dampak Performa & Kualitas Visual |
| :--- | :--- | :--- | :--- |
| **Geometri Hutan (148 Pohon Conifer BOTD)** | Seluruh 148 pohon dirender penuh pada detail tertinggi (*LOD0*) tanpa transisi halus | `LODGroup` aktif + `m_EnableLODCrossFade = 1` di `PC_RPAsset.asset` | Menurunkan beban *Triangles/Vertices* secara drastis untuk pohon di kejauhan sambil menghindari *pop-in* kasar |
| **Memori Tekstur PBR (8 Tekstur 2K di `Assets/Textures/`)** | Tekstur 2K RGBA32 *uncompressed* (~16 MB/tekstur ≈ **~128 MB VRAM**) tanpa mipmap | `textureCompression: 1` (DXT1/BC5) + `enableMipMap: 1` + `maxTextureSize: 2048` (**~32 MB VRAM**) | Menghemat **~75% VRAM** tekstur PBR serta menghilangkan *shimmering / texture aliasing* di permukaan jauh |
| **Overdraw & Shadow Pass (16 Api Brazier)** | Shader api *Transparent* dengan *depth sorting*, *transparent overdraw*, dan *shadow caster pass* | `SG_AnimatedFlame` mode **Opaque + Alpha Clip** (`m_SurfaceType: 0`, `m_AlphaClip: true`, `m_CastShadows: false`) + `MaterialPropertyBlock` | Menghilangkan *transparent overdraw*, biaya *sorting*, 16 *shadow caster pass* yang tidak diperlukan, dan duplikasi material instance |
| **Beban Post-Processing GPU (SSAO & DoF)** | *Bokeh Depth of Field* aktif terus-menerus selama eksplorasi gameplay | DoF `active: 0` saat gameplay normal, aktif selektif hanya pada kamera *close-up* (`[3]` & `[4]`) / `[F]`; SSAO moderat (`Intensity: 0.4`, `Radius: 0.3`); uji ON/OFF via `[P]` | Mengurangi beban *full-screen shader pass* di GPU saat eksplorasi normal tanpa mengorbankan kualitas shot sinematik |
| **Pencahayaan Struktur Statis** | Seluruh lampu & shadow dihitung *real-time* di setiap frame | *Mixed Lighting* + 6 pasang *Baked Lightmap* (`Shadowmask`) & `ReflectionProbe` pada `Ground`, 62 `Wall`, 40 `Pillar`, 41 `Rock`, `DF_Altar` | Mengurangi biaya kalkulasi pencahayaan tidak langsung (*indirect GI*) di *runtime* sambil mempertahankan interaksi *real-time* |

---

## 7. Sumber dan Lisensi Aset

### A. Aset Buatan Kelompok (Original)
| Aset | Lokasi | Keterangan & Lisensi |
| :--- | :--- | :--- |
| 7 Model 3D Arsitektur & Properti (`DF_Altar`, `DF_Brazier`, `DF_Chest_Old`, `DF_Gate`, `DF_Pillar_Ruined`, `DF_Sword_Lore`, `DF_Wall_Ruined`) | `Assets/Models/` | Dibuat sendiri oleh kelompok menggunakan **Blender** |
| 2 Custom URP Shader Graph (`SG_AnimatedFlame`, `SG_ArcaneCrystalPulse`) | `Assets/Shaders/` | Dibuat sendiri oleh kelompok di Unity Shader Graph |
| 12 Skrip Runtime C# & 4 Skrip Editor Builder | `Assets/Scripts/`, `Assets/Editor/` | Ditulis oleh kelompok untuk Final Project Grafika Komputer |

### B. Aset Eksternal & Lisensi

#### 1. Model 3D Karakter, Environment & Skybox
| Nama Aset | Kreator & Sumber | Lokasi di Proyek | Lisensi / Ketentuan Penggunaan |
| :--- | :--- | :--- | :--- |
| **Dark Fantasy Knight – Free Rigged Character** *(Player)* | Darkplates / Bento Pack — [itch.io](https://darkplates.itch.io/dark-fantasy-knight-free) | `Assets/ExternalAssets/DarkFantasyKnight/` | **Bento Pack Direct-Channel License (Free)** (lihat `LICENSE.txt` di folder aset) |
| **Fire Keeper (Dark Souls III Rigged)** *(NPC)* | Tokami-Fuko / HOLYSPELL *(karakter © FromSoftware / Bandai Namco)* — [DeviantArt](https://www.deviantart.com/tokami-fuko/art/Firekeeper-645267427) · [Direct File (MEGA)](https://mega.nz/file/j4ZklY7R#m0B9pFLiQqKxtqAoVANdapOvN3eWqScXMW0_MpkPe34) | `Assets/ExternalAssets/Firekeeper/` | **Non-Commercial Fanart / Educational Use Only** |
| **Conifers [BOTD]** *(148 Pohon Konifer Hutan + CTI URP)* | forst — [Unity Asset Store](https://assetstore.unity.com/packages/3d/vegetation/trees/conifers-botd-142076) | `Assets/ExternalAssets/Forst/Conifers [BOTD]/` | **Standard Unity Asset Store EULA (Free)** |
| **Rock Moss Set 01** *(6 Varian Batu Berlumut + PBR Maps)* | Poly Haven — [polyhaven.com/a/rock_moss_set_01](https://polyhaven.com/a/rock_moss_set_01) | `Assets/ExternalAssets/Rock_Moss_Set_01/` | **CC0 1.0 (Public Domain)** |
| **AllSky Free – 10 Sky / Skybox Set** *(Skybox Night & Dusk)* | rpgwhitelock — [Unity Asset Store](https://assetstore.unity.com/packages/2d/textures-materials/sky/allsky-free-10-sky-skybox-set-146014) | `Assets/ExternalAssets/AllSkyFree/` | **Standard Unity Asset Store EULA (Free)** |

#### 2. Tekstur PBR 2K (`Assets/Textures/`) — Poly Haven (**CC0 1.0 Public Domain**)
| Material | Tekstur | Sumber | Lisensi |
| :--- | :--- | :--- | :--- |
| `Mat_Ground_Cobblestone` | **Cobblestone Floor 001** (`diff` + `nor_gl` 2K) | [polyhaven.com/a/cobblestone_floor_001](https://polyhaven.com/a/cobblestone_floor_001) | **CC0 1.0** |
| `Mat_Stone_Dark` | **Rustic Stone Wall 02** (`diff` + `nor_gl` 2K) | [polyhaven.com/a/rustic_stone_wall_02](https://polyhaven.com/a/rustic_stone_wall_02) | **CC0 1.0** |
| `Mat_Wood_Dark` | **Dark Wood** (`diff` + `nor_gl` 2K) | [polyhaven.com/a/dark_wood](https://polyhaven.com/a/dark_wood) | **CC0 1.0** |
| `Mat_Metal_Iron` | **Rusty Metal** (`diff` + `nor_gl` 2K) | [polyhaven.com/a/rusty_metal](https://polyhaven.com/a/rusty_metal) | **CC0 1.0** |

#### 3. Audio Eksternal & SFX (`Assets/Audio/`)
| Nama Audio | Komposer / Sumber | Lokasi di Proyek | Lisensi / Penggunaan |
| :--- | :--- | :--- | :--- |
| **Dark Souls III Original Game Soundtrack** (*04 Firelink Shrine* & *01 Premonition*) | Yuka Kitamura *(© FromSoftware / Bandai Namco)* — [Internet Archive](https://archive.org/details/yuka-kitamura-motoi-sakuraba-nobuyoshi-suzuki-tsukasa-saitoh-dark-souls-3-original-game-soundtrack) | `Assets/Audio/Music/` | **Non-Commercial Educational Use** |
| **Ambience & SFX** (`Fallback_*.wav`) | Audio prosedural / fallback proyek (`DarkFantasyAudioBuilder`) | `Assets/Audio/Ambience/`, `Assets/Audio/SFX/` | Sintetis internal untuk kebutuhan proyek akademik |

## 8. Unduhan Build Aplikasi
Unduh build executable (Windows 64-bit) melalui GitHub Releases:
- [Dark Fantasy Courtyard v1.0 (Windows Build)](https://github.com/Winkyboo/Grafika-Komputer-2026/releases/tag/v1.0)

**Cara menjalankan:** Unduh file `.zip` pada bagian **Assets**, ekstrak seluruh isinya ke satu folder, lalu jalankan file `.exe` (jangan pisahkan `.exe` dari folder `*_Data`).
