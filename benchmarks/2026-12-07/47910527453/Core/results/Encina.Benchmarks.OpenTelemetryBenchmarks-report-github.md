```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.29 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.891 μs | 0.0889 μs | 0.0049 μs |  1.00 | 0.0267 |   2.19 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.839 μs | 0.1399 μs | 0.0077 μs |  0.97 | 0.0267 |   2.19 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 2.185 μs | 0.2922 μs | 0.0160 μs |  1.16 | 0.0305 |   2.56 KB |        1.17 |
| Publish_Notification_WithOpenTelemetry             | 2.121 μs | 0.2436 μs | 0.0134 μs |  1.12 | 0.0305 |   2.56 KB |        1.17 |
