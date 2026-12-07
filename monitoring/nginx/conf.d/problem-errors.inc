# Included in a server block: nginx's own errors (rate limit and gateway errors) become
# RFC 7807 problem responses with the same shape as the API's (title, status, detail, code, traceId).
#
# Only errors made by nginx itself are replaced. proxy_intercept_errors stays off, so the
# API's own error responses (e.g. 503 Search.Unavailable) reach the client unchanged.
#
# $req_id only ever holds [A-Za-z0-9._:-] (see the map in default.conf), so it is safe to
# put into the JSON as is.

# A named location keeps the original method (a plain error_page URI turns a POST into a GET),
# which $retry_after needs to recognise a rejected booking.
error_page 429 @rate_limited;
error_page 502 /_errors/502;
error_page 503 /_errors/503;
error_page 504 /_errors/504;

location @rate_limited {
    default_type application/problem+json;
    add_header X-Request-Id $req_id always;
    add_header Retry-After $retry_after always;
    return 429 '{"title":"Gateway.RateLimited","status":429,"detail":"Too many requests. Please wait a moment and try again.","code":"Gateway.RateLimited","traceId":"$req_id"}\n';
}

location = /_errors/502 {
    internal;
    default_type application/problem+json;
    add_header X-Request-Id $req_id always;
    add_header X-Upstream $upstream_addr always;
    return 502 '{"title":"Gateway.Unavailable","status":502,"detail":"The service is temporarily unavailable. Please try again shortly.","code":"Gateway.Unavailable","traceId":"$req_id"}\n';
}

location = /_errors/503 {
    internal;
    default_type application/problem+json;
    add_header X-Request-Id $req_id always;
    add_header X-Upstream $upstream_addr always;
    return 503 '{"title":"Gateway.Overloaded","status":503,"detail":"The service is busy. Please try again shortly.","code":"Gateway.Overloaded","traceId":"$req_id"}\n';
}

location = /_errors/504 {
    internal;
    default_type application/problem+json;
    add_header X-Request-Id $req_id always;
    add_header X-Upstream $upstream_addr always;
    return 504 '{"title":"Gateway.Timeout","status":504,"detail":"The service took too long to answer. Please try again.","code":"Gateway.Timeout","traceId":"$req_id"}\n';
}
