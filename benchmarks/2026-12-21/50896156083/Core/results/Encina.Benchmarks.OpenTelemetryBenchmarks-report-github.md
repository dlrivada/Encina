```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.72GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 2.555 μs | 0.2487 μs | 0.0136 μs |  1.00 | 0.0839 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 2.512 μs | 0.1488 μs | 0.0082 μs |  0.98 | 0.0839 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 3.003 μs | 0.2358 μs | 0.0129 μs |  1.18 | 0.0954 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 3.065 μs | 0.1379 μs | 0.0076 μs |  1.20 | 0.0954 |   2.41 KB |        1.15 |
