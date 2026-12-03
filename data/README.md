# Dataset Pack

`Option_C_Creator_Content/` is the instructor's Option C pack, version `2026.11.20-v1`, unchanged.
Don't edit anything in it: `manifest.json` lists a SHA-256 checksum for every file.

## Missing file: `data_1000000_shuffled.json`

The one-million-record file is **not in the repo**. It's about 380 MB, and GitHub rejects
files over 100 MB. `.gitignore` excludes it so nobody commits it by accident.

| File | Bytes | SHA-256 |
| --- | --- | --- |
| `data_1000000_shuffled.json` | 380,748,505 | `c8430b701f9365c7e4061d4aae6596e57eb052c7bc36cbb448508ca0414be66e` |

To get it:

1. Download the Option C pack from eConestoga and extract it.
2. Copy `data_1000000_shuffled.json` into `data/Option_C_Creator_Content/`.
3. Check the copy isn't corrupted. In PowerShell:

   ```powershell
   Get-FileHash data\Option_C_Creator_Content\data_1000000_shuffled.json -Algorithm SHA256
   ```

   The hash should match the one above (PowerShell prints it in uppercase, which is fine).

Nothing in the test suite needs this file. It's only for the million-record load test.