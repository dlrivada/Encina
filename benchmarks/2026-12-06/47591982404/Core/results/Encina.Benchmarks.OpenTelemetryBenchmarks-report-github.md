```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                             | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 2.221 μs | 0.0085 μs | 0.0121 μs | 2.223 μs |  1.00 |    0.00 | 0.0267 |   2.19 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 2.233 μs | 0.0544 μs | 0.0798 μs | 2.279 μs |  1.01 |    0.04 | 0.0267 |   2.19 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 2.609 μs | 0.0352 μs | 0.0504 μs | 2.641 μs |  1.17 |    0.02 | 0.0305 |   2.56 KB |        1.17 |
| Publish_Notification_WithOpenTelemetry             | 2.591 μs | 0.0659 μs | 0.0924 μs | 2.526 μs |  1.17 |    0.04 | 0.0305 |   2.56 KB |        1.17 |
