# Metro Kapısı İttiricileri: içerik kaynakları ve lisanslar

Projedeki dış içeriğin tamamı CC0 1.0 (kamu malı) lisanslıdır. Ücretli ya da kaynağı belirsiz içerik yoktur.

## Karakter modelleri ve animasyonları (dış kaynak, CC0 1.0)

Yapan: Quaternius (https://quaternius.com). Lisans: CC0 1.0 Universal
(https://creativecommons.org/publicdomain/zero/1.0/). İndirme yeri: poly.pizza.

- Ultimate Modular Men Pack: https://poly.pizza/bundle/Ultimate-Modular-Men-Pack-ZiH8muWqwQ
- Ultimate Modular Women Pack: https://poly.pizza/bundle/Ultimate-Modular-Women-Pack-aCBDXDdTNN

| Projedeki dosya (`Assets/MetroKapisi/Modeller/Karakterler/`) | Kaynak model | poly.pizza sayfası |
|---|---|---|
| `IsAdami.glb` | Business Man | https://poly.pizza/m/JFrLIKqvCH |
| `GundelikErkek.glb` | Casual Character | https://poly.pizza/m/kZ3DmIoGip |
| `Kapusonlu.glb` | Hoodie Character | https://poly.pizza/m/gKLBoRsyKe |
| `SapkaliAmca.glb` | Farmer | https://poly.pizza/m/7pn3R6hPvE |
| `SirtCantali.glb` | Adventurer (erkek) | https://poly.pizza/m/5EGWBMpuXq |
| `Tatilci.glb` | Beach Character | https://poly.pizza/m/DojKLcO34E |
| `ElbiseliKadin.glb` | Animated Woman | https://poly.pizza/m/nIItLV9nxS |
| `GundelikKadin.glb` | Animated Woman | https://poly.pizza/m/qJ2gsTUBHL |
| `GezginKadin.glb` | Adventurer (kadın) | https://poly.pizza/m/ZwF0K7WBmu |

Dosyalar değiştirilmeden kullanılır. Modellerdeki Idle, Walk ve Run klipleri kurulum sırasında
`Assets/MetroKapisi/Animasyonlar/` altına kopyalanır (eksik kemik eğrileri dinlenme duruşuyla doldurulur).
Renkler oyun içinde yeniden atanır (takım, gömlek, okul üniforması, saç, ten).

## Bu proje için üretilenler (dış kaynak yok)

- Tren, peron, merdiven, tabelalar, afişler, tutamaklar, sarı kabartmalı şerit, kapı işaretleri:
  kodla üretilen geometri ve dokular (`Assets/MetroKapisi/Kod/Cevre.cs`, `Yapici.cs`).
  Tren gerçek bir trenin kopyası değildir; yeşil şeritli genel bir banliyö treni görünümüdür.
- Eklentiler (evrak çantası, omuz çantası, sırt çantası, valiz, kulaklık, baston) ve eldivenli
  birinci şahıs kollar: kodla üretilen geometri (`YolcuGorunum.cs`, `His.cs`).
- Sesler (19 adet, `Assets/MetroKapisi/Resources/Sesler/`): `Araclar/ses_uret.py` ile sentezlendi
  (numpy ve scipy). Kayıt ya da örnek kullanılmadı. Kalkış melodisi özgün bir ezgidir.
- Yazı tipi: pakete dahil değildir; çalışma anında işletim sisteminin yazı tipleri kullanılır
  (Helvetica Neue, Hiragino Sans).

## Paketler

Unity 6000.6.7f1, Universal Render Pipeline, Input System, glTFast (Unity Companion License ve
Apache 2.0; Unity ile gelen paketler).
