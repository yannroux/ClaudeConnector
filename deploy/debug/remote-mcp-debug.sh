#!/usr/bin/env bash

set -euo pipefail

: "${MCP_URL:?Set MCP_URL to the remote MCP endpoint, for example https://gateway.example.com/mcp}"
: "${MCP_TOKEN:?Set MCP_TOKEN to a bearer token, for example: export MCP_TOKEN=\"\$(bash deploy/debug/generate-local-debug-token.sh)\"}"

CLIENT_NAME="${CLIENT_NAME:-remote-debug-client}"
CLIENT_VERSION="${CLIENT_VERSION:-1.0.0}"
MESSAGE="${MESSAGE:-debug-from-remote}"
ORIGIN="${ORIGIN:-}"
CURL_INSECURE="${CURL_INSECURE:-false}"

build_headers() {
    local -a headers=(
        -H "Authorization: Bearer ${MCP_TOKEN}"
        -H "Accept: application/json, text/event-stream"
        -H "Content-Type: application/json"
    )

    if [[ -n "${ORIGIN}" ]]; then
        headers+=(-H "Origin: ${ORIGIN}")
    fi

    printf '%s\n' "${headers[@]}"
}

post_mcp() {
    local payload="$1"
    mapfile -t headers < <(build_headers)
    local -a curl_args=(-sS -N)

    if [[ "${CURL_INSECURE}" == "true" ]]; then
        curl_args+=(-k)
    fi

    curl "${curl_args[@]}" \
        "${headers[@]}" \
        --data "${payload}" \
        "${MCP_URL}"

    printf '\n'
}

initialize_payload=$(cat <<JSON
{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26","capabilities":{},"clientInfo":{"name":"${CLIENT_NAME}","version":"${CLIENT_VERSION}"}}}
JSON
)

list_tools_payload=$(cat <<JSON
{"jsonrpc":"2.0","id":2,"method":"tools/list","params":{}}
JSON
)

call_echo_payload=$(cat <<JSON
{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"tenant.echo","arguments":{"message":"${MESSAGE}"}}}
JSON
)

call_health_payload=$(cat <<JSON
{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"tenant.health","arguments":{}}}
JSON
)

printf '== initialize ==\n'
post_mcp "${initialize_payload}"

printf '\n== tools/list ==\n'
post_mcp "${list_tools_payload}"

printf '\n== tools/call tenant.echo ==\n'
post_mcp "${call_echo_payload}"

printf '\n== tools/call tenant.health ==\n'
post_mcp "${call_health_payload}"

printf '\n== walkthrough note ==\n'
printf 'Operator-free first success is complete when initialize, tools/list, tenant.echo, and tenant.health all succeed.\n'
printf 'Retry/idempotency note: the first release supports safe retries for the current read-oriented starter capabilities only; explicit idempotency keys and replay deduplication are deferred.\n'
