"""Publish and deploy the Carpediem API from a committed Git revision."""

import argparse
import ftplib
import getpass
import hashlib
import io
from pathlib import Path, PurePosixPath
import re
import ssl
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.request
import zipfile


REPO = Path(__file__).resolve().parents[1]
PROJECT = "src/Carpediem.Web/Carpediem.Web.csproj"
HEALTH_URL = "https://carpediem-api.runasp.net/api/health"
FTP_HOST = "site104486.siteasp.net"
WEB_ROOT = PurePosixPath("/wwwroot")
LOCK_DIR = "/private/carpediem-api-deploy.lock"
OFFLINE = str(WEB_ROOT / "app_offline.htm")
MAINTENANCE = b"Carpediem API deployment in progress. Please retry shortly."
PROTECTED = {"web.config", "appsettings.production.json", "appsettings.development.json", "app_offline.htm"}


def git(*args, capture=False):
    return subprocess.run(["git", "-C", REPO, *args], check=True, text=True, capture_output=capture).stdout


def build_release(revision, workspace, publish):
    checkout = workspace / "source"
    git("worktree", "add", "--quiet", "--detach", checkout, revision)
    try:
        subprocess.run(["dotnet", "publish", PROJECT, "-c", "Release", "-o", publish, "--nologo"], cwd=checkout, check=True)
    finally:
        git("worktree", "remove", "--force", checkout)

    return sorted(
        file.relative_to(publish).as_posix()
        for file in publish.rglob("*")
        if file.is_file() and file.name.lower() not in PROTECTED
    )


def check_health(expected, seconds=60):
    deadline = time.monotonic() + seconds
    while True:
        try:
            with urllib.request.urlopen(HEALTH_URL, timeout=8) as response:
                if expected == 200 and response.status == 200 and response.read(100).strip() == b"Healthy":
                    return
        except urllib.error.HTTPError as error:
            with error:
                if expected == 503 and error.code == 503 and MAINTENANCE in error.read(4096):
                    return
        except (urllib.error.URLError, TimeoutError):
            pass
        if time.monotonic() >= deadline:
            raise RuntimeError(f"The API did not return the expected health response ({expected}).")
        time.sleep(2)


def names(ftp, folder):
    ftp.cwd(str(folder))
    return {PurePosixPath(entry).name.casefold() for entry in ftp.nlst()}


def upload(ftp, name, source):
    with source.open("rb") as stream:
        ftp.storbinary(f"STOR {WEB_ROOT / name}", stream)


def download(ftp, name, target):
    target.parent.mkdir(parents=True, exist_ok=True)
    with target.open("xb") as stream:
        ftp.retrbinary(f"RETR {WEB_ROOT / name}", stream.write)


def deploy(ftp, publish, files, backup):
    check_health(200)
    ftp.mkd(LOCK_DIR)
    release_lock = True
    marker_created = False
    attempted = []
    originals = set()
    try:
        root_names = names(ftp, WEB_ROOT)
        if "web.config" not in root_names or "app_offline.htm" in root_names:
            raise RuntimeError("Expected a running IIS site with web.config and no app_offline.htm.")

        directories = {WEB_ROOT: root_names}
        for name in files:
            remote = WEB_ROOT / name
            for folder in reversed(remote.parents[:-2]):
                if folder not in directories:
                    directories[folder] = names(ftp, folder) if folder.name.casefold() in directories[folder.parent] else set()
            if remote.name.casefold() in directories[remote.parent]:
                download(ftp, name, backup / name)
                originals.add(name)

        # Create the marker only once the rollback files are available locally.
        marker_created = True
        ftp.storbinary(f"STOR {OFFLINE}", io.BytesIO(MAINTENANCE))
        check_health(503, seconds=35)
        for folder in directories:
            if folder != WEB_ROOT and folder.name.casefold() not in directories[folder.parent]:
                ftp.mkd(str(folder))
        for name in files:
            attempted.append(name)
            upload(ftp, name, publish / name)

        digest = hashlib.sha256()
        ftp.retrbinary(f"RETR {WEB_ROOT / 'Carpediem.Web.dll'}", digest.update)
        with (publish / "Carpediem.Web.dll").open("rb") as stream:
            if digest.digest() != hashlib.file_digest(stream, "sha256").digest():
                raise RuntimeError("Uploaded API assembly does not match the release.")
        ftp.delete(OFFLINE)
        marker_created = False
        check_health(200)
    except BaseException:
        if marker_created or attempted:
            try:
                if attempted:
                    ftp.storbinary(f"STOR {OFFLINE}", io.BytesIO(MAINTENANCE))
                    check_health(503, seconds=35)
                for name in reversed(attempted):
                    if name in originals:
                        upload(ftp, name, backup / name)
                    elif PurePosixPath(name).name.casefold() in names(ftp, (WEB_ROOT / name).parent):
                        ftp.delete(str(WEB_ROOT / name))
                if "app_offline.htm" in names(ftp, WEB_ROOT):
                    ftp.delete(OFFLINE)
                check_health(200)
                print("The previous API is healthy after rollback.", file=sys.stderr)
            except Exception as rollback_error:
                release_lock = False
                raise RuntimeError(f"Automatic rollback failed. Keep the deployment lock and restore from {backup}.") from rollback_error
        raise
    finally:
        if release_lock:
            ftp.rmd(LOCK_DIR)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--commit", help="Deploy an explicitly approved full commit SHA. Defaults to origin/main.")
    parser.add_argument("--package-only", action="store_true", help="Build a ZIP for the MonsterASP File Manager without uploading it.")
    args = parser.parse_args()
    if args.commit and not re.fullmatch(r"[0-9a-fA-F]{40}", args.commit):
        parser.error("--commit must be a full 40-character Git SHA")
    if not args.commit:
        git("fetch", "origin", "+refs/heads/main:refs/remotes/origin/main")
    revision = git("rev-parse", "--verify", f"{args.commit or 'origin/main'}^{{commit}}", capture=True).strip()
    output = REPO / "out" / "monsterasp"
    output.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="build-", dir=output) as staging:
        workspace = Path(staging)
        publish = workspace / "publish"
        files = build_release(revision, workspace, publish)
        archive = output / f"carpediem-api-{revision[:12]}.zip"
        candidate = workspace / archive.name
        with zipfile.ZipFile(candidate, "w", zipfile.ZIP_DEFLATED) as package:
            for name in files:
                package.write(publish / name, name)
        candidate.replace(archive)
        print(f"API package for {revision}: {archive}", flush=True)
        if args.package_only:
            return

        username = input("MonsterASP FTP login: ")
        password = getpass.getpass("MonsterASP FTP password: ")
        backup = Path(tempfile.mkdtemp(prefix="backup-", dir=output))
        # Require a trusted certificate and TLS on both the login and data channels.
        with ftplib.FTP_TLS(context=ssl.create_default_context(), timeout=30) as ftp:
            ftp.connect(FTP_HOST, 21)
            ftp.login(username, password)
            ftp.prot_p()
            deploy(ftp, publish, files, backup)
        print(f"Production API is healthy after deploying {revision}. Rollback files: {backup}")


if __name__ == "__main__":
    try:
        main()
    except (OSError, RuntimeError, subprocess.SubprocessError, ftplib.Error) as error:
        sys.exit(str(error))
