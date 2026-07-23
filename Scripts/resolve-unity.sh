#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
project_root="$(cd "${script_dir}/.." && pwd)"
unity_version="$(awk '/^m_EditorVersion: / { print $2; exit }' "${project_root}/ProjectSettings/ProjectVersion.txt")"

if [[ -z "${unity_version}" ]]; then
  echo "Could not read m_EditorVersion from ProjectSettings/ProjectVersion.txt." >&2
  exit 1
fi

unity_editor="${BASKETWAR_UNITY_PATH:-/Applications/Unity/Hub/Editor/${unity_version}/Unity.app/Contents/MacOS/Unity}"
if [[ ! -x "${unity_editor}" ]]; then
  echo "Unity ${unity_version} was not found at '${unity_editor}'." >&2
  echo "Install that editor, or set BASKETWAR_UNITY_PATH to the Unity executable." >&2
  exit 1
fi

printf '%s\n' "${unity_editor}"
