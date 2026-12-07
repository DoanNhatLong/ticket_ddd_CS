# browser-lab

Standalone sandbox for testing and interacting with beta websites (browser automation, screenshots, manual experiments).

- Independent from the TrainBooking app: it has its own `package.json` and `node_modules`,
  and nothing in the backend (`TrainBooking.*`) or the frontend (`web/`) depends on it.
- `scripts/`: automation scripts.
- `output/`: screenshots, traces and other generated files (git-ignored).
- `.auth/`: saved login sessions / storage state (git-ignored; never commit credentials).
