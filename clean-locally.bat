@echo off
setlocal
:: Remove gitignored build output (bin, obj, msix-layout, dist-store, ...) after confirmation.
:: Keeps .claude\ ; nested repos such as private\ are always skipped by git clean.

cd /d "%~dp0"

set "KEEP=:(exclude).claude"

echo Files and folders that will be deleted:
echo.
git clean -ndX -- . "%KEEP%"
if errorlevel 1 exit /b 1

for /f %%i in ('git clean -ndX -- . "%KEEP%"') do goto :ask
echo   Nothing to clean.
exit /b 0

:ask
echo.
choice /c YN /m "Delete these files"
if errorlevel 2 (
    echo Cancelled. Nothing was deleted.
    exit /b 0
)

git clean -fdX -- . "%KEEP%"
echo Done.
