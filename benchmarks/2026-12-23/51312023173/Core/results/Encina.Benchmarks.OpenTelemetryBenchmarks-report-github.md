```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.37GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.31 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.471 μs | 1.1966 μs | 0.0656 μs |  1.00 |    0.00 | 0.1278 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.360 μs | 0.0457 μs | 0.0025 μs |  0.93 |    0.04 | 0.1278 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 1.574 μs | 0.1863 μs | 0.0102 μs |  1.07 |    0.04 | 0.1469 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 1.577 μs | 0.6654 μs | 0.0365 μs |  1.07 |    0.05 | 0.1469 |   2.41 KB |        1.15 |
