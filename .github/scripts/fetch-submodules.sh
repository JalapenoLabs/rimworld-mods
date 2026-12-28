#!/usr/bin/env bash
# fetch-submodules.sh: fetch the named submodules, retrying a download that stalls.
#
# Called from callable-build-mod.yml and release.yml after checkout.
# Usage: bash .github/scripts/fetch-submodules.sh <path>...
#
# A path that is not a submodule (a mod kept in-tree) is skipped, so callers can
# pass a mod's folder without knowing which kind it is.
#
# This replaces the "submodules" option of actions/checkout for two reasons:
#   - That option fetches every submodule, while a job needs one or two of them.
#   - It has no time limit. GitHub occasionally accepts a fetch and never sends the
#     data, which used up the whole job timeout instead of being retried.

set -euo pipefail

ATTEMPTS=3
# A healthy fetch of RimworldForCICD, the largest submodule, takes about 30 seconds.
ATTEMPT_LIMIT=3m

# actions/checkout keeps the SSH key in this repo's own config, which submodule clones do not read.
if checkout_ssh_command="$(git config --local core.sshCommand)"; then
  export GIT_SSH_COMMAND="$checkout_ssh_command"
fi

git_dir="$(git rev-parse --git-dir)"
submodule_paths="$(git config --file .gitmodules --get-regexp '^submodule\..*\.path$' | awk '{ print $2 }')"

fetch_submodule() {
  local path="$1"
  local attempt

  for ((attempt = 1; attempt <= ATTEMPTS; attempt++)); do
    if timeout --kill-after=10s "$ATTEMPT_LIMIT" git submodule update --init --depth 1 -- "$path"; then
      return 0
    fi

    echo "::warning title=Submodule fetch failed::$path, attempt $attempt of $ATTEMPTS"
    # An interrupted clone leaves a partial copy behind that would break the next attempt.
    git submodule deinit --force -- "$path"
    rm -rf "$git_dir/modules/$path"
  done

  echo "::error title=Submodule fetch failed::Gave up on $path after $ATTEMPTS attempts."
  return 1
}

for path in "$@"; do
  if grep -qxF "$path" <<< "$submodule_paths"; then
    fetch_submodule "$path"
  else
    echo "$path is not a submodule, nothing to fetch."
  fi
done
