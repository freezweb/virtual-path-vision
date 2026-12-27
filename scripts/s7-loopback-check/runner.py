"""Optional test-runner entry point. Never installs packages or contacts a PLC."""
import importlib.util
import subprocess
import sys
from pathlib import Path


def main():
    if importlib.util.find_spec("snap7") is None:
        print("S7 SKIP: python-snap7 is not installed in the selected Python.", flush=True)
        return 0
    return subprocess.run(
        [sys.executable, str(Path(__file__).with_name("run.py"))], check=False
    ).returncode


if __name__ == "__main__":
    sys.exit(main())
