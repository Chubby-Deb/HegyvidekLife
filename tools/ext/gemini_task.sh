#!/bin/zsh
# Run one bounded Gemini (Antigravity CLI) task headless. Verified 2026-11-18 by the edu PM.
# Usage: tools/ext/gemini_task.sh <model> <output_dir> <prompt_file> [timeout_seconds]
#   model: gemini-3.8-flash-high (scout, critic, research) | gemini-3.8-flash-medium|low (bulk). Owner decision 2026-11-24: Flash is fine (Hydrogen/Argon no longer offered).
#   Never a claude-* or gpt-oss-* model: those would put the load back on Claude/OpenAI.
# Gemini runs sandboxed (terminal restrictions) with its workspace limited to <output_dir>; tool prompts are auto-approved
# because headless mode cannot ask. It writes only inside <output_dir>. Log: <output_dir>/gemini_<time>.log
set -u
model=$1; out=$2; pf=$3; t=${4:-1800}
case $model in gemini-*) ;; *) echo "refused: only gemini-* models" >&2; exit 1;; esac
mkdir -p "$out"; cd "$out" || exit 1
log="$out/gemini_$(date +%Y%m%d-%H%M%S).log"
perl -e "alarm $((t+60)); exec @ARGV" /Applications/Gemini.app/Contents/Helpers/agy \
  --model "$model" --print-timeout "${t}s" --sandbox --dangerously-skip-permissions --add-dir "$out" \
  -p "$(cat "$pf")

Rules: write output files only inside $out. Cite a source URL or DOI for every factual line. If something cannot be sourced, leave it out and say so. When finished, reply DONE plus the list of files written." >"$log" 2>&1
rc=$?
grep -q -i "usage limit\|quota\|rate limit\|resource_exhausted" "$log" && { echo "QUOTA: see $log"; exit 4; }
echo "exit=$rc log=$log"; tail -5 "$log"; exit $rc
