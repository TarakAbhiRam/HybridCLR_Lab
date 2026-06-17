#!/bin/bash

SERVER_DIR="/Users/tarak.puppala/Scriptable_Object/LocalServer"

if [ -d "$SERVER_DIR" ]; then
    osascript -e "tell application \"Terminal\" to do script \"cd '$SERVER_DIR' && python3 -m http.server 8000\""
    echo "✅ Server starting on port 8000"
else
    echo "❌ Directory not found"
fi