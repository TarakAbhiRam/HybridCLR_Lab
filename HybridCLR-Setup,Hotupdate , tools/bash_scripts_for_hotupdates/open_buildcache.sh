#!/bin/bash

DLL_DIR="$HOME/Library/Application Support/com.DefaultCompany.2dProject/DownloadedDLLs"

if [ -d "$DLL_DIR" ]; then
    osascript -e "tell application \"Terminal\" to do script \"cd '$DLL_DIR' && ls\""
    echo "✅ Opened new Terminal window for game build cache"
else
    echo "❌ Directory not found"
fi