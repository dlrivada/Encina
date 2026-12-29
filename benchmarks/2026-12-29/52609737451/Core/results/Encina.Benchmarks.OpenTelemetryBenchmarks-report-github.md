```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.421 μs | 0.8926 μs | 0.0489 μs |  1.00 |    0.00 | 0.1278 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.415 μs | 0.2696 μs | 0.0148 μs |  1.00 |    0.03 | 0.1278 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 1.701 μs | 0.5551 μs | 0.0304 μs |  1.20 |    0.04 | 0.1469 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 1.620 μs | 0.3531 μs | 0.0194 μs |  1.14 |    0.04 | 0.1469 |   2.41 KB |        1.15 |
