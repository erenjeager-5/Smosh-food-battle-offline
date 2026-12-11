"""Package a Food Battle mod as a code-free add-on APK.

usage: pack_mod.py <mod folder> <out.apk>

<mod folder> must contain mod.json and the AssetBundles (*.bundle) built by FBModBuilder.
Everything goes into assets/ uncompressed so the game can read the bundles in place.
"""
import json
import os
import shutil
import subprocess
import sys
import tempfile
from xml.sax.saxutils import escape

PORT = os.environ.get("FB_PORT") or os.path.dirname(os.path.dirname(os.path.abspath(__file__)))  # folder holding ripped/, tools/ and mod_src/
ANDROID = os.path.join(PORT, "tools", "Unity6000.0.85f2", "Editor", "Data", "PlaybackEngines", "AndroidPlayer")
BT = os.path.join(ANDROID, "SDK", "build-tools", "36.0.0")
JAR = os.path.join(ANDROID, "SDK", "platforms", "android-35", "android.jar")
KEYSTORE = os.environ.get("FB_KEYSTORE", os.path.join(PORT, "keys", "foodbattle.keystore"))
KS_ALIAS = os.environ.get("FB_KS_ALIAS", "foodbattle")
KS_PASS = os.environ["FB_KS_PASS"]  # keystore password; never commit it

MANIFEST = """<?xml version="1.0" encoding="utf-8"?>
<manifest xmlns:android="http://schemas.android.com/apk/res/android"
    package="{package}" android:versionCode="{code}" android:versionName="{version}">
    <application android:label="{label}" android:hasCode="false" android:allowBackup="false">
        <meta-data android:name="foodbattle.mod" android:value="1" />
        <meta-data android:name="foodbattle.mod.id" android:value="{id}" />
    </application>
</manifest>
"""


def run(*args):
    env = dict(os.environ, JAVA_HOME=os.path.join(ANDROID, "OpenJDK"))
    subprocess.run(args, check=True, env=env)


def main(src, out):
    mod = json.load(open(os.path.join(src, "mod.json"), encoding="utf-8"))
    major, minor, *_ = (mod["version"] + ".0.0").split(".")
    tmp = tempfile.mkdtemp()
    try:
        assets = os.path.join(tmp, "assets")
        os.makedirs(assets)
        for f in os.listdir(src):
            if f == "mod.json" or f.endswith(".bundle"):
                shutil.copy(os.path.join(src, f), assets)
        manifest = os.path.join(tmp, "AndroidManifest.xml")
        with open(manifest, "w", encoding="utf-8") as fh:
            fh.write(MANIFEST.format(package="com.smosh.foodbattle.mod." + mod["id"], code=int(major) * 100 + int(minor),
                                     version=mod["version"], label=escape("Food Battle mod: " + mod["name"]), id=mod["id"]))
        unsigned = os.path.join(tmp, "unsigned.apk")
        aligned = os.path.join(tmp, "aligned.apk")
        run(os.path.join(BT, "aapt2.exe"), "link", "-o", unsigned, "-I", JAR, "--manifest", manifest, "-A", assets,
            "--min-sdk-version", "23", "--target-sdk-version", "35", "-0", "bundle", "-0", "json")
        run(os.path.join(BT, "zipalign.exe"), "-f", "-p", "16", unsigned, aligned)
        run(os.path.join(BT, "apksigner.bat"), "sign", "--ks", KEYSTORE, "--ks-pass", "env:FB_KS_PASS",
            "--ks-key-alias", KS_ALIAS, "--key-pass", "env:FB_KS_PASS", "--out", out, aligned)
        print("wrote", out, os.path.getsize(out) // 1024, "KB")
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
