@echo off
rd /s /q publish 2>nul
dotnet publish -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true ^
  -p:EnableCompressionInSingleFile=true ^
  -p:IncludeNativeLibsForSelfExtract=true ^
  -p:PublishReadyToRun=false ^
  -p:DebuggerSupport=false ^
  -p:MetadataUpdaterSupport=false ^
  -p:UseSystemResourceKeys=true ^
  -o publish
echo.
echo Готово: publish\UsedeskChecker.exe
pause