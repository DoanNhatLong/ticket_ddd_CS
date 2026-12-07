# Project status (as of 2026-11-26)

A snapshot of where TrainBooking stands, written so that a new session (human or AI) can pick the
work up again. Read this first, then `CLAUDE.md`, `web/CLAUDE.md`, `GLOSSARY.md` and the tickets.
Update this file whenever a larger piece of work is finished.

## What the project is

A train ticket booking system built for learning:

- **Backend:** .NET 8 API, DDD with Domain / Application / Infrastructure / Api layers, MediatR,
  FastEndpoints, EF Core with Pomelo (MySQL). Runs on `http://localhost:7777`.
- **Frontend:** `web/` (Vite + React + TypeScript), `http://localhost:5173`, proxies `/api` to the API.
- **Infrastructure (Docker Compose):** MySQL, Redis, Prometheus, Grafana, mysqld/redis exporters,
  the ELK stack (Elasticsearch, Logstash, Kibana) and nginx.
- The customer is identified by the `X-Customer-Id` header (seed users 1–3 are customers, 4 staff,
  5 admin). There is no real authentication yet.

## How to run it

```powershell
cd "D:\0 CS\project_ticket"
docker compose up -d                        # everything; or only: mysql-db redis elasticsearch
dotnet run --project TrainBooking.Api       # wait for "Indexed 5 stations." / "Indexed 5 train trips."
# optional second API copy behind nginx (another terminal; --no-build because copy 1 locks the exe):
dotnet run --project TrainBooking.Api --no-build --launch-profile http-2
cd web; npm run dev                         # http://localhost:5173 (dev, hot reload)
# or the built app through nginx: cd web; npm run build  -> http://localhost:8080
```

| Service | Address | Notes |
|---|---|---|
| API | http://localhost:7777 | Postman collection: `docs/postman/TrainBooking.postman_collection.json` |
| Web | http://localhost:5173 (dev) / http://localhost:8080 (built, via nginx) | |
| MySQL | localhost:3306 | Dev database `0test1`, test database `trainbooking_test`; root password in `.env` |
| Redis | localhost:6380 | Registered in the API but not used yet |
| Elasticsearch | http://localhost:9200 | Single node, security disabled (dev only) |
| Kibana | http://localhost:5601 | Dashboard "TrainBooking logs" |
| Grafana / Prometheus | :3000 / :9090 | API, MySQL and Redis metrics |
| API copy 2 | http://localhost:7778 | Profile `http-2`; see "Two API copies behind nginx" |
| Nginx | http://localhost:8080 | `/` the built web app (`web/dist`), `/api/` spread over 7777 and 7778 |

Things that have bitten us:

- A native Windows MySQL service (`MySQL84`) used to hold port 3306, so the API silently talked to
  the wrong database. It is now stopped and set to Manual. If `train_mysql` shows no
  `0.0.0.0:3306->3306/tcp`, check that first.
- Port 7777 is inside a Windows-reserved range on this machine; it was excluded manually with
  `netsh int ipv4 add excludedportrange`.
- Stop the API (both copies) before `dotnet build` (the running exe is locked), and before stopping Docker
  (otherwise the booking expiry job logs a connection error every 30 s).
- `init.sql` rebuilds the whole schema and seed. To apply it to the dev database:
  `docker cp init.sql train_mysql:/tmp/init.sql` then
  `docker exec train_mysql sh -c 'mysql --default-character-set=utf8mb4 -uroot -p"$MYSQL_ROOT_PASSWORD" < /tmp/init.sql'`.
  Seed train trips run 2027-01-10 to 2027-01-14.

## Two API copies behind nginx

Simulates two servers on one machine. Config: `monitoring/nginx/conf.d/default.conf`.

```
client -> nginx :8080 -> /api/ -> upstream trainbooking_api
                                   |-- host.docker.internal:7777  api-1 (profile "http")
                                   `-- host.docker.internal:7778  api-2 (profile "http-2")
