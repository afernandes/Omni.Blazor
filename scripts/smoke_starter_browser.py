"""Exercise a generated omni-crud project in a private dotnet new hive."""
from pathlib import Path
import os
import re
import subprocess
import tempfile

from playwright.sync_api import expect, sync_playwright
from create_starters import create


def exercise(page):
    page.locator("summary").click()
    batch = page.locator("details")
    data = batch.locator("textarea")
    status = batch.locator("output")
    apply = batch.get_by_role("button", name="Aplicar lote")
    data.fill("Ana\tana@example.org\nBia")
    apply.click()
    expect(status).to_contain_text("Linha 2 inválida")
    expect(page.get_by_text("Ana", exact=True)).to_have_count(0)
    data.fill("Ana\tana@example.org\nBia\tbia@example.org")
    apply.click()
    expect(status).to_contain_text("Registros aplicados: 2")
    expect(page.get_by_text("Ana", exact=True)).to_be_visible()
    batch.locator("input").fill("2")
    data.fill("Carla\tcarla@example.org")
    apply.click()
    expect(page.get_by_text("Carla", exact=True)).to_be_visible()
    batch.get_by_role("button", name="Desfazer").click()
    expect(page.get_by_text("Bia", exact=True)).to_be_visible()
    batch.get_by_role("button", name="Refazer").click()
    expect(page.get_by_text("Carla", exact=True)).to_be_visible()
    expect(page.get_by_text("Ana", exact=True)).to_be_visible()


def main():
    with tempfile.TemporaryDirectory() as tmp, sync_playwright() as pw:
        root = Path(tmp)
        create(root / "templates/crud", "crud", "Cliente", ["Nome", "Email"])
        hive = ["--debug:custom-hive", str(root / "hive")]
        subprocess.run(["dotnet", "new", "install", "templates", *hive], cwd=root, check=True)
        subprocess.run(["dotnet", "new", "omni-crud", "-n", "Vendas", *hive], cwd=root, check=True)
        project = root / "Vendas"
        subprocess.run(["dotnet", "build", "-c", "Release"], cwd=project, check=True)
        host = subprocess.Popen(
            ["dotnet", "bin/Release/net10.0/Vendas.dll", "--urls", "http://127.0.0.1:0"],
            cwd=project, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors="replace",
            env={**os.environ, "ASPNETCORE_ENVIRONMENT": "Development"})
        try:
            for line in host.stdout:
                match = re.search("http://127[.]0[.]0[.]1:[0-9]+", line)
                if match:
                    url = match.group()
                    break
            else:
                raise RuntimeError("Generated host exited before startup.")
            browser = pw.chromium.launch()
            page = browser.new_page()
            page.set_default_timeout(10000)
            page.goto(url, wait_until="networkidle")
            exercise(page)
            browser.close()
        finally:
            host.terminate()
            host.wait(timeout=15)
            host.stdout.close()


if __name__ == "__main__":
    main()
