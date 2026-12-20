#!/usr/bin/env bash
# scripts/test-e2e.sh — E2E-тесты ВышМаркет
# Требует: curl, python3, docker
# Использование: ./scripts/test-e2e.sh
# Порты можно переопределить: PAY=http://localhost:5001 ORD=http://localhost:5002 ./scripts/test-e2e.sh

set -uo pipefail

PAY="${PAY:-http://localhost:5001}"
ORD="${ORD:-http://localhost:5002}"
RABBIT="${RABBIT:-http://localhost:15672}"
RABBIT_AUTH="${RABBIT_AUTH:-guest:guest}"

USER_ID=$(python3 -c "import uuid; print(uuid.uuid4())")
USER_NOACC=$(python3 -c "import uuid; print(uuid.uuid4())")
USER2=$(python3 -c "import uuid; print(uuid.uuid4())")

PASS=0
FAIL=0

pass() { printf "  \033[32m✓\033[0m %s\n" "$*"; PASS=$((PASS+1)); }
fail() { printf "  \033[31m✗\033[0m %s\n" "$*"; FAIL=$((FAIL+1)); }

expect_code() {
  local name="$1" expected="$2" actual="$3"
  if [ "$actual" = "$expected" ]; then pass "$name → $expected"
  else fail "$name → $actual (expected $expected)"; fi
}

expect_eq() {
  local name="$1" expected="$2" actual="$3"
  if [ "$expected" = "$actual" ]; then pass "$name = $actual"
  else fail "$name = $actual (expected $expected)"; fi
}

jget() {
  python3 -c "import sys,json,decimal; d=json.load(sys.stdin, parse_float=decimal.Decimal); print(d.get('$1',''))"
}

wait_status() {
  local order_id="$1" expected="$2" user="$3"
  local st=""
  for i in $(seq 1 15); do
    st=$(curl -s "$ORD/orders/$order_id" -H "X-User-Id: $user" | jget status)
    if [ "$st" = "$expected" ]; then echo "$st"; return 0; fi
    sleep 1
  done
  echo "$st"; return 1
}

echo "=== PaymentsService + OrdersService E2E ==="
echo "  user      : $USER_ID"
echo "  user-noacc: $USER_NOACC"
echo "  user2     : $USER2"
echo

# ── 1. Health ────────────────────────────────────────────
echo "[1] Health"
expect_code "payments /health" 200 "$(curl -s -o /dev/null -w %{http_code} $PAY/health)"
expect_code "orders   /health" 200 "$(curl -s -o /dev/null -w %{http_code} $ORD/health)"
echo

# ── 2. RabbitMQ: consumers attached ──────────────────────
echo "[2] RabbitMQ: consumers"
for q in orders.payment.requested payments.payment.processed; do
  c=$(curl -s -u "$RABBIT_AUTH" "$RABBIT/api/queues/%2F/$q" 2>/dev/null | jget consumers)
  expect_eq "queue $q consumers" 1 "${c:-0}"
done
echo

# ── 3. Payments: create + deposit ────────────────────────
echo "[3] Payments: create + deposit"
expect_code "create account" 201 \
  "$(curl -s -o /dev/null -w %{http_code} -X POST $PAY/api/accounts -H "X-User-Id: $USER_ID")"
expect_code "duplicate account → 409" 409 \
  "$(curl -s -o /dev/null -w %{http_code} -X POST $PAY/api/accounts -H "X-User-Id: $USER_ID")"
expect_code "deposit 100" 200 \
  "$(curl -s -o /dev/null -w %{http_code} -X POST $PAY/api/accounts/deposit \
     -H "X-User-Id: $USER_ID" -H 'Content-Type: application/json' -d '{"amount":100}')"
bal=$(curl -s $PAY/api/accounts/balance -H "X-User-Id: $USER_ID" | jget balance)
expect_eq "balance after deposit" "100.00" "$bal"
echo

# ── 4. E2E success ───────────────────────────────────────
echo "[4] E2E: order → FINISHED"
oj=$(curl -s -X POST $ORD/orders -H "X-User-Id: $USER_ID" -H 'Content-Type: application/json' \
  -d '{"amount":30,"description":"Success test"}')