```

- Weighted round-robin, api-1 : api-2 = 10 : 18 (for the concurrency experiment). A copy that refuses a connection is skipped for 10 s (`max_fails=1 fail_timeout=10s`)
  and the request goes to the other copy. nginx only retries a POST if it never reached the API.
- Every response through nginx has an `X-Upstream` header naming the copy that answered.
- Experiments: the request header `X-Target-Server: api-1|api-2` skips load balancing and goes to
  that copy (used by the Event tickets buttons). Remove this before exposing nginx to others.
- Request id: every request gets one `X-Request-Id`, kept from the client when it matches
  `^[A-Za-z0-9._:-]{1,64}$`, otherwise made by nginx (or by the API when called directly).
  nginx passes it to the API and returns it on every response, its own 502/504 included; the
  nginx access log shows it as `req_id=`. The API (`Http/RequestIdMiddleware.cs`) logs it as
  `CorrelationId` (`correlationId` in Kibana) and uses it as `HttpContext.TraceIdentifier`.
  Find one request everywhere: Kibana `correlationId : "<id>"`, nginx `docker logs train_nginx | grep <id>`.
- Web app: nginx serves `web/dist` (bind mount, read-only) at `/`, so the app and `/api/` share one
  origin and need neither CORS nor the Vite proxy. Run `npm run build` in `web/` to update it; no
  nginx restart needed. Unknown paths fall back to `index.html` (client-side routes survive a reload);
  `index.html` is `no-cache`, `/assets/*` (hashed names) are cached for a year (`immutable`), a
  missing asset is a plain 404 without that cache header. JS 244 KB -> 77 KB with gzip.
  An empty or missing `web/dist` makes `/` return 403/404 until the app is built.
- Rate limits (per client address, `default.conf`); over the limit nginx answers **429** with
  `code: Gateway.RateLimited` and `Retry-After`, and the request never reaches the API:

  | Requests | Rate | Burst | Accepted at once |
  |---|---|---|---|
  | `POST /api/bookings` | 5/min | 3 | 4, then one every 12 s |
  | `/api/stations/suggest` | 10/s | 20 | 21 |
  | `/api/train-trips/search` | 5/s | 10 | 11 |
  | all of `/api/` | 20/s | 40 | 41 |

  Web files are not limited. Rejections show in `docker logs train_nginx` (`limiting requests`).
  Limits: every call from this machine appears as `172.18.0.1` and shares one bucket (whether LAN
  clients keep their own address through Kiri is not verified); calling :7777/:7778 directly skips
  them (accepted for now); the web app has not been checked for how it shows `Gateway.RateLimited`.
- Gateway errors: when nginx itself fails (502 no API copy answered, 503, 504 API too slow;
  `proxy_read_timeout` is nginx's default 60 s) it answers with a problem response in the API's
  shape, e.g. `{"title":"Gateway.Unavailable","status":502,...,"code":"Gateway.Unavailable","traceId":"<request id>"}`
  (codes `Gateway.Unavailable` 502, `Gateway.Overloaded` 503, `Gateway.Timeout` 504).
  Config: `monitoring/nginx/conf.d/problem-errors.inc`. `proxy_intercept_errors` is off, so the
  API's own errors (e.g. 503 `Search.Unavailable`) pass through unchanged.
- Compression: gzip for JSON/JS/CSS/SVG when the client sends `Accept-Encoding: gzip`
  (seat map 1138 -> 300 bytes, train trip search 1707 -> 481). The API answers chunked, so
  `gzip_min_length` cannot skip tiny bodies (station suggestions 70 -> 78 bytes); harmless.
- Client address: the API runs `UseForwardedHeaders` (X-Forwarded-For/-Proto) and logs `ClientIp`
  (`clientIp` in Kibana). Only loopback proxies are trusted (through Kiri/Docker Desktop nginx
  reaches the API from loopback); add others in `ForwardedHeaders:KnownProxies`. Through nginx the
  logged address is the one nginx saw (`172.18.0.1` for a call from this machine). Dev caveat: a
  direct call from this machine can fake `X-Forwarded-For`, since loopback is trusted.
- api-2 (`launchSettings.json`, profile `http-2`): `Instance:Name=api-2`, logs to
  `logs/trainbooking-api2-*.json`, Elasticsearch rebuild on startup off, booking expiry job off.
  So only api-1 runs the background work.
- Every log line has an `Instance` property (`instance` in Kibana); Prometheus scrapes both copies
  with the label `instance_name`.
- Gotcha: inside the nginx container `host.docker.internal` also resolves to an IPv6 address that
  cannot be reached. nginx therefore resolves the name itself (`resolver 127.0.0.11 ipv6=off` plus
  `resolve` on each server); with a plain `server host.docker.internal:7777;` it would see 4 servers.
- The `instance` field was added to the log index template; the live data stream got it with
  `PUT logs-trainbooking-default/_mapping`. If the Elasticsearch volume is recreated, the template
  (installed by `elasticsearch-setup`) already has it.

## Running on Kiri (experimental)

[Kiri](https://github.com/libracoder/kiri) is a Docker-compatible engine (Rust, runs in WSL2 on
Windows). It was tried as a learning exercise on 2026-11-30 with Kiri 0.3.0 (Windows beta): the
whole stack runs on it with **no change** to `docker-compose.yml` or any config file. Docker Desktop
stays installed. Since 2026-11-30 the global Docker context is `kiri` (`docker context use kiri`);
`docker context use desktop-linux` switches back.

- Install: `Kiri-<version>-x86_64.msi` from GitHub releases (check it against `SHA256SUMS`; the
  installer is not code-signed). Setup adds the WSL distro `kiri` and the Docker context `kiri`
  (`npipe:////./pipe/kiri`); the current context stays `desktop-linux`. "Reach containers by":
  `localhost` (ports), not `.kiri.local`.
- Never run both engines at once: they publish the same host ports. Before switching, stop the API,
  `docker compose stop`, then quit Docker Desktop (its `restart: always` containers would come back).
- To pick an engine for one shell only (overrides the global context):

  ```powershell
  $env:DOCKER_CONTEXT = "kiri"     # this PowerShell window only
  docker compose up -d --wait
  ```

- Images and volumes are **not** shared with Docker Desktop. On a fresh Kiri engine:
  1. Load `init.sql` into the dev database (same `docker cp` / `docker exec` commands as above).
  2. Start the API, or call the two `POST /api/admin/search/*/rebuild` endpoints once
     Elasticsearch is up.
  3. Re-import `monitoring/kibana/trainbooking-logs.ndjson` (Kibana → Stack Management →
     Saved Objects, or `POST :5601/api/saved_objects/_import?overwrite=true` with `kbn-xsrf: true`).
  Grafana needs nothing: datasource and dashboards come from provisioning.
  Kiri can also copy images/volumes from Docker Desktop (Settings → Import, Docker Desktop running);
  this was not used.
- Verified on Kiri: bind mounts from Windows paths, Docker's DNS `127.0.0.11` (nginx `resolver`),
  `host.docker.internal` and `extra_hosts: host-gateway` (IPv4 `192.168.65.254` only), healthchecks
  with `depends_on` conditions, `127.0.0.1:` port binding (Kibana), `vm.max_map_count` = 262144
  (enough for Elasticsearch), nginx round-robin over 7777/7778, Prometheus scraping both API copies.
- Host ports are held by `kiri-win` (all interfaces, including the LAN address) and `wslrelay`
  (loopback). That is expected; any other owner means something else holds the port.
- **Failover differs from Docker Desktop** (measured 2026-11-30, api-2 stopped). Kiri's port relay
  accepts the connection to a host port nobody listens on and closes it ~4 s later, so nginx sees
  `upstream prematurely closed connection` instead of `Connection refused`:
  - GET: still moved to the other copy, but that request takes ~4 s.
  - POST: nginx counts the request as sent and does not retry it, so the client gets **502**
    (~4 s) whenever round-robin picks the stopped copy. Docker Desktop refused at once and nginx
    moved the POST to the live copy.
  - After a failure the copy is skipped for `fail_timeout` (10 s), then tried again.
- The test database `trainbooking_test` does not exist on a fresh Kiri engine (only `0test1`);
  create it before `dotnet test`.
- Back to Docker Desktop: stop the API, `docker compose down` (no `-v`, to keep Kiri's data),
  quit Kiri, `docker context use desktop-linux` (and `Remove-Item Env:DOCKER_CONTEXT` if set),
  start Docker Desktop, `docker compose up -d`.
  Uninstalling Kiri (Settings → Apps) deletes its distro with all its images and volumes.

## Business: booking lifecycle

Specification: `.scratch/booking-lifecycle/spec.md`. Vocabulary: `GLOSSARY.md`.
Decision record: `docs/adr/0001-tickets-cover-the-whole-train-trip.md`.

Decided rules: seat hold 5 minutes; cancellation fee 10% when 24 h or more before departure,
20% from 4 h to 24 h, refused under 4 h or after departure (fee rounded down); a payment that
arrives late or twice is returned in full (payment reversal). Out of scope: counter sales,
operator cancellations/delays, selling parts of a train trip.

| Ticket | Status |
|---|---|
| 01 Test harness | Done |
| 02 Seats and fares of a train trip | Done |
| 03 Create a booking with a seat hold | Business logic done; tests not written (file still says ready-for-agent) |
| 04 Seat hold expiry, cancel an unpaid booking | Business logic done; tests deferred |
| 05 Pay a booking | **Next** |
| 06 Payment reversal | Not started (needs 04, 05) |
| 07 Cancel a ticket and refund it | Not started (needs 05) |
| 08 Cancel a whole paid booking | Not started (needs 07) |
| 09 Used tickets and completed bookings | Not started (needs 04, 07) |

Details of what exists:

- Double booking is prevented by MySQL: `Tickets.OccupiedSeatKey` (generated column) has a unique index.
- A booking whose hold ran out becomes `Expired` and its tickets become `Cancelled` (no separate
  ticket status). Expiry happens in three places: when someone books the same seat, in the
  background job `BookingExpiryService` (every 30 s, `BookingExpiry:IntervalSeconds`, 0 disables it),
  and when the booking is read or cancelled.
- Known gaps: ticket responses lack seat number/carriage; a booking code collision gives a 500.
- Seed data inconsistency: booking `BK20261103001` is `Pending` but has a `Completed` payment
  (a late payment; ticket 06 will handle that case).

## API endpoints

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/customers/me` | Current customer (`X-Customer-Id`) |
| GET | `/api/train-trips/{id}/seats` | Seat map with fares and free/taken |
| GET | `/api/train-trips/search?q=&from=&to=&date=&page=&pageSize=` | Search train trips (Elasticsearch) |
| GET | `/api/stations/suggest?q=&max=` | Station suggestions while typing (Elasticsearch) |
| POST | `/api/bookings` | Create a booking (holds seats) |
| GET | `/api/bookings/{code}` | One of the customer's bookings |
| POST | `/api/bookings/{code}/cancel` | Cancel an unpaid booking |
| GET | `/api/bookings` | All bookings (staff view, no auth yet) |
| GET | `/api/users/summary` | Users summary |
| POST | `/api/admin/search/stations/rebuild` | Copy stations from MySQL to Elasticsearch |
| POST | `/api/admin/search/train-trips/rebuild` | Copy train trips from MySQL to Elasticsearch |

