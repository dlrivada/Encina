```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.06 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.702 μs | 0.1538 μs | 0.0084 μs |  1.00 | 0.0267 |   2.19 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.658 μs | 0.0993 μs | 0.0054 μs |  0.97 | 0.0267 |   2.19 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 2.099 μs | 0.3524 μs | 0.0193 μs |  1.23 | 0.0305 |   2.56 KB |        1.17 |
| Publish_Notification_WithOpenTelemetry             | 1.922 μs | 0.0502 μs | 0.0028 μs |  1.13 | 0.0305 |   2.56 KB |        1.17 |
