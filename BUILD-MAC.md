# Mac build (IFix menu)

This package retains all original project files. Only `menu/source/build.cjs` and
`menu/source/test.cjs` were edited for macOS support, plus this guide and `menu/build-mac.sh`.
Windows paths remain unchanged on Windows. The macOS path uses Homebrew `csc` and
runs generated `.exe` files with `mono`.

## Setup (Terminal)

Install Homebrew from https://brew.sh if not already installed, then:

```sh
brew install node mono
node -v
csc -help | head
mono --version
```

Unzip this archive, open a Terminal in its extracted `menu` directory, and run:

```sh
zsh build-mac.sh
```

Equivalent commands from the parent directory:

```sh
node menu/source/build.cjs menu/toolchain
node menu/source/package.cjs
node menu/source/test.cjs --quick
```

Output: `menu/source/dist/Assembly-CSharp-patch.bytes`.

## Limitations

This is a **port of the build launcher**, not a verified macOS binary build.
`csc` from Mono may generate IL different from the Windows .NET Framework CSC
used by the original project, so IFix translation and quick tests may fail.
If the compiler or IFix translator reports an error, use the original archive on
a Windows VM, or compare Windows-produced output before deploying. No code or
in-game functionality has been tested on an iPhone by this change.

## Test alignment note (Aurora logo)

The UI selects `MzTexLogo ?? MzBadgeTexture` for the floating launcher. Three
offline test assertions previously checked only the old `MzBadgeTexture` and
could falsely fail when the updated logo rendered. These *test-only* assertions
now check the actual selected texture (or the explicit `A` fallback for the
visibility helper). The original asset integrity checks remain intact.

No production C# sources, IFix patch data, licensing or gameplay logic were
changed. The macOS build and runtime tests have **not** been re-run on a Mac.