Errors are RFC 7807 problem responses with a stable `code` (e.g. `Booking.SeatTaken` 409,
`Search.Unavailable` 503).

## Concurrency experiment (promotion claims)

Learning exercise with the two API copies sharing one database. Tables `Promotions` (seed `TET2027`,
10 claims) and `PromotionClaims`; `POST /api/promotions/{code}/claims` (needs `X-Customer-Id`).

- Step 1 (current): **deliberately unsafe** read-then-write with a 100 ms pause
  (`ClaimPromotionCommandHandler`, `PromotionRepository`). Measured: 30 simultaneous claims all got
  201, 30 claim rows for 10 units, `RemainingQuantity` 8-9 (lost updates).
- Run: `powershell -ExecutionPolicy Bypass -File docs/experiments/promotion-race.ps1`
  (resets the promotion tables, fires the claims through :8080, prints the outcome).
- Watch it: the web app's **Promotion** tab (`PromotionPage.tsx`) polls
  `GET /api/promotions/{code}` every second and shows total, stored remaining, recorded claims,
  whether they add up, and claims per API copy (all from MySQL).
- Next: step 2 in-process lock with one copy (works), step 3 same lock with two copies (fails again),
  step 4 fix in the database or with a distributed lock.
- An existing database needs only the two new tables from the end of `init.sql` (applied to `0test1`
  on Kiri on 2026-12-07).

