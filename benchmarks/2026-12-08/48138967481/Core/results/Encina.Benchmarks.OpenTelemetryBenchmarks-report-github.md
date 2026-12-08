```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 2.952 μs | 0.1863 μs | 0.0102 μs |  1.00 | 0.1335 |   2.19 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 2.865 μs | 0.1827 μs | 0.0100 μs |  0.97 | 0.1335 |   2.19 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 3.233 μs | 0.1629 μs | 0.0089 μs |  1.10 | 0.1564 |   2.56 KB |        1.17 |
| Publish_Notification_WithOpenTelemetry             | 3.206 μs | 0.1489 μs | 0.0082 μs |  1.09 | 0.1564 |   2.56 KB |        1.17 |
