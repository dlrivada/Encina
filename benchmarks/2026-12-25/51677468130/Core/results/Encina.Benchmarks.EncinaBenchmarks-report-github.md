```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.26 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean     | Error     | StdDev    | Median   | Gen0   | Allocated |
|------------------------------------------ |---------:|----------:|----------:|---------:|-------:|----------:|
| Publish_Notification_WithMultipleHandlers | 3.415 μs | 0.0238 μs | 0.0349 μs | 3.395 μs | 0.0458 |   3.75 KB |
| Send_Command_WithInstrumentation          | 3.671 μs | 0.0182 μs | 0.0255 μs | 3.676 μs | 0.0534 |   4.53 KB |
