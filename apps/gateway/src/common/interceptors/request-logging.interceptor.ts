import { Injectable } from '@nestjs/common';
import type { CallHandler, ExecutionContext, NestInterceptor } from '@nestjs/common';
import type { Request, Response } from 'express';
import type { Observable } from 'rxjs';
import { attachStructuredAccessLog } from '../../infrastructure/logging/structured-access-log.js';
import { GatewayMetricsService } from '../../observability/gateway-metrics.service.js';

@Injectable()
export class RequestLoggingInterceptor implements NestInterceptor {
  constructor(private readonly metrics: GatewayMetricsService) {}

  intercept(context: ExecutionContext, next: CallHandler): Observable<unknown> {
    const request = context.switchToHttp().getRequest<Request>();
    const response = context.switchToHttp().getResponse<Response>();
    attachStructuredAccessLog(request, response);
    this.metrics.attach(request, response);
    return next.handle();
  }
}
