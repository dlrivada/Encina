```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 2.815 μs | 0.0304 μs | 0.0436 μs |  1.00 |    0.00 | 0.1259 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 2.743 μs | 0.0146 μs | 0.0219 μs |  0.97 |    0.02 | 0.1259 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 3.074 μs | 0.0178 μs | 0.0261 μs |  1.09 |    0.02 | 0.1450 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 3.047 μs | 0.0156 μs | 0.0224 μs |  1.08 |    0.02 | 0.1450 |   2.41 KB |        1.15 |
