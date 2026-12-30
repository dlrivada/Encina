```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.41GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error    | StdDev    | Gen0   | Allocated |
|------------------------------------------ |---------:|---------:|----------:|-------:|----------:|
| Publish_Notification_WithMultipleHandlers | 4.569 μs | 1.199 μs | 0.0657 μs | 0.2289 |   3.75 KB |
| Send_Command_WithInstrumentation          | 6.002 μs | 1.917 μs | 0.1051 μs | 0.2747 |   4.53 KB |
