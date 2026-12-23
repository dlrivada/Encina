```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.760 μs | 0.2080 μs | 0.0114 μs |  1.00 | 0.0248 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.594 μs | 0.0448 μs | 0.0025 μs |  0.91 | 0.0248 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 1.815 μs | 0.1570 μs | 0.0086 μs |  1.03 | 0.0286 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 1.803 μs | 0.0654 μs | 0.0036 μs |  1.02 | 0.0286 |   2.41 KB |        1.15 |
