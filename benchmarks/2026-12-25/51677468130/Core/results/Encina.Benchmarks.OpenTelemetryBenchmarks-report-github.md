```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Send_Request_Baseline_WithoutOpenTelemetry         | 1.849 μs | 0.0147 μs | 0.0210 μs |  1.00 |    0.00 | 0.1278 |   2.09 KB |        1.00 |
| Send_Request_WithOpenTelemetry                     | 1.875 μs | 0.0176 μs | 0.0253 μs |  1.01 |    0.02 | 0.1278 |   2.09 KB |        1.00 |
| Publish_Notification_Baseline_WithoutOpenTelemetry | 2.206 μs | 0.0156 μs | 0.0223 μs |  1.19 |    0.02 | 0.1450 |   2.41 KB |        1.15 |
| Publish_Notification_WithOpenTelemetry             | 2.237 μs | 0.0169 μs | 0.0253 μs |  1.21 |    0.02 | 0.1450 |   2.41 KB |        1.15 |
