# Sourced by setup.sh / lab.sh. On Windows (Git Bash) the tools installed by winget / their installers are often not
# on the PATH of an already open terminal, and the Python installer has no python3.exe (the WindowsApps "python3" is
# a Microsoft Store stub). Put the real ones first; elsewhere nothing changes.
case "$(uname -s)" in
  MINGW*|MSYS*|CYGWIN*)
    LAD=$(cygpath -u "${LOCALAPPDATA:-$HOME/AppData/Local}")
    for d in "$LAD"/Programs/Python/Python3*/ "$LAD"/Programs/Python/Python3*/Scripts/ \
             "/c/Program Files/7-Zip/" "$LAD"/Microsoft/WinGet/Links/ \
             "$LAD"/Microsoft/WinGet/Packages/Gyan.FFmpeg*/ffmpeg-*/bin/ \
             "/c/Program Files/Blender Foundation"/Blender*/ "/d/Blender/"; do
      [ -d "$d" ] && PATH="${d%/}:$PATH"
    done
    # python3 → the real python (a shim in a temp dir, also seen by child scripts)
    if ! python3 -c "" >/dev/null 2>&1 && command -v python >/dev/null && python -c "" >/dev/null 2>&1; then
      shim="${TMPDIR:-/tmp}/bq-shim"; mkdir -p "$shim"
      printf '#!/usr/bin/env bash\nexec python "$@"\n' > "$shim/python3"; chmod +x "$shim/python3"
      PATH="$shim:$PATH"
    fi
    export PATH
    # Python's UTF-8 mode: the tools read / print Azerbaijani text and arrows (the console code page is cp125x)
    export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
    # Unity Hub's own editors folder (Installs → location), e.g. D:\Unity\Editor
    f="$(cygpath -u "${APPDATA:-}" 2>/dev/null)/UnityHub/secondaryInstallPath.json"
    [ -f "$f" ] && HUBDIR=$(cygpath -u "$(tr -d '"' < "$f" | sed 's|\\\\|\\|g')" 2>/dev/null) ;;
esac
