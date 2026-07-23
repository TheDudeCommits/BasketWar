#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
project_root="$(cd "${script_dir}/.." && pwd)"
unity_editor="$("${script_dir}/resolve-unity.sh")"
artifact_root="${BASKETWAR_BUILD_ROOT:-${project_root}/Artifacts/macOS}"
development_build="${BASKETWAR_DEVELOPMENT_BUILD:-false}"
log_path="${project_root}/Logs/macOS-release-build.log"

mkdir -p "${artifact_root}" "$(dirname "${log_path}")"

echo "Building BasketWar universal macOS release..."
echo "Artifacts: ${artifact_root}"
echo "Development build: ${development_build}"

set +e
"${unity_editor}" \
  -batchmode \
  -nographics \
  -quit \
  -projectPath "${project_root}" \
  -executeMethod BasketWar.Build.Editor.BasketWarReleasePipeline.BuildMacOSUniversal \
  -basketWarBuildRoot "${artifact_root}" \
  -basketWarDevelopmentBuild "${development_build}" \
  -logFile "${log_path}"
exit_code=$?
set -e

if [[ ${exit_code} -ne 0 ]]; then
  echo "BasketWar macOS build failed with exit code ${exit_code}." >&2
  echo "Log: ${log_path}" >&2
  tail -n 160 "${log_path}" >&2 || true
  exit "${exit_code}"
fi

echo "BasketWar macOS release artifacts:"
find "${artifact_root}" -maxdepth 1 -type f -print | sort
