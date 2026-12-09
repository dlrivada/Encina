```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 2.691 μs | 0.2350 μs | 0.0129 μs |  1.00 | 0.1259 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 2.753 μs | 0.3551 μs | 0.0195 μs |  1.02 | 0.1259 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 3.024 μs | 0.0960 μs | 0.0053 μs |  1.12 | 0.1450 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 3.049 μs | 0.2807 μs | 0.0154 μs |  1.13 | 0.1450 |   2.41 KB |        1.15 |
