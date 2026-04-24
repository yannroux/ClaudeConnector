#!/usr/bin/env bash

set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd -- "${SCRIPT_DIR}/../.." && pwd)"

export APPSETTINGS_PATH="${APPSETTINGS_PATH:-${REPO_ROOT}/src/ClaudeConnector.McpGateway.Host/appsettings.json}"
export COMPANY_ID="${COMPANY_ID:-company-123}"
export USER_ID="${USER_ID:-user-123}"
export SCOPES="${SCOPES:-capabilities.read}"
export AUTH_SOURCE="${AUTH_SOURCE:-SaaSManaged}"
export LIFETIME_MINUTES="${LIFETIME_MINUTES:-15}"
export ISSUER="${ISSUER:-}"
export AUDIENCE="${AUDIENCE:-}"
export SIGNING_KEY="${SIGNING_KEY:-}"

TOKEN="$(python3 <<'PY'
import base64
import hashlib
import hmac
import json
import os
import sys
import time
import uuid


def b64url(data: bytes) -> str:
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode("ascii")


appsettings_path = os.environ["APPSETTINGS_PATH"]
if not os.path.exists(appsettings_path):
    print(f"appsettings file not found: {appsettings_path}", file=sys.stderr)
    sys.exit(1)

with open(appsettings_path, "r", encoding="utf-8") as handle:
    appsettings = json.load(handle)

auth = appsettings.get("Authentication", {})
issuer = os.environ["ISSUER"] or auth.get("Issuer", "")
audience = os.environ["AUDIENCE"] or auth.get("Audience", "")
signing_key = os.environ["SIGNING_KEY"] or auth.get("SigningKey", "")

if not issuer or not audience or not signing_key:
    print("Authentication issuer, audience, and signing key are required.", file=sys.stderr)
    sys.exit(1)

company_id = os.environ["COMPANY_ID"]
user_id = os.environ["USER_ID"]
scopes = os.environ["SCOPES"]
auth_source = os.environ["AUTH_SOURCE"]
lifetime_minutes = int(os.environ["LIFETIME_MINUTES"])

now = int(time.time())

header = {
    "alg": "HS256",
    "typ": "JWT",
}

payload = {
    "iss": issuer,
    "aud": audience,
    "companyId": company_id,
    "userId": user_id,
    "sub": user_id,
    "jti": uuid.uuid4().hex,
    "authSource": auth_source,
    "scope": scopes,
    "iat": now,
    "nbf": now - 60,
    "exp": now + (lifetime_minutes * 60),
}

header_part = b64url(json.dumps(header, separators=(",", ":")).encode("utf-8"))
payload_part = b64url(json.dumps(payload, separators=(",", ":")).encode("utf-8"))
signing_input = f"{header_part}.{payload_part}"
signature = hmac.new(signing_key.encode("utf-8"), signing_input.encode("ascii"), hashlib.sha256).digest()

print(f"{signing_input}.{b64url(signature)}")
PY
)"

if [[ ! -t 1 ]]; then
    printf 'MCP_TOKEN=%s\n' "${TOKEN}" >&2
fi

printf '%s\n' "${TOKEN}"
