```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 2.720 μs | 0.5765 μs | 0.0316 μs |  1.00 | 0.1335 |   2.19 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 2.650 μs | 0.0264 μs | 0.0014 μs |  0.97 | 0.1335 |   2.19 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 3.070 μs | 0.5546 μs | 0.0304 μs |  1.13 | 0.1564 |   2.56 KB |        1.17 |
| Publish_Notification_WithOpenTelemetry             | 2.988 μs | 0.2464 μs | 0.0135 μs |  1.10 | 0.1564 |   2.56 KB |        1.17 |
