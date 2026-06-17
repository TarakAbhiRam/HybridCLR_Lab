#!/bin/bash

DLL_DIR="/Users/tarak.puppala/Library/Application Support/DefaultCompany/Tic-Tac-Toe/DownloadedDLLs"

if [ -d "$DLL_DIR" ]; then
    osascript -e "tell application \"Terminal\" to do script \"cd '$DLL_DIR' && ls\""
    echo "✅ Opened new Terminal window for unity cache"
else
    echo "❌ Directory not found"
fi