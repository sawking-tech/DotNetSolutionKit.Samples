#!/usr/bin/env bash
#
# Backfills the missing version reports of one sample branch:
#
#   ./backfill.sh <branch> [version ...]
#
# For each version the branch has no covered report of, oldest first: a version with a report whose last
# run has no coverage counts as missing too. The branch is generated from that release (generate.sh),
# replaced with the generation, and the push's CI run and its report are waited out, then the next
# version. A version whose template does not know the branch's flags fails the
# generation: it is logged and skipped. Then the branch is regenerated from the newest release, so it
# ends there rather than on the newest backfilled version, and the newest report gets the coverage an
# older run left out. Without versions, every stable release on nuget.org is a candidate.
#
# The reports of earlier runs stay on the branch; the push uses the deploy key through GIT_SSH_COMMAND,
# as the regeneration does, so the workflows the push starts run.
set -uo pipefail

branch="$1"; shift || { echo "usage: backfill.sh <branch> [version ...]" >&2; exit 1; }
repo="${GITHUB_REPOSITORY:-sawking-tech/DotNetSolutionKit.Samples}"
template_repo="${TEMPLATE_REPO:-sawking-tech/DotNetSolutionKit}"
here="$(cd "$(dirname "$0")" && pwd)"
sample="$RUNNER_TEMP/sample"
wait_minutes="${WAIT_MINUTES:-60}"

if [ "$#" -gt 0 ]; then
    versions="$1"
else
    # The versions are the tags of the template's repository: a release is what carried a v<version> tag.
    versions=$(git ls-remote --tags --refs "https://github.com/$template_repo.git" 'v*' \
        | sed 's|.*refs/tags/v||' | grep -E '^[0-9]+\.[0-9]+\.[0-9]+$' | sort -V | paste -sd' ')
fi
# Releases older than the branch's oldest "since" have no commands for it (variants.json): skip them
# before each one's template is fetched and installed.
since=$(jq -r --arg b "$branch" '[.[] | select(.branch == $b) | .generate[].since] | min // empty' "$here/variants.json" | tr -d '\r')
if [ -n "$since" ]; then
    kept=""
    for version in $versions; do
        [ "$(printf '%s\n%s\n' "$since" "$version" | sort -V | head -1)" = "$since" ] && kept="$kept $version"
    done
    versions=$kept
fi
echo "$branch: candidates $versions"

replace() {
    local version="$1" key="$RUNNER_TEMP/deploy_key"
    printf '%s\n' "$DEPLOY_KEY" > "$key" && chmod 600 "$key"
    export GIT_SSH_COMMAND="ssh -i $key -o IdentitiesOnly=yes -o StrictHostKeyChecking=accept-new"
    git clone -q "git@github.com:$repo.git" "$RUNNER_TEMP/branch"
    cd "$RUNNER_TEMP/branch"
    # The exact ref: a bare name matches by its tail, and a pull request's branch such as feat/full-alt
    # would pass for full-alt.
    if git ls-remote --exit-code origin "refs/heads/$branch" >/dev/null; then
        git checkout -q "$branch"
    else
        git checkout -q --orphan "$branch"
    fi
    git rm -rqf . 2>/dev/null || true
    # The reports of earlier runs stay: they are the branch's history, which the site shows.
    git checkout -q HEAD -- reports 2>/dev/null || true
    cp -a "$sample/." .
    git add -A
    git -c user.name="github-actions[bot]" -c user.email="41898282+github-actions[bot]@users.noreply.github.com" \
        commit -qm "Generated from DotNetSolutionKit v$version"
    git push -q origin "$branch"
    git rev-parse HEAD
}

# One checking run, its conclusion reached and its report on the branch, before the next version:
# the report of a version a later step overwrites must exist first.
wait_ci() {
    local sha="$1" version="$2" deadline=$((SECONDS + wait_minutes * 60)) run
    while :; do
        run=$(gh run list --branch "$branch" --workflow ci.yml --json databaseId,headSha,conclusion \
            -q ".[] | select(.headSha == \"$sha\")" -L 1)
        if [ -n "$run" ] && [ "$(jq -r .conclusion <<< "$run")" ] && [ "$(jq -r .conclusion <<< "$run")" != "null" ]; then
            echo "$branch $version: CI $(jq -r .conclusion <<< "$run") (run $(jq -r .databaseId <<< "$run"))"
            break
        fi
        if [ "$SECONDS" -ge "$deadline" ]; then
            echo "$branch $version: no CI conclusion in $wait_minutes minutes; the next version waits for a hand" >&2
            return 1
        fi
        sleep 60
    done
    while :; do
        runs=$(gh api "repos/$repo/contents/reports/$branch/$version.json?ref=$branch" -q .content 2>/dev/null | tr -d ' \n' | base64 -d 2>/dev/null | jq -r '[.runs[].commit] | join(" ")' 2>/dev/null || true)
        if grep -q "$sha" <<< "$runs"; then
            echo "$branch $version: report is on the branch"
            break
        fi
        if [ "$SECONDS" -ge "$deadline" ]; then
            echo "$branch $version: the report did not arrive in $wait_minutes minutes; the next version waits for a hand" >&2
            return 1
        fi
        sleep 60
    done
}

for version in $versions; do
    report=$(gh api "repos/$repo/contents/reports/$branch/v$version.json?ref=$branch" -q .content 2>/dev/null | tr -d ' \n' | base64 -d 2>/dev/null || true)
    if [ -n "$report" ] && [ "$(jq -r '.runs[-1].coverage // "null"' <<< "$report")" != "null" ]; then
        echo "$branch: v$version is reported and covered"
        continue
    fi
    if [ -n "$report" ]; then
        echo "$branch: v$version is reported without coverage; regenerating for a covered run"
    else
        echo "$branch: generating from v$version"
    fi
    rm -rf "$sample" "$RUNNER_TEMP/branch"
    if ! bash "$here/generate.sh" "v$version" "$branch" "$sample"; then
        echo "$branch: v$version does not generate the branch; skipped" >&2
        continue
    fi
    sha=$(replace "$version") || exit 1
    wait_ci "$sha" "v$version" || exit 1
    cd "$here"
done

# The branch ends on the newest release, not on the newest backfilled one; a fresh run of its CI also
# gives the newest report the coverage an older run left out.
latest=$(printf '%s\n' $versions | sort -V | tail -1)
tip=$(gh api -q .content "repos/$repo/contents/template-version?ref=$branch" 2>/dev/null | base64 -d | tr -d '\r\n')
covered=$(gh api -q .content "repos/$repo/contents/reports/$branch/v$latest.json?ref=$branch" 2>/dev/null \
    | base64 -d | jq '[.runs[-1].coverage.line, .runs[-1].coverage.branch] | all(. != null)')
if [ "$tip" = "v$latest" ] && [ "$covered" = true ]; then
    echo "$branch: v$latest is on the branch and covered"
else
    echo "$branch: regenerating from v$latest"
    rm -rf "$sample" "$RUNNER_TEMP/branch"
    bash "$here/generate.sh" "v$latest" "$branch" "$sample" || exit 1
    sha=$(replace "$latest") || exit 1
    wait_ci "$sha" "v$latest" || exit 1
    cd "$here"
fi
echo "$branch: backfilled"
