```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.29GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 2.219 μs | 0.0227 μs | 0.0012 μs |  1.00 | 0.0229 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.953 μs | 0.3737 μs | 0.0205 μs |  0.88 | 0.0229 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 2.173 μs | 0.0405 μs | 0.0022 μs |  0.98 | 0.0267 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 2.176 μs | 0.0715 μs | 0.0039 μs |  0.98 | 0.0267 |   2.41 KB |        1.15 |
