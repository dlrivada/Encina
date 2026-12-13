```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean     | Error     | StdDev    | Median   | Gen0   | Allocated |
|------------------------------------------ |---------:|----------:|----------:|---------:|-------:|----------:|
| Publish_Notification_WithMultipleHandlers | 4.405 μs | 0.0465 μs | 0.0651 μs | 4.445 μs | 0.2289 |   3.75 KB |
| Send_Command_WithInstrumentation          | 5.918 μs | 0.0160 μs | 0.0235 μs | 5.920 μs | 0.2747 |   4.53 KB |
