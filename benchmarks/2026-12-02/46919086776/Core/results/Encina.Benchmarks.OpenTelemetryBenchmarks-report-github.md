```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.09 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.573 μs | 0.4356 μs | 0.0239 μs |  1.00 |    0.00 | 0.0267 |   2.19 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.585 μs | 0.0647 μs | 0.0035 μs |  1.01 |    0.01 | 0.0267 |   2.19 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 1.855 μs | 0.1257 μs | 0.0069 μs |  1.18 |    0.02 | 0.0305 |   2.56 KB |        1.17 |
| Publish_Notification_WithOpenTelemetry             | 1.782 μs | 0.0314 μs | 0.0017 μs |  1.13 |    0.01 | 0.0305 |   2.56 KB |        1.17 |
