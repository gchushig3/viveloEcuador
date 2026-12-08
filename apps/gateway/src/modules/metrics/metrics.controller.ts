import { Controller, Get, Res } from '@nestjs/common';
import type { Response } from 'express';
import { Public } from '../../common/decorators/public.decorator.js';
import { GatewayMetricsService } from '../../observability/gateway-metrics.service.js';

@Controller()
export class MetricsController {
  constructor(private readonly metrics: GatewayMetricsService) {}

  @Public()
  @Get('metrics')
  async scrape(@Res({ passthrough: true }) response: Response): Promise<string> {
    response.setHeader('content-type', this.metrics.contentType());
    return this.metrics.metricsText();
  }
}
