#!/usr/bin/env bash
# End-to-end smoke test against a running OutletIQ API (local `dotnet run` or `docker compose up`).
# Uses the demo users from the seed data. Requires curl and jq.
#   ./scripts/smoke-test.sh                 # defaults to http://localhost:5080
#   ./scripts/smoke-test.sh http://localhost:8080
set -euo pipefail
BASE="${1:-http://localhost:5080}"
pass=0; fail=0
check() { if [ "$2" = "$3" ]; then echo "  ok   $1"; pass=$((pass+1)); else echo "  FAIL $1 (expected $3, got $2)"; fail=$((fail+1)); fi; }
login() { curl -s -X POST "$BASE/api/auth/login" -H 'Content-Type: application/json' -d "{\"userName\":\"$1\",\"password\":\"$2\"}" | jq -r .accessToken; }
code() { curl -s -o /dev/null -w '%{http_code}' "$@"; }

echo "Health"
check "GET /health" "$(code "$BASE/health")" 200

echo "Auth"
check "wrong password is 401" "$(code -X POST "$BASE/api/auth/login" -H 'Content-Type: application/json' -d '{"userName":"admin","password":"nope"}')" 401
ADMIN=$(login admin 'Admin@123'); CASHIER=$(login cashier.pat01 'Cashier@123'); MANAGER=$(login manager.pat01 'Manager@123')
check "admin token issued" "$([ ${#ADMIN} -gt 50 ] && echo yes)" yes
check "no token is 401" "$(code "$BASE/api/outlets")" 401
ME=$(curl -s "$BASE/api/auth/me" -H "Authorization: Bearer $CASHIER")
OUTLET=$(echo "$ME" | jq -r '.outlets[0].id'); OCODE=$(echo "$ME" | jq -r '.outlets[0].code')
check "cashier sees exactly one outlet" "$(echo "$ME" | jq '.outlets | length')" 1

echo "Role checks"
check "cashier cannot open reports (403)" "$(code "$BASE/api/reports/sales-summary" -H "Authorization: Bearer $CASHIER")" 403
OTHER=$(curl -s "$BASE/api/outlets" -H "Authorization: Bearer $ADMIN" | jq -r --arg o "$OUTLET" '[.[] | select(.id != $o)][0].id')
check "cashier cannot read another outlet's stock (403)" "$(code "$BASE/api/stock?outletId=$OTHER" -H "Authorization: Bearer $CASHIER")" 403

echo "POS catalog + offline sync (idempotent)"
CATALOG=$(curl -s "$BASE/api/pos/catalog?outletId=$OUTLET" -H "Authorization: Bearer $CASHIER")
ITEM=$(echo "$CATALOG" | jq -r '.[0].itemId'); PRICE=$(echo "$CATALOG" | jq -r '.[0].price'); GST=$(echo "$CATALOG" | jq -r '.[0].gstRate')
STOCK_BEFORE=$(echo "$CATALOG" | jq -r '.[0].stockQuantity')
BILL_ID=$(cat /proc/sys/kernel/random/uuid); TODAY=$(TZ=Asia/Kolkata date +%F); NUM="$OCODE-$(TZ=Asia/Kolkata date +%y%m%d)-T9-$RANDOM"
BODY=$(jq -n --arg id "$BILL_ID" --arg o "$OUTLET" --arg n "$NUM" --arg d "$TODAY" --arg i "$ITEM" --argjson p "$PRICE" --argjson g "$GST" \
  '{deviceId:"smoke", bills:[{id:$id, outletId:$o, billNumber:$n, businessDate:$d, billedAt:(now|todate), paymentMode:"Cash", lines:[{itemId:$i, quantity:2, unitPrice:$p, gstRate:$g}]}]}')
R1=$(curl -s -X POST "$BASE/api/sync/bills" -H "Authorization: Bearer $CASHIER" -H 'Content-Type: application/json' -d "$BODY" | jq -r '.results[0].status')
R2=$(curl -s -X POST "$BASE/api/sync/bills" -H "Authorization: Bearer $CASHIER" -H 'Content-Type: application/json' -d "$BODY" | jq -r '.results[0].status')
check "first sync creates the bill" "$R1" Created
check "same bill again is Duplicate" "$R2" Duplicate
STOCK_AFTER=$(curl -s "$BASE/api/pos/catalog?outletId=$OUTLET" -H "Authorization: Bearer $CASHIER" | jq -r --arg i "$ITEM" '.[] | select(.itemId==$i) | .stockQuantity')
check "stock went down by 2 exactly once" "$(echo "$STOCK_BEFORE - $STOCK_AFTER" | bc)" "2.000"

echo "Void with audit"
check "cashier cannot void (403)" "$(code -X POST "$BASE/api/bills/$BILL_ID/void" -H "Authorization: Bearer $CASHIER" -H 'Content-Type: application/json' -d '{"reason":"test"}')" 403
check "manager voids the bill" "$(curl -s -X POST "$BASE/api/bills/$BILL_ID/void" -H "Authorization: Bearer $MANAGER" -H 'Content-Type: application/json' -d '{"reason":"Smoke test"}' | jq -r .status)" Voided
check "voiding twice is 409" "$(code -X POST "$BASE/api/bills/$BILL_ID/void" -H "Authorization: Bearer $MANAGER" -H 'Content-Type: application/json' -d '{"reason":"again"}')" 409
check "audit has the void" "$(curl -s "$BASE/api/audit?entityName=Bill" -H "Authorization: Bearer $ADMIN" | jq -r --arg b "$BILL_ID" '[.items[] | select(.entityId==$b and .action=="Voided")] | length')" 1

echo "Reports and AI"
check "sales summary has sales" "$(curl -s "$BASE/api/reports/sales-summary" -H "Authorization: Bearer $ADMIN" | jq '.totalSales > 0')" true
check "weekly comparison has 7 days" "$(curl -s "$BASE/api/reports/weekly-comparison" -H "Authorization: Bearer $ADMIN" | jq '.days | length')" 7
AI=$(curl -s -X POST "$BASE/api/ai/ask" -H "Authorization: Bearer $MANAGER" -H 'Content-Type: application/json' -d '{"question":"Which outlets sold the most in the last 7 days?"}')
check "AI answer only covers the manager's outlet" "$(echo "$AI" | jq -r '[.rows[][0]] | unique | join(",")')" "$OCODE"
check "AI suggests a chart or single row" "$(echo "$AI" | jq -r '(.rows|length) >= 1')" true

echo "Day close"
YESTERDAY=$(TZ=Asia/Kolkata date -d yesterday +%F)
PREVIEW=$(curl -s "$BASE/api/day-close/preview?outletId=$OUTLET&businessDate=$YESTERDAY" -H "Authorization: Bearer $MANAGER")
EXPECTED=$(echo "$PREVIEW" | jq -r .expectedCash)
CLOSE=$(curl -s -X POST "$BASE/api/day-close" -H "Authorization: Bearer $MANAGER" -H 'Content-Type: application/json' -d "{\"outletId\":\"$OUTLET\",\"businessDate\":\"$YESTERDAY\",\"countedCash\":$EXPECTED}")
check "day close with exact cash is Balanced" "$(echo "$CLOSE" | jq -r .status)" Balanced
check "closing the same day again is 409" "$(code -X POST "$BASE/api/day-close" -H "Authorization: Bearer $MANAGER" -H 'Content-Type: application/json' -d "{\"outletId\":\"$OUTLET\",\"businessDate\":\"$YESTERDAY\",\"countedCash\":1}")" 409

echo; echo "Passed: $pass  Failed: $fail"
[ "$fail" -eq 0 ]
