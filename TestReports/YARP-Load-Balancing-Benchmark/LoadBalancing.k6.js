import http from 'k6/http';
import { check } from 'k6';
import { Counter } from 'k6/metrics';

// شمارنده درخواست‌های هر سرور
const server7001 = new Counter('server_7001');
const server7002 = new Counter('server_7002');
const server7003 = new Counter('server_7003');

// شمارنده درخواست‌های ناموفق
const failedRequests = new Counter('failed_requests');

// تنظیمات تست بار
export const options = {
    scenarios: {
        load_balancing: {
            executor: 'constant-arrival-rate',
            rate: 30,
            timeUnit: '1s',
            duration: '30s',
            preAllocatedVUs: 80,
            maxVUs: 150,
        },
    },

    summaryTrendStats: [
        'avg',
        'min',
        'med',
        'max',
        'p(90)',
        'p(95)',
        'p(99)',
    ],
};

// اجرای درخواست
export default function () {

    const response = http.get(
        'http://localhost:7000/api/trips/1001'
    );

    const success = check(response, {
        'status is 200': (r) => r.status === 200,
    });

    if (!success) {
        failedRequests.add(1);
        return;
    }

    const data = response.json();

    // شناسایی سرور پردازش‌کننده
    switch (data.instancePort) {

        case 7001:
            server7001.add(1);
            break;

        case 7002:
            server7002.add(1);
            break;

        case 7003:
            server7003.add(1);
            break;
    }
}