@echo off
echo ==================================================
echo         Git Privacy Auto-Publish Script
echo ==================================================
echo.

:: 1. Force delete the existing .git directory to completely wipe history locally
if exist .git (
    echo Wiping local Git repository history...
    attrib -h -r -s .git /s /d >nul 2>&1
    rd /s /q .git
)

:: 2. Re-initialize git repository
echo Re-initializing Git repository...
git init

:: 3. Set remote origin
echo Setting remote origin...
git remote add origin https://github.com/mrnathinn/first-repoo.git
git branch -M main

:: 4. Add all files
echo Staging files...
git add .

:: 5. Create initial commit
echo Creating single clean commit...
git commit -m "feat: initial commit MyWin v2.0.5"

:: 6. Force push to remote
echo Force pushing to GitHub to overwrite all remote history...
git push -u origin main --force

echo.
echo ==================================================
echo [SUCCESS] Git history wiped and force-pushed successfully!
echo ==================================================
