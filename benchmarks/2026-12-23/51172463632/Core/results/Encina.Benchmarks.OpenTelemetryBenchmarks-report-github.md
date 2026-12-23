```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.6 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.766 μs | 0.0233 μs | 0.0013 μs |  1.00 | 0.0248 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.614 μs | 0.0296 μs | 0.0016 μs |  0.91 | 0.0248 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 1.906 μs | 0.1425 μs | 0.0078 μs |  1.08 | 0.0286 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 1.824 μs | 0.0344 μs | 0.0019 μs |  1.03 | 0.0286 |   2.41 KB |        1.15 |
