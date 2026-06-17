# Local Game Content Server

This folder is served over HTTP for Unity dynamic game loading.

## Structure

- `manifest.json`
- `games/TicTacToe/tictactoe.dll`
- `games/NumberGuess/numberguess.dll`
- `games/BallBounce/ballbounce.dll`

## Start Server

Run from project root:

```bash
./Server/start_server.sh
```

This starts:

- Content server for Unity at `http://127.0.0.1:8000`
- Dev admin UI at `http://127.0.0.1:8001`

The admin UI rewrites active fields in `manifest.json` (`entry_class`, DLL `url`, DLL `assembly_name`, and `component_bindings`) so you can switch versions without manual JSON editing.

## Verify

```bash
curl http://127.0.0.1:8000/manifest.json
curl -I http://127.0.0.1:8000/games/TicTacToe/tictactoe.dll
curl http://127.0.0.1:8001/api/manifest
```

## Unity

Set `ManifestLoader.serverURL` to:

`http://127.0.0.1:8000`
