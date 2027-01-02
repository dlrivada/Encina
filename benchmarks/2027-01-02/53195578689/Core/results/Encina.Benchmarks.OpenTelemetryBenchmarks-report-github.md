```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.41 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 2.047 μs | 0.2406 μs | 0.0132 μs |  1.00 |    0.00 | 0.0229 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.767 μs | 0.3646 μs | 0.0200 μs |  0.86 |    0.01 | 0.0248 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 2.030 μs | 1.0337 μs | 0.0567 μs |  0.99 |    0.02 | 0.0267 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 2.022 μs | 0.2784 μs | 0.0153 μs |  0.99 |    0.01 | 0.0267 |   2.41 KB |        1.15 |
