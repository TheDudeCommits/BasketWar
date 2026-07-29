#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
project_root="$(cd "${script_dir}/.." && pwd)"
expected_unity_version="6000.5.4f1"

cd "${project_root}"

actual_unity_version="$(awk '/^m_EditorVersion: / { print $2; exit }' ProjectSettings/ProjectVersion.txt)"
if [[ "${actual_unity_version}" != "${expected_unity_version}" ]]; then
  echo "Expected Unity ${expected_unity_version}, found '${actual_unity_version}'." >&2
  exit 1
fi

while IFS= read -r -d '' json_file; do
  python3 -m json.tool "${json_file}" >/dev/null
done < <(find Packages Assets -type f \( -name '*.json' -o -name '*.asmdef' \) -print0)

required_files=(
  "Assets/BasketWar/Scripts/Editor/BasketWarSceneGenerator.cs"
  "Assets/BasketWar/Scripts/Build/Editor/BasketWar.Build.Editor.asmdef"
  "Assets/BasketWar/Scripts/Build/Editor/AssemblyInfo.cs"
  "Assets/BasketWar/Scripts/Build/Editor/BasketWarReleasePipeline.cs"
  "Assets/BasketWar/Tests/BuildEditMode/BasketWar.Tests.Build.EditMode.asmdef"
  "Assets/BasketWar/Tests/BuildEditMode/ReleaseProcessSecurityTests.cs"
  ".github/dependabot.yml"
  ".github/workflows/release.yml"
  ".github/workflows/validate.yml"
  "Scripts/resolve-unity.sh"
  "Scripts/validate-unity.sh"
  "Scripts/build-macos.sh"
)

for required_file in "${required_files[@]}"; do
  if [[ ! -f "${required_file}" ]]; then
    echo "Missing required file: ${required_file}" >&2
    exit 1
  fi
done

if ! grep -Eq 'public static void GenerateAll\(' \
  Assets/BasketWar/Scripts/Editor/BasketWarSceneGenerator.cs; then
  echo "The public BasketWarSceneGenerator.GenerateAll entry point is missing." >&2
  exit 1
fi

if ! grep -q 'com.amirthedude69.basketwar' \
  Assets/BasketWar/Scripts/Build/Editor/BasketWarReleasePipeline.cs; then
  echo "The expected release bundle identifier is missing." >&2
  exit 1
fi

release_pipeline="Assets/BasketWar/Scripts/Build/Editor/BasketWarReleasePipeline.cs"
release_workflow=".github/workflows/release.yml"

if grep -Eq '\bArguments[[:space:]]*=' "${release_pipeline}"; then
  echo "Release subprocesses must use ProcessStartInfo.ArgumentList, not a joined Arguments string." >&2
  exit 1
fi

if ! grep -q 'startInfo.ArgumentList.Add(argument)' "${release_pipeline}" ||
   ! grep -q 'UseShellExecute = false' "${release_pipeline}"; then
  echo "The structured, shell-free release subprocess boundary is missing." >&2
  exit 1
fi

if grep -Eq 'uses:[[:space:]]+game-ci/(unity-test-runner|unity-builder)@v4([[:space:]#]|$)' \
  "${release_workflow}"; then
  echo "GameCI actions must be pinned to immutable full commit SHAs." >&2
  exit 1
fi

for action in unity-test-runner unity-builder; do
  if ! grep -Eq "uses:[[:space:]]+game-ci/${action}@[0-9a-f]{40}([[:space:]#]|$)" \
    "${release_workflow}"; then
    echo "game-ci/${action} is not pinned to a full commit SHA." >&2
    exit 1
  fi
done

while IFS= read -r action_reference; do
  if [[ ! "${action_reference}" =~ uses:[[:space:]]+[^[:space:]@]+@[0-9a-f]{40}([[:space:]]|#|$) ]]; then
    echo "Every remote action must be pinned to a full commit SHA: ${action_reference}" >&2
    exit 1
  fi
done < <(grep -Eh '^[[:space:]]*uses:[[:space:]]+' .github/workflows/*.yml)

bash -n Scripts/resolve-unity.sh
bash -n Scripts/validate-unity.sh
bash -n Scripts/build-macos.sh
bash -n Scripts/ci-static-check.sh

echo "Static repository validation passed. Unity compilation, tests, and builds were not executed."
