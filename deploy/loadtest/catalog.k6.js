// k6 run -e BASE_URL=http://localhost:8080 deploy/loadtest/catalog.k6.js
// The global rate limit is 200 requests / 10 s per IP: raise it while load testing, or you measure 429s.
import http from 'k6/http';
import { check } from 'k6';

const BASE = __ENV.BASE_URL || 'http://localhost:8080';

export const options = {
  stages: [
    { duration: '30s', target: 50 },
    { duration: '1m', target: 200 },
    { duration: '30s', target: 0 },
  ],
  thresholds: {
    http_req_failed: ['rate<0.01'],
    http_req_duration: ['p(95)<300', 'p(99)<800'],
  },
};

export default function () {
  const paths = [
    '/api/products?pageIndex=1&pageSize=12',
    '/api/products/search?term=cla',
    '/api/products/brands',
    '/api/products/1',
  ];
  const response = http.get(BASE + paths[Math.floor(Math.random() * paths.length)]);
  check(response, { 'status is 200': (r) => r.status === 200 });
}
