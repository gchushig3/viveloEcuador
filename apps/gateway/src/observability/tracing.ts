import { diag, DiagConsoleLogger, DiagLogLevel } from '@opentelemetry/api';
import { getNodeAutoInstrumentations } from '@opentelemetry/auto-instrumentations-node';
import { OTLPTraceExporter } from '@opentelemetry/exporter-trace-otlp-http';
import { Resource } from '@opentelemetry/resources';
import { NodeSDK } from '@opentelemetry/sdk-node';

let sdk: NodeSDK | null = null;

function tracingEnabled(): boolean {
  const value = (process.env.OTEL_ENABLED ?? 'true').toLowerCase();
  return value !== '0' && value !== 'false' && value !== 'off';
}

function traceExporterUrl(): string {
  return process.env.OTEL_EXPORTER_OTLP_TRACES_ENDPOINT
    ?? process.env.OTEL_EXPORTER_OTLP_ENDPOINT
    ?? 'http://localhost:4318/v1/traces';
}

export async function initializeTracing(): Promise<void> {
  if (!tracingEnabled() || sdk) return;

  const serviceName = process.env.OTEL_SERVICE_NAME ?? 'descubre-ec-gateway';
  const serviceVersion = process.env.OTEL_SERVICE_VERSION ?? process.env.npm_package_version ?? '1.0.0';
  const environment = process.env.OTEL_DEPLOYMENT_ENVIRONMENT ?? process.env.NODE_ENV ?? 'development';

  diag.setLogger(new DiagConsoleLogger(), DiagLogLevel.ERROR);

  sdk = new NodeSDK({
    resource: new Resource({
      'service.name': serviceName,
      'service.version': serviceVersion,
      'deployment.environment': environment,
    }),
    traceExporter: new OTLPTraceExporter({
      url: traceExporterUrl(),
    }),
    instrumentations: [getNodeAutoInstrumentations()],
  });

  try {
    await sdk.start();
    process.stdout.write(`${JSON.stringify({
      event: 'observability.tracing.started',
      service: serviceName,
      exporter: traceExporterUrl(),
      environment,
    })}\n`);
  } catch (error) {
    sdk = null;
    const reason = error instanceof Error ? error.message : 'unknown error';
    process.stderr.write(`observability: tracing startup failed: ${reason.slice(0, 300)}\n`);
  }
}

export async function shutdownTracing(): Promise<void> {
  if (!sdk) return;
  try {
    await sdk.shutdown();
  } catch (error) {
    const reason = error instanceof Error ? error.message : 'unknown error';
    process.stderr.write(`observability: tracing shutdown failed: ${reason.slice(0, 300)}\n`);
  } finally {
    sdk = null;
  }
}

