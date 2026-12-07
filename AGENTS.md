## Graphify

Use the project’s Graphify skill when asked to use `$graphify`. When `graphify-out/graph.json` is available, use it for structural code questions and verify the relevant source before making changes. The report is at `graphify-out/GRAPH_REPORT.md`.

Run Graphify from the project root. On Windows, use `& .\.graphify-venv\Scripts\graphify.exe` in place of `graphify` when the command is unavailable on `PATH`.

To recreate the local environment and build the code graph in PowerShell, run these commands:

```powershell
python -m venv .graphify-venv
& .\.graphify-venv\Scripts\python.exe -m pip install graphifyy==0.9.127
& .\.graphify-venv\Scripts\graphify.exe extract . --code-only
& .\.graphify-venv\Scripts\graphify.exe cluster-only . --no-label
```

After changing application source, run `& .\.graphify-venv\Scripts\graphify.exe update .` to refresh the local index.
