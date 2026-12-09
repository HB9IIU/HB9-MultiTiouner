@echo off
rem ===========================================================================
rem  build_ffmpeg_for_multitiouner.bat - STEP 1 of 2: FFmpeg for HB9 MultiTiouner, with AV1 decoding
rem
rem  A small, FREE (LGPL) FFmpeg:
rem    - decoders: FFmpeg's own H.264 / H.265 / H.266 / MPEG-2 / AAC, and dav1d for AV1 (new)
rem    - the H.264 encoder of Windows (Media Foundation) for the browser picture, D3D11 / DXVA2
rem    - no fdk-aac, no x264, no x265, nothing GPL, nothing non-free
rem  Run this file from anywhere (double-click is fine). It uses the suite in C:\mabs.
rem  The suite builds in its own window and takes a while. When that window says it is finished,
rem  run STEP 2: finish_ffmpeg_for_multitiouner.bat
rem
rem  Before it starts, the current C:\mabs\local64\bin-video is copied to C:\mabs\hb9-multitiouner-backup
rem  (only once, never overwritten): the suite writes its result to bin-video, over what is there.
rem  Do not run another media-autobuild_suite build at the same time.
rem ===========================================================================

setlocal
set MABS=C:\mabs
cd /d "%MABS%"
if errorlevel 1 (
    echo %MABS% not found.
    pause
    exit /b 1
)
if not exist media-autobuild_suite.bat (
    echo media-autobuild_suite.bat not found in %MABS%.
    pause
    exit /b 1
)

if not exist build mkdir build

rem --- Keep the current build, once ------------------------------------------------
if exist local64\bin-video\ffmpeg.exe (
    if not exist hb9-multitiouner-backup (
        echo Keeping the current ffmpeg/ffplay/ffprobe in hb9-multitiouner-backup ...
        mkdir hb9-multitiouner-backup
        copy /y local64\bin-video\ffmpeg.exe  hb9-multitiouner-backup >nul
        copy /y local64\bin-video\ffplay.exe  hb9-multitiouner-backup >nul
        copy /y local64\bin-video\ffprobe.exe hb9-multitiouner-backup >nul
    )
)

rem --- Use half the logical processors for compiling (at least 1) -----------
set /a CORES=%NUMBER_OF_PROCESSORS%/2
if %CORES% LSS 1 set CORES=1

rem --- FFmpeg source: latest development version (H.266 decoding needs a recent one) ---
set FFMPEG_PATH=https://code.ffmpeg.org/FFmpeg/FFmpeg.git

rem --- Answers to all suite questions (1 = Yes, 2 = No unless noted) -------
rem     license2=4 is LGPL. dav1d=1 is the AV1 decoder (BSD). Nothing else external.
(
echo [compiler list]
echo license2=4
echo standalone=2
echo av1an=2
echo vpx2=2
echo aom=2
echo rav1e=2
echo dav1d=1
echo libavif=2
echo libheif=2
echo jpegxl=2
echo x2643=2
echo x2653=2
echo other265=2
echo svthevc=2
echo xvc=2
echo uvg266=2
echo vvenc=2
echo vvdec=2
echo svtav1=2
echo svtvp9=2
echo flac=2
echo fdkaac=2
echo faac=2
echo exhale=2
echo mediainfo=2
echo soxB=2
echo ffmpegB2=1
echo ffmpegUpdate=1
echo ffmpegChoice=1
echo ffmpegKeepLegacyOpts=2
echo mp4box=2
echo rtmpdump=2
echo mpv=2
echo vlc=2
echo bmx=2
echo curl=2
echo cyanrip2=2
echo ripgrep=2
echo jq=2
echo jo=2
echo dssim=2
echo gifski=3
echo avs2=2
echo dovitool=2
echo hdr10plustool=2
echo zlib=6
echo CC=2
echo cores=%CORES%
echo deleteSource=1
echo strip=1
echo pack=2
echo logging=1
echo updateSuite=2
echo timeStamp=2
echo ccache=2
echo noMintty=2
echo ffmpegPath=%FFMPEG_PATH%
echo pkgUpdateTime=86400
) > build\media-autobuild_suite.ini

rem --- FFmpeg configure options (the suite uses this as the COMPLETE list) ---
rem     (the list is complete: libdav1d must be named here, the AV1 decoder)
(
echo # HB9 MultiTiouner - FFmpeg, LGPL, with AV1 decoding
echo # Lines starting with # are ignored
echo.
echo --disable-autodetect
echo --disable-debug
echo --disable-doc
echo --enable-d3d11va
echo --enable-dxva2
echo --enable-mediafoundation
echo --enable-libdav1d
) > build\ffmpeg_options.txt

rem --- Safety check: nothing GPL or non-free in the list ---------------------
findstr /i /c:"nonfree" /c:"enable-gpl" /c:"fdk" /c:"x264" /c:"x265" /c:"vvenc" build\ffmpeg_options.txt >nul && goto :optfail
findstr /x /c:"--enable-mediafoundation" build\ffmpeg_options.txt >nul || goto :optfail
findstr /x /c:"--enable-libdav1d" build\ffmpeg_options.txt >nul || goto :optfail

rem --- The suite skips FFmpeg when one is already there: remove it, so that it is built (the copy is kept above) ---
del /q local64\bin-video\ffmpeg.exe local64\bin-video\ffplay.exe local64\bin-video\ffprobe.exe 2>nul

rem --- Empty mpv options file, so the suite does not stop to ask about it ---
if not exist build\mpv_options.txt (
    echo # mpv is not built> build\mpv_options.txt
)

echo.
echo Answers and FFmpeg options written to %CD%\build
echo Starting media-autobuild_suite ... when its window says it is finished,
echo run finish_ffmpeg_for_multitiouner.bat ^(STEP 2^).
echo.
call media-autobuild_suite.bat
endlocal
exit /b 0

:optfail
echo.
echo ERROR: build\ffmpeg_options.txt does not have the expected free option list.
echo The suite was NOT started. Please report this.
pause
endlocal
exit /b 1
