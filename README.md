# Otomatik Layer

**English:** An add-in for Autodesk Inventor 2027. It puts the parts of a drawing on layers automatically, based on the assembly's BOM, and exports the drawing to DWG with those layers. The interface is available in English.

**Download:** [OtomatikLayer.zip](https://github.com/doannaod/OtomatikLayer/releases/latest/download/OtomatikLayer.zip). Unzip it, close Inventor, and run `Kur.cmd`. To uninstall, run `Kaldir.cmd`.

---

Autodesk Inventor 2027 eklentisi. Çizimdeki parçaları montajın BOM listesine göre layer'lara ayırır ve çizimi bu layer'larla DWG olarak kaydeder.

## İndirme ve kurulum

1. [OtomatikLayer.zip](https://github.com/doannaod/OtomatikLayer/releases/latest/download/OtomatikLayer.zip) dosyasını indirin ve bir klasöre çıkarın.
2. Inventor'u kapatın.
3. `Kur.cmd` dosyasını çalıştırın.
4. Inventor'u açın. Üstte **Otomatik Layer** sekmesi görünür.

Kaldırmak için `Kaldir.cmd` dosyasını çalıştırın.

## Ne yapar

1. Çizimdeki montajın BOM listesini okur.
2. Seçtiğiniz parçalara layer atarsınız. Benzer parçalar birlikte atanabilir.
3. **Uygula** ile layer'lar çizime yazılır.
4. **DWG Oluştur** ile çizim DWG olarak kaydedilir. Layer renkleri, kalınlıkları ve çizgi tipleri korunur. AutoCAD gerekmez.

Ayrıntılar için [KULLANIM.md](KULLANIM.md).

## Gereksinimler

- Windows x64
- Autodesk Inventor 2027

## Klasörler

| Klasör / dosya | İçerik |
|---|---|
| `Eklenti/` | Eklentinin kendisi |
| `Kaynak/` | C# kaynak kodu |
| `Kur.cmd`, `Kaldir.cmd` | Kurma ve kaldırma |
| `KULLANIM.md` | Kullanım kılavuzu |
| `SURUM.txt` | Sürüm notları |

## Derleme

.NET 10 SDK ve Inventor 2027 gerekir.

```
dotnet build Kaynak/OtomatikLayer.csproj -c Release
```

Inventor farklı bir klasördeyse: `-p:InventorBin="D:\Autodesk\Inventor 2027\Bin"`
