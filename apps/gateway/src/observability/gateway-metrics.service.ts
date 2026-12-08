import { Injectable } from '@nestjs/common';
import type { Request, Response } from 'express';
import { performance } from 'node:perf_hooks';
import { Counter, Histogram, Registry, collectDefaultMetrics } from 'prom-client';

@Injectable()
export class GatewayMetricsService {
  private readonly registry = new Registry();
  private readonly httpRequestsTotal = new Counter({
    name: 'gateway_http_requests_total',
    help: 'Total HTTP requests observed by the gateway.',
    labelNames: ['method', 'route_group', 'status_class'],
    registers: [this.registry],
  });
  private readonly httpRequestDurationSeconds = new Histogram({
    name: 'gateway_http_request_duration_seconds',
    help: 'HTTP request duration in seconds observed by the gateway.',
    labelNames: ['method', 'route_group', 'status_class'],
    buckets: [0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2, 5, 10],
    registers: [this.registry],
  });

  constructor() {
    collectDefaultMetrics({
      register: this.registry,
      prefix: 'gateway_process_',
    });
  }

  attach(request: Request, response: Response): void {
    if (request.metricsAttached) return;
    request.metricsAttached = true;

    const startedAt = request.requestStartedAt ?? performance.now();
    const method = request.method.toUpperCase();
    const routeGroup = this.routeGroup(request.originalUrl);

    let written = false;
    const write = () => {
      if (written) return;
      written = true;
      const statusClass = `${Math.max(1, Math.floor(response.statusCode / 100))}xx`;
      const durationSeconds = Math.max(0, performance.now() - startedAt) / 1000;
      this.httpRequestsTotal.inc({ method, route_group: routeGroup, status_class: statusClass });
      this.httpRequestDurationSeconds.observe(
        { method, route_group: routeGroup, status_class: statusClass },
        durationSeconds,
      );
    };

    response.once('finish', write);
    response.once('close', write);
  }

  async metricsText(): Promise<string> {
    return this.registry.metrics();
  }

  contentType(): string {
    return this.registry.contentType;
  }

  private routeGroup(rawUrl: string | undefined): string {
    const firstSegment = (rawUrl ?? '/').split('?')[0];
    const path = firstSegment && firstSegment.length > 0 ? firstSegment : '/';
    if (path === '/metrics') return 'metrics';
    if (path === '/health' || path === '/health/live' || path === '/health/ready') return 'health';
    if (path === '/docs' || path.startsWith('/docs/')) return 'docs';
    const match = /^\/api\/v\d+\/([^/?]+)/.exec(path);
    if (match?.[1]) return match[1];
    return 'other';
  }
}

