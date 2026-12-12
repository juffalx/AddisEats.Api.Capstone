#!/usr/bin/env bash
# Usage: bash docs/load-orders.sh [base_url]
BASE=${1:-http://localhost:5297}
USERS=10
PER_USER=5
OUT=/tmp/addis-load-results.txt
rm -f "$OUT"

tokens=()
for i in $(seq 1 $USERS); do
  phone=$(printf "09110000%02d" "$i")
  curl -s -o /dev/null -X POST "$BASE/api/v1/auth/register" \
    -H "Content-Type: application/json" \
    -d "{\"phoneNumber\":\"$phone\",\"password\":\"Passw0rd!x\"}"
  token=$(curl -s -X POST "$BASE/api/v1/auth/login" \
    -H "Content-Type: application/json" \
    -d "{\"phoneNumber\":\"$phone\",\"password\":\"Passw0rd!x\"}" \
    | grep -o '"accessToken":"[^"]*"' | cut -d'"' -f4)
  tokens+=("$token")
done

fire() {
  curl -s -o /dev/null -w "%{http_code} %{time_total}\n" -X POST "$BASE/api/v1/orders" \
    -H "Authorization: Bearer $1" -H "Content-Type: application/json" \
    -d '{"restaurantId":1,"menuItemId":1,"customerName":"Load Test","deliveryAddress":"Bole","customerPhone":"0911000001","quantity":1,"customerEmail":"load@example.com"}' >> "$OUT"
}

for t in "${tokens[@]}"; do
  for n in $(seq 1 $PER_USER); do fire "$t" & done
done
wait

echo "requests: $(wc -l < "$OUT")   non-2xx: $(awk '$1 !~ /^2/' "$OUT" | wc -l)"
awk '{s+=$2; if ($2>m) m=$2} END {printf "avg %.3fs   max %.3fs\n", s/NR, m}' "$OUT"

## Audit
- `.Result` / `.Wait()` / `GetAwaiter().GetResult()` found: <your count>, all fixed.
- OrderService: `_nextId++` replaced by `Interlocked.Increment`; the static order list is now accessed under a lock.
- Jobs never carry the request token. The worker passes its own stopping token to every handler.