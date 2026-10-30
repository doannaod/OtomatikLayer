param([switch]$Quiet)
$ErrorActionPreference='Stop'
try {
 if(Get-Process -Name Inventor -ErrorAction SilentlyContinue){throw 'Inventor acik. Ciziminizi kaydedip Inventor uygulamasini kapatin; sonra Kur.cmd dosyasini tekrar calistirin.'}
 $source=Join-Path $PSScriptRoot 'Eklenti'
 foreach($name in @('OtomatikLayer.dll','OtomatikLayer.addin')){if(-not (Test-Path -LiteralPath (Join-Path $source $name))){throw "Paket eksik: $name. ZIP dosyasinin tamamini klasore cikarin."}}
 $inventor=Join-Path ${env:ProgramFiles} 'Autodesk\Inventor 2027\Bin\Inventor.exe'
 if(-not (Test-Path -LiteralPath $inventor)){throw 'Inventor 2027 standart konumda bulunamadi. Elle kurulum adimlari KULLANIM.md dosyasinda.'}
 $base=[IO.Path]::GetFullPath((Join-Path $env:APPDATA 'Autodesk\Inventor 2027\Addins'))
 $destination=[IO.Path]::GetFullPath((Join-Path $base 'OtomatikLayer'))
 if($destination -ne (Join-Path $base 'OtomatikLayer')){throw 'Kurulum hedefi dogrulanamadi.'}
 New-Item -ItemType Directory -Path $base -Force | Out-Null
 $backup=$null
 if(Test-Path -LiteralPath $destination){
  $resolved=(Resolve-Path -LiteralPath $destination).ProviderPath
  if(-not [string]::Equals($resolved,$destination,[StringComparison]::OrdinalIgnoreCase)){throw 'Mevcut kurulum yolu beklenen hedefle uyusmuyor.'}
  if((Get-Item -LiteralPath $destination).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Kurulum hedefi bir baglanti. Elle kurulum adimlarini kullanin.'}
  $backups=Join-Path $env:LOCALAPPDATA 'OtomatikLayer\Yedekler';New-Item -ItemType Directory -Path $backups -Force | Out-Null
  $backup=Join-Path $backups ('Eklenti_'+[DateTime]::Now.ToString('yyyyMMdd_HHmmss_fff'))
  Move-Item -LiteralPath $destination -Destination $backup
 }
 try {
  New-Item -ItemType Directory -Path $destination -Force | Out-Null
  foreach($file in Get-ChildItem -LiteralPath $source -File){
   $target=Join-Path $destination $file.Name;Copy-Item -LiteralPath $file.FullName -Destination $target -Force
   Unblock-File -LiteralPath $target -ErrorAction SilentlyContinue
   if((Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash){throw ('Dosya kopyalama dogrulanamadi: '+$file.Name)}
  }
 } catch {
  if(Test-Path -LiteralPath $destination){
   $failed=Join-Path $env:LOCALAPPDATA ('OtomatikLayer\BasarisizKurulum_'+[guid]::NewGuid().ToString('N'))
   New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($failed)) -Force | Out-Null
   Move-Item -LiteralPath $destination -Destination $failed
  }
  if($backup){Move-Item -LiteralPath $backup -Destination $destination}
  throw
 }
 Write-Host ''
 Write-Host 'KURULUM TAMAMLANDI - v1.6.4' -ForegroundColor Green
 Write-Host $destination
 Write-Host ''
 Write-Host '1. Inventor 2027 uygulamasini acin.'
 Write-Host '2. IDW veya DWG teknik resminizi acin.'
 Write-Host '3. Ustte Otomatik Layer sekmesine, sonra Layer Ata dugmesine basin.'
 Write-Host 'Dugme gorunmezse: Tools > Add-Ins > Otomatik Layer: yuklu ve otomatik yukle acik olmali.'
 Write-Host ''
 exit 0
} catch {Write-Host ('KURULUM TAMAMLANAMADI: '+$_.Exception.Message) -ForegroundColor Red;exit 1}