## Stale cache experiment (event tickets)

Second learning exercise: table `TicketedEvents` (seed `CONCERT2027`, 100 tickets),
`GET /api/events/{code}` and `POST /api/events/{code}/purchases`, web tab **Event tickets**.

- **Deliberately wrong** with two copies: `LocallyCachedTicketedEventRepository` keeps readings in
  each process's memory for 60 s; a sale (atomic `UPDATE`) clears only the selling copy's entry.
  Measured: after one sale api-2 (which sold) answered 99, api-1 still 100, database 99; after the
  60 s both answered 99.
- Steps: `docs/experiments/event-cache-test-steps.txt`.
- Not fixed yet. Options: shared cache in Redis, publish invalidations to all copies, shorter TTL,
  or no cache for this number.

## Elasticsearch search

MySQL is the source of truth; Elasticsearch holds read-only copies that can be rebuilt any time.

- Port in `TrainBooking.Application` (`IStationSuggester`, `ITrainTripSearch`), adapters in
  `TrainBooking.Infrastructure/Search/`. `SearchIndexBuilder` creates a new index, fills it and
  switches the alias (`stations`, `train-trips`), so searches never see a half-built index.
- The API rebuilds both indices on startup (`Elasticsearch:RebuildOnStartup`, default true).
  Nothing updates them when data changes; call the rebuild endpoints after changing stations or trips.
