#!/bin/bash

DLL_PATH="$HOME/Library/Application Support/com.DefaultCompany.2dProject/DownloadedDLLs/tictac_v2.dll.bytes"

echo "Removing downloaded DLL..."
echo "Path: $DLL_PATH"

if [ -f "$DLL_PATH" ]; then
    rm "$DLL_PATH"
    echo "✅ Deleted"
else
    echo "❌ File not found"
fi