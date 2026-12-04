```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.93GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.617 μs | 0.5013 μs | 0.0275 μs |  1.00 |    0.00 | 0.1335 |   2.19 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.581 μs | 0.3419 μs | 0.0187 μs |  0.98 |    0.02 | 0.1335 |   2.19 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 1.765 μs | 0.2039 μs | 0.0112 μs |  1.09 |    0.02 | 0.1564 |   2.56 KB |        1.17 |
| Publish_Notification_WithOpenTelemetry             | 1.751 μs | 0.1585 μs | 0.0087 μs |  1.08 |    0.02 | 0.1564 |   2.56 KB |        1.17 |
