```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.965 μs | 0.1155 μs | 0.0063 μs |  1.00 |    0.00 | 0.1259 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.937 μs | 0.0179 μs | 0.0010 μs |  0.99 |    0.00 | 0.1259 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 2.239 μs | 0.1211 μs | 0.0066 μs |  1.14 |    0.00 | 0.1450 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 2.312 μs | 1.4660 μs | 0.0804 μs |  1.18 |    0.04 | 0.1450 |   2.41 KB |        1.15 |
