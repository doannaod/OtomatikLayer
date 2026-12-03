param([switch]$Quiet)
$ErrorActionPreference='Stop'
$AddinGuid='F4354DD5-18C3-4DD8-AD54-476E5A48972E'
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
 $backups=Join-Path $env:LOCALAPPDATA 'OtomatikLayer\Yedekler'
 $stamp=[DateTime]::Now.ToString('yyyyMMdd_HHmmss_fff')

 # Ayni eklentinin baska klasorlerde kalmis eski kopyalari Inventor acilisinda cakisma/cokme yapabilir.
 $searchRoots=@(
  (Join-Path $env:APPDATA 'Autodesk\Inventor 2027\Addins'),
  (Join-Path $env:APPDATA 'Autodesk\Inventor Addins'),
  (Join-Path $env:APPDATA 'Autodesk\ApplicationPlugins'),
  (Join-Path $env:ProgramData 'Autodesk\Inventor 2027\Addins'),
  (Join-Path $env:ProgramData 'Autodesk\Inventor Addins'),
  (Join-Path $env:ProgramData 'Autodesk\ApplicationPlugins'),
  (Join-Path ${env:ProgramFiles} 'Autodesk\ApplicationPlugins'),
  (Join-Path ${env:ProgramFiles} 'Autodesk\Inventor 2027\Bin\Addins')
 ) | Where-Object { Test-Path -LiteralPath $_ }
 $duplicates=@()
 foreach($root in $searchRoots){
  foreach($manifest in Get-ChildItem -LiteralPath $root -Filter '*.addin' -Recurse -File -ErrorAction SilentlyContinue){
   $inOurFolder=$manifest.FullName.StartsWith($destination+'\',[StringComparison]::OrdinalIgnoreCase)
   if($inOurFolder){continue}
   $text=''
   try{$text=[IO.File]::ReadAllText($manifest.FullName)}catch{}
   if($text -match $AddinGuid){$duplicates+=$manifest}
  }
 }
 foreach($dup in $duplicates){
  $target=Join-Path $backups ('EskiManifest_'+$stamp)
  New-Item -ItemType Directory -Path $target -Force | Out-Null
  try{
   Move-Item -LiteralPath $dup.FullName -Destination (Join-Path $target $dup.Name) -Force
   Write-Host ('Eski kopya devre disi birakildi (yedeklendi): '+$dup.FullName) -ForegroundColor Yellow
  }catch{
   throw ('Eklentinin eski bir kopyasi bulundu ve tasinamadi: '+$dup.FullName+'. Bu dosyayi silin veya Kur.cmd dosyasini yonetici olarak calistirin.')
  }
 }

 $backup=$null
 if(Test-Path -LiteralPath $destination){
  $resolved=(Resolve-Path -LiteralPath $destination).ProviderPath
  if(-not [string]::Equals($resolved,$destination,[StringComparison]::OrdinalIgnoreCase)){throw 'Mevcut kurulum yolu beklenen hedefle uyusmuyor.'}
  if((Get-Item -LiteralPath $destination).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Kurulum hedefi bir baglanti. Elle kurulum adimlarini kullanin.'}
  New-Item -ItemType Directory -Path $backups -Force | Out-Null
  $backup=Join-Path $backups ('Eklenti_'+$stamp)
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
 # Onceki surumlerin Export klasorunde biriken ara DWG dosyalarini temizle (yalniz programin kendi klasoru).
 $exportTemp=Join-Path $env:LOCALAPPDATA 'OtomatikLayer\Export'
 if(Test-Path -LiteralPath $exportTemp){Remove-Item -LiteralPath $exportTemp -Recurse -Force -ErrorAction SilentlyContinue}
 Write-Host ''
 Write-Host 'KURULUM TAMAMLANDI - v1.7.1' -ForegroundColor Green
 Write-Host $destination
 Write-Host ''
 Write-Host '1. Inventor 2027 uygulamasini acin.'
 Write-Host '2. IDW veya DWG teknik resminizi acin.'
 Write-Host '3. Ustte Otomatik Layer sekmesine, sonra Layer Ata dugmesine basin.'
 Write-Host 'Dugme gorunmezse: Tools > Add-Ins > Otomatik Layer: yuklu ve otomatik yukle acik olmali.'
 Write-Host ''
 exit 0
} catch {Write-Host ('KURULUM TAMAMLANAMADI: '+$_.Exception.Message) -ForegroundColor Red;exit 1}
