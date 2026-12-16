```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 2.483 μs | 0.2925 μs | 0.0160 μs |  1.00 |    0.00 | 0.1259 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 2.519 μs | 0.4523 μs | 0.0248 μs |  1.01 |    0.01 | 0.1259 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 2.860 μs | 0.7634 μs | 0.0418 μs |  1.15 |    0.02 | 0.1450 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 2.893 μs | 0.2274 μs | 0.0125 μs |  1.17 |    0.01 | 0.1450 |   2.41 KB |        1.15 |
