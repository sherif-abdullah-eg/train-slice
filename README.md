# TrainSlice - Unity pipeline proof

Goal of this repo: prove that a signed Android APK can be built from a Unity 6.7 URP project
without a desktop, so the Cairo-Alexandria train sim has a build path before anything is bought.

The build itself is a cube on a plane that slowly turns, with a camera and a directional light.
If that APK installs and the cube turns on Sherif's Honor, the pipeline is proven.

## Versions (verified 15 Dec 2026)

- Unity 6000.7.0f1, the current LTS, released 9 Dec 2026
  (https://unity.com/blog/unity-6.7-lts-is-now-available, https://endoflife.date/unity)
- Build image: `unityci/editor:ubuntu-6000.7.0f1-android-4.0.0`, 8.3 GB compressed, published
  9 Dec 2026 16:45 UTC - the same day as the release
- URP: installed at build time with `PackageManager.Client.Add("com.unity.render-pipelines.universal")`
  so the version resolves to whatever 6000.7 ships, instead of pinning a number by hand
- Android: Mono scripting backend, ARM64, min SDK 26, target SDK auto

## Why a container instead of editor + Android module

Unity's own release metadata for 6000.7.0f1 lists the Linux Android Build Support module with a
**macOS .pkg URL**, and the Linux tarball that the same naming convention implies returns 404:

```
https://download.unity3d.com/download_unity/ea2b73bb28cf/MacEditorTargetInstaller/UnitySetup-Android-Support-for-Editor-6000.7.0f1.pkg   (200, 2.56 GB, a .pkg)
https://download.unity3d.com/download_unity/ea2b73bb28cf/LinuxEditorTargetInstaller/UnitySetup-Android-Support-for-Editor-6000.7.0f1.tar.xz  (404)
```

So a scripted "download the editor, unpack the Android module" install is broken for this release
right now. The GameCI image already contains editor + Android + JDK + NDK + SDK, so we use it.
Linux editor alone is 4.17 GB to download, 9.36 GB installed, before the ~5 GB Android module.

## Two things this needs from Sherif (both free)

1. A GitHub account, so the free Actions runner (4 vCPU, 16 GB RAM) can run the build.
   Private-repo minutes are free up to 2,000 a month; one build here is roughly 10-15 minutes.
2. A Unity account with a free Personal licence. Headless activation uses the Editor's bundled
   licensing client:

   ```
   Unity.Licensing.Client --activate-ulf --username <email> --password <password> --include-personal
   ```

   The old `.alf`/`.ulf` manual activation page now refuses Personal seats (Enterprise/Industry only).
   The licence binds to the hostname and `/etc/machine-id`, and in one documented pipeline it did
   not survive 24 hours, so it is activated per build, not once.
   Sources: https://gist.github.com/NYDJustin/ebf065b89f48e2f22585faaae3b22381 ,
   https://www.tytarenkoagency.com/blog/a-unity-editor-inside-the-agent-container-how-our-fleet-shipped-its-first-game

## Running it

GitHub Actions (route B): push to `main` or trigger `build-apk` manually. Needs repo secrets
`UNITY_EMAIL`, `UNITY_PASSWORD`, and once a licence exists, `UNITY_LICENSE`. Signing secrets are
`ANDROID_KEYSTORE_PATH`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`.

Rented VM (route A): `scripts/build-on-vm.sh` on any Linux box with docker and 8 GB+ RAM. Hetzner
CX32 (4 vCPU / 8 GB / 80 GB) is enough; the image plus project needs ~25 GB of disk.

Both routes run the same `scripts/ci-build.sh`.

## What is not done yet

- No build has run. Nothing is proven until an APK exists and installs.
- Signing key not generated yet. The first successful run should generate one keystore and keep it,
  because an APK signed with a different key cannot install over the previous one - the same trap
  that bit the cafe builds. Store the keystore in the vault and as a private backup.
- No 3D assets, no train models, no commission. That is all downstream of this proof.
