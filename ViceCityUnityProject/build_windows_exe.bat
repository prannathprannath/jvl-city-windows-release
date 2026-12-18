@echo off
echo Building Vice City 86 scene and Windows EXE with Unity 6000.6.10f1...
echo Make sure Unity Hub is open and signed in before running this script.
"C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" -projectPath "c:\Users\prann\Downloads\JVL_City_Windows_Release\ViceCityUnityProject" -executeMethod ViceCityProjectBuilder.BuildAllCLI -logFile "c:\Users\prann\Downloads\JVL_City_Windows_Release\unity_build.log"
if %ERRORLEVEL% NEQ 0 (
    echo Build exited with error code %ERRORLEVEL%. See unity_build.log for details.
    pause
    exit /b %ERRORLEVEL%
)
echo BUILD SUCCEEDED! Launch c:\Users\prann\Downloads\JVL_City_Windows_Release\ViceCity_Windows_Build\ViceCityGame.exe
pause
