```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 2.875 μs | 0.1581 μs | 0.0087 μs |  1.00 | 0.1335 |   2.19 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 2.857 μs | 0.1509 μs | 0.0083 μs |  0.99 | 0.1335 |   2.19 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 3.147 μs | 0.1239 μs | 0.0068 μs |  1.09 | 0.1564 |   2.56 KB |        1.17 |
| Publish_Notification_WithOpenTelemetry             | 3.183 μs | 0.1083 μs | 0.0059 μs |  1.11 | 0.1564 |   2.56 KB |        1.17 |