- Matching: `folding` analyzer (lowercase + ASCII folding, so "ha noi" finds "Hà Nội"),
  fuzziness `AUTO` with the first character required to be right.
  - Station suggestions: completion suggester; each station is stored with its name, name without
    "Ga ", city and code.
  - Train trip search: `from`/`to` are exact station codes, `date` is a UTC day, `q` is free text
    where every word must match (typos allowed); departed train trips are never returned.
- Known behaviour: a short train code like `se2` also matches SE4/SE7/SE21 (exact match ranks first);
  words like "đi"/"đến" are not ignored, so "sai gon di da nang" finds nothing.

## Logging (ELK)

```
API (Serilog) → logs/trainbooking-*.json → Logstash → Elasticsearch (logs-trainbooking-default) → Kibana
```

- `TrainBooking.Api/Logging/LoggingSetup.cs`: console + JSON file (`FileLogging` settings: 10 MB per
  file, 7 files). One line per request; `/metrics` and routine SQL are kept out of the file.
  Request bodies and query strings are never logged (passenger data stays out).
- `monitoring/logstash/pipeline/trainbooking.conf`: reads the files, maps the Serilog fields,
  deduplicates by a hash of the line.
- `monitoring/elasticsearch/trainbooking-logs-template.json`: data stream fields and 7-day retention,
  installed by the one-shot `elasticsearch-setup` container.
- `monitoring/kibana/trainbooking-logs.ndjson`: data view + dashboard; re-import it in
  Kibana → Stack Management → Saved Objects if the Elasticsearch volume is lost.

## Frontend (`web/`)

- Train trip search: From/To with station suggestions, date, free text, results with paging;
  "Choose seats" opens the seat map of that trip.
- Seat map, seat selection across trips, passenger details, booking creation, booking confirmation
  with the seat hold countdown.
- Not built yet: cancel / pay buttons, booking history.

## Tests

Testing is deferred (see `CLAUDE.md`). `TrainBooking.Api.Tests` has an HTTP harness against
`trainbooking_test`, but:

- `TripSeatsTests` is probably broken (written against the old schema and seed).
- When tests are resumed, set `BookingExpiry:IntervalSeconds=0` and
  `Elasticsearch:RebuildOnStartup=false` in the test factory, and `FileLogging:Path` to empty;
  otherwise background jobs change data mid-test and tests overwrite the real search indices.
- `trainbooking_test` still has the old seed dates (November 2026) until the harness rebuilds it.

## Possible next steps

1. Ticket 05 (pay a booking), then 06–09.
2. Frontend: cancel and pay buttons, booking history.
3. Keep search indices in sync when trips change (instead of rebuild only).
4. Bind Elasticsearch to `127.0.0.1:9200` (it is open to the LAN with security disabled).
5. Real authentication instead of `X-Customer-Id`.
6. Architecture ideas from `.scratch/architecture-review-20261105.html` (deepen the Booking aggregate).
