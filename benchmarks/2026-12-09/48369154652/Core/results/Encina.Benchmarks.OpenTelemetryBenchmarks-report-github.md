```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.613 μs | 0.1543 μs | 0.0085 μs |  1.00 | 0.0248 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.607 μs | 0.0796 μs | 0.0044 μs |  1.00 | 0.0248 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 1.992 μs | 0.1321 μs | 0.0072 μs |  1.24 | 0.0267 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 1.938 μs | 0.2296 μs | 0.0126 μs |  1.20 | 0.0267 |   2.41 KB |        1.15 |