ORDER_ID=$(echo "$oj" | jget id)
echo "  order id: $ORDER_ID"
st=$(wait_status "$ORDER_ID" FINISHED "$USER_ID" || true)
expect_eq "order status" FINISHED "$st"
bal=$(curl -s $PAY/api/accounts/balance -H "X-User-Id: $USER_ID" | jget balance)
expect_eq "balance after 30" "70.00" "$bal"
echo

# ── 5. E2E insufficient funds ────────────────────────────
echo "[5] E2E: insufficient funds → CANCELLED"
oj=$(curl -s -X POST $ORD/orders -H "X-User-Id: $USER_ID" -H 'Content-Type: application/json' \
  -d '{"amount":100000,"description":"Too expensive"}')
ORDER_FAIL_ID=$(echo "$oj" | jget id)
st=$(wait_status "$ORDER_FAIL_ID" CANCELLED "$USER_ID" || true)
expect_eq "order status" CANCELLED "$st"
bal=$(curl -s $PAY/api/accounts/balance -H "X-User-Id: $USER_ID" | jget balance)
expect_eq "balance unchanged" "70.00" "$bal"
echo

# ── 6. E2E no account ────────────────────────────────────
echo "[6] E2E: no account → CANCELLED"
oj=$(curl -s -X POST $ORD/orders -H "X-User-Id: $USER_NOACC" -H 'Content-Type: application/json' \
  -d '{"amount":10,"description":"No account"}')
ORDER_NOACC_ID=$(echo "$oj" | jget id)
st=$(wait_status "$ORDER_NOACC_ID" CANCELLED "$USER_NOACC" || true)
expect_eq "order status" CANCELLED "$st"
echo

# ── 7. Idempotency: same orderId, new messageId ──────────
echo "[7] Idempotency: same orderId, new messageId → no debit"
before=$(curl -s $PAY/api/accounts/balance -H "X-User-Id: $USER_ID" | jget balance)
NEW_MSG=$(python3 -c "import uuid; print(uuid.uuid4())")
payload="{\"messageId\":\"$NEW_MSG\",\"orderId\":\"$ORDER_ID\",\"userId\":\"$USER_ID\",\"amount\":30.00,\"occurredAt\":\"2026-12-20T12:05:00Z\"}"
esc=$(python3 -c "import json,sys; print(json.dumps(sys.argv[1]))" "$payload")
curl -s -u "$RABBIT_AUTH" -X POST "$RABBIT/api/exchanges/%2F/payments/publish" \
  -H 'Content-Type: application/json' \
  -d "{\"properties\":{\"content_type\":\"application/json\",\"delivery_mode\":2},\"routing_key\":\"orders.payment.requested\",\"payload\":$esc,\"payload_encoding\":\"string\"}" > /dev/null
sleep 2
after=$(curl -s $PAY/api/accounts/balance -H "X-User-Id: $USER_ID" | jget balance)
expect_eq "balance unchanged on duplicate orderId" "$before" "$after"
echo

# ── 8. CAS: two concurrent 100-debits with balance 100 ───
echo "[8] CAS: two concurrent 100-debits with balance 100"
curl -s -X POST $PAY/api/accounts -H "X-User-Id: $USER2" > /dev/null
curl -s -X POST $PAY/api/accounts/deposit -H "X-User-Id: $USER2" -H 'Content-Type: application/json' \
  -d '{"amount":100}' > /dev/null
curl -s -X POST $ORD/orders -H "X-User-Id: $USER2" -H 'Content-Type: application/json' \
  -d '{"amount":100,"description":"A"}' > /dev/null &
curl -s -X POST $ORD/orders -H "X-User-Id: $USER2" -H 'Content-Type: application/json' \
  -d '{"amount":100,"description":"B"}' > /dev/null &
wait
sleep 5
bal2=$(curl -s $PAY/api/accounts/balance -H "X-User-Id: $USER2" | jget balance)
expect_eq "balance2 (not negative)" "0.00" "$bal2"
echo

echo "=== RESULT: PASS=$PASS FAIL=$FAIL ==="
[ "$FAIL" -eq 0 ]