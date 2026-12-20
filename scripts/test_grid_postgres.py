"""Run the grid integration suite in an isolated PostgreSQL cluster."""
import os
from pathlib import Path
import secrets
import shutil
import socket
import subprocess
import tempfile


def main():
    root = Path(__file__).resolve().parent.parent
    binary = os.getenv("PG_BIN") or Path(shutil.which("pg_ctl") or "pg_ctl").parent
    binary = Path(binary)
    with tempfile.TemporaryDirectory(prefix="omni-grid-") as directory:
        folder = Path(directory)
        data = folder / "data"
        password = secrets.token_hex(24)
        credentials = folder / "password"
        credentials.write_text(password, encoding="ascii")
        credentials.chmod(0o600)
        with socket.socket() as sock:
            sock.bind(("127.0.0.1", 0))
            port = sock.getsockname()[1]
        subprocess.run([binary / "initdb", "-D", data, "-U", "grid", "-A", "scram-sha-256",
                        "--pwfile", credentials, "--encoding=UTF8", "--locale=C"], check=True)
        credentials.unlink()
        ctl = [binary / "pg_ctl", "-D", data, "-w"]
        subprocess.run([*ctl, "-l", folder / "server.log", "-o", f"-h 127.0.0.1 -p {port}", "start"], check=True)
        try:
            connection = f"Host=127.0.0.1;Port={port};Username=grid;Password={password};Database=postgres"
            subprocess.run(["dotnet", "test", "test/Omni.Blazor.PostgresTests", "-c", "Release"],
                           cwd=root, env={**os.environ, "OMNI_TEST_POSTGRES": connection}, check=True)
        finally:
            subprocess.run([*ctl, "stop", "-m", "fast"], check=True)


if __name__ == "__main__":
    main()
