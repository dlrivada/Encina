```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 2.362 μs | 0.1272 μs | 0.0070 μs |  1.00 | 0.0229 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 2.120 μs | 0.1788 μs | 0.0098 μs |  0.90 | 0.0229 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 2.436 μs | 0.0470 μs | 0.0026 μs |  1.03 | 0.0267 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 2.463 μs | 0.1314 μs | 0.0072 μs |  1.04 | 0.0267 |   2.41 KB |        1.15 |
