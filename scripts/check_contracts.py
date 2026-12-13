"""Compare the tagged catalog and actual NuGet packages, then run an unchanged consumer."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
from zipfile import ZipFile

from smoke_packages import package_version

ROOT = Path(__file__).resolve().parents[1]
BASELINE = "0.12.0"


def contract(manifest, index, theme):
    result = {}
    for component in manifest["components"]:
        name = component["name"]
        result[name] = {k: component.get(k) for k in ("baseType", "isInput", "hasChildContent")}
        for member in component["parameters"]:
            key = f"{name}.{member['name']}"
            result[key] = {k: member.get(k) for k in ("kind", "type", "default", "required", "enumValues")}
    for api in manifest.get("configurationApis", []):
        key = "configuration:" + api["name"]
        result[key] = api["kind"]
        for member in api["members"]:
            result[f"{key}.{member['signature']}"] = member["kind"]
    for token in re.findall(r"^- \x60(--omni-[^\x60]+)\x60$", index, re.M):
        values = re.findall(rf"^\s*{re.escape(token)}\s*:\s*([^;]+);", theme, re.M)
        result[token] = [value.strip() for value in values]
    return result


def compare(old, new):
    return {
        "removed": sorted(old.keys() - new.keys()),
        "added": sorted(new.keys() - old.keys()),
        "changed": {key: {"before": old[key], "after": new[key]}
                    for key in sorted(old.keys() & new.keys()) if old[key] != new[key]},
    }


def run(cwd, *command, check=True):
    result = subprocess.run(command, cwd=cwd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            text=True, encoding="utf-8", errors="replace", timeout=300,
                            env={**os.environ, "DOTNET_CLI_UI_LANGUAGE": "en-US"})
    if check and result.returncode:
        raise RuntimeError(result.stdout)
    return result


def catalog(tag=None):
    def read(path):
        if tag:
            return run(ROOT, "git", "show", f"{tag}:{path}").stdout
        return (ROOT / path).read_text(encoding="utf-8-sig")
    return contract(json.loads(read("docs/components.json")), read("llms-full.txt"),
                    read("src/Omni.Blazor/Themes/_tokens.scss"))


def api_check(root, stable, candidate):
    return run(root, "dotnet", "msbuild", "Consumer.csproj", "-t:ComparePackages",
               f"-p:StableVersion={BASELINE}", f"-p:CandidateFile={candidate}",
               f"-p:StableFile={stable}", check=False)


def prove_removal(root):
    packages = []
    for version, parameter in (("1.0.0", "[Parameter] public string Text { get; set; }"), ("2.0.0", "")):
        folder = root / version
        folder.mkdir()
        (folder / "Fixture.csproj").write_text(
            '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework>'
            f'<Version>{version}</Version></PropertyGroup><ItemGroup>'
            '<FrameworkReference Include="Microsoft.AspNetCore.App"/></ItemGroup></Project>', encoding="utf-8")
        (folder / "Field.cs").write_text(
            "using Microsoft.AspNetCore.Components;\npublic class Field : ComponentBase { " + parameter + " }",
            encoding="utf-8")
        run(folder, "dotnet", "pack", "-c", "Release", "-o", str(folder))
        packages.append(folder / f"Fixture.{version}.nupkg")
    result = api_check(root, *packages)
    if not result.returncode or "CP0002" not in result.stdout or "Text" not in result.stdout:
        raise RuntimeError("ApiCompat did not detect the fixture removal.\n" + result.stdout)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("artifacts", type=Path)
    parser.add_argument("--output", type=Path, default=Path("contract-reports"))
    args = parser.parse_args()
    folder = args.artifacts.resolve()
    version = package_version(folder, None)
    tag = "v" + BASELINE
    commit = run(ROOT, "git", "rev-parse", tag + "^{}").stdout.strip()
    report = {"baseline": tag, "baseline_commit": commit, "candidate": version,
              "revision": run(ROOT, "git", "rev-parse", "HEAD").stdout.strip(),
              "catalog": compare(catalog(tag), catalog())}
    args.output.mkdir(parents=True, exist_ok=True)
    output = args.output / f"contracts-{BASELINE}-to-{version}.json"

    def save():
        output.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    save()
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        files = ROOT / "scripts/compatibility"
        shutil.copy(ROOT / "global.json", root)
        shutil.copy(files / "Consumer.csproj.template", root / "Consumer.csproj")
        shutil.copy(files / "Consumer.cs", root)
        run(root, "dotnet", "build", "-c", "Release", f"-p:StableVersion={BASELINE}")
        stable = Path((root / "baseline.txt").read_text(encoding="utf-8-sig").strip())
        original = stable / f"andersonn.omni.blazor.{BASELINE}.nupkg"
        with ZipFile(original) as package:
            if commit not in package.read("AndersonN.Omni.Blazor.nuspec").decode("utf-8"):
                raise RuntimeError("The stable package does not match the selected Git tag.")
        binary = root / "bin/Release/net10.0"
        report["previous_consumer"] = run(binary, "dotnet", "Consumer.dll").stdout.strip()
        prove_removal(root)
        report["fixture_removed_parameter"] = "CP0002"
        for name in ("Omni.Blazor", "Omni.Localization"):
            package = folder / f"AndersonN.{name}.{version}.nupkg"
            with ZipFile(package) as archive:
                (binary / f"{name}.dll").write_bytes(archive.read(f"lib/net10.0/{name}.dll"))
        candidate_file = folder / f"AndersonN.Omni.Blazor.{version}.nupkg"
        report["candidate_sha256"] = hashlib.sha256(candidate_file.read_bytes()).hexdigest()
        result = api_check(root, original, candidate_file)
        diagnostics = [line.strip() for line in result.stdout.splitlines() if re.search(r"\bCP\d{4}\b", line)]
        if result.returncode and not diagnostics:
            raise RuntimeError(result.stdout)
        report["api_compat"] = {"exit": result.returncode, "diagnostics": diagnostics}
        report["additional_packages"] = {}
        for name in ("Omni.Blazor.Ai", "Omni.Localization", "Omni.Localization.Json", "Omni.Localization.Po"):
            package_id = "AndersonN." + name
            previous = stable.parents[1] / package_id.lower() / BASELINE / f"{package_id.lower()}.{BASELINE}.nupkg"
            current = folder / f"{package_id}.{version}.nupkg"
            with ZipFile(previous) as archive:
                if commit not in archive.read(f"{package_id}.nuspec").decode("utf-8"):
                    raise RuntimeError(f"Unexpected source revision in {previous.name}")
            check = api_check(root, previous, current)
            issues = [line.strip() for line in check.stdout.splitlines() if re.search(r"\bCP\d{4}\b", line)]
            if check.returncode and not issues:
                raise RuntimeError(check.stdout)
            report["additional_packages"][name] = {
                "sha256": hashlib.sha256(current.read_bytes()).hexdigest(),
                "exit": check.returncode, "diagnostics": issues,
            }
        tool = folder / f"AndersonN.Omni.Blazor.Mcp.{version}.nupkg"
        with ZipFile(tool) as archive:
            settings, = [path for path in archive.namelist() if path.endswith("/DotnetToolSettings.xml")]
            if b'Name="omni-blazor-mcp"' not in archive.read(settings):
                raise RuntimeError("The MCP command changed.")
        report["mcp_command"] = {"name": "omni-blazor-mcp", "sha256": hashlib.sha256(tool.read_bytes()).hexdigest()}
        save()
        candidate = run(binary, "dotnet", "Consumer.dll", check=False)
        report["candidate_consumer"] = {"exit": candidate.returncode, "output": candidate.stdout.strip()}
        save()
        if (result.returncode or candidate.returncode or report["catalog"]["removed"] or report["catalog"]["changed"]
                or any(check["exit"] for check in report["additional_packages"].values())):
            print("::warning::Review the compatibility report before release.")
        print(output)


if __name__ == "__main__":
    main()
