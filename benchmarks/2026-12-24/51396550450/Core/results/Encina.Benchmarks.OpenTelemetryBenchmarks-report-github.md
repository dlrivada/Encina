```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.748 μs | 0.0768 μs | 0.0042 μs |  1.00 | 0.0248 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.569 μs | 0.0249 μs | 0.0014 μs |  0.90 | 0.0248 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 1.829 μs | 0.0276 μs | 0.0015 μs |  1.05 | 0.0286 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 1.828 μs | 0.0455 μs | 0.0025 μs |  1.05 | 0.0286 |   2.41 KB |        1.15 |
