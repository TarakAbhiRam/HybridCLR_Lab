#!/bin/bash

DLL_PATH="/Users/tarak.puppala/Library/Application Support/DefaultCompany/Tic-Tac-Toe/DownloadedDLLs/tictac_v2.dll.bytes"

if [ -f "$DLL_PATH" ]; then
    rm "$DLL_PATH"
    echo "✅ Deleted"
else
    echo "❌ Not found"
fi