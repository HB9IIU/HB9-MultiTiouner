@echo off
rem ===========================================================================
rem  finish_ffmpeg_for_multitiouner.bat - STEP 2 of 2
rem
rem  Run this AFTER the suite window of build_ffmpeg_for_multitiouner.bat says it is finished.
rem    1. checks the new FFmpeg (free, has the AV1 decoder dav1d, the H.264 encoder and the decoders we need)
rem    2. keeps the old FFmpeg of the program in C:\mabs\hb9-multitiouner-backup and puts the new one in tools\ffmpeg
rem    3. puts the earlier build (hb9-multitiouner-backup) back into C:\mabs\local64\bin-video
rem  It stops without changing anything if a check fails.
rem ===========================================================================

setlocal
set MABS=C:\mabs
set NEW=%MABS%\local64\bin-video\ffmpeg.exe
set TARGET=%~dp0..\tools\ffmpeg

if not exist "%NEW%" (
    echo %NEW% not found: the build has not finished, or it failed.
    pause
    exit /b 1
)

echo.
echo Checking the new build ...
"%NEW%" -hide_banner -buildconf 2>&1 | findstr /i "nonfree enable-gpl fdk libx264 libx265" >nul
if not errorlevel 1 (
    echo *** NOT FREE: the build contains GPL or non-free parts. Nothing was changed. ***
    pause
    exit /b 1
)
"%NEW%" -hide_banner -decoders 2>&1 | findstr /i /c:" libdav1d " >nul || goto :missing_dav1d
"%NEW%" -hide_banner -encoders 2>&1 | findstr /i /c:" h264_mf " >nul || goto :missing_h264mf
"%NEW%" -hide_banner -decoders 2>&1 | findstr /i /c:" hevc " >nul || goto :missing_hevc
"%NEW%" -hide_banner -decoders 2>&1 | findstr /i /c:" vvc " >nul || goto :missing_vvc
"%NEW%" -hide_banner -muxers 2>&1 | findstr /i /c:" rtsp " >nul || goto :missing_rtsp
"%NEW%" -hide_banner -version | findstr /b /c:"ffmpeg version"
echo Free build: OK. AV1 decoder libdav1d, H.264 encoder h264_mf, H.265 / H.266 decoders, RTSP: present.

if not exist "%MABS%\hb9-multitiouner-backup\ffmpeg-multitiouner-0.3.0-before-av1.exe" (
    if exist "%TARGET%\ffmpeg.exe" copy /y "%TARGET%\ffmpeg.exe" "%MABS%\hb9-multitiouner-backup\ffmpeg-multitiouner-0.3.0-before-av1.exe" >nul
)
copy /y "%NEW%" "%TARGET%\ffmpeg.exe" >nul
if errorlevel 1 (
    echo Could not copy to %TARGET%. Is the program running? Close it and run this file again.
    pause
    exit /b 1
)
echo New FFmpeg is in %TARGET%

if exist "%MABS%\hb9-multitiouner-backup\ffmpeg.exe" (
    copy /y "%MABS%\hb9-multitiouner-backup\ffmpeg.exe"  "%MABS%\local64\bin-video" >nul
    copy /y "%MABS%\hb9-multitiouner-backup\ffplay.exe"  "%MABS%\local64\bin-video" >nul
    copy /y "%MABS%\hb9-multitiouner-backup\ffprobe.exe" "%MABS%\local64\bin-video" >nul
    echo The earlier build is back in %MABS%\local64\bin-video
)
echo.
echo Done. Tell Claude: the new FFmpeg is in place.
pause
endlocal
exit /b 0

:missing_dav1d
echo *** No AV1 decoder (libdav1d) in this build. Nothing was changed. ***
pause
exit /b 1
:missing_h264mf
echo *** No h264_mf encoder in this build. Nothing was changed. ***
pause
exit /b 1
:missing_hevc
echo *** No H.265 decoder in this build. Nothing was changed. ***
pause
exit /b 1
:missing_vvc
echo *** No H.266 decoder in this build. Nothing was changed. ***
pause
exit /b 1
:missing_rtsp
echo *** No RTSP output in this build. Nothing was changed. ***
pause
exit /b 1
