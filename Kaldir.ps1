$ErrorActionPreference='Stop'
try {
 if(Get-Process -Name Inventor -ErrorAction SilentlyContinue){throw 'Once Inventor uygulamasini kapatin.'}
 $base=[IO.Path]::GetFullPath((Join-Path $env:APPDATA 'Autodesk\Inventor 2027\Addins'))
 $target=[IO.Path]::GetFullPath((Join-Path $base 'OtomatikLayer'))
 if(Test-Path -LiteralPath $target){
  if(-not [string]::Equals((Resolve-Path -LiteralPath $target).ProviderPath,(Join-Path $base 'OtomatikLayer'),[StringComparison]::OrdinalIgnoreCase)){throw 'Hedef dogrulanamadi.'}
  if((Get-Item -LiteralPath $target).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Hedef bir baglanti; otomatik kaldirma durduruldu.'}
  Remove-Item -LiteralPath $target -Recurse -Force
 }
 Write-Host 'Otomatik Layer kaldirildi. Cizimleriniz ve montaj tercihleri silinmedi.' -ForegroundColor Green
}catch{Write-Host $_.Exception.Message -ForegroundColor Red;exit 1}
