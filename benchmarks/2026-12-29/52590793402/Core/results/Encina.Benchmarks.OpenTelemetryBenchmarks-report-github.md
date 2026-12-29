```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.752 μs | 1.1438 μs | 0.0627 μs |  1.00 |    0.00 | 0.0248 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.479 μs | 0.1223 μs | 0.0067 μs |  0.84 |    0.03 | 0.0248 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 1.766 μs | 1.8608 μs | 0.1020 μs |  1.01 |    0.06 | 0.0286 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 1.809 μs | 2.0257 μs | 0.1110 μs |  1.03 |    0.06 | 0.0286 |   2.41 KB |        1.15 |
