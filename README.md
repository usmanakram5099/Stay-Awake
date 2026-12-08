# Stay Awake

Stay Awake adds a sun/moon button to the right side of the Ubuntu GNOME top bar. Click the moon to pause automatic suspend. Click the sun to restore your normal power behavior. The screen can still blank and lock normally. Stay Awake starts off with each new Shell session.

## Install on Ubuntu

Use the `.deb` on Ubuntu Desktop with GNOME Shell 46–51 and the .NET 10 runtime available to APT. The package targets Ubuntu 24.04 LTS and 26.04 LTS. Other Ubuntu releases with the listed dependencies can use the same package. The native panel integration requires GNOME.

From the folder containing the downloaded package, run:

```sh
sudo apt install ./stay-awake_1.0.0_all.deb
```

Log out and back in to let GNOME discover the extension. Then enable it once from a terminal in your Ubuntu desktop session:

```sh
gnome-extensions enable stay-awake@stay-awake.local
```

If GNOME still reports that the extension is unavailable or disabled, open the Extensions app and check that extensions are enabled globally and that Stay Awake is on. Installation is system-wide. Each user enables the extension in their own session.

## Remove

```sh
gnome-extensions disable stay-awake@stay-awake.local
sudo apt remove stay-awake
```

## Build from Git

Commit the contents of this directory to your Git repository. On a build machine with the .NET 10 SDK and Debian packaging tools, run:

```sh
sudo apt install dotnet-sdk-10.0 dpkg
./build-deb.sh
```

The build writes `dist/stay-awake_1.0.0_all.deb`. The package contains architecture-neutral .NET assemblies and uses the distro runtime at installation. You can set `PACKAGE_MAINTAINER` to your name and email before building a release.

The C# helper holds GNOME's session suspend inhibitor over D-Bus. The GJS extension starts it when you toggle Stay Awake on and tells it to release the inhibitor when you toggle off. The session bus also releases the inhibitor if the helper exits unexpectedly.

If the icon returns to the moon unexpectedly, check the GNOME Shell session log from a terminal:

```sh
journalctl --user -b | grep -i 'stay awake'
```
# Stay-Awake
