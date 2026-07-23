#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
project_root="$(cd "${script_dir}/.." && pwd)"
unity_editor="$("${script_dir}/resolve-unity.sh")"
requested_mode="${1:-all}"
normalized_mode="$(printf '%s' "${requested_mode}" | tr '[:upper:]' '[:lower:]')"
result_root="${project_root}/Artifacts/TestResults"
log_root="${project_root}/Logs"

mkdir -p "${result_root}" "${log_root}"

run_test_mode() {
  local test_platform="$1"
  local result_path="${result_root}/${test_platform}.xml"
  local log_path="${log_root}/${test_platform}-tests.log"

  echo "Running Unity ${test_platform} tests..."
  set +e
  "${unity_editor}" \
    -batchmode \
    -nographics \
    -projectPath "${project_root}" \
    -runTests \
    -testPlatform "${test_platform}" \
    -testResults "${result_path}" \
    -logFile "${log_path}"
  local exit_code=$?
  set -e

  if [[ ${exit_code} -ne 0 ]]; then
    echo "Unity ${test_platform} tests failed with exit code ${exit_code}." >&2
    echo "Log: ${log_path}" >&2
    tail -n 120 "${log_path}" >&2 || true
    return "${exit_code}"
  fi

  echo "Unity ${test_platform} tests passed. Results: ${result_path}"
}

case "${normalized_mode}" in
  all)
    run_test_mode EditMode
    run_test_mode PlayMode
    ;;
  editmode)
    run_test_mode EditMode
    ;;
  playmode)
    run_test_mode PlayMode
    ;;
  *)
    echo "Usage: $0 [all|editmode|playmode]" >&2
    exit 2
    ;;
esac
