```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 3.031 μs | 0.2430 μs | 0.0133 μs |  1.00 | 0.1335 |   2.19 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 2.894 μs | 0.1593 μs | 0.0087 μs |  0.96 | 0.1335 |   2.19 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 3.278 μs | 0.3081 μs | 0.0169 μs |  1.08 | 0.1564 |   2.56 KB |        1.17 |
| Publish_Notification_WithOpenTelemetry             | 3.246 μs | 0.8040 μs | 0.0441 μs |  1.07 | 0.1564 |   2.56 KB |        1.17 |
